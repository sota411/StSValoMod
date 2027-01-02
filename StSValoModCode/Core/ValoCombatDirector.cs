using StSValoMod.StSValoModCode.Characters.Fade;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Clove;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Characters.Jett.Relics;
using StSValoMod.StSValoModCode.Core.Economy;
using StSValoMod.StSValoModCode.Core.Roles;
using StSValoMod.StSValoModCode.Core.Rules;
using StSValoMod.StSValoModCode.Core.Ultimate;

namespace StSValoMod.StSValoModCode.Core;

public sealed class ValoCombatDirector() : CustomSingletonModel(HookType.Combat)
{
    private static readonly Dictionary<Creature, Player> ActiveDirectDamageDealers = [];
    private static readonly Dictionary<Creature, CardModel> FatalCardSources = [];
    private readonly Dictionary<Creature, Player> _fatalDealers = [];
    private readonly HashSet<ulong> _seenCombatPlayers = [];
    private CombatState? _activeCombatState;

    public static bool IsEligibleEnemy(Creature? creature)
    {
        return creature != null &&
               creature.Side == CombatSide.Enemy &&
               !creature.HasPower<MinionPower>() &&
               creature.Powers.All(p => p.ShouldOwnerDeathTriggerFatal());
    }

    public override Task BeforeCombatStart()
    {
        ActiveDirectDamageDealers.Clear();
        FatalCardSources.Clear();
        _fatalDealers.Clear();
        _seenCombatPlayers.Clear();
        _activeCombatState = CombatManager.Instance.DebugOnlyGetState();
        if (_activeCombatState == null) return Task.CompletedTask;

        foreach (var player in _activeCombatState.Players)
        {
            if (player.Character is not IValoAgentCharacter) continue;
            var creds = ValoPlayerData.GetCreds(player);
            creds.ResetCombatCounters();
            ValoPlayerData.GetEntry(player).ResetCombat();
            ValoPlayerData.GetUlt(player).ResetCombat();
            ValoPlayerData.GetPending(player).ResetCombat();
            ValoPlayerData.GetTurnFlags(player).ResetCombat();
            _seenCombatPlayers.Add(player.NetId);
        }
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player.Character is not ChamberCharacter) return;
        ResetTurn(player);
        await ChamberCombat.StartTurn(player, choiceContext);
    }

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Character is not IValoAgentCharacter) return;
        // Chamber resets in BeforeHandDraw; Clove resets at the start of CloveCombat.BeforeHandDraw.
        if (player.Character is not (ChamberCharacter or CloveCharacter)) ResetTurn(player);
        await SyncHudPowersAsync(player, choiceContext);
    }

    internal static void ResetTurn(Player player)
    {
        ValoPlayerData.GetTurnFlags(player).ResetTurn();
        ValoPlayerData.GetEntry(player).ResetTurn();
        ValoPlayerData.GetUlt(player).ResetTurn();
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Character is not IValoAgentCharacter) return;

        var creds = ValoPlayerData.GetCreds(player);

        // Single owner for initial Buy Menu on turn 1
        if (!creds.InitialBuyCompletedThisCombat)
        {
            creds.InitialBuyCompletedThisCombat = true;
            await BuyMenuHelper.OpenBuyMenuAsync(player, choiceContext);
        }

        await FlushPendingReturnsAsync(player, choiceContext);
        if (player.Character is ChamberCharacter)
            await ChamberCombat.AfterDraw(player, choiceContext);
        if (player.Character is FadeCharacter) await FadeCombat.AfterDraw(player, choiceContext);
        await SyncHudPowersAsync(player, choiceContext);
    }

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        // The final hit can end combat before it is written to combat history.
        if (result.WasTargetKilled && result.Receiver.IsEnemy && (dealer?.Player ?? dealer?.PetOwner) is { } killer)
            _fatalDealers[result.Receiver] = killer;

        var player = dealer?.Player;
        if (player == null || player.Character is not IValoAgentCharacter) return;
        if (target.Side != CombatSide.Enemy) return;

        bool isMine = dealer == player.Creature;
        bool brokeBlock = result.WasBlockBroken;
        int hpLost = result.UnblockedDamage;

        if (player.Character is ChamberCharacter && target.CombatState?.CurrentSide == CombatSide.Enemy &&
            !ValoPlayerData.GetTurnFlags(player).Intercepting) return;

        if (player.Character is CloveCharacter)
        {
            if (hpLost > 0 && player.Creature.HasPower<NotDeadYetPower>())
                await CloveCombat.RecordNotDeadYetDamageAsync(player, hpLost, choiceContext);
            return;
        }

        if (brokeBlock || hpLost >= EntryFlaggerState.SingleHitHpThreshold)
        {
            await ProcessHitTriggerAsync(player, brokeBlock, hpLost, isMine, choiceContext);
        }

        // Blade Storm Stance refill & Breach Tempo on block break
        if (isMine && brokeBlock)
        {
            if (player.Creature.HasPower<BladeStormStancePower>())
            {
                await TryTriggerBladeStormRefillAsync(player);
            }
            await TryTriggerBreachTempoAsync(player, choiceContext);
        }
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        _fatalDealers.Remove(creature, out var killer);
        if (wasRemovalPrevented || !IsEligibleEnemy(creature)) return;

        var combatState = creature.CombatState;
        if (combatState == null) return;

        if (source != null) FatalCardSources[creature] = source;
        var credited = source?.Owner
                       ?? ActiveDirectDamageDealers.GetValueOrDefault(creature)
                       ?? killer;
        foreach (var player in combatState.Players)
        {
            if (player.Character is not IValoAgentCharacter agent) continue;

            bool soloFallback = combatState.Players.Count == 1 && player.Character is not FadeCharacter;
            var rewards = KillRewardRules.ForPlayer(credited != null, player.Creature.IsAlive, credited == player, soloFallback);
            if (!rewards.GainsUlt) continue;

            if (!rewards.IsPrimary)
            {
                if (ValoPlayerData.GetUlt(player).OnKill(isEligibleEnemy: true, isPrimary: false))
                    await QueueOrCreateUltAsync(player, agent, choiceContext);
                await SyncHudPowersAsync(player, choiceContext);
                continue;
            }

            var flags = ValoPlayerData.GetTurnFlags(player);
            CombatFeedback.Kill(player, ++flags.KillsThisTurn);

            if (source is Kunai)
            {
                int reloadCount = KunaiReloadRules.ComputeReloadCount(flags.KunaiPlayedThisTurn, flags.KunaiReloadedThisTurn);
                if (reloadCount > 0)
                {
                    flags.KunaiReloadedThisTurn += reloadCount;
                    // The killing play is already in history, but has not reached AfterCardPlayed yet.
                    var played = CombatManager.Instance.History.CardPlaysStarted
                        .Where(e => e.Actor == player.Creature && e.CardPlay.Card is Kunai && e.HappenedThisTurn(combatState))
                        .TakeLast(reloadCount).ToArray();
                    foreach (var entry in played)
                    {
                        if (PileType.Hand.GetPile(player).Cards.Count >= HandSpaceRules.MaxHandSize) break;
                        await CardPileCmd.AddGeneratedCardToCombat(entry.CardPlay.Card.CreateClone(), PileType.Hand, player);
                    }
                }

                var honed = player.Creature.GetPower<HonedBladesPower>();
                if (honed != null && flags.HonedBladesTriggersThisTurn < honed.Amount)
                {
                    flags.HonedBladesTriggersThisTurn++;
                    await PlayerCmd.GainEnergy(1m, player);
                }
            }

            if (agent.AgentRole == ValoAgentRole.Duelist)
            {
                var entry = ValoPlayerData.GetEntry(player);
                bool jettDiff = player.Creature.HasPower<JettDiffPower>();
                int recharges = entry.OnKill(isEligibleEnemy: true, jettDiff);
                for (int i = 0; i < recharges; i++)
                {
                    await QueueOrRechargeSignatureAsync(player, agent, choiceContext);
                }
            }

            var ult = ValoPlayerData.GetUlt(player);
            if (ult.OnKill(isEligibleEnemy: true))
            {
                await QueueOrCreateUltAsync(player, agent, choiceContext);
            }

            if (player.Creature.HasPower<BladeStormStancePower>())
            {
                await TryTriggerBladeStormRefillAsync(player);
            }

            var bounty = player.Creature.GetPower<BountyContractPower>();
            if (bounty != null && bounty.Amount > 0)
            {
                if (ValoPlayerData.GetCreds(player).AddCardIncome(bounty.Amount) > 0)
                {
                    ValoPlayerData.PersistCreds(player);
                }
            }

            await SyncHudPowersAsync(player, choiceContext);
        }
    }

    // AfterDeath confirms the kill even when Decay, rather than raw damage, finished the target.
    public static bool WasKilledByCard(CardModel card, Creature target) =>
        target.IsDead && FatalCardSources.TryGetValue(target, out var source) && source == card;

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target.Player?.Character is IValoAgentCharacter && dealer?.IsEnemy == true &&
            props.HasFlag(ValueProp.Move) && result.TotalDamage > 0)
            AgentMotion.Hit(target, result.UnblockedDamage == 0);
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        var player = cardPlay.Card.Owner;
        if (cardPlay.Card.Type == CardType.Attack && player.Character is IValoAgentCharacter)
            AgentMotion.Attack(player.Creature);
        if (cardPlay.Card is BespokeWeapon weapon)
            WeaponVisual.PunchThrough(weapon);
        // Use the slot freed by this play before its effect generates a new card.
        return player.Character is ChamberCharacter or FadeCharacter or CloveCharacter
            ? FlushPendingReturnsAsync(player, new BlockingPlayerChoiceContext())
            : Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var player = cardPlay.Card.Owner;
        if (player == null || player.Character is not IValoAgentCharacter) return;

        var flags = ValoPlayerData.GetTurnFlags(player);
        if (player.Character is FadeCharacter && cardPlay.Card is NightmareCard nightmare)
        {
            await nightmare.ApplyPlayPenalty(choiceContext);
            if (ValoPlayerData.GetUlt(player).OnNightmare())
                await QueueOrCreateUltAsync(player, (IValoAgentCharacter)player.Character, choiceContext);
        }
        if (flags.ResolvingKeptWeapons && cardPlay.Card is BespokeWeapon)
            await ChamberCombat.WeaponFired(player, choiceContext);
        if (cardPlay.Card is not ValoBuyOptionCard)
        {
            flags.CardsPlayedThisTurn++;
        }
        if (cardPlay.Card is Kunai)
        {
            flags.KunaiPlayedThisTurn++;
        }
        if (cardPlay.Card.Type == CardType.Skill)
        {
            flags.PlayedSkillThisTurn = true;
        }
        if (cardPlay.Card is Tailwind)
        {
            flags.UsedTailwindThisTurn = true;
        }

        if (cardPlay.Card == flags.FreeCardSource)
        {
            flags.FreeCardSource = null;
        }
        else if (flags.FreeCardsRemainingThisTurn > 0 && cardPlay.Card is not ValoBuyOptionCard)
        {
            flags.FreeCardsRemainingThisTurn--;
        }

        var gale = player.Relics.OfType<UnleashedGale>().FirstOrDefault();
        if (gale != null && !flags.UnleashedGaleDrawUsedThisTurn && cardPlay.Card.EnergyCost.GetResolved() == 0)
        {
            flags.UnleashedGaleDrawUsedThisTurn = true;
            gale.Flash();
            await CardPileCmd.Draw(choiceContext, 1m, player);
        }

        await FlushPendingReturnsAsync(player, choiceContext);
    }

    public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
    {
        var player = card.Owner;
        if (player == null || player.Character is not IValoAgentCharacter) return;

        var flags = ValoPlayerData.GetTurnFlags(player);
        flags.DiscardsThisTurn++;

        var phantomStep = player.Creature.GetPower<PhantomStepPower>();
        if (phantomStep != null && phantomStep.Amount > 0 && !flags.PhantomStepUsedThisTurn)
        {
            flags.PhantomStepUsedThisTurn = true;
            await CreatureCmd.GainBlock(player.Creature, phantomStep.Amount, ValueProp.Unpowered, null, fast: true);
        }

        await TriggerSlipstreamAsync(player, choiceContext);
        await FlushPendingReturnsAsync(player, choiceContext);
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        var player = card.Owner;
        if (player == null || player.Character is not IValoAgentCharacter) return;

        if (player.Character is CloveCharacter)
            await CloveCombat.OnCardExhaustedAsync(player, card, choiceContext);
        await TriggerSlipstreamAsync(player, choiceContext);
        await FlushPendingReturnsAsync(player, choiceContext);
    }

    public override Task AfterCombatVictory(CombatRoom room)
    {
        if (Events.ValoRange.IsPractice(room)) return Task.CompletedTask;
        var combatState = room.CombatState;
        if (combatState == null) return Task.CompletedTask;

        var victoryType = room.RoomType switch
        {
            RoomType.Boss => VictoryType.Boss,
            RoomType.Elite => VictoryType.Elite,
            _ => VictoryType.Regular
        };

        foreach (var player in combatState.Players)
        {
            if (player.Character is not IValoAgentCharacter) continue;
            var creds = ValoPlayerData.GetCreds(player);
            creds.AddVictoryReward(victoryType);
            ValoPlayerData.PersistCreds(player);
        }
        return Task.CompletedTask;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        var player = card.Owner;
        if (player == null || originalCost <= 0m) return false;
        if (player.Character is not IValoAgentCharacter) return false;

        var flags = ValoPlayerData.GetTurnFlags(player);
        if (flags.FreeCardsRemainingThisTurn > 0 && card is not ValoBuyOptionCard)
        {
            modifiedCost = 0m;
            return true;
        }
        return false;
    }

    public static async Task ProcessHitTriggerAsync(Player player, bool brokeBlock, int hpLost, bool isMine, PlayerChoiceContext choiceContext)
    {
        if (!isMine || player.Character is not IValoAgentCharacter agent) return;

        if (agent.AgentRole == ValoAgentRole.Duelist)
        {
            var entry = ValoPlayerData.GetEntry(player);
            bool jettDiff = player.Creature.HasPower<JettDiffPower>();
            int recharges = entry.OnAttackHit(brokeBlock, hpLost, isMine: true, jettDiff);
            for (int i = 0; i < recharges; i++)
            {
                await QueueOrRechargeSignatureAsync(player, agent, choiceContext);
            }
        }

        var ult = ValoPlayerData.GetUlt(player);
        if (player.Character is not (FadeCharacter or CloveCharacter) && ult.OnAttackHit(brokeBlock, hpLost, isMine: true))
        {
            await QueueOrCreateUltAsync(player, agent, choiceContext);
        }

        await SyncHudPowersAsync(player, choiceContext);
    }

    public static async Task TriggerDirectBlockBreakAsync(Player player, PlayerChoiceContext choiceContext)
    {
        if (player.Character is not IValoAgentCharacter agent) return;

        if (agent.AgentRole == ValoAgentRole.Duelist)
        {
            var entry = ValoPlayerData.GetEntry(player);
            bool jettDiff = player.Creature.HasPower<JettDiffPower>();
            int recharges = entry.OnDirectBlockBreak(isMine: true, jettDiff);
            for (int i = 0; i < recharges; i++)
            {
                await QueueOrRechargeSignatureAsync(player, agent, choiceContext);
            }
        }

        var ult = ValoPlayerData.GetUlt(player);
        if (player.Character is not (FadeCharacter or CloveCharacter) && ult.OnDirectBlockBreak(isMine: true))
        {
            await QueueOrCreateUltAsync(player, agent, choiceContext);
        }

        if (player.Creature.HasPower<BladeStormStancePower>())
        {
            await TryTriggerBladeStormRefillAsync(player);
        }
        await TryTriggerBreachTempoAsync(player, choiceContext);

        await SyncHudPowersAsync(player, choiceContext);
    }

    public static async Task AddUltDirectAsync(Player player, int amount, PlayerChoiceContext choiceContext)
    {
        if (player.Character is not IValoAgentCharacter agent) return;
        var ult = ValoPlayerData.GetUlt(player);
        if (ult.AddDirect(amount))
        {
            await QueueOrCreateUltAsync(player, agent, choiceContext);
        }
        await SyncHudPowersAsync(player, choiceContext);
    }

    public static async Task QueueOrCreateUltAsync(Player player, IValoAgentCharacter agent, PlayerChoiceContext choiceContext)
    {
        var ult = ValoPlayerData.GetUlt(player);
        if (player.Character is CloveCharacter && (ult.IsSuspendedDeath || player.Creature.HasPower<NotDeadYetPower>()))
            return;

        if (ult.ConsumeReadyAnnouncement())
            ValoUltimateFx.PlayReady(player);

        var hand = player.PlayerCombatState?.Hand;
        if (hand == null) return;
        if (player.Character is CloveCharacter && hand.Cards.Any(c => c is NotDeadYet))
        {
            ValoPlayerData.GetPending(player).Ult = true;
            return;
        }
        if (ValoPlayerData.GetTurnFlags(player).ResolvingKeptWeapons || hand.Cards.Count >= HandSpaceRules.MaxHandSize)
        {
            ValoPlayerData.GetPending(player).Ult = true;
            return;
        }
        bool added = await agent.TryCreateUltCardInHandAsync(player, choiceContext);
        ValoPlayerData.GetPending(player).Ult = !added;
        if (ult.ConfirmUltAddedToHand(added))
            ValoUltimateFx.PlayCardArrived();
    }

    public static async Task QueueOrRechargeSignatureAsync(Player player, IValoAgentCharacter agent, PlayerChoiceContext choiceContext)
    {
        if (agent.HasSignatureCardInHandOrPlay(player)) return;
        var hand = player.PlayerCombatState?.Hand;
        if (hand == null) return;
        if (ValoPlayerData.GetTurnFlags(player).ResolvingKeptWeapons || hand.Cards.Count >= HandSpaceRules.MaxHandSize)
        {
            ValoPlayerData.GetPending(player).Tailwind = true;
            return;
        }
        if (player.Character is CloveCharacter)
            await CloveCombat.TryReturnRuseRawAsync(player, choiceContext);
        else
            await agent.TryRechargeSignatureCardAsync(player, choiceContext);
    }

    public static async Task AddOrQueueOperatorShotAsync(Player player, bool purchase)
    {
        var combatState = player.Creature.CombatState;
        var pcs = player.PlayerCombatState;
        if (combatState == null || pcs == null) return;

        // Avoid duplicate if already in hand or play pile
        if (pcs.Hand.Cards.Any(c => c is OperatorShot) || pcs.PlayPile.Cards.Any(c => c is OperatorShot))
        {
            return;
        }

        var existing = pcs.DiscardPile.Cards.FirstOrDefault(c => c is OperatorShot);
        if (purchase)
            existing ??= pcs.DrawPile.Cards.FirstOrDefault(c => c is OperatorShot);
        else if (existing == null || !player.Creature.HasPower<OperatorWeaponPower>())
            return;

        bool full = pcs.Hand.Cards.Count >= HandSpaceRules.MaxHandSize;
        ValoPlayerData.GetPending(player).Operator = full;
        if (existing == null)
        {
            var shot = combatState.CreateCard<OperatorShot>(player);
            await CardPileCmd.AddGeneratedCardToCombat(shot, full ? PileType.Discard : PileType.Hand, player);
        }
        else if (!full || existing.Pile != pcs.DiscardPile)
        {
            await CardPileCmd.Add(existing, full ? PileType.Discard : PileType.Hand);
        }
    }

    public static async Task FlushPendingReturnsAsync(Player player, PlayerChoiceContext choiceContext)
    {
        if (player.Character is not IValoAgentCharacter agent) return;
        var pcs = player.PlayerCombatState;
        if (pcs == null) return;

        if (ValoPlayerData.GetTurnFlags(player).ResolvingKeptWeapons) return;
        var pending = ValoPlayerData.GetPending(player);
        bool keepUltPending = false;
        while (pcs.Hand.Cards.Count < HandSpaceRules.MaxHandSize)
        {
            var next = pending.DequeueNext(pcs.Hand.Cards.Count);
            if (next == PendingReturnKind.None) break;

            switch (next)
            {
                case PendingReturnKind.Ult:
                    if (player.Character is CloveCharacter)
                    {
                        if (ValoPlayerData.GetUlt(player).IsSuspendedDeath || player.Creature.HasPower<NotDeadYetPower>())
                            break;
                        if (pcs.Hand.Cards.Any(c => c is NotDeadYet))
                        {
                            keepUltPending = true;
                            continue;
                        }
                    }
                    bool added = await agent.TryCreateUltCardInHandAsync(player, choiceContext);
                    if (added)
                    {
                        if (ValoPlayerData.GetUlt(player).ConfirmUltAddedToHand(true))
                            ValoUltimateFx.PlayCardArrived();
                    }
                    else
                    {
                        pending.Ult = true;
                        return;
                    }
                    break;
                case PendingReturnKind.Operator:
                    await AddOrQueueOperatorShotAsync(player, purchase: false);
                    break;
                case PendingReturnKind.Tailwind:
                    if (player.Character is CloveCharacter)
                        await CloveCombat.TryReturnRuseRawAsync(player, choiceContext);
                    else
                        await agent.TryRechargeSignatureCardAsync(player, choiceContext);
                    break;
            }
        }
        if (keepUltPending) pending.Ult = true;
        if (player.Character is ChamberCharacter) await Armory.DeliverPending(player, choiceContext);
    }

    public static async Task AddKunaiToHandAsync(Player player, int requested, bool upgraded = false)
    {
        var combatState = player.Creature.CombatState;
        var pcs = player.PlayerCombatState;
        if (combatState == null || pcs == null) return;

        int count = HandSpaceRules.ComputeSpawnCount(requested, pcs.Hand.Cards.Count);
        for (int i = 0; i < count; i++)
        {
            var kunai = combatState.CreateCard<Kunai>(player);
            if (upgraded) CardCmd.Upgrade(kunai);
            await CardPileCmd.AddGeneratedCardToCombat(kunai, PileType.Hand, player);
        }
    }

    private static async Task TryTriggerBladeStormRefillAsync(Player player)
    {
        var flags = ValoPlayerData.GetTurnFlags(player);
        if (flags.BladeStormRefillsThisTurn >= 3) return;
        var pcs = player.PlayerCombatState;
        if (pcs == null || pcs.Hand.Cards.Count >= HandSpaceRules.MaxHandSize) return;
        flags.BladeStormRefillsThisTurn++;
        await AddKunaiToHandAsync(player, 1);
    }

    private static async Task TryTriggerBreachTempoAsync(Player player, PlayerChoiceContext choiceContext)
    {
        var power = player.Creature.GetPower<BreachTempoPower>();
        if (power == null || power.Amount <= 0) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        if (flags.BreachTempoTriggersThisTurn >= power.Amount) return;
        flags.BreachTempoTriggersThisTurn++;
        await PlayerCmd.GainEnergy(1m, player);
        await CardPileCmd.Draw(choiceContext, 1m, player);
    }

    public static async Task DamageRandomEnemyFromPowerAsync(Player player, decimal damage, PlayerChoiceContext choiceContext)
    {
        if (damage <= 0m) return;
        var combatState = player.Creature.CombatState;
        if (combatState == null) return;

        var aliveEnemies = combatState.Creatures.Where(c => c.Side == CombatSide.Enemy && c.IsAlive).ToList();
        if (aliveEnemies.Count == 0) return;

        var rng = player.RunState.Rng.CombatTargets;
        var target = aliveEnemies[rng.NextInt(aliveEnemies.Count)];
        await DamageEnemyFromPowerAsync(player, target, damage, choiceContext);
    }

    internal static Task DamageEnemyFromPowerAsync(Player player, Creature target, decimal damage, PlayerChoiceContext choiceContext, bool pierce = false) =>
        WithDealer(player, target, () => CreatureCmd.Damage(choiceContext, target, damage,
            pierce ? ValueProp.Unpowered | ValueProp.Unblockable : ValueProp.Unpowered, player.Creature, null, null));

    internal static Task ExecuteEnemyAsync(Player player, Creature target, CardModel? source) =>
        WithDealer(player, target, async () =>
        {
            await DecayKillFx.PlayAsync(target);
            await CreatureCmd.Kill(target, source);
        });

    private static async Task WithDealer(Player player, Creature target, Func<Task> apply)
    {
        bool hadPrev = ActiveDirectDamageDealers.TryGetValue(target, out var prevDealer);
        ActiveDirectDamageDealers[target] = player;
        try
        {
            await apply();
        }
        finally
        {
            if (hadPrev) ActiveDirectDamageDealers[target] = prevDealer!;
            else ActiveDirectDamageDealers.Remove(target);
        }
    }

    public static async Task DamageAllEnemiesFromPowerAsync(Player player, decimal damage, PlayerChoiceContext choiceContext)
    {
        if (damage <= 0m) return;
        var combatState = player.Creature.CombatState;
        if (combatState == null) return;

        var aliveEnemies = combatState.Creatures.Where(c => c.Side == CombatSide.Enemy && c.IsAlive).ToList();
        foreach (var target in aliveEnemies)
        {
            if (!target.IsAlive) continue;
            await DamageEnemyFromPowerAsync(player, target, damage, choiceContext);
        }
    }

    private static async Task TriggerSlipstreamAsync(Player player, PlayerChoiceContext choiceContext)
    {
        var power = player.Creature.GetPower<SlipstreamPower>();
        if (power == null || power.Amount <= 0) return;
        await DamageRandomEnemyFromPowerAsync(player, power.DamageAmount, choiceContext);
    }

    public static async Task SyncHudPowersAsync(Player player, PlayerChoiceContext choiceContext)
    {
        var creature = player.Creature;
        if (!creature.IsAlive) return;

        int creds = ValoPlayerData.GetCreds(player).Creds;
        var econ = creature.GetPower<ValoEconomyPower>();
        if (econ == null)
        {
            await PowerCmd.Apply<ValoEconomyPower>(choiceContext, creature, Math.Max(1, creds), creature, null, silent: true);
            econ = creature.GetPower<ValoEconomyPower>();
        }
        if (econ != null) econ.SetAmount(creds, silent: true);

        int ultCharge = ValoPlayerData.GetUlt(player).Charge;
        var ultPower = creature.GetPower<UltChargePower>();
        if (ultPower == null && ultCharge > 0)
        {
            await PowerCmd.Apply<UltChargePower>(choiceContext, creature, ultCharge, creature, null, silent: true);
        }
        else if (ultPower != null)
        {
            if (ultCharge <= 0) await PowerCmd.Remove<UltChargePower>(creature);
            else ultPower.SetAmount(ultCharge, silent: true);
        }

        await SyncRoleCountPowerAsync(player, choiceContext);
    }

    public static async Task SyncRoleCountPowerAsync(Player player, PlayerChoiceContext choiceContext)
    {
        var creature = player.Creature;
        if (!creature.IsAlive || player.Character is not IValoAgentCharacter agent) return;
        switch (agent.AgentRole)
        {
            case ValoAgentRole.Duelist:
                await EnsureCounterPowerAsync<DuelistEntryPower>(creature, choiceContext, ValoPlayerData.GetEntry(player).Count);
                break;
            case ValoAgentRole.Controller:
                await EnsureCounterPowerAsync<ControlCountPower>(creature, choiceContext, ValoPlayerData.GetTurnFlags(player).Control.Count);
                break;
            case ValoAgentRole.Sentinel:
                await EnsureCounterPowerAsync<DefenseCountPower>(creature, choiceContext, ValoPlayerData.GetTurnFlags(player).Defense.Count);
                break;
            case ValoAgentRole.Initiator:
                await EnsureCounterPowerAsync<ReconCountPower>(creature, choiceContext, ValoPlayerData.GetTurnFlags(player).Recon.Count);
                break;
        }
    }

    private static async Task EnsureCounterPowerAsync<TPower>(Creature creature, PlayerChoiceContext choiceContext, int count)
        where TPower : PowerModel
    {
        var power = creature.GetPower<TPower>();
        if (power == null)
        {
            // PowerCmd.Apply skips amount 0, so create the visible buff first, then show the real count.
            await PowerCmd.Apply<TPower>(choiceContext, creature, 1m, creature, null, silent: true);
            power = creature.GetPower<TPower>();
        }
        power?.SetAmount(count, silent: true);
    }
}

public static class BuyOptionMarker { }
