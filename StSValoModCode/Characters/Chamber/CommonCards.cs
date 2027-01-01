using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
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

public sealed class WeaponDrop() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move), new IntVar("Tier", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        int tier = Value("Tier");
        await Armory.Add(Owner, Armory.RandomWeapon(Owner, tier, tier));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
    }
}

public sealed class HalfBuy() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<NeoFrontierSheriff>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Armory.Add(Owner, ModelDb.Card<NeoFrontierSheriff>(), IsUpgraded);
        await ChamberCombat.SelectToKeep(context, Owner, this);
    }
}

public sealed class WeaponKeep() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move), new IntVar("Keep", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await ChamberCombat.SelectToKeep(context, Owner, this, Value("Keep"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["Keep"].UpgradeValueBy(1);
    }
}

public sealed class OffAngle() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move), new IntVar("Counter", 4)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Gain<InterceptPower>(context, Value("Counter"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Counter"].UpgradeValueBy(2);
    }
}

public sealed class OneTap() : ChamberCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4, ValueProp.Move), new IntVar("Rounds", 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        await Armory.Add(Owner, ModelDb.Card<HeadhunterRound>(), count: Value("Rounds"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
    }
}

public sealed class FirstBlood() : ChamberCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<TrademarkPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        if (play.Target.IsAlive && Owner.Creature.HasPower<TrademarkPower>())
            await PowerCmd.Apply<VulnerablePower>(context, play.Target, 2, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
    }
}

public sealed class RadianiteUpgrade() : ChamberCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Draw", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CardPileCmd.Draw(context, Value("Draw"), Owner);
        var card = await ChamberCombat.SelectToKeep(context, Owner, this, filter: c => c is BespokeWeapon);
        if (card?.IsUpgradable == true) CardCmd.Upgrade(card);
    }

    protected override void OnUpgrade() => DynamicVars["Draw"].UpgradeValueBy(1);
}

public sealed class AntiRush() : ChamberCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(5, ValueProp.Move), new IntVar("Counter", 3)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];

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

public sealed class OnePickRetreat() : ChamberCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(7, ValueProp.Move), new BlockVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        if (Flags.Retained || Flags.PlayedRendezvous) await Block(play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}

public sealed class NightMarket() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Armory.Choose(context, Owner, Armory.Standard(1, 3), IsUpgraded, false);
    }
}

public sealed class HeadhunterAim() : ChamberCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new IntVar("Bonus", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int rounds = CombatManager.Instance.History.CardPlaysStarted.Count(e =>
            e.Actor == Owner.Creature && e.CardPlay.Card is HeadhunterRound && e.HappenedThisTurn(CombatState!));
        await Attack(context, play, damage: DynamicVars.Damage.BaseValue + Math.Min(3, rounds) * Value("Bonus"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(1);
    }
}

public sealed class UltOrbPickupChamber() : ChamberCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<UltChargePower>(), HoverTipFactory.FromCard<HeadhunterRound>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await ValoCombatDirector.AddUltDirectAsync(Owner, 2, context);
        await Armory.Add(Owner, ModelDb.Card<HeadhunterRound>());
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
