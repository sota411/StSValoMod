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

public sealed class DarkTide() : PlayableNightmare(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(18, ValueProp.Move), new IntVar("Bonus", 4)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Attack(context, play, enemy: target);
        await Trail(context, target, 2);
    }

    protected override async Task UnsealBonus(PlayerChoiceContext context, Creature? target)
    {
        await Hit(context, target, Value("Bonus"));
        await Hit(context, target, Value("Bonus"));
        await Trail(context, target);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(5);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class ISeeYourMind() : NightmareCard(-1, CardType.Skill, CardRarity.Uncommon, TargetType.None)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(14, ValueProp.Move), new IntVar("Weak", 2)];

    internal override async Task OnUnsealed(PlayerChoiceContext context)
    {
        await Block(null);
        foreach (var enemy in Enemies)
        {
            await Apply<WeakPower>(context, enemy, Value("Weak"));
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(5);
        DynamicVars["Weak"].UpgradeValueBy(1);
    }
}

public sealed class Seize() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        foreach (var enemy in Enemies)
        {
            await Apply<SeizePower>(context, enemy, 1);
        }
        await Unseal(context, async () =>
        {
            foreach (var enemy in Enemies)
            {
                await Decay(context, enemy, Value("Decay"));
            }
        }, all: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(2);
    }
}

public sealed class FaceYourFear() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await PlayNightmares(context, 1);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}

public sealed class BugInTheWeb() : FadeCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Amount", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<BugInTheWebPower>(context, Owner.Creature, Value("Amount"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Amount"].UpgradeValueBy(3);
    }
}

public sealed class DeeperShadow() : FadeCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Amount", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<DeeperShadowPower>(context, Owner.Creature, Value("Amount"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Amount"].UpgradeValueBy(2);
    }
}

public sealed class FrayedNerves() : FadeCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Amount", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Apply<FrayedNervesPower>(context, Owner.Creature, Value("Amount"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Amount"].UpgradeValueBy(1);
    }
}

public sealed class PackHunt() : FadeCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Bonus", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, damage: Value("Damage") + Flags.Unsealed * Value("Bonus"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class ShadowEco() : FadeCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(12, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (Owner.Creature.HasPower<FadeEcoPower>()) await Trail(context, play.Target);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
    }
}

public sealed class HushMoney() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(7, ValueProp.Move), new IntVar("Creds", 500)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Unseal(context, async () =>
        {
            if (Flags.HushMoneyUsed) return;
            Flags.HushMoneyUsed = true;
            await Credit(context, Value("Creds"));
        });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
        DynamicVars["Creds"].UpgradeValueBy(250);
    }
}

public sealed class RevealTheDark() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => IsUpgraded ? [] : [CardKeyword.Exhaust];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(9, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await FadeCombat.Recon(Owner, context, manual: true);
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
        DynamicVars["Block"].UpgradeValueBy(3);
    }
}

public sealed class WakingTerror() : PlayableNightmare(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(13, ValueProp.Move), new IntVar("Decay", 5), new IntVar("Bonus", 3)];

    protected override async Task BaseEffect(PlayerChoiceContext context, CardPlay? play, Creature? target)
    {
        await Attack(context, play, enemy: target);
        if (target != null && FadeCombat.Marked(Owner, target)) await Decay(context, target, Value("Decay"));
    }

    protected override async Task UnsealBonus(PlayerChoiceContext context, Creature? target)
    {
        await Draw(context, 1);
        await Decay(context, target, Value("Bonus"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(4);
        DynamicVars["Decay"].UpgradeValueBy(2);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class SuffocatingDread() : FadeCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var enemy = play.Target!;
        if (IsUpgraded) await Decay(context, enemy, 3);
        var decay = enemy.GetPowerInstances<NightmareDecayPower>().FirstOrDefault(p => p.Applier == Owner.Creature);
        if (decay != null) await Decay(context, enemy, decay.Amount);
    }
}
