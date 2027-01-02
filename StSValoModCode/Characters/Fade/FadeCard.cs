using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Patches.Content;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Fade;

[Pool(typeof(FadeCardPool))]
public abstract class FadeCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : CustomCardModel(cost, type, rarity, target)
{
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    protected override string PortraitPngPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;
    private static HoverTip Tip(string id) => new(new LocString("static_hover_tips", $"STSVALOMOD-{id}.title"),
        new LocString("static_hover_tips", $"STSVALOMOD-{id}.description"));
    internal static IEnumerable<IHoverTip> Rules => [Tip("NIGHTMARE_CARD"), Tip("UNSEAL")];
    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (this is not (FadeStrike or FadeDefend or FollowTheTrail or NightmareSnare or NowhereToRun
                or ShadowEco or RevealTheDark or SuffocatingDread or Blackmail
                or CutOffRetreat or RedThread or CrossedPaths or BloodScent or ShatterArmor
                or RunningOut or FrenzyBurst or SuppressiveFire or MarketSweep or AllEyesOnYou
                or BlackFlood or CrushingGrasp or NoWayOut or SolitaryConfinement or BindBreach))
                foreach (var tip in Rules) yield return tip;
            if (this is LivingNightmare or NightmareSnare or CreepingGloom or NowhereToRun or Seize or FrayedNerves
                or WakingTerror or SuffocatingDread or NightmareTakeThem or GiveHimBack or HazeOfIstanbul or NightmareHound or Nightfall
                or FirstLight or DrowningDream or SilentScream or WitchingHour
                or BloodScent or ShatterArmor or TidalSurge or RunningOut or SleepParalysis
                or BlackFlood or CrushingGrasp or NoWayOut or SolitaryConfinement)
                yield return HoverTipFactory.FromPower<NightmareDecayPower>();
            if (this is BoathouseDuel)
            {
                yield return HoverTipFactory.FromPower<DexterityPower>();
                yield return HoverTipFactory.FromPower<StrengthPower>();
            }
            if (this is HauntEye or Prowler or ProwlerAmbush or NightmareHound or FollowTheTrail or NightmareSnare or ShadowBite or CreepingGloom
                or DarkTide or BugInTheWeb or FrayedNerves or ShadowEco or Blackmail or Nightfall
                or CutOffRetreat or EyeLevel or SilentScream or RooftopLineup
                or RedThread or CrossedPaths or BloodScent or TightenTheGrip or SuppressiveFire
                or MarketSweep or SunkenCity or PredatorsGaze
                or AllEyesOnYou or BlackFlood or NoWayOut or EyesInTheSky or BindBreach)
                yield return HoverTipFactory.FromPower<TrailPower>();
            if (this is DoublePeek or HauntEye or WhisperOfDread)
                yield return HoverTipFactory.FromCard<StareIntoTheDark>();
            if (this is SiteHold or HauntEye or WhisperOfDread)
                yield return HoverTipFactory.FromCard<SleeplessNight>();
            if (this is NightmareOrb or EyeLevel or BackAlley)
                yield return HoverTipFactory.FromCard<LivingNightmare>();
            if (this is KarabasanShorty) yield return HoverTipFactory.FromCard<CreepingGloom>();
            if (this is RooftopLineup) yield return HoverTipFactory.FromCard<SilentScream>();
            if (this is DarkGlass) yield return HoverTipFactory.FromCard<DrowningDream>();
            if (this is BehindTheVeil) yield return HoverTipFactory.FromCard<UnderTheBed>();
            if (this is ForbiddenGift) yield return HoverTipFactory.FromCard<SunkenCity>();
            if (this is ForbiddenGift) yield return HoverTipFactory.FromCard<FalseAwakening>();
            if (this is EyesInTheSky) yield return HoverTipFactory.FromCard<FeralHowl>();
            if (this is EyesInTheSky) yield return HoverTipFactory.FromCard<SleepParalysis>();
            if (this is HauntEye or RevealTheDark) yield return HoverTipFactory.FromPower<ReconCountPower>();
        }
    }

    protected CombatTurnFlags Flags => ValoPlayerData.GetTurnFlags(Owner);
    protected Creature[] Enemies => FadeCombat.Enemies(Owner);
    protected Creature? PriorityTarget => FadeCombat.Target(Owner);
    protected int Value(string name) => DynamicVars[name].IntValue;
    protected Task Block(CardPlay? play) => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected Task Draw(PlayerChoiceContext context, int count) => CardPileCmd.Draw(context, count, Owner);
    protected Task Apply<T>(PlayerChoiceContext context, Creature? target, int amount) where T : PowerModel =>
        target is { IsAlive: true } ? PowerCmd.Apply<T>(context, target, amount, Owner.Creature, this) : Task.CompletedTask;
    protected Task Decay(PlayerChoiceContext context, Creature? target, int amount) =>
        FadeCombat.Decay(Owner, context, target, amount, this);
    protected Task Trail(PlayerChoiceContext context, Creature? target, int amount = 1) =>
        target == null ? Task.CompletedTask : FadeCombat.Trail(Owner, context, [target], amount, this);

    protected async Task Attack(PlayerChoiceContext context, CardPlay? play, int hits = 1, decimal? damage = null,
        Creature? enemy = null, bool all = false)
    {
        if (Enemies.Length == 0) return;
        var attack = DamageCmd.Attack(damage ?? DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play);
        if (all || TargetType == TargetType.AllEnemies) attack.TargetingAllOpponents(CombatState!);
        else if ((enemy ?? play?.Target) is { IsAlive: true } target) attack.Targeting(target);
        else return;
        await attack.WithHitFx("vfx/vfx_attack_slash").Execute(context);
    }

    protected async Task Hit(PlayerChoiceContext context, Creature? enemy, int damage)
    {
        if (enemy is { IsAlive: true })
            await CreatureCmd.Damage(context, enemy, damage, ValueProp.Move, Owner.Creature, this, null);
    }

    protected int HeldNightmares => Owner.PlayerCombatState!.Hand.Cards.Count(c => c is NightmareCard);
    protected int Marks(Creature? enemy) => enemy == null ? 0 : FadeCombat.TrailAmount(enemy);
    protected static int DecayAmount(Creature? enemy) => enemy?.GetPowerAmount<NightmareDecayPower>() ?? 0;

    protected Task MarkAll(PlayerChoiceContext context, int amount) =>
        FadeCombat.Trail(Owner, context, Enemies, amount, this);

    protected async Task DecayAll(PlayerChoiceContext context, int amount)
    {
        foreach (var enemy in Enemies) await Decay(context, enemy, amount);
    }

    protected Task LoseHealth(PlayerChoiceContext context, int amount) =>
        CreatureCmd.Damage(context, Owner.Creature, amount, ValueProp.Unpowered | ValueProp.Unblockable,
            Owner.Creature, this, null);

    protected async Task PlayNightmares(PlayerChoiceContext context, int max)
    {
        var cards = FadeCombat.Nightmares(Owner, PileType.Hand)
            .Where(c => c.CanPlay(out var reason, out _) || reason == UnplayableReason.EnergyCostTooHigh).ToArray();
        foreach (var card in await FadeCombat.Choose(Owner, context, cards, max, optional: max > 1))
        {
            if (!Owner.Creature.IsAlive || Enemies.Length == 0) break;
            if (card.Pile?.Type == PileType.Hand)
                await CardCmd.AutoPlay(context, card, card.TargetType == TargetType.AnyEnemy ? PriorityTarget : null);
        }
    }

    protected async Task OfferNightmare<TAttack, TSkill>(PlayerChoiceContext context)
        where TAttack : NightmareCard where TSkill : NightmareCard
    {
        await ValoCombatDirector.FlushPendingReturnsAsync(Owner, context);
        if (Enemies.Length == 0 || Owner.PlayerCombatState!.Hand.Cards.Count >= HandSpaceRules.MaxHandSize) return;
        var choice = await CardSelectCmd.FromChooseACardScreen(context,
            [CombatState!.CreateCard<TAttack>(Owner), CombatState.CreateCard<TSkill>(Owner)],
            Owner, canSkip: true);
        if (choice != null) await CardPileCmd.AddGeneratedCardToCombat(choice, PileType.Hand, Owner);
    }

    protected async Task SupplyNightmare<T>(PlayerChoiceContext context) where T : NightmareCard
    {
        if (Enemies.Length == 0) return;
        await ValoCombatDirector.FlushPendingReturnsAsync(Owner, context);
        if (HeldNightmares == 0 && Owner.PlayerCombatState!.Hand.Cards.Count < HandSpaceRules.MaxHandSize)
            await CardPileCmd.AddGeneratedCardToCombat(CombatState!.CreateCard<T>(Owner), PileType.Hand, Owner);
    }

    protected async Task Retrieve(PlayerChoiceContext context, bool exhausted = false)
    {
        await ValoCombatDirector.FlushPendingReturnsAsync(Owner, context);
        int space = HandSpaceRules.MaxHandSize - Owner.PlayerCombatState!.Hand.Cards.Count;
        var pool = exhausted ? FadeCombat.Nightmares(Owner, PileType.Exhaust)
            : FadeCombat.Nightmares(Owner, PileType.Draw, PileType.Discard);
        if (!exhausted && pool.Length == 0 && space > 0)
        {
            await OfferNightmare<StareIntoTheDark, SleeplessNight>(context);
            return;
        }
        foreach (var card in await FadeCombat.Choose(Owner, context, pool, Math.Min(space, exhausted ? 2 : 1), exhausted))
            await CardPileCmd.Add(card, PileType.Hand);
    }

    protected async Task Unseal(PlayerChoiceContext context, Func<Task>? bonus = null, bool all = false)
    {
        var cards = FadeCombat.Nightmares(Owner, PileType.Hand);
        if (!all) cards = (await FadeCombat.Choose(Owner, context, cards)).Cast<NightmareCard>().ToArray();
        foreach (var card in cards)
            await FadeCombat.Unseal(card, context, bonus, this is Nightfall);
    }

    protected async Task Credit(PlayerChoiceContext context, int amount)
    {
        ValoPlayerData.GetCreds(Owner).AddCardIncome(amount);
        ValoPlayerData.PersistCreds(Owner);
        await ValoCombatDirector.SyncHudPowersAsync(Owner, context);
    }
}

