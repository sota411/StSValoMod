using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class CloveCombat() : CustomSingletonModel(HookType.Combat)
{
    private enum DeathPreventionKind
    {
        None,
        DefyDeath,
        NotDeadYet
    }

    private readonly Dictionary<Creature, DeathPreventionKind> _pendingPrevention = [];

    public static Creature[] Enemies(Player player) =>
        player.Creature.CombatState?.HittableEnemies.ToArray() ?? [];

    public static Creature? RandomEnemy(Player player)
    {
        var enemies = Enemies(player);
        return enemies.Length == 0 ? null : player.RunState.Rng.CombatTargets.NextItem(enemies);
    }

    public static int GetOverheal(Player player) => player.Creature.GetPowerAmount<OverhealPower>();

    public static bool IsSuspendedDeath(Player player) => player.Creature.HasPower<NotDeadYetPower>();

    public static async Task GainOverhealAsync(Player player, int amount, PlayerChoiceContext context)
    {
        if (amount <= 0 || !player.Creature.IsAlive) return;
        int applied = CloveRules.ComputeCappedOverhealGain(GetOverheal(player), amount, player.Creature.MaxHp);
        if (applied <= 0) return;
        await PowerCmd.Apply<OverhealPower>(context, player.Creature, applied, player.Creature, null);

        var mothQueen = player.Creature.GetPower<MothQueenPower>();
        var flags = ValoPlayerData.GetTurnFlags(player);
        if (mothQueen != null && mothQueen.Amount > 0 &&
            flags.TryConsumeMothQueenTrigger())
        {
            await ValoCombatDirector.DamageRandomEnemyFromPowerAsync(player, mothQueen.Amount, context);
        }
    }

    public static async Task GainIntangibleAsync(Player player, int amount, PlayerChoiceContext context)
    {
        if (amount <= 0 || !player.Creature.IsAlive) return;
        await PowerCmd.Apply<IntangiblePower>(context, player.Creature, amount, player.Creature, null);
    }

    public static async Task<bool> TrySpendOverhealAsync(Player player, int amount, PlayerChoiceContext context)
    {
        if (amount <= 0 || !player.Creature.IsAlive) return false;
        int current = GetOverheal(player);
        if (current < amount) return false;
        await DeductOverhealAndTriggerAsync(player, amount, context);
        return true;
    }

    public static async Task<int> SpendUpToOverhealAsync(Player player, int maxAmount, PlayerChoiceContext context)
    {
        if (maxAmount <= 0 || !player.Creature.IsAlive) return 0;
        int spent = Math.Min(GetOverheal(player), maxAmount);
        if (spent <= 0) return 0;
        await DeductOverhealAndTriggerAsync(player, spent, context);
        return spent;
    }

    public static async Task<int> SpendAllOverhealAsync(Player player, PlayerChoiceContext context)
    {
        if (!player.Creature.IsAlive) return 0;
        int spent = GetOverheal(player);
        if (spent <= 0) return 0;
        await DeductOverhealAndTriggerAsync(player, spent, context);
        return spent;
    }

    private static async Task DeductOverhealAndTriggerAsync(Player player, int amount, PlayerChoiceContext context)
    {
        var power = player.Creature.GetPower<OverhealPower>();
        if (power == null || amount <= 0) return;

        int remaining = Math.Max(0, power.Amount - amount);
        if (remaining <= 0)
            await PowerCmd.Remove(power);
        else
            power.SetAmount(remaining, silent: false);

        var flags = ValoPlayerData.GetTurnFlags(player);
        flags.OverhealSpentThisTurn = true;
        flags.OverhealSpendCount++;

        if (player.Character is CloveCharacter agent)
        {
            var ult = ValoPlayerData.GetUlt(player);
            if (!ult.IsSuspendedDeath && !player.Creature.HasPower<NotDeadYetPower>() && ult.OnOverhealSpent())
            {
                await ValoCombatDirector.QueueOrCreateUltAsync(player, agent, context);
            }
        }

        await ProgressControlAsync(player, 1, context);

        var metalWings = player.Creature.GetPower<MetalWingsPower>();
        if (metalWings != null && metalWings.Amount > 0 && flags.TryConsumeMetalWingsTrigger())
        {
            await CreatureCmd.GainBlock(player.Creature, metalWings.Amount, ValueProp.Unpowered, null);
        }

        var soulFuel = player.Creature.GetPower<SoulFuelPower>();
        if (soulFuel != null && soulFuel.Amount > 0 && flags.TryConsumeSoulFuelTrigger())
        {
            await ValoCombatDirector.DamageRandomEnemyFromPowerAsync(player, soulFuel.Amount, context);
        }

        if (remaining <= 0)
        {
            await CheckHourglassShardAsync(player, context);
        }

        await ValoCombatDirector.SyncHudPowersAsync(player, context);
    }

    public static async Task CheckHourglassShardAsync(Player player, PlayerChoiceContext? context = null)
    {
        var owner = player.Creature;
        if (!owner.IsAlive || owner.CombatState?.CurrentSide != CombatSide.Player) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        if (flags.HourglassShardUsedThisTurn) return;
        var shard = player.GetRelic<HourglassShard>();
        if (shard == null) return;

        flags.HourglassShardUsedThisTurn = true;
        shard.Flash();
        await CreatureCmd.GainBlock(owner, 5m, ValueProp.Unpowered, null);
        await GainUltAsync(player, 1, context ?? new BlockingPlayerChoiceContext());
    }

    public static async Task DirectHpLossAsync(Player player, int amount, CardModel? source, PlayerChoiceContext context)
    {
        if (amount <= 0 || !player.Creature.IsAlive) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        bool previous = flags.DirectHpLossActive;
        flags.DirectHpLossActive = true;
        try
        {
            await CreatureCmd.Damage(context, player.Creature, amount,
                ValueProp.Unpowered | ValueProp.Unblockable, player.Creature, source, null);
        }
        finally
        {
            flags.DirectHpLossActive = previous;
        }
    }

    public static async Task GainUltAsync(Player player, int amount, PlayerChoiceContext context)
    {
        if (amount <= 0 || !player.Creature.IsAlive) return;
        var ult = ValoPlayerData.GetUlt(player);
        if (ult.IsSuspendedDeath || player.Creature.HasPower<NotDeadYetPower>()) return;
        await ValoCombatDirector.AddUltDirectAsync(player, amount, context);
    }

    public static async Task GainCredsAsync(Player player, int amount, PlayerChoiceContext context)
    {
        if (amount <= 0) return;
        ValoPlayerData.GetCreds(player).AddCardIncome(amount);
        ValoPlayerData.PersistCreds(player);
        await ValoCombatDirector.SyncHudPowersAsync(player, context);
    }

    public static async Task ProgressControlAsync(Player player, int amount, PlayerChoiceContext context)
    {
        if (amount <= 0 || !player.Creature.IsAlive || player.Character is not CloveCharacter) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        bool ashen = player.Creature.HasPower<AshenSovereignPower>();
        if (flags.Control.AddProgress(amount, ashen))
        {
            await ReturnRuseWithBonusAsync(player, context);
        }
        await ValoCombatDirector.SyncRoleCountPowerAsync(player, context);
    }

    public static async Task TryReturnRuseAsync(Player player, PlayerChoiceContext context)
    {
        if (!player.Creature.IsAlive || player.Character is not CloveCharacter agent) return;
        if (agent.HasSignatureCardInHandOrPlay(player)) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        if (!flags.Control.TryConsumeReturn()) return;
        await ReturnRuseWithBonusAsync(player, context);
    }

    private static async Task ReturnRuseWithBonusAsync(Player player, PlayerChoiceContext context)
    {
        bool returned = await TryReturnRuseRawAsync(player, context);
        if (!returned)
        {
            ValoPlayerData.GetPending(player).Tailwind = true;
            return;
        }
        var ashen = player.Creature.GetPower<AshenSovereignPower>();
        if (ashen != null && ashen.Amount > 0)
        {
            await GainOverhealAsync(player, ashen.Amount, context);
        }
    }

    public static async Task<bool> TryReturnRuseRawAsync(Player player, PlayerChoiceContext context)
    {
        var pcs = player.PlayerCombatState;
        if (pcs == null || player.Character is not CloveCharacter agent) return false;
        if (agent.HasSignatureCardInHandOrPlay(player)) return false;
        if (pcs.Hand.Cards.Count >= HandSpaceRules.MaxHandSize)
        {
            ValoPlayerData.GetPending(player).Tailwind = true;
            return false;
        }

        // Priority order: Exhaust -> Discard -> Draw (never duplicate).
        var existing = pcs.ExhaustPile.Cards.FirstOrDefault(c => c is Ruse)
                       ?? pcs.DiscardPile.Cards.FirstOrDefault(c => c is Ruse)
                       ?? pcs.DrawPile.Cards.FirstOrDefault(c => c is Ruse);
        if (existing == null) return false;

        var result = await CardPileCmd.Add(existing, PileType.Hand);
        return result.success;
    }

    public static async Task<int> ExhaustFromHandAsync(Player player, PlayerChoiceContext context, int maxCount,
        bool optional = false, Func<CardModel, bool>? filter = null, CardModel? exclude = null)
    {
        var pcs = player.PlayerCombatState;
        if (pcs == null || maxCount <= 0) return 0;

        var candidates = pcs.Hand.Cards
            .Where(c => c != exclude && (filter == null || filter(c)))
            .ToArray();
        if (candidates.Length == 0) return 0;

        int pickMax = Math.Min(maxCount, candidates.Length);
        IEnumerable<CardModel> picked;
        if (!optional && candidates.Length == 1)
        {
            picked = candidates;
        }
        else
        {
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, optional ? 0 : 1, pickMax);
            picked = await CardSelectCmd.FromSimpleGrid(context, candidates, player, prefs);
        }

        int exhausted = 0;
        foreach (var card in picked.ToArray())
        {
            if (card.Pile?.Type != PileType.Hand) continue;
            await CardCmd.Exhaust(context, card);
            exhausted++;
        }
        return exhausted;
    }

    public static async Task<int> MoveAfterlifeFromDiscardToExhaustAsync(Player player, int maxCount)
    {
        var pcs = player.PlayerCombatState;
        if (pcs == null || maxCount <= 0) return 0;

        var candidates = pcs.DiscardPile.Cards.Where(CloveCard.IsAfterlifeCard).ToList();
        if (candidates.Count == 0) return 0;

        int moved = 0;
        var rng = player.RunState.Rng.CombatCardSelection;
        var context = new BlockingPlayerChoiceContext();
        while (moved < maxCount && candidates.Count > 0)
        {
            var card = rng.NextItem(candidates)!;
            candidates.Remove(card);
            if (card.Pile?.Type != PileType.Discard) continue;
            await CardCmd.Exhaust(context, card);
            moved++;
        }
        return moved;
    }

    public static async Task OnCardExhaustedAsync(Player player, CardModel card, PlayerChoiceContext context)
    {
        var flags = ValoPlayerData.GetTurnFlags(player);
        if (flags.BanishingDefense || !player.Creature.IsAlive) return;

        flags.ExhaustTriggersThisTurn++;

        var essenceCore = player.GetRelic<ImmortalEssenceCore>();
        if (essenceCore != null && flags.ExhaustTriggersThisTurn == 1)
        {
            essenceCore.Flash();
            await GainOverhealAsync(player, 3, context);
        }

        if (player.Creature.HasPower<CloveSpectrePower>() && flags.TryConsumeSpectreTrigger())
        {
            await GainOverhealAsync(player, 1, context);
        }

        if (CloveCard.IsAfterlifeCard(card))
        {
            var cocoon = player.Creature.GetPower<CrimsonCocoonPower>();
            if (cocoon != null && cocoon.Amount > 0 && flags.TryConsumeCrimsonCocoonTrigger())
            {
                await GainOverhealAsync(player, cocoon.Amount, context);
            }
        }

        if (card is not Ruse)
        {
            var restless = player.Creature.GetPower<RestlessAshPower>();
            if (restless != null && restless.Amount > 0 && flags.TryConsumeRestlessAshTrigger())
            {
                await ValoCombatDirector.DamageRandomEnemyFromPowerAsync(player, restless.Amount, context);
            }

            await ProgressControlAsync(player, 1, context);
        }
    }

    public static async Task TriggerAfterlifeCardsAsync(Player player, PlayerChoiceContext context,
        int maxCount = int.MaxValue, bool isTurnEnd = false)
    {
        var pcs = player.PlayerCombatState;
        var owner = player.Creature;
        if (pcs == null || !owner.IsAlive || maxCount <= 0) return;

        var cards = pcs.ExhaustPile.Cards.OfType<CloveCard>().Where(c => c.IsAfterlife).ToArray();
        if (cards.Length == 0) return;

        var flags = ValoPlayerData.GetTurnFlags(player);
        var beyond = isTurnEnd ? owner.GetPower<BeyondTheGravePower>() : null;
        var leith = isTurnEnd ? owner.GetPower<LeithMuralPower>() : null;
        var sov = owner.GetPower<SovereignSmokePower>();
        var grimoire = player.GetRelic<EdinburghGrimoire>();
        bool hasJudge = isTurnEnd && owner.HasPower<CloveJudgePower>();

        int processed = 0;
        foreach (var card in cards)
        {
            if (processed >= maxCount || !owner.IsAlive || CombatManager.Instance.IsOverOrEnding) break;
            processed++;

            int repeats = 1;
            if (beyond != null && flags.BeyondTheGraveTriggersThisTurn < beyond.Amount)
            {
                flags.BeyondTheGraveTriggersThisTurn++;
                repeats = 2;
            }

            for (int i = 0; i < repeats; i++)
            {
                if (!owner.IsAlive || CombatManager.Instance.IsOverOrEnding) break;
                await AfterlifeFx.PlayAsync(card, owner);
                await card.OnAfterlife(context);

                if (grimoire != null && !flags.EdinburghGrimoireUsedThisCombat)
                {
                    flags.EdinburghGrimoireUsedThisCombat = true;
                    grimoire.Flash();
                    await CardPileCmd.Draw(context, 1m, player);
                    await GainOverhealAsync(player, 4, context);
                }

                if (leith != null && flags.LeithMuralTriggersThisTurn < leith.Amount)
                {
                    flags.LeithMuralTriggersThisTurn++;
                    await CreatureCmd.GainBlock(owner, 2m, ValueProp.Unpowered, null);
                }

                if (hasJudge && flags.TryConsumeJudgeTrigger())
                {
                    await ValoCombatDirector.DamageAllEnemiesFromPowerAsync(player, 2m, context);
                    await GainOverhealAsync(player, 1, context);
                }

                if (card is Ruse && sov != null && sov.Amount > 0)
                {
                    await GainOverhealAsync(player, sov.Amount, context);
                    await ValoCombatDirector.DamageRandomEnemyFromPowerAsync(player, sov.Amount, context);
                }
            }
        }
    }

    public static async Task RecordNotDeadYetDamageAsync(Player player, int unblockedDamage, PlayerChoiceContext context)
    {
        if (unblockedDamage <= 0 || !player.Creature.IsAlive || !IsSuspendedDeath(player)) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        flags.NotDeadYetDamageDealt += unblockedDamage;
        int goal = CloveRules.ActDamageGoal(player.RunState.CurrentActIndex);
        if (CloveRules.ShouldSurviveNotDeadYet(flags.NotDeadYetDamageDealt, goal, killedEnemy: false))
        {
            await CompleteNotDeadYetSurvivalAsync(player, context);
        }
    }

    public static async Task CompleteNotDeadYetSurvivalAsync(Player player, PlayerChoiceContext context)
    {
        var owner = player.Creature;
        if (!owner.IsAlive) return;
        var ndy = owner.GetPower<NotDeadYetPower>();
        if (ndy == null) return;

        await PowerCmd.Remove(ndy);
        if (owner.GetPower<IntangiblePower>() is { } intangible)
        {
            await PowerCmd.Remove(intangible);
        }
        var ult = ValoPlayerData.GetUlt(player);
        ult.IsSuspendedDeath = false;

        var flags = ValoPlayerData.GetTurnFlags(player);
        flags.NotDeadYetDamageDealt = 0;

        foreach (var card in flags.BanishedDefenseCards.ToArray())
        {
            if (card.Pile?.Type == PileType.Exhaust)
            {
                await CardPileCmd.Add(card, PileType.Discard);
            }
        }
        flags.BanishedDefenseCards.Clear();

        var (heal, bonusOverheal) = CloveRules.ComputeReviveHeal(owner.MaxHp, flags.NotDeadYetRevivedThisCombat);
        if (heal > 0)
        {
            flags.NotDeadYetRevivedThisCombat = true;
            await CreatureCmd.Heal(owner, heal);
        }
        if (bonusOverheal > 0)
        {
            await GainOverhealAsync(player, bonusOverheal, context);
        }

        if (player.GetRelic<DeathIsOnlyTheBeginning>() is { } relic)
        {
            relic.Flash();
            await PowerCmd.Apply<StrengthPower>(context, owner, 3m, owner, null);
            await GainOverhealAsync(player, 8, context);
        }

        NotDeadYetFx.PlaySurvive(owner);
        await ValoCombatDirector.SyncHudPowersAsync(player, context);
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer?.Player is not { Character: CloveCharacter } player || dealer != player.Creature) return 0m;
        if (!props.HasFlag(ValueProp.Move) || cardSource?.Type != CardType.Attack) return 0m;
        return ValoPlayerData.GetTurnFlags(player).NextAttackBonusDamage;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner is { Character: CloveCharacter } player &&
            cardPlay.Card.Type == CardType.Attack)
        {
            ValoPlayerData.GetTurnFlags(player).NextAttackBonusDamage = 0;
        }
        return Task.CompletedTask;
    }

    public override Task BeforeCombatStart()
    {
        _pendingPrevention.Clear();
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player.Character is not CloveCharacter) return;
        ValoCombatDirector.ResetTurn(player);
        var owner = player.Creature;
        var pcs = player.PlayerCombatState;
        if (!owner.IsAlive || pcs == null) return;

        if (pcs.TurnNumber == 1)
        {
            if (player.GetRelic<Chrysalis>() is { } chrysalis)
            {
                chrysalis.Flash();
                await GainOverhealAsync(player, CloveRules.ChrysalisStartingOverheal, context);
            }
            else if (player.GetRelic<ButterflyRings>() is { } rings)
            {
                rings.Flash();
                await GainOverhealAsync(player, CloveRules.StartingOverheal, context);
            }
        }

        if (owner.HasPower<NotDeadYetPower>())
            await PlayerCmd.GainEnergy(1m, player);

        if (player.GetRelic<ImmortalEssenceCore>() is { } core)
        {
            core.Flash();
            await PlayerCmd.GainEnergy(1m, player);
        }

        var bloom = owner.GetPower<EternalBloomPower>();
        if (bloom != null && bloom.Amount > 0)
            await GainOverhealAsync(player, bloom.Amount, context);

        var meta = owner.GetPower<MetamorphosisPower>();
        if (meta != null && meta.Amount > 0)
        {
            int cost = 4 * meta.Amount;
            if (await TrySpendOverhealAsync(player, cost, context))
            {
                await PowerCmd.Apply<StrengthPower>(context, owner, meta.Amount, owner, null);
                await CardPileCmd.Draw(context, meta.Amount, player);
            }
        }
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        foreach (var owner in participants)
        {
            if (!owner.IsAlive || owner.Player is not { Character: CloveCharacter } player) continue;
            await TriggerAfterlifeCardsAsync(player, context, int.MaxValue, isTurnEnd: true);

            var flags = ValoPlayerData.GetTurnFlags(player);
            var hollow = owner.GetPower<HollowVeilPower>();
            if (hollow != null && hollow.Amount > 0 && flags.ExhaustTriggersThisTurn > 0)
            {
                await CreatureCmd.GainBlock(owner, hollow.Amount, ValueProp.Unpowered, null);
            }

            var grit = owner.GetPower<ScottishGritPower>();
            if (grit != null && grit.Amount > 0 && owner.Block > 0)
            {
                int convert = Math.Min(owner.Block, grit.Amount);
                owner.LoseBlockInternal(convert);
                await GainOverhealAsync(player, convert, context);
            }
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        foreach (var owner in participants)
        {
            if (!owner.IsAlive || owner.Player is not { Character: CloveCharacter } player) continue;
            var ndy = owner.GetPower<NotDeadYetPower>();
            if (ndy == null) continue;

            if (ndy.Amount <= 1)
            {
                await PowerCmd.Remove(ndy);
                if (owner.GetPower<IntangiblePower>() is { } intangible)
                {
                    await PowerCmd.Remove(intangible);
                }
                ValoPlayerData.GetUlt(player).IsSuspendedDeath = false;
                await CreatureCmd.Kill(owner, force: true);
            }
            else
            {
                await PowerCmd.Decrement(ndy);
            }
        }
    }

    public override bool ShouldDie(Creature creature)
    {
        if (creature.Player is not { Character: CloveCharacter } player || creature != player.Creature)
            return true;

        var flags = ValoPlayerData.GetTurnFlags(player);
        if (!flags.DefyDeathTriggeredThisCombat && creature.GetPower<DefyDeathPower>() is { Amount: > 0 })
        {
            _pendingPrevention[creature] = DeathPreventionKind.DefyDeath;
            return false;
        }

        if (!creature.HasPower<NotDeadYetPower>() &&
            player.PlayerCombatState?.Hand.Cards.Any(c => c is NotDeadYet) == true)
        {
            _pendingPrevention[creature] = DeathPreventionKind.NotDeadYet;
            return false;
        }

        return true;
    }

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature.Player is not { Character: CloveCharacter } player || creature != player.Creature)
            return;

        if (!_pendingPrevention.Remove(creature, out var kind))
        {
            kind = DeathPreventionKind.None;
        }

        // Bypass CreatureCmd.Heal / MarkOfTheBloom hooks so Creature.IsDead is strictly false after this hook.
        if (creature.CurrentHp <= 0)
            creature.HealInternal(1m);
        else if (creature.CurrentHp != 1)
            creature.SetCurrentHpInternal(1m);

        var context = new BlockingPlayerChoiceContext();
        var flags = ValoPlayerData.GetTurnFlags(player);

        if (kind == DeathPreventionKind.DefyDeath)
        {
            flags.DefyDeathTriggeredThisCombat = true;
            var defy = creature.GetPower<DefyDeathPower>();
            int overheal = defy?.Amount ?? 0;
            if (defy != null) await PowerCmd.Remove(defy);
            if (overheal > 0) await GainOverhealAsync(player, overheal, context);
            return;
        }

        if (kind != DeathPreventionKind.NotDeadYet) return;
        await EnterNotDeadYetAsync(player, context);
    }

    private static async Task EnterNotDeadYetAsync(Player player, PlayerChoiceContext context)
    {
        var owner = player.Creature;
        var pcs = player.PlayerCombatState;
        if (pcs == null || owner.HasPower<NotDeadYetPower>()) return;

        var ultCard = pcs.Hand.Cards.OfType<NotDeadYet>().FirstOrDefault();
        if (ultCard == null) return;

        var flags = ValoPlayerData.GetTurnFlags(player);
        bool upgraded = ultCard.IsUpgraded;
        bool hasChrysalis = player.Relics.Any(r => r is Chrysalis);

        flags.BanishingDefense = true;
        try
        {
            await CardCmd.Exhaust(context, ultCard);

            var ult = ValoPlayerData.GetUlt(player);
            ult.ClearPending();
            ult.IsSuspendedDeath = true;
            ValoPlayerData.GetPending(player).Ult = false;
            flags.NotDeadYetDamageDealt = 0;

            await PowerCmd.Apply<NotDeadYetPower>(context, owner, CloveRules.NotDeadYetTurns, owner, null);
            await PowerCmd.Apply<IntangiblePower>(context, owner, CloveRules.NotDeadYetIntangibleTurns, owner, null);
            int bonusOverheal = CloveRules.ComputeNotDeadYetOverhealOnEnter(hasChrysalis, upgraded);
            await GainOverhealAsync(player, bonusOverheal, context);

            var toBanish = pcs.DrawPile.Cards
                .Concat(pcs.Hand.Cards)
                .Concat(pcs.DiscardPile.Cards)
                .Where(c => c is not NotDeadYet && (c.GainsBlock || c.DynamicVars.ContainsKey("Block")))
                .ToArray();

            foreach (var card in toBanish)
            {
                if (!flags.BanishedDefenseCards.Contains(card))
                    flags.BanishedDefenseCards.Add(card);
                await CardCmd.Exhaust(context, card);
            }
        }
        finally
        {
            flags.BanishingDefense = false;
        }

        NotDeadYetFx.PlayEnter(owner);
        await ValoCombatDirector.SyncHudPowersAsync(player, context);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature.Side != CombatSide.Enemy || creature.CombatState is not { } state)
            return;

        // Surviving Not Dead Yet counts ANY enemy kill, including minions.
        foreach (var player in state.Players)
        {
            if (player.Character is not CloveCharacter || !player.Creature.IsAlive) continue;
            if (player.Creature.HasPower<NotDeadYetPower>())
            {
                await CompleteNotDeadYetSurvivalAsync(player, choiceContext);
            }
        }
    }
}
