using StSValoMod.StSValoModCode.Characters.Fade;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using StSValoMod.StSValoModCode.Characters.Jett;
using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Clove;

namespace StSValoMod.StSValoModCode.Core.Ultimate;

internal static class ValoUltimateFx
{
    public static void PlayReady(Player player)
    {
        SfxCmd.Play("event:/sfx/buff", 1f);
        NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
        AgentMotion.Ultimate(player.Creature);
        VfxCmd.PlayOnCreatureCenter(player.Creature, "vfx/vfx_line_burst");

        if (NCombatRoom.Instance != null)
        {
            var finale = NGrandFinaleVfx.Create(player.Creature);
            if (finale != null)
                NCombatRoom.Instance.CombatVfxContainer.AddChildSafely(finale);
        }

        var overlayColor = player.Character is CloveCharacter ? VfxColor.Cyan
            : player.Character is FadeCharacter ? VfxColor.Purple
            : player.Character is ChamberCharacter ? VfxColor.Gold
            : VfxColor.Cyan;
        var overlay = NAdditiveOverlayVfx.Create(overlayColor);
        if (overlay != null)
            NGame.Instance?.AddChildSafely(overlay);

        if (NGame.Instance is not { } game) return;
        if (player.Character is CloveCharacter) AgentCutIn.Play(game, chamber: false, fade: false, clove: true);
        else if (player.Character is FadeCharacter) AgentCutIn.Play(game, chamber: false, fade: true);
        else if (player.Character is ChamberCharacter)
            AgentCutIn.Play(game, chamber: true);
        else if (player.Character is JettCharacter)
        {
            AgentCutIn.Play(game, chamber: false);
            SfxCmd.Play("event:/sfx/characters/silent/silent_dagger_spray", 0.7f);
        }
    }

    public static void PlayCardArrived()
    {
        SfxCmd.Play("event:/sfx/ui/enchant_shimmer", 0.9f);
    }
}
