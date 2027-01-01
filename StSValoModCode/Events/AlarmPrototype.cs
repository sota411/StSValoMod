using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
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

    [SavedProperty] public int Wins { get; private set; }
    public override bool ShowCounter => Wins < 3;
    public override int DisplayAmount => 3 - Wins;

    public override Task AfterCombatVictory(CombatRoom room)
    {
        if (Wins < 3 && !ValoRange.IsPractice(room))
        {
            Wins++;
            InvokeDisplayAmountChanged();
            if (Wins == 3) Flash();
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || player.PlayerCombatState?.TurnNumber != 1) return;
        Flash();
        await CreatureCmd.GainBlock(player.Creature, Wins < 3 ? 2 : 8, ValueProp.Unpowered, null);
    }
}
