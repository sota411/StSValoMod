using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class Meddle() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<WeakPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Vulnerable", 1), new IntVar("Weak", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<VulnerablePower>(context, play.Target, Value("Vulnerable"));
        await Apply<WeakPower>(context, play.Target, Value("Weak"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
        DynamicVars["Weak"].UpgradeValueBy(1);
    }
}

public sealed class SmokeDive() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move), new IntVar("AfterlifeBlock", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Block(play);

    internal override Task OnAfterlife(PlayerChoiceContext context) => AfterlifeBlock(Value("AfterlifeBlock"));

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["AfterlifeBlock"].UpgradeValueBy(1);
    }
}

public sealed class BorrowedTime() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Overheal", 6), new BlockVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainOverheal(context, Value("Overheal"));
        if (await TrySpendOverheal(context, 3))
            await Block(play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Overheal"].UpgradeValueBy(3);
        DynamicVars.Block.UpgradeValueBy(3);
    }
}

public sealed class EcoSmoke() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override bool GainsBlock => true;
    internal override bool FreeWithEco => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<CloveEcoPower>(), HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move), new IntVar("AfterlifeBlock", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Block(play);

    internal override Task OnAfterlife(PlayerChoiceContext context) => AfterlifeBlock(Value("AfterlifeBlock"));

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["AfterlifeBlock"].UpgradeValueBy(1);
    }
}

public sealed class RoseFlick() : CloveCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move), new IntVar("Bonus", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        bool boosted = await TrySpendOverheal(context, 2);
        decimal damage = DynamicVars.Damage.BaseValue + (boosted ? Value("Bonus") : 0);
        await Attack(context, play, damage: damage);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

public sealed class MistJab() : CloveCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new IntVar("AfterlifeDamage", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Attack(context, play);

    internal override Task OnAfterlife(PlayerChoiceContext context) =>
        AfterlifeDamage(context, Value("AfterlifeDamage"));

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["AfterlifeDamage"].UpgradeValueBy(1);
    }
}

public sealed class VitalSiphon() : CloveCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new IntVar("Overheal", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await GainOverheal(context, Value("Overheal"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Overheal"].UpgradeValueBy(2);
    }
}

public sealed class MothVeil() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move), new IntVar("Overheal", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await GainOverheal(context, Value("Overheal"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Overheal"].UpgradeValueBy(1);
    }
}

public sealed class CheekyPeek() : CloveCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (OverhealAmount > 0)
            await Draw(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class PetalGuard() : CloveCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(4, ValueProp.Move), new IntVar("Overheal", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await GainOverheal(context, Value("Overheal"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Overheal"].UpgradeValueBy(1);
    }
}
