using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Events;

[Pool(typeof(EventRelicPool))]
public sealed class AlarmPrototype : CustomRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => "alarm_prototype.png".RelicImagePath();
    protected override string PackedIconOutlinePath => "alarm_prototype_outline.png".RelicImagePath();
    protected override string BigIconPath => "alarm_prototype.png".BigRelicImagePath();

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || player.PlayerCombatState?.TurnNumber != 1) return;
        Flash();
        await CreatureCmd.GainBlock(player.Creature, 2, ValueProp.Unpowered, null);
    }
}
