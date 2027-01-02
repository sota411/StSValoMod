using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class PulseOfRuin() : CloveCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(12, ValueProp.Move), new IntVar("Bonus", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int spent = await SpendUpToOverheal(context, 6);
        decimal damage = DynamicVars.Damage.BaseValue + (spent / 2) * Value("Bonus");
        await Attack(context, play, damage: damage, all: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class TwilightBreeze() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Overheal", 7), new IntVar("AfterlifeOverheal", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        GainOverheal(context, Value("Overheal"));

    internal override Task OnAfterlife(PlayerChoiceContext context) =>
        GainOverheal(context, Value("AfterlifeOverheal"));

    protected override void OnUpgrade()
    {
        DynamicVars["Overheal"].UpgradeValueBy(3);
        DynamicVars["AfterlifeOverheal"].UpgradeValueBy(1);
    }
}

public sealed class CloverCharm() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Overheal", 5), new IntVar("Creds", 250)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainOverheal(context, Value("Overheal"));
        await Credit(context, Value("Creds"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Overheal"].UpgradeValueBy(3);
        DynamicVars["Creds"].UpgradeValueBy(250);
    }
}

public sealed class DuskBarrage() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int hits = await TrySpendOverheal(context, 3) ? 4 : 3;
        await AttackRandom(context, play, hits: hits);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

public sealed class RestlessAsh() : CloveCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<RestlessAshPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Damage", 3)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<RestlessAshPower>(context, Owner.Creature, Value("Damage"));

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(2);
}

public sealed class PlayfulTaunt() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Weak", 2), new IntVar("Overheal", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<WeakPower>(context, play.Target, Value("Weak"));
        await GainOverheal(context, Value("Overheal"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Weak"].UpgradeValueBy(1);
        DynamicVars["Overheal"].UpgradeValueBy(2);
    }
}

public sealed class MortalCoil() : CloveCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14, ValueProp.Move), new IntVar("Vulnerable", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (await ExhaustFromHand(context, 1) > 0)
            await Apply<VulnerablePower>(context, play.Target, Value("Vulnerable"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}

public sealed class EdinburghMist() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8, ValueProp.Move), new IntVar("AfterlifeBlock", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Block(play);

    internal override Task OnAfterlife(PlayerChoiceContext context) => AfterlifeBlock(Value("AfterlifeBlock"));

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["AfterlifeBlock"].UpgradeValueBy(1);
    }
}

public sealed class ReaperWink() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<WeakPower>(), OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move), new IntVar("Overheal", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        bool debuffed = play.Target != null &&
                        (play.Target.HasPower<VulnerablePower>() || play.Target.HasPower<WeakPower>());
        await Attack(context, play);
        if (debuffed)
        {
            await GainOverheal(context, Value("Overheal"));
            await Draw(context, 1);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Overheal"].UpgradeValueBy(2);
    }
}

public sealed class OverdoseVial() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Cap", 15)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int gain = Math.Min(Value("Cap"), OverhealAmount);
        return GainOverheal(context, gain);
    }

    protected override void OnUpgrade() => DynamicVars["Cap"].UpgradeValueBy(10);
}

public sealed class WovenSmoke() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Count", 1), new BlockVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int exhausted = await ExhaustFromHand(context, Value("Count"), optional: true);
        for (int i = 0; i < exhausted; i++)
            await Block(play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Count"].UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(1);
    }
}

public sealed class PetalNeedle() : CloveCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (await TrySpendOverheal(context, 2))
            await Draw(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class RoseThorn() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move), new IntVar("Bonus", 2), new IntVar("Cap", 12)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int bonus = Math.Min(Value("Cap"), CountExhaustPile() * Value("Bonus"));
        return Attack(context, play, damage: DynamicVars.Damage.BaseValue + bonus);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(1);
        DynamicVars["Cap"].UpgradeValueBy(6);
    }
}

public sealed class LastGasp() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [NotDeadYetTip, CloveUltTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2), new IntVar("Ult", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (IsSuspendedDeath)
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        else
            await GainUlt(context, Value("Ult"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Energy.UpgradeValueBy(1);
        DynamicVars["Ult"].UpgradeValueBy(1);
    }
}

public sealed class GlimmerWing() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Overheal", 5), new IntVar("Bonus", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainOverheal(context, Value("Overheal"));
        Flags.NextAttackBonusDamage += Value("Bonus");
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Overheal"].UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

public sealed class VeiledReload() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => IsUpgraded ? [] : [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Ruse>(), HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await ReturnRuse(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        RemoveKeyword(CardKeyword.Exhaust);
    }
}

public sealed class GraveRaffle() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Cards", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (await TrySpendOverheal(context, 3))
        {
            await Draw(context, Value("Cards"));
            await ExhaustFromHand(context, 1);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Cards"].UpgradeValueBy(1);
}

public sealed class CasketKick() : CloveCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Move), new IntVar("Overheal", 8)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var target = play.Target;
        bool eligible = ValoCombatDirector.IsEligibleEnemy(target);
        await Attack(context, play);
        if (eligible && target is { IsDead: true })
            await GainOverheal(context, Value("Overheal"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["Overheal"].UpgradeValueBy(4);
    }
}

public sealed class ShatteredGlass() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Damage", 2), new IntVar("Cap", 30)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int spent = await SpendAllOverheal(context);
        int perPoint = Value("Damage");
        int remaining = Math.Min(Value("Cap"), spent * perPoint);
        while (remaining > 0 && Enemies.Length > 0)
        {
            int hit = Math.Min(perPoint, remaining);
            await ValoCombatDirector.DamageRandomEnemyFromPowerAsync(Owner, hit, context);
            remaining -= hit;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(1);
        DynamicVars["Cap"].UpgradeValueBy(15);
    }
}
