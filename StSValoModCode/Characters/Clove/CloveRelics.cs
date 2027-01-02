using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Clove;

[Pool(typeof(CloveRelicPool))]
public abstract class CloveRelic : CustomRelicModel
{
    public override string PackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();
    protected override string PackedIconOutlinePath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();
    protected override string BigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();
}

public sealed class ButterflyRings : CloveRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<Chrysalis>();
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [CloveCard.OverhealTip, CloveCard.CloveUltTip];
}

public sealed class Chrysalis : CloveRelic, IValoOperatorUnlockRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [CloveCard.OverhealTip, CloveCard.NotDeadYetTip, HoverTipFactory.FromPower<IntangiblePower>(), CloveCard.CloveUltTip];
}

public sealed class EdinburghGrimoire : CloveRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [CloveCard.AfterlifeTip, CloveCard.OverhealTip];
}

public sealed class HourglassShard : CloveRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [CloveCard.OverhealTip];
}

public sealed class DeathIsOnlyTheBeginning : CloveRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [CloveCard.NotDeadYetTip, CloveCard.OverhealTip];
}

public sealed class ImmortalEssenceCore : CloveRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [CloveCard.OverhealTip];
}
