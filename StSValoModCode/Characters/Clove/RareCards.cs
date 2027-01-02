using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class Metamorphosis() : CloveCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<MetamorphosisPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<MetamorphosisPower>(context, Owner.Creature, 1);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class BeyondTheGrave() : CloveCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<BeyondTheGravePower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Count", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<BeyondTheGravePower>(context, Owner.Creature, Value("Count"));

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars["Count"].UpgradeValueBy(1);
    }
}

public sealed class DefyDeath() : CloveCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, NotDeadYetTip, HoverTipFactory.FromPower<DefyDeathPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Overheal", 8)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<DefyDeathPower>(context, Owner.Creature, Value("Overheal"));

    protected override void OnUpgrade() => DynamicVars["Overheal"].UpgradeValueBy(4);
}

public sealed class ShanghaiTripleSmoke() : CloveCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<ControlCountPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await ExhaustFromHand(context, 2, optional: true);
        await TriggerAfterlife(context, 3);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SeoulLotusClutch() : CloveCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10, ValueProp.Move), new IntVar("Bonus", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int procs = 0;
        while (procs < 2 && await TrySpendOverheal(context, 4))
            procs++;
        if (procs > 0)
            await PlayerCmd.GainEnergy(procs, Owner);
        decimal damage = DynamicVars.Damage.BaseValue + procs * Value("Bonus");
        await Attack(context, play, damage: damage, all: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

public sealed class ImmortalPistolEco() : CloveCard(0, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<CloveEcoPower>(), OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Overheal", 6), new IntVar("Creds", 250)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (Owner.Creature.HasPower<CloveEcoPower>())
        {
            await GainOverheal(context, Value("Overheal"));
            await Credit(context, Value("Creds"));
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Overheal"].UpgradeValueBy(3);
        DynamicVars["Creds"].UpgradeValueBy(250);
    }
}

public sealed class MyTurnNow() : CloveCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [NotDeadYetTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(20, ValueProp.Move)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        decimal damage = DynamicVars.Damage.BaseValue * (IsSuspendedDeath ? 2m : 1m);
        return Attack(context, play, damage: damage);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(8);
}

public sealed class BackLikeNeverLeft() : CloveCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<WeakPower>(), OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Overheal", 10)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (Owner.Creature.HasPower<VulnerablePower>())
            await PowerCmd.Remove<VulnerablePower>(Owner.Creature);
        if (Owner.Creature.HasPower<WeakPower>())
            await PowerCmd.Remove<WeakPower>(Owner.Creature);
        await GainOverheal(context, Value("Overheal"));
    }

    protected override void OnUpgrade() => DynamicVars["Overheal"].UpgradeValueBy(5);
}

public sealed class CrimsonCocoon() : CloveCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, OverhealTip, HoverTipFactory.FromPower<CrimsonCocoonPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Overheal", 4)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<CrimsonCocoonPower>(context, Owner.Creature, Value("Overheal"));

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars["Overheal"].UpgradeValueBy(2);
    }
}

public sealed class EternalBloom() : CloveCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<EternalBloomPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Overheal", 3), new IntVar("Keep", 5)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<EternalBloomPower>(context, Owner.Creature, Value("Overheal"));
        if (Owner.Creature.GetPower<EternalBloomPower>() is { } bloom)
            bloom.KeepCap = Math.Max(bloom.KeepCap, Value("Keep"));
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars["Overheal"].UpgradeValueBy(1);
        DynamicVars["Keep"].UpgradeValueBy(3);
    }
}

public sealed class Heartstopper() : CloveCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(18, ValueProp.Move), new IntVar("Vulnerable", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await LoseRealHp(context, 4);
        if (!Owner.Creature.IsAlive) return;
        await Attack(context, play);
        await Apply<VulnerablePower>(context, play.Target, Value("Vulnerable"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}

public sealed class SpectralWaltz() : CloveCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<IntangiblePower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<IntangiblePower>(1m)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainIntangible(context, Value("IntangiblePower"));
        await Draw(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars["IntangiblePower"].UpgradeValueBy(1m);
}

public sealed class NoRestForTheDead() : CloveCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [AfterlifeTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Count", 5)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        TriggerAfterlife(context, Value("Count"));

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(2);
}

public sealed class MothQueen() : CloveCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<MothQueenPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Damage", 3)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<MothQueenPower>(context, Owner.Creature, Value("Damage"));

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars["Damage"].UpgradeValueBy(1);
    }
}

public sealed class BorrowedHeart() : CloveCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Cards", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int spent = await SpendAllOverheal(context);
        int energy = Math.Min(3, spent / 5);
        if (energy > 0)
            await PlayerCmd.GainEnergy(energy, Owner);
        await Draw(context, Value("Cards"));
    }

    protected override void OnUpgrade() => DynamicVars["Cards"].UpgradeValueBy(1);
}
