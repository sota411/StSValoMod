using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using StSValoMod.StSValoModCode.Core.Economy;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Core.Economy;

[Pool(typeof(ValoTokenCardPool))]
public abstract class ValoBuyOptionCard(int cost = 0)
    : CustomCardModel(cost, CardType.Skill, CardRarity.Token, TargetType.Self, showInCardLibrary: false)
{
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    protected override string PortraitPngPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;
}
