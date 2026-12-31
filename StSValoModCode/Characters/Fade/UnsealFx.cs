using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;

namespace StSValoMod.StSValoModCode.Characters.Fade;

internal static class UnsealFx
{
    private const string ShaderPath = "res://StSValoMod/shaders/nightmare_unseal.gdshader";
    private const float Duration = 0.84f;
    private const int HitDelayMs = 200;

    private static readonly Lazy<ImageTexture> WhitePixel = new(() =>
    {
        var img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        img.SetPixel(0, 0, Colors.White);
        return ImageTexture.CreateFromImage(img);
    });

    internal static async Task PlayAsync(NightmareCard card, bool fromNightfall, int unsealedThisTurn)
    {
        if (TestMode.IsOn || NGame.Instance is not { } game) return;

        var viewportSize = game.GetViewportRect().Size;
        var cardNode = NCard.FindOnTable(card, PileType.Hand);
        Vector2 origin = cardNode != null
            ? cardNode.GlobalPosition
            : NCombatRoom.Instance?.GetCreatureNode(card.Owner.Creature)?.GetBottomOfHitbox() is { } pos
                ? pos - new Vector2(0f, 120f)
                : viewportSize * new Vector2(0.5f, 0.72f);

        Vector2? targetCenter = NCombatRoom.Instance?.GetCreatureNode(card.Owner.Creature)?.VfxSpawnPosition;
        float intensity = fromNightfall ? 1.35f : Math.Min(1.25f, 1f + Math.Max(0, unsealedThisTurn - 1) * 0.12f);

        SpawnEffect(game, origin, targetCenter, intensity, fromNightfall || unsealedThisTurn >= 2);
        if (cardNode != null && GodotObject.IsInstanceValid(cardNode))
            AnimateCardPop(cardNode);

        // Layered SFX (all verified in sts2.dll).
        SfxCmd.Play("event:/sfx/block_break", 0.9f);
        SfxCmd.Play("event:/sfx/enemy/enemy_attacks/spectral_knight/spectral_knight_hex", 0.85f);
        SfxCmd.Play("event:/sfx/ui/enchant_shimmer", 0.8f);
        game.ScreenShake(fromNightfall || unsealedThisTurn >= 2 ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short);

        await Task.Delay(HitDelayMs);
    }

