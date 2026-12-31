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
            var outTween = creatureNode.AnimateOutStateDisplay();
            if (outTween != null)
            {
                outTween.TweenCallback(Callable.From(creatureNode.QueueFreeSafely));
                stateFadeTask = WaitTweenAsync(outTween, creatureNode);
            }
            else
            {
                creatureNode.QueueFreeSafely();
            }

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
            room.RemoveCreatureNode(creatureNode);
        }

        // Start full nightmare execution effect (back eye/vortex -> sink-clipped enemy -> front chains/rift/slash).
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
            int aliveCount = target.CombatState!.GetTeammatesOf(target).Count(c => c.IsAlive);
            await Cmd.Wait(aliveCount > 1 ? 0.30f : 1.15f);
        }
        else
        {
            await Cmd.Wait(0.28f);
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

        // Back layer: abyss pit + swirling dark ink vortex + looming nightmare eye.
        var backMat = new ShaderMaterial { Shader = shader };
        backMat.SetShaderParameter("front", false);
        backMat.SetShaderParameter("duration", Duration);
        var backRect = new TextureRect
        {
            Texture = WhitePixel.Value,
            Material = backMat,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = new Vector2(fxW, fxH),
            Position = new Vector2(footCenter.X - fxW * 0.5f, footCenter.Y - floorY),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        root.AddChild(backRect);

        // Middle layer: enemy body inside a floor-clipped container getting dragged into the abyss!
        Sprite2D? sinkSprite = null;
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

            // Clip exactly at footCenter.Y so the submerged body vanishes cleanly into the rift.
            var clipBox = new Control
            {
                ClipContents = true,
                Position = new Vector2(footCenter.X - vpSize.X * 0.5f, footCenter.Y - vpSize.Y),
                Size = new Vector2(vpSize.X, vpSize.Y),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            root.AddChild(clipBox);

            sinkSprite = new Sprite2D
            {
                Texture = viewport.GetTexture(),
                Position = new Vector2(vpSize.X * 0.5f, vpSize.Y * 0.5f)
            };
            clipBox.AddChild(sinkSprite);
        }

        // Front layer: snapping iron chains, serrated rift teeth, execution slash, rising flames.
        var frontMat = new ShaderMaterial { Shader = shader };
        frontMat.SetShaderParameter("front", true);
        frontMat.SetShaderParameter("duration", Duration);
        var frontRect = new TextureRect
        {
            Texture = WhitePixel.Value,
            Material = frontMat,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = new Vector2(fxW, fxH),
            Position = new Vector2(footCenter.X - fxW * 0.5f, footCenter.Y - floorY),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        root.AddChild(frontRect);

        // Animate cursed body tremble -> violet-crimson stain -> violent sink into the abyss!
        var tween = root.CreateTween().SetParallel();
        if (sinkSprite != null)
        {
            float baseX = sinkSprite.Position.X;
            float baseY = sinkSprite.Position.Y;
            float sinkDist = sinkSprite.Texture.GetSize().Y * 1.12f;
            tween.TweenProperty(sinkSprite, "modulate", new Color(0.58f, 0.14f, 0.56f, 1f), 0.28f);
            tween.TweenProperty(sinkSprite, "position:x", baseX - 7f, 0.05f).SetDelay(0.08f);
            tween.TweenProperty(sinkSprite, "position:x", baseX + 7f, 0.05f).SetDelay(0.13f);
            tween.TweenProperty(sinkSprite, "position:x", baseX - 5f, 0.05f).SetDelay(0.18f);
            tween.TweenProperty(sinkSprite, "position:x", baseX + 4f, 0.05f).SetDelay(0.23f);
            tween.TweenProperty(sinkSprite, "position:x", baseX, 0.05f).SetDelay(0.28f);
            tween.TweenProperty(sinkSprite, "position:y", baseY + sinkDist, 0.68f)
                .SetDelay(0.36f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.In);
            tween.TweenProperty(sinkSprite, "modulate", new Color(0.06f, 0.01f, 0.10f, 0.92f), 0.56f).SetDelay(0.40f);
        }

        // Physical rising nightmare embers + shattered iron chain fragments bursting out of the rift!
        var rng = new Random();
        for (int i = 0; i < 20; i++)
        {
            bool isChain = i % 3 == 0;
            bool isCyan = i % 5 == 0;
            var poly = isChain
                ? new Vector2[] { new(-9, -4), new(9, -4), new(12, 0), new(9, 4), new(-9, 4), new(-12, 0) }
                : new Vector2[] { new(0, -10), new(4, 0), new(0, 10), new(-4, 0) };
            var mote = new Polygon2D
            {
                Polygon = poly,
                Color = isCyan ? new Color("2af6ff") : isChain ? new Color("351042") : new Color("ff1e56"),
                Position = footCenter + new Vector2((float)(rng.NextDouble() - 0.5) * fxW * 0.55f, -6f),
                Rotation = (float)(rng.NextDouble() * Math.Tau),
                Modulate = new Color(1f, 1f, 1f, 0f)
            };
            if (isChain)
                mote.AddChild(new Polygon2D
                {
                    Polygon = [new(-6, -1.8f), new(6, -1.8f), new(8, 0), new(6, 1.8f), new(-6, 1.8f), new(-8, 0)],
                    Color = new Color("ff8ab8")
                });
            root.AddChild(mote);

            float delay = 0.22f + (float)rng.NextDouble() * 0.42f;
            float life = 0.50f + (float)rng.NextDouble() * 0.36f;
            var dest = mote.Position + new Vector2((float)(rng.NextDouble() - 0.5) * 140f, -(90f + (float)rng.NextDouble() * 210f));
            tween.TweenProperty(mote, "modulate:a", 1f, 0.06f).SetDelay(delay);
            tween.TweenProperty(mote, "position", dest, life).SetDelay(delay)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(mote, "rotation", mote.Rotation + (float)(rng.NextDouble() - 0.5) * 8.0f, life).SetDelay(delay);
            tween.TweenProperty(mote, "modulate:a", 0f, life * 0.5f).SetDelay(delay + life * 0.5f);
        }

        // Drive both shader passes synchronously.
        tween.TweenMethod(Callable.From<float>(t =>
        {
            backMat.SetShaderParameter("elapsed", t);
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
