using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class DryPeek() : ChamberCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        if (play.Target is { IsAlive: true } enemy && enemy.Monster!.IntendsToAttack)
            await PowerCmd.Apply<VulnerablePower>(context, enemy, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(3);
}

public sealed class ShoulderPeek() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await CardPileCmd.Draw(context, 1, Owner);
    }

    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(3);
}

public sealed class EcoAdjustment() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move), new IntVar("Creds", 250)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Credit(context, Value("Creds"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
        DynamicVars["Creds"].UpgradeValueBy(250);
    }
}

public sealed class CoverFire() : ChamberCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new IntVar("Counter", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int intercept = Owner.Creature.GetPowerAmount<InterceptPower>();
        await Attack(context, play, damage: DynamicVars.Damage.BaseValue + Math.Min(intercept, IsUpgraded ? 14 : 10));
        if (intercept == 0) await Gain<InterceptPower>(context, Value("Counter"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Counter"].UpgradeValueBy(1);
    }
}

public sealed class ReloadMagazine() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Rounds", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Armory.Deal(Owner, ModelDb.Card<HeadhunterRound>(), context, count: Value("Rounds"));
    }

    protected override void OnUpgrade() => DynamicVars["Rounds"].UpgradeValueBy(1);
}

public sealed class SaveRound() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await ChamberCombat.SelectToKeep(context, Owner, this, filter: c => c is BespokeWeapon && !c.ShouldRetainThisTurn);
    }

    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(3);
}

public sealed class OneWaySetup() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.AllEnemies)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<DefenseCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await PowerCmd.Apply<WeakPower>(context, CombatState!.HittableEnemies, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(3);
}

public sealed class SurgicalShot() : ChamberCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (await Attack(context, play))
            await Armory.Deal(Owner, ModelDb.Card<HeadhunterRound>(), context);
    }

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(3);
}