    // Exposed so headless/isolated visual probes can trigger and capture the exact live animation.
    internal static Node2D? SpawnEffect(CanvasItem host, Vector2 origin, Vector2? playerTarget, float intensity = 1f, bool heavy = false)
    {
        var shader = ResourceLoader.Load<Shader>(ShaderPath);
        if (shader == null)
        {
            GD.PushError($"Could not load unseal shader: {ShaderPath}");
            return null;
        }

        var layer = new CanvasLayer { Layer = 88 };
        var root = new Node2D { Name = "UnsealFxRoot" };
        layer.AddChild(root);

        // Brief crimson-violet vignette pulse across the screen edge.
        var flashRect = new ColorRect
        {
            Color = new Color(0.95f, 0.08f, 0.34f, 0f),
            Size = host.GetViewportRect().Size,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        root.AddChild(flashRect);

        // Primary radial shatter + slash + cursed seal shader overlay centered on the card.
        float size = heavy ? 680f : 580f;
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("intensity", intensity);
        var burst = new TextureRect
        {
            Texture = WhitePixel.Value,
            Material = material,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = new Vector2(size, size),
            Position = origin - new Vector2(size, size) * 0.5f,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        root.AddChild(burst);

        // Flying shattered iron chain-link polygons + glowing sparks.
        var rng = new Random();
        int shardCount = heavy ? 22 : 16;
        var anim = root.CreateTween().SetParallel();
        for (int i = 0; i < shardCount; i++)
        {
            float angle = (float)(i * (Math.Tau / shardCount) + (rng.NextDouble() - 0.5) * 0.35);
            float dist = (heavy ? 240f : 185f) + (float)rng.NextDouble() * 145f;
            bool isCyan = i % 4 == 0;
            bool isChainLink = i % 2 == 0;
            var shard = CreateShard(isChainLink, isCyan);
            shard.Position = origin + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 18f;
            shard.Rotation = angle;
            shard.Scale = Vector2.One * (0.75f + (float)rng.NextDouble() * 0.65f);
            shard.Modulate = new Color(1f, 1f, 1f, 0f);
            root.AddChild(shard);

            var dest = origin + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * dist + new Vector2(0f, 36f * (float)rng.NextDouble());
            float life = 0.42f + (float)rng.NextDouble() * 0.32f;
            anim.TweenProperty(shard, "modulate:a", 1f, 0.02f).SetDelay(0.15f);
            anim.TweenProperty(shard, "position", dest, life).SetDelay(0.15f)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            anim.TweenProperty(shard, "rotation", angle + (float)(rng.NextDouble() - 0.5) * 9.5f, life).SetDelay(0.15f);
            anim.TweenProperty(shard, "scale", Vector2.Zero, life * 0.7f).SetDelay(0.15f + life * 0.3f);
            anim.TweenProperty(shard, "modulate:a", 0f, life * 0.42f).SetDelay(0.17f + life * 0.55f);
        }

        // Crisp spark flecks shooting fast from the break point.
        int sparkCount = heavy ? 28 : 20;
        for (int i = 0; i < sparkCount; i++)
        {
            float angle = (float)(rng.NextDouble() * Math.Tau);
            float dist = 140f + (float)rng.NextDouble() * 260f;
            bool isCyan = rng.NextDouble() > 0.65;
            var spark = new Polygon2D
            {
                Polygon = [new(-10, 0), new(0, -3), new(10, 0), new(0, 3)],
                Color = isCyan ? new Color("54fbff") : new Color("ff5c8a"),
                Position = origin,
                Rotation = angle,
                Modulate = new Color(1f, 1f, 1f, 0f)
            };
            root.AddChild(spark);
            float life = 0.28f + (float)rng.NextDouble() * 0.26f;
            var dest = origin + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * dist;
            anim.TweenProperty(spark, "modulate:a", 1f, 0.02f).SetDelay(0.16f);
            anim.TweenProperty(spark, "position", dest, life).SetDelay(0.16f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            anim.TweenProperty(spark, "modulate:a", 0f, life).SetDelay(0.18f);
        }

        // Glowing nightmare energy ribbon curving from the broken card to Fade.
        if (playerTarget is { } target)
        {
            var ribbon = new Line2D
            {
                Width = heavy ? 16f : 12f,
                DefaultColor = new Color("ff1e5c"),
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round,
                Antialiased = true,
                Modulate = new Color(1f, 1f, 1f, 0f)
            };
            var coreLine = new Line2D
            {
                Width = 5.5f,
                DefaultColor = new Color("9afdff"),
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round,
                Antialiased = true
            };
            ribbon.AddChild(coreLine);
            root.AddChild(ribbon);

            Vector2 control = (origin + target) * 0.5f + new Vector2((origin.X < target.X ? -1f : 1f) * 90f, -150f);
            anim.TweenMethod(Callable.From<float>(p =>
            {
                ribbon.ClearPoints();
                coreLine.ClearPoints();
                float head = Math.Clamp(p * 1.45f, 0f, 1f);
                float tail = Math.Clamp(p * 1.45f - 0.52f, 0f, 1f);
                for (int s = 0; s <= 12; s++)
                {
                    float u = Mathf.Lerp(tail, head, s / 12f);
                    float inv = 1f - u;
                    var pt = inv * inv * origin + 2f * inv * u * control + u * u * target;
                    ribbon.AddPoint(pt);
                    coreLine.AddPoint(pt);
                }
                ribbon.Modulate = new Color(1f, 1f, 1f, Math.Clamp(1f - Math.Max(0f, p - 0.65f) / 0.35f, 0f, 1f));
            }), 0f, 1f, 0.44f).SetDelay(0.18f);
        }

        // Flash pulse timeline.
        anim.TweenProperty(flashRect, "color:a", heavy ? 0.20f : 0.12f, 0.08f).SetDelay(0.14f);
        anim.TweenProperty(flashRect, "color:a", 0f, 0.34f).SetDelay(0.22f);

        // Drive main shader elapsed uniform and dispose cleanly.
        anim.TweenMethod(Callable.From<float>(t => material.SetShaderParameter("elapsed", t)), 0f, Duration, Duration);
        anim.Chain().TweenCallback(Callable.From(layer.QueueFree));

        host.AddChild(layer);
        return root;
    }

    private static Polygon2D CreateShard(bool chainLink, bool cyan)
    {
        var poly = chainLink
            ? new Vector2[] { new(-11, -5), new(11, -5), new(14, 0), new(11, 5), new(-11, 5), new(-14, 0) }
            : new Vector2[] { new(-8, -3), new(10, -7), new(4, 6), new(-9, 4) };
        var outer = new Polygon2D
        {
            Polygon = poly,
            Color = cyan ? new Color("15f5ff") : chainLink ? new Color("30103a") : new Color("ff1f57")
        };
        if (chainLink)
        {
            outer.AddChild(new Polygon2D
            {
                Polygon = [new(-7, -2), new(7, -2), new(9, 0), new(7, 2), new(-7, 2), new(-9, 0)],
                Color = cyan ? new Color("d8ffff") : new Color("ff8ab8")
            });
        }
        return outer;
    }

    private static void AnimateCardPop(NCard card)
    {
        var body = card.Body;
        if (body == null || !GodotObject.IsInstanceValid(body)) return;
        var basePos = body.Position;
        var baseScale = body.Scale;
        var tween = body.CreateTween();
        tween.TweenProperty(body, "position", basePos + new Vector2(-8f, -10f), 0.04f);
        tween.Parallel().TweenProperty(body, "scale", baseScale * 1.14f, 0.08f)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(body, "modulate", new Color(2.0f, 1.35f, 1.65f, 1f), 0.08f);
        tween.TweenProperty(body, "position", basePos + new Vector2(8f, -4f), 0.04f);
        tween.TweenProperty(body, "position", basePos + new Vector2(-5f, 2f), 0.04f);
        tween.TweenProperty(body, "position", basePos, 0.06f);
        tween.Parallel().TweenProperty(body, "scale", baseScale, 0.14f);
        tween.Parallel().TweenProperty(body, "modulate", Colors.White, 0.16f);
    }
}
