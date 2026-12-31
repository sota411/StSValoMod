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

public sealed class StareIntoTheDark() : PlayableNightmare(2, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10, ValueProp.Move), new IntVar("Weak", 1), new IntVar("Bonus", 4)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Attack(context, play);
        foreach (var enemy in Enemies)
        {
            await Apply<WeakPower>(context, enemy, Value("Weak"));
        }
    }

    protected override async Task UnsealBonus(PlayerChoiceContext context, Creature? target)
    {
        foreach (var enemy in Enemies)
        {
            await Hit(context, enemy, Value("Bonus"));
            await Apply<WeakPower>(context, enemy, 1);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Weak"].UpgradeValueBy(1);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class ProwlerAmbush() : FadeCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move), new IntVar("Bonus", 6), new IntVar("Amount", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Unseal(context, async () =>
        {
            await Attack(context, play, damage: Value("Bonus"));
            await Apply<VulnerablePower>(context, play.Target, Value("Amount"));
        });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(3);
        DynamicVars["Amount"].UpgradeValueBy(1);
    }
}

public sealed class IfINeverSleep() : FadeCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(7, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Unseal(context, () => Block(play));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }
}

public sealed class FollowTheTrail() : FadeCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Trail", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        bool marked = FadeCombat.Marked(Owner, play.Target!);
        await Attack(context, play);
        await Trail(context, play.Target, Value("Trail"));
        if (marked) await Draw(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Trail"].UpgradeValueBy(1);
    }
}

public sealed class NightmareSnare() : FadeCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move), new IntVar("Decay", 5)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Decay(context, play.Target, Value("Decay"));
        await Trail(context, play.Target);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
        DynamicVars["Decay"].UpgradeValueBy(2);
    }
}

public sealed class WhisperOfDread() : FadeCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Retrieve(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }
}

public sealed class ShadowBite() : FadeCard(1, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, Flags.UnsealedThisTurn > 0 ? 3 : 2, enemy: PriorityTarget);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
    }
}

public sealed class SleeplessNight() : PlayableNightmare(2, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(11, ValueProp.Move), new IntVar("Bonus", 3)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Block(play);
        await Apply<DrawCardsNextTurnPower>(context, Owner.Creature, 1);
    }

    protected override async Task UnsealBonus(PlayerChoiceContext context, Creature? target)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Value("Bonus"), ValueProp.Move, null);
        await Trail(context, PriorityTarget);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class CreepingGloom() : NightmareCard(-1, CardType.Skill, CardRarity.Common, TargetType.None)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 7)];

    internal override async Task OnUnsealed(PlayerChoiceContext context)
    {
        var enemy = PriorityTarget;
        await Decay(context, enemy, Value("Decay"));
        await Trail(context, enemy);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(3);
    }
}

public sealed class ColdBlackmail() : FadeCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (Flags.UnsealedThisTurn > 0) await PlayerCmd.GainEnergy(1, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }
}

public sealed class NowhereToRun() : FadeCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Vulnerable", 1), new IntVar("Decay", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<VulnerablePower>(context, play.Target, Value("Vulnerable"));
        await Decay(context, play.Target, Value("Decay"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
        DynamicVars["Decay"].UpgradeValueBy(2);
    }
}

public sealed class NightmareOrb() : FadeCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await ValoCombatDirector.AddUltDirectAsync(Owner, 2, context);
        await FadeCombat.Fetch(Owner, context, true, PileType.Draw);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class DoublePeek() : FadeCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await SupplyNightmare<StareIntoTheDark>(context);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SiteHold() : FadeCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await SupplyNightmare<SleeplessNight>(context);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
