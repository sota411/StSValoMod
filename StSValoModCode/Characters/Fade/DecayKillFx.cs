using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;

namespace StSValoMod.StSValoModCode.Characters.Fade;

internal static class DecayKillFx
{
    private const string ShaderPath = "res://StSValoMod/shaders/decay_kill.gdshader";
    private const float Duration = 1.45f;

    private static readonly Lazy<ImageTexture> WhitePixel = new(() =>
    {
        var img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        img.SetPixel(0, 0, Colors.White);
        return ImageTexture.CreateFromImage(img);
    });

    internal static async Task PlayAsync(Creature target)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room) return;
        var creatureNode = room.GetCreatureNode(target);
        if (creatureNode == null || !GodotObject.IsInstanceValid(creatureNode)) return;

        bool shouldDie = target.IsMonster
            && Hook.ShouldDie(target.Player?.RunState ?? target.CombatState!.RunState, target.CombatState, target, out _)
            && target.Monster!.ShouldDisappearFromDoom;

        var host = room.CombatVfxContainer;
        var hitboxPos = creatureNode.Hitbox.GlobalPosition;
        var hitboxSize = creatureNode.Hitbox.Size;
        var sceneScale = room.SceneContainer.Scale;
        Vector2 footCenter = hitboxPos + new Vector2(hitboxSize.X * 0.5f, hitboxSize.Y) * sceneScale;

        Task stateFadeTask = Task.CompletedTask;
        Node2D? sinkBody = null;
        if (shouldDie)
        {
            target.Monster?.OnDieToDoom();
            creatureNode.DisableInteractionForDeath();

            if (creatureNode.SpineAnimation.IsValid)
            {
                creatureNode.SetAnimationTrigger("Hit");
                using MegaTrackEntry? entry = creatureNode.SpineAnimation.GetCurrentTrack();
                if (entry?.GetAnimationName() == "hurt")
                {
                    entry.SetTrackTime(target.Monster?.HurtAnimationTrackOffsetForDoom ?? 0.1f);
                    entry.SetTimeScale(0f);
                }
            }

            sinkBody = creatureNode.Visuals.GetCurrentBody();
            // Keep the HP bar visible during the opening beat.
            stateFadeTask = FadeStateDisplayDelayedAsync(creatureNode, 0.32f);
            room.RemoveCreatureNode(creatureNode);
        }

        var vfxTask = SpawnEffectAsync(host, footCenter, hitboxSize * sceneScale, sinkBody, shouldDie);
        if (shouldDie)
            creatureNode.DeathAnimationTask = Task.WhenAll(stateFadeTask, vfxTask);

        // Layered curse-execution SFX (all verified in sts2.dll).
        SfxCmd.Play("event:/sfx/characters/necrobinder/necrobinder_doom_kill", 0.95f);
        SfxCmd.Play("event:/sfx/enemy/enemy_attacks/spectral_knight/spectral_knight_hex", 0.9f);
        SfxCmd.Play("event:/sfx/enemy/enemy_attacks/spectral_knight/spectral_knight_soul_slash", 0.8f);
        NGame.Instance?.ScreenShake(shouldDie ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short);

        if (shouldDie)
        {
            // Wait until the enemy is fully dragged into the abyss (~1.04s) before killing it.
            int aliveCount = target.CombatState!.GetTeammatesOf(target).Count(c => c.IsAlive);
            if (aliveCount > 1) await Cmd.Wait(1.06f);
            else await vfxTask;
        }
        else
        {
            await Cmd.Wait(0.62f);
        }
    }

    private static async Task FadeStateDisplayDelayedAsync(NCreature creatureNode, float delay)
    {
        await Cmd.Wait(delay);
        if (!GodotObject.IsInstanceValid(creatureNode)) return;
        var outTween = creatureNode.AnimateOutStateDisplay();
        if (outTween != null)
        {
            outTween.TweenCallback(Callable.From(creatureNode.QueueFreeSafely));
            await WaitTweenAsync(outTween, creatureNode);
        }
        else
        {
            creatureNode.QueueFreeSafely();
        }
    }

    // Exposed so isolated visual probes can render the exact live animation with any stand-in body node.
    internal static async Task SpawnEffectAsync(Node host, Vector2 footCenter, Vector2 size, Node2D? sinkBody, bool shouldDie)
    {
        var shader = ResourceLoader.Load<Shader>(ShaderPath);
        if (shader == null)
        {
            GD.PushError($"Could not load decay kill shader: {ShaderPath}");
            return;
        }

        float fxW = Math.Max(280f, size.X * 2.2f);
        float fxH = Math.Max(340f, size.Y * 1.95f);
        float floorY = fxH * 0.72f;

        var root = new Node2D { Name = "DecayKillFxRoot" };
        host.AddChildSafely(root);

        // Subtle room-edge nightmare darkening pulse (echoing Nightfall closing in).
        CanvasLayer? dimLayer = null;
        if (host.GetTree() != null && NGame.Instance != null)
        {
            dimLayer = new CanvasLayer { Layer = 82 };
            var dimRect = new ColorRect
            {
                Color = new Color(0.06f, 0.008f, 0.12f, 0f),
                Size = NGame.Instance.GetViewportRect().Size,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            dimLayer.AddChild(dimRect);
            NGame.Instance.AddChild(dimLayer);
            var dimTween = dimLayer.CreateTween();
            dimTween.TweenProperty(dimRect, "color:a", shouldDie ? 0.36f : 0.22f, 0.20f);
            dimTween.TweenProperty(dimRect, "color:a", 0f, 0.48f).SetDelay(0.68f);
            dimTween.TweenCallback(Callable.From(dimLayer.QueueFree));
        }

        ShaderMaterial AddLayer(bool front)
        {
            var material = new ShaderMaterial { Shader = shader };
            material.SetShaderParameter("front", front);
            material.SetShaderParameter("duration", Duration);
            root.AddChild(new TextureRect
            {
                Texture = WhitePixel.Value,
                Material = material,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Size = new Vector2(fxW, fxH),
                Position = new Vector2(footCenter.X - fxW * 0.5f, footCenter.Y - floorY),
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
            return material;
        }

        var backMat = AddLayer(false);
        ShaderMaterial? bodyMat = null;
        if (shouldDie && sinkBody != null && GodotObject.IsInstanceValid(sinkBody))
        {
            var vpSize = new Vector2I((int)Math.Ceiling(Math.Max(220f, size.X * 1.65f)), (int)Math.Ceiling(Math.Max(220f, size.Y * 1.55f)));
            var viewport = new SubViewport
            {
                Size = vpSize,
                TransparentBg = true,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Always
            };
            root.AddChild(viewport);

            var originalParent = sinkBody.GetParent();
            var originalScale = sinkBody.GlobalScale;
            if (originalParent != null)
            {
                originalParent.RemoveChildSafely(sinkBody);
                await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            if (!GodotObject.IsInstanceValid(root)) return;

            viewport.AddChildSafely(sinkBody);
            sinkBody.Position = new Vector2(vpSize.X * 0.5f, vpSize.Y);
            sinkBody.Scale = originalScale;

            bodyMat = new ShaderMaterial { Shader = shader };
            bodyMat.SetShaderParameter("body", true);
            root.AddChild(new Sprite2D
            {
                Texture = viewport.GetTexture(),
                Material = bodyMat,
                Position = footCenter - new Vector2(0f, vpSize.Y * 0.5f)
            });
        }

        var frontMat = AddLayer(true);
        var tween = root.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            backMat.SetShaderParameter("elapsed", t);
            bodyMat?.SetShaderParameter("elapsed", t);
            frontMat.SetShaderParameter("elapsed", t);
        }), 0f, Duration, Duration);

        await root.ToSignal(tween, Tween.SignalName.Finished);
        if (GodotObject.IsInstanceValid(root))
            root.QueueFreeSafely();
    }

    private static async Task WaitTweenAsync(Tween tween, Node owner)
    {
        await tween.AwaitFinished(owner);
    }
}
