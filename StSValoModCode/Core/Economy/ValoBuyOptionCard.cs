using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Core.Economy;

[Pool(typeof(ValoTokenCardPool))]
public abstract class ValoBuyOptionCard(int cost = 0)
    : CustomCardModel(cost, CardType.Skill, CardRarity.Token, TargetType.Self, showInCardLibrary: false)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => this switch
    {
        ChamberBuyGhost => [HoverTipFactory.FromCard<HeadhunterRound>(), HoverTipFactory.FromPower<WeakPower>()],
        ChamberBuyPhantom => [BespokeWeapon.RuleTip, HoverTipFactory.FromPower<Characters.Chamber.InterceptPower>()],
        ChamberBuyOperator => [BespokeWeapon.RuleTip],
        BuyEcoCard => [HoverTipFactory.FromCard<EcoHunter>()],
        BuyOperatorCard => [HoverTipFactory.FromPower<AirbornePower>(), HoverTipFactory.FromPower<ExtraTurnPower>()],
        _ => base.ExtraHoverTips
    };

    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    protected override string PortraitPngPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;
}