public abstract class NightmareCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : FadeCard(cost, type, rarity, target)
{
    [CustomEnum] public static CardTag Nightmare;
    public override Godot.Material CreateCustomFrameMaterial => CreateCurseMaterial();
    internal static Godot.ShaderMaterial CreateCurseMaterial() => new()
    {
        Shader = Godot.ResourceLoader.Load<Godot.Shader>("res://StSValoMod/shaders/nightmare.gdshader")
    };
    protected override HashSet<CardTag> CanonicalTags => [Nightmare];
    internal Task ApplyPlayPenalty(PlayerChoiceContext context) =>
        Type == CardType.Attack
            ? Apply<VulnerablePower>(context, Owner.Creature, 1)
            : Apply<WeakPower>(context, Owner.Creature, 2);

    internal virtual bool CanExhaustOnUnseal => true;
    internal abstract Task OnUnsealed(PlayerChoiceContext context);
}

public abstract class PlayableNightmare(int cost, CardType type, CardRarity rarity, TargetType target)
    : NightmareCard(cost, type, rarity, target)
{
    protected sealed override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        BaseEffect(context, play, play.Target);

    internal sealed override async Task OnUnsealed(PlayerChoiceContext context)
    {
        var enemy = TargetType == TargetType.AnyEnemy ? PriorityTarget : null;
        if (TargetType == TargetType.AnyEnemy && enemy == null) return;

        if (!Owner.Creature.IsAlive) return;
        await BaseEffect(context, null, enemy);
        if (Owner.Creature.IsAlive) await UnsealEffect(context, enemy);
    }

    protected abstract Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target);
    protected abstract Task UnsealEffect(PlayerChoiceContext context, Creature? target);
}
