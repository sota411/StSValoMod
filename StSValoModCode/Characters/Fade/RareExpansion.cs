using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Fade;

public sealed class SunkenCity() : PlayableNightmare(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Move), new IntVar("Bonus", 9)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Attack(context, play);
        await MarkAll(context, 2);
    }

    protected override async Task UnsealEffect(PlayerChoiceContext context, Creature? target)
    {
        foreach (var enemy in Enemies) await Hit(context, enemy, Value("Bonus"));
        await MarkAll(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(5);
        DynamicVars["Bonus"].UpgradeValueBy(3);
    }
}

public sealed class FalseAwakening() : PlayableNightmare(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(12, ValueProp.Move), new IntVar("Bonus", 8)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Block(play);
        await Draw(context, 1);
    }

    protected override async Task UnsealEffect(PlayerChoiceContext context, Creature? target)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Value("Bonus"), ValueProp.Move, null);
        await Draw(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(3);
    }
}

public sealed class FeralHowl() : PlayableNightmare(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move), new IntVar("Bonus", 5)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Attack(context, play, 3, enemy: target);
    }

    protected override async Task UnsealEffect(PlayerChoiceContext context, Creature? target)
    {
        for (int i = 0; i < 3 && target?.IsHittable == true; i++)
            await Hit(context, target, Value("Bonus"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

public sealed class SleepParalysis() : PlayableNightmare(2, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 13), new IntVar("Bonus", 8)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Decay(context, target, Value("Decay"));
        await Apply<WeakPower>(context, target, 2);
    }

    protected override async Task UnsealEffect(PlayerChoiceContext context, Creature? target)
    {
        await Decay(context, target, Value("Bonus"));
        await Apply<WeakPower>(context, target, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(4);
        DynamicVars["Bonus"].UpgradeValueBy(3);
    }
}

public sealed class PredatorsGaze() : NightmareCard(-1, CardType.Skill, CardRarity.Rare, TargetType.None)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Trail", 3)];

    internal override async Task OnUnsealed(PlayerChoiceContext context)
    {
        await MarkAll(context, Value("Trail"));
        await Draw(context, 2);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Trail"].UpgradeValueBy(1);
    }
}

public sealed class MidnightPack() : FadeCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 2 + HeldNightmares);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
    }
}

public sealed class AllEyesOnYou() : FadeCard(1, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Trail", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await MarkAll(context, Value("Trail"));
        foreach (var enemy in Enemies) await Apply<VulnerablePower>(context, enemy, 2);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Trail"].UpgradeValueBy(1);
    }
}

public sealed class BreakFree() : FadeCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(10, ValueProp.Move), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Unseal(context, () => PlayerCmd.GainEnergy(1, Owner), all: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(4);
    }
}

public sealed class LucidDream() : FadeCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await PlayNightmares(context, 2);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class BlackFlood() : FadeCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 8)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        foreach (var enemy in Enemies) await Decay(context, enemy, Value("Decay") + 2 * Marks(enemy));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(3);
    }
}

public sealed class CrushingGrasp() : FadeCard(2, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 10)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var amount = DecayAmount(play.Target) / 2;
        foreach (var enemy in Enemies.Where(e => e != play.Target)) await Decay(context, enemy, amount);
        await Decay(context, play.Target, Value("Decay"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(4);
    }
}

public sealed class Rake() : FadeCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 3);
        await Unseal(context, () => Attack(context, play, 2));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
    }
}

public sealed class NoWayOut() : FadeCard(1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Trail", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Trail(context, play.Target, Value("Trail"));
        await Decay(context, play.Target, 3 * Marks(play.Target));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Trail"].UpgradeValueBy(1);
    }
}

public sealed class ReadTheirFear() : FadeCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Cards", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Draw(context, Value("Cards"));
        await Unseal(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Cards"].UpgradeValueBy(1);
    }
}

public sealed class BloodMoney() : FadeCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(13, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Credit(context, 250 * Math.Min(2, Flags.Unsealed));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
    }
}

public sealed class ForbiddenGift() : FadeCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await OfferNightmare<SunkenCity, FalseAwakening>(context);
        await Unseal(context);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class SolitaryConfinement() : FadeCard(2, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 12)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Decay(context, play.Target, Enemies.Length == 1 ? 2 * Value("Decay") : Value("Decay"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(4);
    }
}

public sealed class TearThrough() : FadeCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(13, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Unseal(context, all: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
    }
}

public sealed class TwinGuardians() : FadeCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Amount", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<TwinGuardiansPower>(context, Owner.Creature, Value("Amount"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Amount"].UpgradeValueBy(2);
    }
}

public sealed class EyesInTheSky() : FadeCard(1, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Trail", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await MarkAll(context, Value("Trail"));
        await OfferNightmare<FeralHowl, SleepParalysis>(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Trail"].UpgradeValueBy(1);
    }
}

public sealed class BindBreach() : FadeCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 14)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (HeldNightmares == 0) await LoseHealth(context, 3);
        if (!Owner.Creature.IsAlive) return;
        await MarkAll(context, 2);
        await DecayAll(context, Value("Decay"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(5);
    }
}

public sealed class BoathouseDuel() : FadeCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(12, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (Flags.UnsealedThisTurn == 0) await LoseHealth(context, 3);
        if (Owner.Creature.IsAlive) await Attack(context, play, Flags.UnsealedThisTurn > 0 ? 2 : 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
    }
}

public sealed class DefuseUnderFire() : FadeCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(18, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        if (HeldNightmares == 0) await LoseHealth(context, 4);
        else await Unseal(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(6);
    }
}
