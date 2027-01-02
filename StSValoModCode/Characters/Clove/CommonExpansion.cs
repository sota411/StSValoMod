using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class FadingSpark() : CloveCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4, ValueProp.Move), new IntVar("AfterlifeDamage", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Attack(context, play);

    internal override Task OnAfterlife(PlayerChoiceContext context) =>
        AfterlifeDamage(context, Value("AfterlifeDamage"));

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["AfterlifeDamage"].UpgradeValueBy(1);
    }
}

public sealed class GraveDust() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Weak", 1), new IntVar("AfterlifeDamage", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<WeakPower>(context, play.Target, Value("Weak"));

    internal override Task OnAfterlife(PlayerChoiceContext context) =>
        AfterlifeDamage(context, Value("AfterlifeDamage"));

    protected override void OnUpgrade()
    {
        DynamicVars["Weak"].UpgradeValueBy(1);
        DynamicVars["AfterlifeDamage"].UpgradeValueBy(1);
    }
}

public sealed class SecondSpark() : CloveCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4, ValueProp.Move), new IntVar("Overheal", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, hits: 2);
        if (Flags.OverhealSpentThisTurn)
            await GainOverheal(context, Value("Overheal"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Overheal"].UpgradeValueBy(1);
    }
}

public sealed class HazyStep() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await ExhaustFromHand(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class VioletLure() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Draw(context, 2);
        await ExhaustFromHand(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class LifebloodTap() : CloveCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Vulnerable", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (await TrySpendOverheal(context, 2))
            await Apply<VulnerablePower>(context, play.Target, Value("Vulnerable"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}

public sealed class AshDrift() : CloveCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(5, ValueProp.Move), new IntVar("AfterlifeDamage", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Attack(context, play, all: true);

    internal override Task OnAfterlife(PlayerChoiceContext context) =>
        AfterlifeDamage(context, Value("AfterlifeDamage"));

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["AfterlifeDamage"].UpgradeValueBy(1);
    }
}

public sealed class CheeryBluff() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Credit(context, 250);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class SpiritOrb() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [CloveUltTip, NotDeadYetTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainUlt(context, 2);
        await Draw(context, 1);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class QuickMending() : CloveCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Overheal", 6)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        GainOverheal(context, Value("Overheal"));

    protected override void OnUpgrade() => DynamicVars["Overheal"].UpgradeValueBy(3);
}
