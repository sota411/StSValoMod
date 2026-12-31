using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

[HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Exhaust))]
internal static class WeaponConsumeFx
{
    private const string ShaderPath = "res://StSValoMod/shaders/weapon_consume.gdshader";
    private const float Duration = 0.80f;

    private static readonly Lazy<ImageTexture> WhitePixel = new(() =>
    {
        var img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        img.SetPixel(0, 0, Colors.White);
        return ImageTexture.CreateFromImage(img);
    });

    [HarmonyPrefix]
    private static void BeforeExhaust(CardModel card, bool causedByEthereal, bool skipVisuals)
    {
        if (skipVisuals || TestMode.IsOn || NGame.Instance is not { } game) return;
        if (card is not BespokeWeapon weapon || CombatManager.Instance.IsOverOrEnding || card.Owner.Creature.IsDead) return;

        var viewportSize = game.GetViewportRect().Size;
        var cardNode = NCard.FindOnTable(weapon, PileType.Hand) ?? NCard.FindOnTable(weapon, PileType.Play);
        Vector2 origin = cardNode != null
            ? cardNode.GlobalPosition
            : NCombatRoom.Instance?.GetCreatureNode(weapon.Owner.Creature)?.GetBottomOfHitbox() is { } pos
                ? pos - new Vector2(0f, 120f)
                : viewportSize * new Vector2(0.5f, 0.70f);

        Vector2? playerCenter = NCombatRoom.Instance?.GetCreatureNode(weapon.Owner.Creature)?.VfxSpawnPosition;
        int tier = Math.Clamp(weapon.Tier, 1, 4);
        float intensity = causedByEthereal ? 1.05f : 0.95f + (tier - 1) * 0.14f;

        SpawnEffect(game, origin, playerCenter, tier, intensity, causedByEthereal);
        if (cardNode != null && GodotObject.IsInstanceValid(cardNode))
            AnimateCardSnap(cardNode, causedByEthereal);

        if (causedByEthereal)
        {
            SfxCmd.Play("event:/sfx/ui/gold/gold_1", 0.55f);
            SfxCmd.Play("event:/sfx/ui/enchant_shimmer", 0.55f);
        }
        else
        {
            SfxCmd.Play("event:/sfx/characters/regent/regent_forge", 0.85f);
            SfxCmd.Play("event:/sfx/characters/defect/defect_glass_channel", 0.65f);
            SfxCmd.Play("event:/sfx/ui/gold/gold_2", 0.80f);
            game.ScreenShake(tier >= 3 ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short);
        }
    }

