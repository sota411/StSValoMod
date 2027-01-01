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

public sealed class DrowningDream() : PlayableNightmare(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(12, ValueProp.Move), new IntVar("Bonus", 7)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Block(play);
        await DecayAll(context, 5);
    }

    protected override async Task UnsealEffect(PlayerChoiceContext context, Creature? target)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Value("Bonus"), ValueProp.Move, null);
        await DecayAll(context, 3);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(3);
    }
}

public sealed class CrackedReflection() : PlayableNightmare(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(13, ValueProp.Move), new IntVar("Bonus", 8)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Attack(context, play, enemy: target);
        await Apply<VulnerablePower>(context, target, 2);
    }

    protected override async Task UnsealEffect(PlayerChoiceContext context, Creature? target)
    {
        await Hit(context, target, Value("Bonus"));
        await Apply<VulnerablePower>(context, target, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
        DynamicVars["Bonus"].UpgradeValueBy(3);
    }
}

public sealed class SealedCoffer() : NightmareCard(-1, CardType.Skill, CardRarity.Uncommon, TargetType.None)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Bonus", 10)];

    internal override async Task OnUnsealed(PlayerChoiceContext context)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Value("Bonus"), ValueProp.Move, null);
        await Credit(context, 500);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Bonus"].UpgradeValueBy(4);
    }
}

public sealed class SilentScream() : PlayableNightmare(2, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 8), new IntVar("Bonus", 5)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await DecayAll(context, Value("Decay"));
    }

    protected override async Task UnsealEffect(PlayerChoiceContext context, Creature? target)
    {
        await DecayAll(context, Value("Bonus"));
        await MarkAll(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(3);
    }
}

public sealed class WitchingHour() : PlayableNightmare(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(26, ValueProp.Move), new IntVar("Bonus", 12)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Attack(context, play, enemy: target);
    }

    protected override async Task UnsealEffect(PlayerChoiceContext context, Creature? target)
    {
        await Decay(context, target, Value("Bonus"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(8);
        DynamicVars["Bonus"].UpgradeValueBy(4);
    }
}

public sealed class UnderTheBed() : PlayableNightmare(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move), new IntVar("Bonus", 4)];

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
        DynamicVars["Block"].UpgradeValueBy(2);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

public sealed class RooftopLineup() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Trail", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await MarkAll(context, Value("Trail"));
        await SupplyNightmare<SilentScream>(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Trail"].UpgradeValueBy(1);
    }
}

public sealed class RedThread() : FadeCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Amount", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<RedThreadPower>(context, Owner.Creature, Value("Amount"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Amount"].UpgradeValueBy(1);
    }
}

public sealed class CrossedPaths() : FadeCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, Marks(play.Target) >= 2 ? 3 : 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
    }
}

public sealed class BloodScent() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Decay(context, play.Target, Value("Decay") + 2 * Marks(play.Target));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(3);
    }
}

public sealed class WatchMyBack() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Value("Block") + 4 * HeldNightmares, ValueProp.Move, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }
}

public sealed class ShatterArmor() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 7)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<SeizePower>(context, play.Target, 1);
        await Decay(context, play.Target, Value("Decay"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(3);
    }
}

public sealed class TidalSurge() : FadeCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 7)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await DecayAll(context, Value("Decay"));
        await Unseal(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(3);
    }
}

public sealed class RunningOut() : FadeCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, DecayAmount(play.Target) >= 10 ? 2 : 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }
}

public sealed class TightenTheGrip() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Trail", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Trail(context, play.Target, Value("Trail"));
        await Unseal(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Trail"].UpgradeValueBy(1);
    }
}

public sealed class DarkGlass() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await SupplyNightmare<DrowningDream>(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }
}

public sealed class FrenzyBurst() : FadeCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(3, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, ValoPlayerData.GetCreds(Owner).Creds < 1000 ? 5 : 3);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(1);
    }
}

public sealed class RansomFund() : FadeCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Amount", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<RansomFundPower>(context, Owner.Creature, Value("Amount"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Amount"].UpgradeValueBy(2);
    }
}

public sealed class BackAlley() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await FadeCombat.Fetch(Owner, context, true, PileType.Exhaust);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }
}

public sealed class LooseEnds() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Cards", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Unseal(context);
        await Draw(context, Value("Cards"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Cards"].UpgradeValueBy(1);
    }
}

public sealed class ProwlerPounce() : FadeCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Unseal(context, async () =>
        {
            foreach (var enemy in Enemies) await Apply<WeakPower>(context, enemy, 1);
        });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }
}

public sealed class BehindTheVeil() : FadeCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Amount", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<BehindTheVeilPower>(context, Owner.Creature, Value("Amount"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Amount"].UpgradeValueBy(2);
    }
}

public sealed class SuppressiveFire() : FadeCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 2);
        await Hit(context, PriorityTarget, Value("Damage"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
    }
}

public sealed class MarketSweep() : FadeCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Trail", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await MarkAll(context, Value("Trail"));
        await Draw(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Trail"].UpgradeValueBy(1);
    }
}

public sealed class PullTheStrings() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(7, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Unseal(context, all: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }
}
