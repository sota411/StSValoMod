using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Ultimate;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class FinesseClassic() : BespokeWeapon(1, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 3);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class NeoFrontierSheriff() : BespokeWeapon(1)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(11, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play, damage: DynamicVars.Damage.BaseValue * (ChamberCombat.Marked(play.Target) ? 1.5m : 1m));
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

public sealed class MagepunkGuardian() : BespokeWeapon(2)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14, ValueProp.Move), new IntVar("Counter", 8)];
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        await Gain<InterceptPower>(context, Value("Counter"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
        DynamicVars["Counter"].UpgradeValueBy(3);
    }
}

public sealed class ReconPhantom() : BespokeWeapon(2, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Weak", 1), new IntVar("Shield", 5)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var enemy = Owner.RunState.Rng.CombatTargets.NextItem(CombatState!.HittableEnemies);
        if (enemy == null) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(2).FromCard(this, play).Targeting(enemy).Execute(context);
        if (enemy.IsAlive) await PowerCmd.Apply<WeakPower>(context, enemy, Value("Weak"), Owner.Creature, this);
    }

    internal override async Task InHand(PlayerChoiceContext context)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Value("Shield"), ValueProp.Unpowered, null);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Weak"].UpgradeValueBy(1);
        DynamicVars["Shield"].UpgradeValueBy(2);
    }
}

public sealed class RgxOutlaw() : BespokeWeapon(3)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play, 2);
    }

    internal override async Task InHand(PlayerChoiceContext context)
    {
        await Expose(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

public sealed class ProtocolBulldog() : BespokeWeapon(3, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(14, ValueProp.Move), new IntVar("Counter", 14)];
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>(), HoverTipFactory.FromPower<TrademarkPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Gain<InterceptPower>(context, Value("Counter"));
        await Gain<TrademarkPower>(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(4);
        DynamicVars["Counter"].UpgradeValueBy(5);
    }
}

public sealed class OriginOperator() : BespokeWeapon(4)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(42, ValueProp.Move | ValueProp.Unblockable)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Pierce(context, play);
    }

    internal override async Task InHand(PlayerChoiceContext context)
    {
        await Expose(context, 0);
        await PowerCmd.Apply<OriginOperatorPower>(context, CombatState!.HittableEnemies, 2, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(12);
}

public sealed class PrimeOdin() : BespokeWeapon(4, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 4);
    }

    internal override async Task InHand(PlayerChoiceContext context)
    {
        await Gain<WeakPower>(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class FallingStarSovereignGun() : BespokeWeapon(2)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14, ValueProp.Move), new IntVar("Forge", 10)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        await ForgeCmd.Forge(Value("Forge"), Owner, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Forge"].UpgradeValueBy(5);
    }
}

public sealed class OstyDoomRifle() : BespokeWeapon(3)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14, ValueProp.Move), new IntVar("Doom", 16), new IntVar("Summon", 6)];
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<DoomPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        if (play.Target.IsAlive) await PowerCmd.Apply<DoomPower>(context, play.Target, Value("Doom"), Owner.Creature, this);
        await OstyCmd.Summon(context, Owner, Value("Summon"), this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Doom"].UpgradeValueBy(6);
        DynamicVars["Summon"].UpgradeValueBy(3);
    }
}

public sealed class TailwindTwinGuns() : BespokeWeapon(2, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Air", 1)];
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<AirbornePower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 2);
        await AirbornePower.GrantAsync(context, Owner.Creature, Value("Air"), this);
        await ValoCombatDirector.AddKunaiToHandAsync(Owner, 2);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Air"].UpgradeValueBy(1);
    }
}

public sealed class DemonFormRifle() : BespokeWeapon(3)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(18, ValueProp.Move), new IntVar("Strength", 1)];
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<DemonFormPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        await Gain<DemonFormPower>(context, Value("Strength"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["Strength"].UpgradeValueBy(1);
    }
}

public sealed class NoxiousFumesDartGun() : BespokeWeapon(2, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move), new IntVar("Poison", 5), new IntVar("Fumes", 2)];
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<NoxiousFumesPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await PowerCmd.Apply<PoisonPower>(context, CombatState!.HittableEnemies, Value("Poison"), Owner.Creature, this);
        await Gain<NoxiousFumesPower>(context, Value("Fumes"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Poison"].UpgradeValueBy(2);
        DynamicVars["Fumes"].UpgradeValueBy(1);
    }
}

public sealed class DefragCoreBlaster() : BespokeWeapon(2)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(12, ValueProp.Move), new IntVar("Focus", 1)];
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<FocusPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        await OrbCmd.AddSlots(Owner, 1);
        await OrbCmd.Channel<LightningOrb>(context, Owner);
        await OrbCmd.Channel<FrostOrb>(context, Owner);
        await Gain<FocusPower>(context, Value("Focus"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Focus"].UpgradeValueBy(1);
    }
}

public sealed class OneInTheChamber() : BespokeWeapon(4)
{
    protected override IEnumerable<IHoverTip> WeaponHoverTips =>
        [HoverTipFactory.FromPower<UltChargePower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(54, ValueProp.Move | ValueProp.Unblockable), new IntVar("Splash", 15), new EnergyVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        bool eligible = ValoCombatDirector.IsEligibleEnemy(play.Target);
        var result = await Pierce(context, play);
        bool killed = eligible && ValoCombatDirector.WasKilledByCard(this, play.Target);
        if (!killed && result.UnblockedDamage < 25) return;
        await ValoCombatDirector.AddUltDirectAsync(Owner, 2, context);
        await PlayerCmd.GainEnergy(2, Owner);
        await DamageCmd.Attack(Value("Splash")).FromCard(this, play).TargetingAllOpponents(CombatState!).Execute(context);
    }

    internal override async Task InHand(PlayerChoiceContext context)
    {
        await PowerCmd.Apply<VulnerablePower>(context, CombatState!.HittableEnemies, 2, Owner.Creature, this);
        await Gain<VulnerablePower>(context, 2);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(16);
        DynamicVars["Splash"].UpgradeValueBy(5);
    }
}
