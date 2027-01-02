using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class ButterflyAscension() : CloveCard(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10, ValueProp.Move), new IntVar("Overheal", 8)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await GainOverheal(context, Value("Overheal"));
        await Draw(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Overheal"].UpgradeValueBy(4);
    }
}

public sealed class ImmortalGrimoire() : CloveCard(1, CardType.Skill, CardRarity.Ancient, TargetType.Self), ITomeCard
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new IntVar("Overheal", 6),
        new IntVar("Count", 2),
        new IntVar("AfterlifeOverheal", 3),
        new IntVar("AfterlifeDamage", 3)
    ];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainOverheal(context, Value("Overheal"));
        await TriggerAfterlife(context, Value("Count"));
    }

    internal override async Task OnAfterlife(PlayerChoiceContext context)
    {
        await GainOverheal(context, Value("AfterlifeOverheal"));
        await AfterlifeDamage(context, Value("AfterlifeDamage"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Overheal"].UpgradeValueBy(3);
        DynamicVars["Count"].UpgradeValueBy(1);
        DynamicVars["AfterlifeOverheal"].UpgradeValueBy(1);
        DynamicVars["AfterlifeDamage"].UpgradeValueBy(1);
    }
}
