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

public sealed class EverettLindeFlash() : ChamberCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(24, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await ChamberCombat.FireWeapons(Owner, context);
    }

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(8);
}

public sealed class FabronsMasterpiece() : ChamberCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<FabronsMasterpiecePower>(context, 1);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KillshotStance() : ChamberCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(24, ValueProp.Move), new EnergyVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!await Attack(context, play)) return;
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
        await CardPileCmd.Draw(context, 2, Owner);
    }

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(6);
}

public sealed class FlawlessSetup() : ChamberCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate, CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<TrademarkPower>(), HoverTipFactory.FromPower<DefenseCountPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<TrademarkPower>(context, 2);
        await ChamberCombat.Defend(Owner, context, trap: false);
        await ChamberCombat.Defend(Owner, context, trap: false);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class BlackCard() : ChamberCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Credit(context, 500);
        await Gain<BlackCardPower>(context, 500);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class GoldenBullet() : ChamberCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(18m),
        new ExtraDamageVar(4m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) =>
            card.CombatState == null ? 0 : CombatManager.Instance.History.CardPlaysStarted.Count(e =>
                e.Actor == card.Owner.Creature && e.CardPlay.Card is HeadhunterRound))
    ];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, play)
            .Targeting(play.Target).WithHitFx("vfx/vfx_attack_slash").Execute(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["CalculationBase"].UpgradeValueBy(4);
        DynamicVars["ExtraDamage"].UpgradeValueBy(1);
    }
}

public sealed class AbsolutePerimeter() : ChamberCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>(), HoverTipFactory.FromPower<DefenseCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Shield", 6), new IntVar("Counter", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var power = await Gain<AbsolutePerimeterPower>(context, Value("Shield"));
        if (power != null) power.Counter += Value("Counter");
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Shield"].UpgradeValueBy(2);
        DynamicVars["Counter"].UpgradeValueBy(1);
    }
}

public sealed class OpenTheVault() : ChamberCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        for (int i = 0; i < 3; i++)
            await Armory.Keep(Owner, Armory.RandomWeapon(Owner, 1, 4), context);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class OneManArmy() : ChamberCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>(), HoverTipFactory.FromPower<InterceptPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<OneManArmyPower>(context, 1);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class Flawless() : ChamberCard(1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(23, ValueProp.Move), new BlockVar(14, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>().Any(e =>
                e.Receiver == Owner.Creature && e.Result.UnblockedDamage > 0)) return;
        await Attack(context, play);
        await Block(play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(8);
        DynamicVars["Block"].UpgradeValueBy(5);
    }
}

public sealed class LastManStanding() : ChamberCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(18, ValueProp.Move), new IntVar("Hit", 10)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!CombatState!.HittableEnemies.Any(e => e.Monster!.IntendsToAttack)) return;
        await Block(play);
        Flags.EndTurnDamage += Value("Hit");
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(7);
        DynamicVars["Hit"].UpgradeValueBy(5);
    }
}

public sealed class OmegaDeal() : ChamberCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Creds", 1000)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CreatureCmd.Damage(context, Owner.Creature, 5, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, play);
        if (Owner.Creature.IsDead) return;
        await Credit(context, Value("Creds"));
        await CardPileCmd.Draw(context, 2, Owner);
    }

    protected override void OnUpgrade() => DynamicVars["Creds"].UpgradeValueBy(500);
}

public sealed class HighRoller() : ChamberCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override bool IsPlayable => Owner != null && BlackCardPower.CanPay(Owner, 500);
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int stacks = ValoPlayerData.GetCreds(Owner).Creds / 500;
        if (stacks > 0) await Attack(context, play, damage: DynamicVars.Damage.BaseValue * stacks);
        await BlackCardPower.Pay(Owner, 500, context);
    }

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(2);
}

public sealed class PrecisionEngineering() : ChamberCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<PrecisionEngineeringPower>(context, 1);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class PostPlantLockdown() : ChamberCard(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<TrademarkPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Turns", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await PowerCmd.Apply<WeakPower>(context, CombatState!.HittableEnemies, Value("Turns"), Owner.Creature, this);
        await PowerCmd.Apply<VulnerablePower>(context, CombatState.HittableEnemies, Value("Turns"), Owner.Creature, this);
        await Gain<TrademarkPower>(context, 2);
    }

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(1);
}

public sealed class Showtime() : ChamberCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Ult", 4), new IntVar("Cards", 3), new EnergyVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (ValoPlayerData.GetUlt(Owner).PendingUlt || Hand.Any(c => c is TourDeForce))
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
            await CardPileCmd.Draw(context, Value("Cards"), Owner);
        }
        else await ValoCombatDirector.AddUltDirectAsync(Owner, Value("Ult"), context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Ult"].UpgradeValueBy(1);
        DynamicVars["Cards"].UpgradeValueBy(1);
    }
}

public sealed class BespokeCustom() : ChamberCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Bonus", 5)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        foreach (var weapon in Hand.OfType<BespokeWeapon>())
        {
            if (weapon.IsUpgradable) CardCmd.Upgrade(weapon);
            if (weapon.DynamicVars.ContainsKey("Damage")) weapon.DynamicVars.Damage.BaseValue += Value("Bonus");
        }
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => DynamicVars["Bonus"].UpgradeValueBy(3);
}

public sealed class GracefulExit() : ChamberCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(16, ValueProp.Move), new IntVar("Hit", 12)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Gain<GracefulExitPower>(context, Value("Hit"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(4);
        DynamicVars["Hit"].UpgradeValueBy(4);
    }
}

public sealed class ArmsDealer() : ChamberCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<ArmsDealerPower>(context, 1);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
