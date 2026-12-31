using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Ultimate;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class HeadhunterRound() : ChamberCard(0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play, damage: DynamicVars.Damage.BaseValue * (ChamberCombat.Marked(play.Target) ? 1.5m : 1m));
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class TourDeForce() : ChamberCard(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    public override Material CreateCustomFrameMaterial => UltCardVisual.CreateFoil(chamber: true);
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Rounds", 2), new IntVar("Counter", 10)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<TourDeForceRound>(), HoverTipFactory.FromPower<InterceptPower>()];
    protected override IEnumerable<string> ExtraRunAssetPaths =>
    [
        ..NGrandFinaleVfx.AssetPaths, ..NLineBurstVfx.AssetPaths, ..NCardRareGlow.AssetPaths,
        SceneHelper.GetScenePath("vfx/additive_overlay_vfx"), AgentCutIn.ChamberTexture, AgentCutIn.ChamberShader
    ];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Armory.Deal(Owner, ModelDb.Card<TourDeForceRound>(), context, count: Value("Rounds"));
        await Gain<InterceptPower>(context, Value("Counter"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Rounds"].UpgradeValueBy(1);
        DynamicVars["Counter"].UpgradeValueBy(4);
    }
}

public sealed class TourDeForceRound() : ChamberCard(0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(24, ValueProp.Move | ValueProp.Unblockable)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        bool eligible = ValoCombatDirector.IsEligibleEnemy(play.Target);
        var result = await Pierce(context, play);
        bool killed = eligible && result.WasTargetKilled && play.Target.IsDead;
        await PowerCmd.Apply<WeakPower>(context, CombatState!.HittableEnemies, 1, Owner.Creature, this);
        if (killed) await PowerCmd.Apply<VulnerablePower>(context, CombatState.HittableEnemies, 2, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}
