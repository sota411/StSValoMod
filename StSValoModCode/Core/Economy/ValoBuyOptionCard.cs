using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Clove;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Core.Economy;

[Pool(typeof(ValoTokenCardPool))]
public abstract class ValoBuyOptionCard(int cost = 0)
    : CustomCardModel(cost, CardType.Skill, CardRarity.Token, TargetType.Self, showInCardLibrary: false)
{
    internal bool Unavailable { get; set; }

    protected override IEnumerable<IHoverTip> ExtraHoverTips => this switch
    {
        ChamberBuyGhost => [HoverTipFactory.FromCard<HeadhunterRound>(), HoverTipFactory.FromPower<WeakPower>()],
        ChamberBuyPhantom => [BespokeWeapon.RuleTip, HoverTipFactory.FromPower<Characters.Chamber.InterceptPower>()],
        ChamberBuyOperator => [BespokeWeapon.RuleTip],
        BuyEcoCard => [HoverTipFactory.FromCard<EcoHunter>()],
        BuyOperatorCard => [HoverTipFactory.FromPower<AirbornePower>(), HoverTipFactory.FromPower<ExtraTurnPower>()],
        CloveBuyShorty => [CloveCard.OverhealTip],
        CloveBuySpectre => [CloveCard.OverhealTip],
        CloveBuyJudge => [CloveCard.AfterlifeTip, CloveCard.OverhealTip],
        _ => base.ExtraHoverTips
    };

    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    protected override string PortraitPngPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;
}

[HarmonyPatch(typeof(NGridCardHolder), "UpdateCardModel")]
internal static class BuyOptionAvailability
{
    [HarmonyPostfix]
    private static void Refresh(NGridCardHolder __instance)
    {
        if (__instance.CardModel is not ValoBuyOptionCard option) return;
        __instance.SetClickable(!option.Unavailable);
        __instance.Modulate = option.Unavailable ? new Color(0.36f, 0.36f, 0.36f) : Colors.White;
    }
}
