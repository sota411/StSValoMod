using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class RoseThorns() : CloveCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [NotDeadYetTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("HpLoss", 3), new DamageVar(14, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await LoseRealHp(context, Value("HpLoss"));
        if (!Owner.Creature.IsAlive) return;
        int hits = IsSuspendedDeath ? 2 : 1;
        await Attack(context, play, hits: hits, all: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["HpLoss"].UpgradeValueBy(-1);
        DynamicVars.Damage.UpgradeValueBy(4);
    }
}

public sealed class GhostlyEncore() : CloveCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Count", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        MoveAfterlifeFromDiscardToExhaust(context, Value("Count"));

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars["Count"].UpgradeValueBy(1);
    }
}

public sealed class SoulBurn() : CloveCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(12, ValueProp.Move), new IntVar("Bonus", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int spent = await SpendUpToOverheal(context, 10);
        decimal damage = DynamicVars.Damage.BaseValue + spent * Value("Bonus");
        await Attack(context, play, damage: damage);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class UndyingGrin() : CloveCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, NotDeadYetTip, HoverTipFactory.FromPower<UndyingGrinPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Bonus", 5)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainOverheal(context, 6);
        await Apply<UndyingGrinPower>(context, Owner.Creature, Value("Bonus"));
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars["Bonus"].UpgradeValueBy(3);
    }
}

public sealed class VioletTempest() : CloveCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        AfterlifeTip,
        HoverTipFactory.FromPower<WeakPower>(),
        HoverTipFactory.FromPower<VulnerablePower>(),
        HoverTipFactory.FromPower<ControlCountPower>()
    ];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Weak", 2), new IntVar("Vulnerable", 2), new IntVar("AfterlifeDamage", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await ApplyAll<WeakPower>(context, Value("Weak"));
        await ApplyAll<VulnerablePower>(context, Value("Vulnerable"));
    }

    internal override Task OnAfterlife(PlayerChoiceContext context) =>
        AfterlifeDamage(context, Value("AfterlifeDamage"));

    protected override void OnUpgrade()
    {
        DynamicVars["Weak"].UpgradeValueBy(1);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
        DynamicVars["AfterlifeDamage"].UpgradeValueBy(1);
    }
}

public sealed class ButterflyKnifeDance() : CloveCard(0, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int count = ResolveEnergyXValue() + (IsUpgraded ? 1 : 0);
        for (int i = 0; i < count; i++)
        {
            await AttackRandom(context, play, hits: 1, damage: 6m);
            await GainOverheal(context, 2);
        }
    }

    protected override void OnUpgrade() { }
}

public sealed class BloodPrice() : CloveCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("HpLoss", 5), new EnergyVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await LoseRealHp(context, Value("HpLoss"));
        if (!Owner.Creature.IsAlive) return;
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars["HpLoss"].UpgradeValueBy(-2);
}

public sealed class AshenSovereign() : CloveCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        OverhealTip,
        HoverTipFactory.FromCard<Ruse>(),
        HoverTipFactory.FromPower<ControlCountPower>(),
        HoverTipFactory.FromPower<AshenSovereignPower>()
    ];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Overheal", 4)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<AshenSovereignPower>(context, Owner.Creature, Value("Overheal"));

    protected override void OnUpgrade() => DynamicVars["Overheal"].UpgradeValueBy(3);
}

public sealed class DeadlyJoke() : CloveCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [NotDeadYetTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14, ValueProp.Move), new IntVar("Bonus", 6)];

    private bool ConditionMet() => Owner.Creature.CurrentHp <= 10 || IsSuspendedDeath;

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card != this || Owner == null || originalCost <= 0m) return false;
        if (ConditionMet())
        {
            modifiedCost = 0m;
            return true;
        }
        return false;
    }

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        decimal damage = DynamicVars.Damage.BaseValue + (ConditionMet() ? Value("Bonus") : 0);
        return Attack(context, play, damage: damage);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

public sealed class FunerealBloom() : CloveCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Count", 4), new BlockVar(6, ValueProp.Move), new IntVar("Overheal", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int count = await ExhaustFromHand(context, Value("Count"), optional: true,
            filter: c => c.Type == CardType.Skill);
        for (int i = 0; i < count; i++)
            await Block(play);
        if (count > 0)
            await GainOverheal(context, count * Value("Overheal"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Count"].UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Overheal"].UpgradeValueBy(1);
    }
}

public sealed class ScottishGrit() : CloveCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ScottishGritPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Cap", 5)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<ScottishGritPower>(context, Owner.Creature, Value("Cap"));

    protected override void OnUpgrade() => DynamicVars["Cap"].UpgradeValueBy(3);
}

public sealed class LastLaugh() : CloveCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Move), new IntVar("Bonus", 1), new IntVar("Cap", 15)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int bonus = Math.Min(Value("Cap"), CountExhaustPile() * Value("Bonus"));
        return Attack(context, play, damage: DynamicVars.Damage.BaseValue + bonus, all: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["Bonus"].UpgradeValueBy(1);
        DynamicVars["Cap"].UpgradeValueBy(10);
    }
}

public sealed class SpectralAegis() : CloveCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<IntangiblePower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(10, ValueProp.Move), new PowerVar<IntangiblePower>(1m)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await GainIntangible(context, Value("IntangiblePower"));
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(6);
}

public sealed class DyingLight() : CloveCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [CloveUltTip, NotDeadYetTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Ult", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await LoseRealHp(context, 3);
        if (!Owner.Creature.IsAlive) return;
        await GainUlt(context, Value("Ult"));
    }

    protected override void OnUpgrade() => DynamicVars["Ult"].UpgradeValueBy(1);
}

public sealed class SovereignSmoke() : CloveCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        AfterlifeTip,
        OverhealTip,
        HoverTipFactory.FromCard<Ruse>(),
        HoverTipFactory.FromPower<SovereignSmokePower>()
    ];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Overheal", 2), new IntVar("Damage", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<SovereignSmokePower>(context, Owner.Creature, Value("Overheal"));

    protected override void OnUpgrade()
    {
        DynamicVars["Overheal"].UpgradeValueBy(1);
        DynamicVars["Damage"].UpgradeValueBy(1);
    }
}
