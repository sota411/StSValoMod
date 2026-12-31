using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;

namespace StSValoMod.StSValoModCode.Characters.Fade;

internal static class NightmarePenaltyFx
{
    // Keep the nightmare in hand so the normal retain and discard rules still apply.
    internal static async Task Show(NightmareCard card)
    {
        if (TestMode.IsOn || !LocalContext.IsMine(card) || NGame.Instance is not { } game ||
            card.Pile?.Type != PileType.Hand || NCard.FindOnTable(card) is not { } source) return;

        var speed = SaveManager.Instance.PrefsSave.FastMode;
        if (speed == FastModeType.Instant) return;
        float travel = speed == FastModeType.Fast ? 0.12f : 0.22f;
        if (NCard.Create(card) is not { } preview) return;
        game.AddChildSafely(preview);
        preview.UpdateVisuals(PileType.Play, CardPreviewMode.Normal);
        preview.GlobalPosition = source.GlobalPosition;
        var origin = source.GetGlobalTransform();
        preview.Scale = origin.Scale;
        preview.Rotation = origin.Rotation;
        preview.MouseFilter = Control.MouseFilterEnum.Ignore;

        var tween = preview.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(preview, "global_position", game.GetViewportRect().Size * 0.5f, travel);
        tween.TweenProperty(preview, "scale", Vector2.One, travel);
        tween.TweenProperty(preview, "rotation", 0f, travel);
        tween.Chain().TweenProperty(preview, "modulate", new Color(1f, 0.48f, 0.48f), 0.06);
        tween.Chain().TweenProperty(preview, "modulate", Colors.Transparent, travel * 0.7f).SetDelay(travel * 0.5f);
        tween.Chain().TweenCallback(Callable.From(preview.QueueFreeSafely));
        await Cmd.Wait(travel + 0.06f);
    }
}
