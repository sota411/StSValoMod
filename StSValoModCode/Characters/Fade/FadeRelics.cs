using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Fade;

[Pool(typeof(FadeRelicPool))]
public abstract class FadeRelic : CustomRelicModel
{
    public override string PackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();
    protected override string PackedIconOutlinePath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();
    protected override string BigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();
}

public sealed class NightmaresEye : FadeRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<MarkOfKarabasan>();
    protected override IEnumerable<IHoverTip> ExtraHoverTips => FadeCard.Rules.Append(HoverTipFactory.FromPower<TrailPower>());
}

public sealed class MarkOfKarabasan : FadeRelic, IValoOperatorUnlockRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => FadeCard.Rules.Append(HoverTipFactory.FromPower<TrailPower>());
}

public sealed class ProwlersCollar : FadeRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
}

public sealed class BlackmailDossier : FadeRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<TrailPower>()];
}

public sealed class RangeCellKey : FadeRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
}

public sealed class AbyssalNightmare : FadeRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
}
