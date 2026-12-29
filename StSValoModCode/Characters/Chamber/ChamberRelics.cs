using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

[Pool(typeof(ChamberRelicPool))]
public abstract class ChamberRelic : CustomRelicModel
{
    public override string PackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();
    protected override string PackedIconOutlinePath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();
    protected override string BigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();
}

public sealed class BespokePocketWatch : ChamberRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<GoldenTourbillon>();
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip, HoverTipFactory.FromPower<TrademarkPower>(), HoverTipFactory.FromCard<HeadhunterRound>()];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || player.PlayerCombatState?.TurnNumber != 1) return;
        Flash();
        await PowerCmd.Apply<TrademarkPower>(context, player.Creature, 1, player.Creature, null);
        await Armory.Add(player, ModelDb.Card<HeadhunterRound>());
    }
}

public sealed class GoldenTourbillon : ChamberRelic, IValoOperatorUnlockRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip, HoverTipFactory.FromPower<TrademarkPower>(), HoverTipFactory.FromPower<InterceptPower>()];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || player.PlayerCombatState?.TurnNumber != 1) return;
        Flash();
        await PowerCmd.Apply<TrademarkPower>(context, player.Creature, 1, player.Creature, null);
        await PowerCmd.Apply<InterceptPower>(context, player.Creature, 6, player.Creature, null);
        await Armory.Add(player, Armory.RandomWeapon(player, 1, 2));
    }
}

public sealed class WeaponKeepCase : ChamberRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
}

public sealed class TrademarkSensor : ChamberRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
}

public sealed class KingdomVipPass : ChamberRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
}

public sealed class RadianiteCore : ChamberRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (Owner != player) return;
        Flash();
        await PlayerCmd.GainEnergy(1, player);
    }
}