    // Exposed so isolated visual probes can capture the exact live animation.
    internal static Node2D? SpawnEffect(CanvasItem host, Vector2 origin, Vector2? playerTarget,
        int tier = 3, float intensity = 1.1f, bool ethereal = false)
    {
        var shader = ResourceLoader.Load<Shader>(ShaderPath);
        if (shader == null)
        {
            GD.PushError($"Could not load weapon consume shader: {ShaderPath}");
            return null;
        }

        var layer = new CanvasLayer { Layer = 87 };
        var root = new Node2D { Name = "WeaponConsumeFxRoot" };
        layer.AddChild(root);

        // Brief warm gold-amber rim flash on non-ethereal high-tier consumptions.
        var flashRect = new ColorRect
        {
            Color = new Color(1.0f, 0.72f, 0.20f, 0f),
            Size = host.GetViewportRect().Size,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        root.AddChild(flashRect);

        float size = ethereal ? 480f : 520f + (Math.Clamp(tier, 1, 4) - 1) * 58f;
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("intensity", intensity);
        material.SetShaderParameter("tier", (float)Math.Clamp(tier, 1, 4));
        material.SetShaderParameter("ethereal", ethereal);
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

        var rng = new Random();
        var anim = root.CreateTween().SetParallel();

        // Spinning ejected brass shell casings + sharp gold/violet Art Deco diamond shards.
        int shellCount = ethereal ? 4 : 6 + tier * 2;
        for (int i = 0; i < shellCount; i++)
        {
            float angle = ethereal
                ? (float)(-Math.PI * 0.85 + rng.NextDouble() * Math.PI * 0.70)
                : (float)(i * (Math.Tau / shellCount) + (rng.NextDouble() - 0.5) * 0.30);
            float dist = (ethereal ? 95f : 155f + tier * 22f) + (float)rng.NextDouble() * 120f;
            bool isBrass = i % 3 != 0 && !ethereal;
            bool isViolet = i % 4 == 0;
            var piece = CreatePiece(isBrass, isViolet);
            piece.Position = origin + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 16f;
            piece.Rotation = angle;
            piece.Scale = Vector2.One * (0.80f + (float)rng.NextDouble() * 0.55f);
            piece.Modulate = new Color(1f, 1f, 1f, 0f);
            root.AddChild(piece);

            float arcDrop = isBrass ? 68f + (float)rng.NextDouble() * 44f : 12f;
            var dest = origin + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * dist + new Vector2(0f, arcDrop);
            float life = 0.40f + (float)rng.NextDouble() * 0.30f;
            anim.TweenProperty(piece, "modulate:a", 1f, 0.02f).SetDelay(0.13f);
            anim.TweenProperty(piece, "position", dest, life).SetDelay(0.13f)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            anim.TweenProperty(piece, "rotation", angle + (float)(rng.NextDouble() - 0.5) * 11.0f, life).SetDelay(0.13f);
            anim.TweenProperty(piece, "scale", Vector2.Zero, life * 0.65f).SetDelay(0.13f + life * 0.35f);
            anim.TweenProperty(piece, "modulate:a", 0f, life * 0.40f).SetDelay(0.15f + life * 0.58f);
        }

        // Fast golden & violet muzzle spark streaks.
        int sparkCount = ethereal ? 10 : 14 + tier * 4;
        for (int i = 0; i < sparkCount; i++)
        {
            float angle = (float)(rng.NextDouble() * Math.Tau);
            float dist = 120f + (float)rng.NextDouble() * (180f + tier * 35f);
            bool isViolet = rng.NextDouble() > 0.72;
            var spark = new Polygon2D
            {
                Polygon = [new(-12, 0), new(0, -2.5f), new(12, 0), new(0, 2.5f)],
                Color = isViolet ? new Color("b66dff") : new Color("ffe484"),
                Position = origin,
                Rotation = angle,
                Modulate = new Color(1f, 1f, 1f, 0f)
            };
            root.AddChild(spark);
            float life = 0.24f + (float)rng.NextDouble() * 0.24f;
            var dest = origin + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * dist;
            anim.TweenProperty(spark, "modulate:a", 1f, 0.02f).SetDelay(0.14f);
            anim.TweenProperty(spark, "position", dest, life).SetDelay(0.14f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            anim.TweenProperty(spark, "modulate:a", 0f, life).SetDelay(0.16f);
        }

        // Crisp Art Deco golden-violet tracer beam shooting straight to Chamber (non-ethereal).
        if (!ethereal && playerTarget is { } target)
        {
            var outerBeam = new Line2D
            {
                Width = 9f + tier * 1.4f,
                DefaultColor = new Color("9f4dff"),
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round,
                WidthCurve = new Curve(),
                Antialiased = true,
                Modulate = new Color(1f, 1f, 1f, 0f)
            };
            outerBeam.WidthCurve.AddPoint(new Vector2(0f, 0.12f));
            outerBeam.WidthCurve.AddPoint(new Vector2(0.85f, 1.0f));
            outerBeam.WidthCurve.AddPoint(new Vector2(1f, 0.35f));
            var innerBeam = new Line2D
            {
                Width = 4.0f + tier * 0.5f,
                DefaultColor = new Color("fff0a8"),
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round,
                WidthCurve = outerBeam.WidthCurve,
                Antialiased = true
            };
            outerBeam.AddChild(innerBeam);
            root.AddChild(outerBeam);

            anim.TweenMethod(Callable.From<float>(p =>
            {
                outerBeam.ClearPoints();
                innerBeam.ClearPoints();
                float head = Math.Clamp(p * 1.6f, 0f, 1f);
                float tail = Math.Clamp(p * 1.6f - 0.60f, 0f, 1f);
                for (int s = 0; s <= 10; s++)
                {
                    var pt = origin.Lerp(target, Mathf.Lerp(tail, head, s / 10f));
                    outerBeam.AddPoint(pt);
                    innerBeam.AddPoint(pt);
                }
                outerBeam.Modulate = new Color(1f, 1f, 1f, Math.Clamp(1f - Math.Max(0f, p - 0.55f) / 0.45f, 0f, 1f));
            }), 0f, 1f, 0.36f).SetDelay(0.15f);
        }

        if (!ethereal)
        {
            float peak = tier >= 4 ? 0.17f : tier >= 3 ? 0.12f : 0.08f;
            anim.TweenProperty(flashRect, "color:a", peak, 0.06f).SetDelay(0.12f);
            anim.TweenProperty(flashRect, "color:a", 0f, 0.28f).SetDelay(0.18f);
        }

        anim.TweenMethod(Callable.From<float>(t => material.SetShaderParameter("elapsed", t)), 0f, Duration, Duration);
        anim.Chain().TweenCallback(Callable.From(layer.QueueFree));

        host.AddChild(layer);
        return root;
    }

    private static Polygon2D CreatePiece(bool brassShell, bool violet)
    {
        if (brassShell)
        {
            // Ejected sniper brass cartridge casing with bright rim cap.
            var shell = new Polygon2D
            {
                Polygon = [new(-9, -3.5f), new(6, -3.5f), new(10, -2f), new(10, 2f), new(6, 3.5f), new(-9, 3.5f)],
                Color = new Color("d9941e")
            };
            shell.AddChild(new Polygon2D
            {
                Polygon = [new(-9, -3.5f), new(-6, -3.5f), new(-6, 3.5f), new(-9, 3.5f)],
                Color = new Color("fff2ad")
            });
            return shell;
        }

        // Sharp Art Deco diamond prism shard.
        var diamond = new Polygon2D
        {
            Polygon = [new(-10, 0), new(0, -6), new(10, 0), new(0, 6)],
            Color = violet ? new Color("9f4dff") : new Color("ffb52e")
        };
        diamond.AddChild(new Polygon2D
        {
            Polygon = [new(-5, 0), new(0, -3), new(5, 0), new(0, 3)],
            Color = violet ? new Color("ebd6ff") : new Color("fff8cf")
        });
        return diamond;
    }

    private static void AnimateCardSnap(NCard card, bool ethereal)
    {
        var body = card.Body;
        if (body == null || !GodotObject.IsInstanceValid(body)) return;
        var baseScale = body.Scale;
        var tween = body.CreateTween();
        if (ethereal)
        {
            tween.TweenProperty(body, "modulate", new Color(1.35f, 1.15f, 0.72f, 0.85f), 0.14f);
            tween.TweenProperty(body, "modulate", Colors.White, 0.16f);
            return;
        }
        tween.TweenProperty(body, "scale", baseScale * 1.12f, 0.07f)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(body, "modulate", new Color(1.9f, 1.65f, 1.1f, 1f), 0.07f);
        tween.TweenProperty(body, "scale", baseScale, 0.13f);
        tween.Parallel().TweenProperty(body, "modulate", Colors.White, 0.15f);
    }
}
