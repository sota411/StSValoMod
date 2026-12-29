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

public sealed class DressAndWeaponFirstClass() : ChamberCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<OneInTheChamber>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Armory.Add(Owner, ModelDb.Card<OneInTheChamber>(), IsUpgraded);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class ThreeHeroesBlueprints() : ChamberCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<DemonFormRifle>(), HoverTipFactory.FromCard<NoxiousFumesDartGun>(), HoverTipFactory.FromCard<DefragCoreBlaster>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Armory.Choose(context, Owner,
            [ModelDb.Card<DemonFormRifle>(), ModelDb.Card<NoxiousFumesDartGun>(), ModelDb.Card<DefragCoreBlaster>()],
            IsUpgraded, IsUpgraded);
    }
}

public sealed class FabronArmory() : ChamberCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<FabronArmoryPower>(context, 1);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SiteLock() : ChamberCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Counter", 6)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<TrademarkPower>(), HoverTipFactory.FromPower<InterceptPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var site = await Gain<SiteLockPower>(context, Value("Counter"));
        if (site != null) site.Installations++;
    }

    protected override void OnUpgrade() => DynamicVars["Counter"].UpgradeValueBy(3);
}

public sealed class LetsPlay() : ChamberCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await ChamberCombat.FireWeapons(Owner, context);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class WeaponRequest() : ChamberCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Creds", 1000)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!ValoPlayerData.GetCreds(Owner).TrySpendAmount(1000))
        {
            await Credit(context, Value("Creds"));
            return;
        }
        ValoPlayerData.PersistCreds(Owner);
        await ValoCombatDirector.SyncHudPowersAsync(Owner, context);
        await Armory.Choose(context, Owner, Armory.Standard(4, 4), true, true);
    }

    protected override void OnUpgrade() => DynamicVars["Creds"].UpgradeValueBy(500);
}

public sealed class TheyAreSoDead() : ChamberCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<UltChargePower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(24, ValueProp.Move | ValueProp.Unblockable)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        bool vulnerable = play.Target.HasPower<VulnerablePower>();
        await Pierce(context, play);
        if (!vulnerable) return;
        await ValoCombatDirector.AddUltDirectAsync(Owner, 2, context);
        await Credit(context, 1000);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(8);
}
