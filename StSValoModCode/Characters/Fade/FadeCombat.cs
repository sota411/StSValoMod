using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Fade;

public sealed class FadeCombat() : CustomSingletonModel(HookType.Combat)
{
    internal static int TrailAmount(Creature enemy) => enemy.GetPowerAmount<TrailPower>();

    internal static bool Marked(Creature enemy) => TrailAmount(enemy) > 0;

    internal static Creature[] Enemies(Player player) => player.Creature.CombatState!.HittableEnemies.ToArray();

    internal static Creature? Target(Player player, bool preferMarked = true)
    {
        var enemies = Enemies(player);
        if (enemies.Length == 0) return null;
        var rng = player.RunState.Rng.CombatTargets;
        if (!preferMarked) return rng.NextItem(enemies);
        var highest = enemies.GroupBy(TrailAmount).MaxBy(group => group.Key);
        return rng.NextItem(highest!);
    }

    internal static Task Decay(Player player, PlayerChoiceContext context, Creature? target, int amount, CardModel? card = null) =>
        target is { IsAlive: true } && amount > 0
            ? PowerCmd.Apply<NightmareDecayPower>(context, target, amount, player.Creature, card)
            : Task.CompletedTask;

    internal static async Task Trail(Player player, PlayerChoiceContext context, IEnumerable<Creature> targets,
        int amount, CardModel? card = null, bool recon = true)
    {
        var owner = player.Creature;
        amount *= 1 + owner.GetPowerAmount<BindBreachPower>();
        bool applied = false;
        foreach (var enemy in targets.Where(e => e.IsAlive))
        {
            int before = TrailAmount(enemy);
            var trail = await PowerCmd.Apply<TrailPower>(context, enemy, amount, owner, card);
            if (trail == null || trail.Amount <= before) continue;
            applied = true;
            if (owner.HasPower<FadeOdinPower>() && enemy.IsAlive)
                await ValoCombatDirector.DamageEnemyFromPowerAsync(player, enemy, 4, context, pierce: true);
            await Decay(player, context, enemy, owner.GetPowerAmount<FrayedNervesPower>(), card);
        }
        if (applied && recon && card is not HauntEye) await Recon(player, context);
    }

    internal static async Task Recon(Player player, PlayerChoiceContext context, bool manual = false)
    {
        if (player.Character is not FadeCharacter agent) return;
        var state = ValoPlayerData.GetTurnFlags(player).Recon;
        if (manual ? state.TryReturn() : state.Progress())
            await ValoCombatDirector.QueueOrRechargeSignatureAsync(player, agent, context);
        await ValoCombatDirector.SyncRoleCountPowerAsync(player, context);
    }

    internal static NightmareCard[] Nightmares(Player player, params PileType[] piles) =>
        piles.SelectMany(pile => pile.GetPile(player).Cards).OfType<NightmareCard>().ToArray();

    internal static async Task Fetch(Player player, PlayerChoiceContext context, bool fallback, params PileType[] piles)
    {
        await ValoCombatDirector.FlushPendingReturnsAsync(player, context);
        if (player.PlayerCombatState!.Hand.Cards.Count >= HandSpaceRules.MaxHandSize) return;
        var cards = Nightmares(player, piles);
        if (cards.Length > 0)
            await CardPileCmd.Add(player.RunState.Rng.CombatCardSelection.NextItem(cards)!, PileType.Hand);
        else if (fallback)
            await CardPileCmd.AddGeneratedCardToCombat(player.Creature.CombatState!.CreateCard<LivingNightmare>(player), PileType.Hand, player);
    }

    internal static async Task<IEnumerable<CardModel>> Choose(Player player, PlayerChoiceContext context,
        NightmareCard[] cards, int max = 1, bool optional = false)
    {
        if (cards.Length == 0 || max <= 0) return [];
        if (!optional && cards.Length == 1) return cards;
        var prefs = new CardSelectorPrefs(new LocString("cards", "STSVALOMOD-NIGHTMARE.prompt"),
            optional ? 0 : 1, Math.Min(max, cards.Length));
        return await CardSelectCmd.FromSimpleGrid(context, cards, player, prefs);
    }

