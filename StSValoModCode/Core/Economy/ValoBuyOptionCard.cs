using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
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
        BuyEcoCard => [HoverTipFactory.FromCard<EcoHunter>()],
        BuyOperatorCard => [HoverTipFactory.FromCard<OperatorShot>(), HoverTipFactory.FromPower<UltChargePower>()],
        _ => base.ExtraHoverTips
    };

    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    protected override string PortraitPngPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;
}
