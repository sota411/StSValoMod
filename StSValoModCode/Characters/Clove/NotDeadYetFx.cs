using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Ultimate;

namespace StSValoMod.StSValoModCode.Characters.Clove;

internal static class NotDeadYetFx
{
    internal static void PlayEnter(Creature owner)
    {
        if (TestMode.IsOn) return;
        SfxCmd.Play("event:/sfx/buff", 1f);
        NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short);
        AgentMotion.Ultimate(owner);
        VfxCmd.PlayOnCreatureCenter(owner, "vfx/vfx_line_burst");

        if (NCombatRoom.Instance != null)
        {
            var finale = NGrandFinaleVfx.Create(owner);
            if (finale != null)
                NCombatRoom.Instance.CombatVfxContainer.AddChildSafely(finale);
        }

        if (NGame.Instance is not { } game) return;
        var overlay = NAdditiveOverlayVfx.Create(VfxColor.Cyan);
        if (overlay != null)
            game.AddChildSafely(overlay);
        AgentCutIn.Play(game, chamber: false, fade: false, clove: true);
    }

    internal static void PlaySurvive(Creature owner)
    {
        if (TestMode.IsOn) return;
        SfxCmd.Play("event:/sfx/heal", 1f);
        VfxCmd.PlayOnCreatureCenter(owner, "vfx/vfx_cross_heal");
        var overlay = NAdditiveOverlayVfx.Create(VfxColor.Cyan);
        if (overlay != null)
            NGame.Instance?.AddChildSafely(overlay);
    }
}
