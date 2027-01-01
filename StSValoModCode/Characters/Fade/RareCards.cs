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

public sealed class NightmareTakeThem() : PlayableNightmare(3, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 15), new IntVar("Vulnerable", 2), new IntVar("Bonus", 8)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        foreach (var enemy in Enemies)
        {
            await Decay(context, enemy, Value("Decay"));
            await Apply<VulnerablePower>(context, enemy, Value("Vulnerable"));
        }
    }

    protected override async Task UnsealEffect(PlayerChoiceContext context, Creature? target)
    {
        await DecayAll(context, Value("Bonus"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(5);
        DynamicVars["Bonus"].UpgradeValueBy(3);
    }
}

public sealed class GiveHimBack() : NightmareCard(-1, CardType.Skill, CardRarity.Rare, TargetType.None)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Bonus", 15), new IntVar("Decay", 7)];

    internal override async Task OnUnsealed(PlayerChoiceContext context)
    {
        foreach (var enemy in Enemies)
        {
            await Hit(context, enemy, Value("Bonus"));
            await Decay(context, enemy, Value("Decay"));
        }
        await Draw(context, 2);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Bonus"].UpgradeValueBy(5);
        DynamicVars["Decay"].UpgradeValueBy(3);
    }
}

public sealed class TruthBeneathDreams() : FadeCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Retrieve(context, exhausted: true);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class EndlessNightmare() : FadeCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<EndlessNightmarePower>(context, Owner.Creature, 1);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class HazeOfIstanbul() : FadeCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<HazeOfIstanbulPower>(context, Owner.Creature, 1);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class TerrorManifest() : FadeCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(12, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 1 + Flags.UnsealedThisTurn);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
    }
}

public sealed class Blackmail() : FadeCard(0, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Creds", 250)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Credit(context, Value("Creds"));
        await FadeCombat.Trail(Owner, context, Enemies, 2, this);
        foreach (var enemy in Enemies)
        {
            await Apply<VulnerablePower>(context, enemy, 1);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Creds"].UpgradeValueBy(250);
    }
}
