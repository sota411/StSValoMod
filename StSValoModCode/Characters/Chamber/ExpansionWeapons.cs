using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Ultimate;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

// === COST 1 (+13 -> 15 total) ===

public sealed class GlitchpopClassic() : BespokeWeapon(1)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        await CardPileCmd.Draw(context, 1, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class AraxysShorty() : BespokeWeapon(1)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Vulnerable", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        if (play.Target.IsAlive)
            await PowerCmd.Apply<VulnerablePower>(context, play.Target, Value("Vulnerable"), Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}

public sealed class OniFrenzy() : BespokeWeapon(1, TargetType.RandomEnemy)
{
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(3, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 3);
        await Armory.Deal(Owner, ModelDb.Card<HeadhunterRound>(), context);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

public sealed class SovereignGhost() : BespokeWeapon(1, TargetType.AllEnemies, CardType.Skill)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await PowerCmd.Apply<WeakPower>(context, CombatState!.HittableEnemies, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class IonSpectre() : BespokeWeapon(1)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(5, ValueProp.Move), new IntVar("Shield", 5)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play, 2);
    }

    internal override async Task InHand(PlayerChoiceContext context)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Value("Shield"), ValueProp.Unpowered, null);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Shield"].UpgradeValueBy(2);
    }
}

public sealed class KuronamiMarshal() : BespokeWeapon(1)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        if (play.Target.Block > 0)
            await CreatureCmd.LoseBlock(context, play.Target, play.Target.Block, Owner.Creature);
        await Attack(context, play);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

public sealed class OverdriveBucky() : BespokeWeapon(1, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move), new IntVar("Counter", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Gain<InterceptPower>(context, Value("Counter"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Counter"].UpgradeValueBy(2);
    }
}

public sealed class SpectrumClassic() : BespokeWeapon(1, TargetType.Self)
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
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["Creds"].UpgradeValueBy(250);
    }
}

public sealed class GaiasVengeanceGhost() : BespokeWeapon(1, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await CardPileCmd.Draw(context, 1, Owner);
        if (Hand.Any(c => c != this))
            await ChamberCombat.SelectToKeep(context, Owner, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class SentinelsOfLightSheriff() : BespokeWeapon(1)
{
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<DefenseCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        await ChamberCombat.Defend(Owner, context, trap: false);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class RuinationGhost() : BespokeWeapon(1, TargetType.AnyEnemy, CardType.Skill)
{
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<TrademarkPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Weak", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Gain<TrademarkPower>(context, 1);
        if (play.Target.IsAlive)
            await PowerCmd.Apply<WeakPower>(context, play.Target, Value("Weak"), Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Weak"].UpgradeValueBy(1);
}

public sealed class PreludeToChaosStinger() : BespokeWeapon(1, TargetType.RandomEnemy)
{
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<UltChargePower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 3);
        await ValoCombatDirector.AddUltDirectAsync(Owner, 1, context);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

public sealed class CryostasisClassic() : BespokeWeapon(1)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        if (await Attack(context, play))
            await PlayerCmd.GainEnergy(1, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

// === COST 2 (+4 -> 6 total) ===

public sealed class ReaverVandal() : BespokeWeapon(2)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(18, ValueProp.Move), new IntVar("Grow", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
    }

    internal override async Task InHand(PlayerChoiceContext context)
    {
        await CreatureCmd.Damage(context, Owner.Creature, 2m, ValueProp.Unblockable | ValueProp.Unpowered, this, null);
        DynamicVars.Damage.BaseValue += Value("Grow");
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["Grow"].UpgradeValueBy(2);
    }
}

public sealed class ChronoVoidJudge() : BespokeWeapon(2, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 2);
        await PowerCmd.Apply<WeakPower>(context, CombatState!.HittableEnemies, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class MystbloomPhantom() : BespokeWeapon(2, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(12, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await CardPileCmd.Draw(context, 2, Owner);
        if (Hand.Any(c => c != this))
            await ChamberCombat.SelectToKeep(context, Owner, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

public sealed class ForsakenVandal() : BespokeWeapon(2)
{
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>(), HoverTipFactory.FromPower<DefenseCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        await Armory.Deal(Owner, ModelDb.Card<HeadhunterRound>(), context, count: 2);
        await ChamberCombat.Defend(Owner, context, trap: false);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

// === COST 3 (+1 -> 3 total) ===

public sealed class SingularityAres() : BespokeWeapon(3, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new IntVar("Counter", 8)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 3);
        await Gain<InterceptPower>(context, Value("Counter"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Counter"].UpgradeValueBy(3);
    }
}

// === COST 4 (+1 -> 3 total) ===

public sealed class ElderflameOperator() : BespokeWeapon(4)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(26, ValueProp.Move), new IntVar("Splash", 12)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        if (CombatState != null)
        {
            await DamageCmd.Attack(Value("Splash")).FromCard(this, play)
                .TargetingAllOpponents(CombatState).WithHitFx("vfx/vfx_attack_slash").Execute(context);
        }
    }

    internal override async Task InHand(PlayerChoiceContext context)
    {
        await PowerCmd.Apply<VulnerablePower>(context, CombatState!.HittableEnemies, 1, Owner.Creature, this);
        await CreatureCmd.Damage(context, Owner.Creature, 3m, ValueProp.Unblockable | ValueProp.Unpowered, this, null);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(8);
        DynamicVars["Splash"].UpgradeValueBy(4);
    }
}
