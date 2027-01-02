using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class RuseCloud() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move), new IntVar("AfterlifeDamage", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Block(play);

    internal override async Task OnAfterlife(PlayerChoiceContext context)
    {
        if (RandomEnemy is not { IsAlive: true } enemy) return;
        await Apply<WeakPower>(context, enemy, 1);
        if (enemy.IsAlive)
            await ValoCombatDirector.DamageEnemyFromPowerAsync(Owner, enemy, Value("AfterlifeDamage"), context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["AfterlifeDamage"].UpgradeValueBy(1);
    }
}

public sealed class EssenceDrain() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<WeakPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Overheal", 3), new IntVar("Bonus", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        bool debuffed = play.Target != null &&
                        (play.Target.HasPower<VulnerablePower>() || play.Target.HasPower<WeakPower>());
        await Attack(context, play);
        await GainOverheal(context, Value("Overheal") + (debuffed ? Value("Bonus") : 0));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Overheal"].UpgradeValueBy(1);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class ButterflySwarm() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int hits = await TrySpendOverheal(context, 3) ? 3 : 2;
        await Attack(context, play, hits: hits, all: true);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class FlutterGhost() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move), new BlockVar(4, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (await TrySpendOverheal(context, 2))
            await Block(play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}

public sealed class MetalWings() : CloveCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<MetalWingsPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Block", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<MetalWingsPower>(context, Owner.Creature, Value("Block"));

    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(1);
}

public sealed class Gloomheart() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip, CloveUltTip, NotDeadYetTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Overheal", 10)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await LoseRealHp(context, 3);
        if (!Owner.Creature.IsAlive) return;
        await GainOverheal(context, Value("Overheal"));
        await GainUlt(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars["Overheal"].UpgradeValueBy(4);
}

public sealed class WeePunk() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move)];

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card != this || Owner == null || originalCost <= 0m) return false;
        if (CloveCombat.GetOverheal(Owner) >= 10)
        {
            modifiedCost = 0m;
            return true;
        }
        return false;
    }

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Attack(context, play);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class LeithMural() : CloveCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<LeithMuralPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Count", 1)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<LeithMuralPower>(context, Owner.Creature, Value("Count"));

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(1);
}

public sealed class TabletopRoll() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<StrengthPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Overheal", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainOverheal(context, Value("Overheal"));
        switch (Owner.RunState.Rng.CombatCardSelection.NextInt(3))
        {
            case 0:
                await Apply<StrengthPower>(context, Owner.Creature, 1);
                break;
            case 1:
                await PlayerCmd.GainEnergy(1m, Owner);
                break;
            default:
                await Draw(context, 2);
                break;
        }
    }

    protected override void OnUpgrade() => DynamicVars["Overheal"].UpgradeValueBy(4);
}

public sealed class LifeExchange() : CloveCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("HpLoss", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await LoseRealHp(context, Value("HpLoss"));
        if (!Owner.Creature.IsAlive) return;
        await PlayerCmd.GainEnergy(1m, Owner);
        await Draw(context, 2);
    }

    protected override void OnUpgrade() => DynamicVars["HpLoss"].UpgradeValueBy(-2);
}

public sealed class ChrysalisShell() : CloveCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(12, ValueProp.Move), new IntVar("Overheal", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await GainOverheal(context, Value("Overheal"));
        await ExhaustFromHand(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(4);
        DynamicVars["Overheal"].UpgradeValueBy(2);
    }
}

public sealed class SmokeScreen() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Weak", 1), new IntVar("AfterlifeBlock", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        ApplyAll<WeakPower>(context, Value("Weak"));

    internal override Task OnAfterlife(PlayerChoiceContext context) => AfterlifeBlock(Value("AfterlifeBlock"));

    protected override void OnUpgrade()
    {
        DynamicVars["Weak"].UpgradeValueBy(1);
        DynamicVars["AfterlifeBlock"].UpgradeValueBy(1);
    }
}

public sealed class CrimsonPetal() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10, ValueProp.Move), new IntVar("Vulnerable", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (await TrySpendOverheal(context, 4))
            await Apply<VulnerablePower>(context, play.Target, Value("Vulnerable"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}

public sealed class MothWingDash() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(4, ValueProp.Move), new IntVar("Cards", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (await TrySpendOverheal(context, 3))
        {
            await Block(play);
            await Draw(context, Value("Cards"));
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Cards"].UpgradeValueBy(1);
    }
}

public sealed class AshenEcho() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [AfterlifeTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Bonus", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        decimal damage = DynamicVars.Damage.BaseValue + CountExhaustAfterlife(4) * Value("Bonus");
        return Attack(context, play, damage: damage);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class SpectralSpark() : CloveCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [AfterlifeTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("AfterlifeDamage", 3)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Attack(context, play);

    internal override Task OnAfterlife(PlayerChoiceContext context) =>
        AfterlifeDamage(context, Value("AfterlifeDamage"));

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["AfterlifeDamage"].UpgradeValueBy(1);
    }
}

public sealed class GraveWhisper() : CloveCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Ruse>(), HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await ReturnRuse(context);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class SoulFuel() : CloveCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<SoulFuelPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Damage", 3)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<SoulFuelPower>(context, Owner.Creature, Value("Damage"));

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(2);
}

public sealed class HollowVeil() : CloveCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<HollowVeilPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Block", 5)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Apply<HollowVeilPower>(context, Owner.Creature, Value("Block"));

    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(3);
}