    internal static async Task Unseal(NightmareCard card, PlayerChoiceContext context, Func<Task>? bonus, bool fromNightfall)
    {
        var player = card.Owner;
        var owner = player.Creature;
        if (card.Pile?.Type != PileType.Hand || !owner.IsAlive) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        flags.Unsealed++;
        flags.UnsealedThisTurn++;
        await UnsealFx.PlayAsync(card, fromNightfall, flags.UnsealedThisTurn);
        if (!owner.IsAlive) return;
        await card.OnUnsealed(context);
        if (!owner.IsAlive) return;
        if (bonus != null) await bonus();

        if (!fromNightfall && ValoPlayerData.GetUlt(player).OnNightmare())
            await ValoCombatDirector.QueueOrCreateUltAsync(player, (IValoAgentCharacter)player.Character, context);
        await Recon(player, context);
        if (flags.Unsealed == 1 && player.GetRelic<ProwlersCollar>() != null)
        {
            await PlayerCmd.GainEnergy(1, player);
            await CardPileCmd.Draw(context, 1, player);
        }
        if (flags.UnsealedThisTurn == 1 && owner.HasPower<FadeFrenzyPower>())
        {
            await CreatureCmd.GainBlock(owner, 2, ValueProp.Unpowered, null);
            await CardPileCmd.Draw(context, 1, player);
        }
        int guard = owner.GetPowerAmount<TwinGuardiansPower>();
        if (flags.UnsealedThisTurn == 1 && owner.GetPower<RansomFundPower>() is { } ransom)
        {
            guard += ransom.Amount;
            ValoPlayerData.GetCreds(player).AddCardIncome(250);
            ValoPlayerData.PersistCreds(player);
            await ValoCombatDirector.SyncHudPowersAsync(player, context);
        }
        if (guard > 0) await CreatureCmd.GainBlock(owner, guard, ValueProp.Unpowered, null);
        if (player.GetRelic<BlackmailDossier>() != null)
            await Decay(player, context, Target(player), 2);
        if (owner.GetPower<BugInTheWebPower>() is { } bug && Target(player) is { } enemy)
            await ValoCombatDirector.DamageEnemyFromPowerAsync(player, enemy, bug.Amount, context);
        int haze = owner.GetPowerAmount<HazeOfIstanbulPower>();
        bool abyssal = player.GetRelic<AbyssalNightmare>() != null;
        foreach (var target in Enemies(player))
        {
            int amount = NightmareRules.UnsealDecay(flags.UnsealedThisTurn, TrailAmount(target), haze, abyssal);
            await Decay(player, context, target, amount);
        }

        if (card.CanExhaustOnUnseal) await CardCmd.Exhaust(context, card);
        await ValoCombatDirector.FlushPendingReturnsAsync(player, context);
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player.Character is not FadeCharacter) return;
        if (player.PlayerCombatState!.TurnNumber == 1 &&
            (player.GetRelic<NightmaresEye>() != null || player.GetRelic<MarkOfKarabasan>() != null))
        {
            await Fetch(player, context, true, PileType.Draw);
            await Trail(player, context, Enemies(player), 1, recon: false);
        }
        if (player.Creature.GetPower<RedThreadPower>() is { } thread)
            await Trail(player, context, Enemies(player), thread.Amount);
        if (player.GetRelic<AbyssalNightmare>() != null) await PlayerCmd.GainEnergy(1, player);
        for (int i = 0; i < player.Creature.GetPowerAmount<EndlessNightmarePower>(); i++)
            await Fetch(player, context, true, PileType.Exhaust, PileType.Discard);
    }

    internal static async Task AfterDraw(Player player, PlayerChoiceContext context)
    {
        if (player.Creature.HasPower<FadeBulldogPower>() && Target(player, false) is { } target)
            await Trail(player, context, [target], 1);
        if (player.GetRelic<RangeCellKey>() != null && Nightmares(player, PileType.Hand).Length == 0)
            await Fetch(player, context, false, PileType.Draw);
        if (player.Creature.GetPower<BehindTheVeilPower>() is { } veil &&
            Nightmares(player, PileType.Hand).Length == 0)
        {
            await CreatureCmd.GainBlock(player.Creature, veil.Amount, ValueProp.Unpowered, null);
            if (player.PlayerCombatState!.Hand.Cards.Count < HandSpaceRules.MaxHandSize)
                await CardPileCmd.AddGeneratedCardToCombat(player.Creature.CombatState!.CreateCard<UnderTheBed>(player),
                    PileType.Hand, player);
        }
    }

    private static (int Damage, bool Blockable) Penalty(Player player, NightmareCard card)
    {
        if (card is GiveHimBack) return (4, false);
        if (player.Creature.HasPower<DeeperShadowPower>()) return (0, false);
        return player.GetRelic<MarkOfKarabasan>() != null ? (1, true) : (2, false);
    }

    internal static int ForecastLoss(Player player)
    {
        if (Events.EventCombatRules.Practicing(player)) return 0;
        var owner = player.Creature;
        int hp = owner.CurrentHp, max = owner.MaxHp, block = owner.Block;
        foreach (var card in Nightmares(player, PileType.Hand))
        {
            if (card is HeavyPrice)
            {
                max -= NightmareRules.MaxHpLoss(max);
                hp = Math.Min(max, hp);
                continue;
            }
            var (damage, blockable) = Penalty(player, card);
            hp = NightmareRules.RemainingHp(hp, max, damage, blockable ? block : 0);
            if (blockable) block = Math.Max(0, block - damage);
        }
        return owner.CurrentHp - hp;
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        foreach (var owner in participants)
        {
            if (owner.Player is not { } player) continue;
            var nightmares = Nightmares(player, PileType.Hand);
            int gain = nightmares.Length * owner.GetPowerAmount<BoathouseDuelPower>();
            if (gain > 0 && owner.IsAlive)
            {
                await PowerCmd.Apply<DexterityPower>(context, owner, gain, owner, null);
                await PowerCmd.Apply<StrengthPower>(context, owner, gain, owner, null);
            }
            int blocked = 0;
            foreach (var card in nightmares)
            {
                if (!owner.IsAlive) break;
                if (card is HeavyPrice)
                {
                    if (Events.EventCombatRules.Practicing(player)) continue;
                    if (NightmareRules.MaxHpLoss(owner.MaxHp) > 0)
                    {
                        await NightmarePenaltyFx.Show(card);
                        await CreatureCmd.LoseMaxHp(context, owner, 1, card);
                    }
                    continue;
                }
                var (damage, blockable) = Penalty(player, card);
                if (damage == 0 && owner.GetPower<DeeperShadowPower>() is { } shadow)
                {
                    if (++blocked <= 3) await CreatureCmd.GainBlock(owner, shadow.Amount, ValueProp.Unpowered, null);
                    continue;
                }
                await NightmarePenaltyFx.Show(card);
                await CreatureCmd.Damage(context, owner, damage,
                    blockable ? ValueProp.Unpowered : ValueProp.Unblockable | ValueProp.Unpowered, owner, card, null);
            }
        }
    }
}
