using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using StSValoMod.StSValoModCode.Core.Rules;
using StSValoMod.StSValoModCode.Core.Ultimate;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class NotDeadYet() : CloveCard(-1, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    public override Godot.Material CreateCustomFrameMaterial => UltCardVisual.CreateFoil(chamber: false, clove: true);
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [CardKeyword.Unplayable, CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [NotDeadYetTip, HoverTipFactory.FromPower<IntangiblePower>(), OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<IntangiblePower>(CloveRules.NotDeadYetIntangibleTurns),
        new IntVar("Overheal", CloveRules.NotDeadYetBaseOverheal)
    ];

    protected override void OnUpgrade() =>
        DynamicVars["Overheal"].UpgradeValueBy(CloveRules.NotDeadYetUpgradeOverhealBonus);
}
