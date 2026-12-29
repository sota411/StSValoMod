using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Core.Ultimate;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Core.Economy;

[Pool(typeof(ValoTokenCardPool))]
public abstract class ValoBuyOptionCard(int cost = 0)
    : CustomCardModel(cost, CardType.Skill, CardRarity.Token, TargetType.Self, showInCardLibrary: false)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => this switch
    {
        BuyOperatorCard => [HoverTipFactory.FromPower<PlatingPower>(), HoverTipFactory.FromCard<OperatorShot>()],
        BuyVandalCard => [HoverTipFactory.FromPower<PlatingPower>(), HoverTipFactory.FromPower<UltChargePower>()],
        BuySheriffCard or BuySpectreCard or BuyPhantomCard or BuyKeepRepairCard => [HoverTipFactory.FromPower<PlatingPower>()],
        _ => base.ExtraHoverTips
    };

    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    protected override string PortraitPngPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;
}
