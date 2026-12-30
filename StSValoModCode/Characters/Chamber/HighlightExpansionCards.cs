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

public sealed class AmericanChamber() : ChamberCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip, HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Bonus", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<AmericanChamberPower>(context, Value("Bonus"));
    }

    protected override void OnUpgrade() => DynamicVars["Bonus"].UpgradeValueBy(2);
}

public sealed class JapaneseChamber() : ChamberCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(20, ValueProp.Move), new IntVar("Bonus", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        bool attacking = play.Target!.Monster!.IntendsToAttack;
        await Attack(context, play, damage: DynamicVars.Damage.BaseValue * (attacking ? 2 : 1));
        if (attacking) await Gain<InterceptDamagePower>(context, Value("Bonus"));
        else await Gain<NoBlockPower>(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(5);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

public sealed class DualWieldMaestro() : ChamberCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>(), HoverTipFactory.FromCard<OriginOperator>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Armory.Keep(Owner, ModelDb.Card<OriginOperator>(), context);
        await Armory.Deal(Owner, ModelDb.Card<HeadhunterRound>(), context, count: 2);
        Flags.LoseBlockAtEnd = true;
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class TwinAnchors() : ChamberCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Shield", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<TwinAnchorsPower>(context, Value("Shield"));
    }

    protected override void OnUpgrade() => DynamicVars["Shield"].UpgradeValueBy(3);
}
