using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;

namespace StSValoMod.StSValoModCode.Characters.Clove;

internal static class AfterlifeFx
{
    internal static async Task PlayAsync(CardModel card, Creature owner)
    {
        if (TestMode.IsOn) return;
        var speed = SaveManager.Instance.PrefsSave.FastMode;
        if (speed == FastModeType.Instant) return;

        VfxCmd.PlayOnCreatureCenter(owner, "vfx/vfx_line_burst");
        if (NGame.Instance is not { } game) return;
        var overlay = NAdditiveOverlayVfx.Create(VfxColor.Purple);
        if (overlay != null)
        {
            overlay.Modulate = new Color(CloveCharacter.SmokeColor, 0.3f);
            game.AddChildSafely(overlay);
        }

        if (NCard.Create(card) is { } preview)
        {
            game.AddChildSafely(preview);
            preview.UpdateVisuals(MegaCrit.Sts2.Core.Entities.Cards.PileType.Exhaust, MegaCrit.Sts2.Core.Entities.Cards.CardPreviewMode.Normal);
            preview.GlobalPosition = game.GetViewportRect().Size * new Vector2(0.16f, 0.72f);
            preview.Scale = Vector2.One * 0.42f;
            preview.MouseFilter = Control.MouseFilterEnum.Ignore;
            float dur = speed == FastModeType.Fast ? 0.14f : 0.24f;
            var tween = preview.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(preview, "global_position", game.GetViewportRect().Size * new Vector2(0.24f, 0.56f), dur);
            tween.TweenProperty(preview, "scale", Vector2.One * 0.62f, dur);
            tween.TweenProperty(preview, "modulate", new Color(0.84f, 0.68f, 1f, 0.92f), dur * 0.5f);
            tween.Chain().TweenProperty(preview, "modulate", Colors.Transparent, dur * 0.7f);
            tween.Chain().TweenCallback(Callable.From(preview.QueueFreeSafely));
            await Cmd.Wait(dur * 0.55f);
        }
    }
}
