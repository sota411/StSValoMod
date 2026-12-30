using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class AmericanChamber() : ChamberCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int count = ResolveEnergyXValue() + (IsUpgraded ? 1 : 0);
        foreach (var card in Hand.ToArray())
        {
            if (card is Rendezvous or HalfBuy or WeaponKeep or RadianiteUpgrade or ShoulderPeek or SaveRound
                or SiteAnchor or RendezvousRecall or FabronArmory or TwinAnchors) continue;
            if (card.Pile?.Type == PileType.Hand) await CardCmd.Exhaust(context, card);
        }
        for (int i = 0; i < count; i++)
            await Armory.Deal(Owner, Armory.RandomWeapon(Owner, 1, 4), context, retain: count >= 5);
    }

    protected override void OnUpgrade() { }
}

public sealed class JapaneseChamber() : ChamberCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        ChamberCombat.FireWeapons(Owner, context, PileType.Exhaust);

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
