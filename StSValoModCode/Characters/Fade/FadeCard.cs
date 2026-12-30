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
                or ShadowEco or RevealTheDark or SuffocatingDread or Blackmail))
                foreach (var tip in Rules) yield return tip;
            if (this is LivingNightmare or NightmareSnare or CreepingGloom or NowhereToRun or Seize or FrayedNerves
                or WakingTerror or SuffocatingDread or NightmareTakeThem or GiveHimBack or HazeOfIstanbul or NightmareHound or Nightfall)
                yield return HoverTipFactory.FromPower<NightmareDecayPower>();
            if (this is HauntEye or Prowler or ProwlerAmbush or NightmareHound or FollowTheTrail or NightmareSnare or ShadowBite or SleeplessNight or CreepingGloom
                or DarkTide or BugInTheWeb or FrayedNerves or ShadowEco or WakingTerror or Blackmail or Nightfall)
                yield return HoverTipFactory.FromPower<TrailPower>();
            if (this is DoublePeek or HauntEye or WhisperOfDread)
                yield return HoverTipFactory.FromCard<StareIntoTheDark>();
            if (this is SiteHold or HauntEye or WhisperOfDread)
                yield return HoverTipFactory.FromCard<SleeplessNight>();
            if (this is NightmareOrb)
                yield return HoverTipFactory.FromCard<LivingNightmare>();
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

    protected async Task Attack(PlayerChoiceContext context, CardPlay play, int hits = 1, decimal? damage = null,
        Creature? enemy = null, bool all = false)
    {
        if (Enemies.Length == 0) return;
        var attack = DamageCmd.Attack(damage ?? DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play);
        if (all || TargetType == TargetType.AllEnemies) attack.TargetingAllOpponents(CombatState!);
        else if ((enemy ?? play.Target) is { IsAlive: true } target) attack.Targeting(target);
        else return;
        await attack.WithHitFx("vfx/vfx_attack_slash").Execute(context);
    }

    protected async Task Hit(PlayerChoiceContext context, Creature? enemy, int damage)
    {
        if (enemy is { IsAlive: true })
            await CreatureCmd.Damage(context, enemy, damage, ValueProp.Move, Owner.Creature, this, null);
    }

    protected async Task SupplyNightmare<T>(PlayerChoiceContext context) where T : NightmareCard
    {
        if (Enemies.Length == 0) return;
        await ValoCombatDirector.FlushPendingReturnsAsync(Owner, context);
        if (!Owner.PlayerCombatState!.Hand.Cards.Any(c => c is NightmareCard))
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
            var choice = await CardSelectCmd.FromChooseACardScreen(context,
                [CombatState!.CreateCard<StareIntoTheDark>(Owner), CombatState.CreateCard<SleeplessNight>(Owner)],
                Owner, canSkip: true);
            if (choice != null) await CardPileCmd.AddGeneratedCardToCombat(choice, PileType.Hand, Owner);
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
        ValoPlayerData.GetCreds(Owner).AddCreds(amount);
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
    internal virtual bool CanExhaustOnUnseal => true;
    internal abstract Task OnUnsealed(PlayerChoiceContext context);
}
