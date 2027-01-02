using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;
using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Clove;
using StSValoMod.StSValoModCode.Characters.Fade;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;

namespace StSValoMod.StSValoModCode.Core.Ultimate;

[HarmonyPatch]
internal static class UltCardVisual
{
    private static readonly Color UltTitleColor = new("ffe9a8");
    private static readonly Color JettOutlineColor = new("0a6aa3");
    private static readonly Color ChamberOutlineColor = new("6e3f05");
    private static readonly Color NightmareTitleColor = new("ffe6f0");
    private static readonly Color NightmareOutlineColor = new("3c041a");
    private static readonly Color NightmarePlaqueTint = new(0.92f, 0.38f, 0.62f, 1f);
    private sealed record FrameStyle(Color Tint, Material? Material);
    private sealed record TitleStyle(bool HasFont, Color Font, bool HasOutline, Color Outline);
    private static readonly ConditionalWeakTable<CanvasItem, FrameStyle> OriginalStyles = new();
    private static readonly ConditionalWeakTable<Label, TitleStyle> OriginalTitles = new();

    private static readonly Lazy<ShaderMaterial> Chains = new(() =>
    {
        var material = NightmareCard.CreateCurseMaterial();
        material.SetShaderParameter("portrait", true);
        return material;
    });

    private static readonly Lazy<ShaderMaterial> AncientChains = new(() =>
    {
        var material = NightmareCard.CreateCurseMaterial();
        material.SetShaderParameter("portrait", true);
        material.SetShaderParameter("ancient", true);
        return material;
    });

    private static readonly Lazy<ShaderMaterial> NightmareBanner = new(() =>
    {
        var material = NightmareCard.CreateCurseMaterial();
        material.SetShaderParameter("banner", true);
        return material;
    });

    private static readonly Lazy<ShaderMaterial> NightmareFrame = new(NightmareCard.CreateCurseMaterial);

    private static readonly Lazy<ShaderMaterial> NightmareAuraMaterial = new(() => new ShaderMaterial
    {
        Shader = ResourceLoader.Load<Shader>("res://StSValoMod/shaders/nightmare_card_aura.gdshader")
    });

    private static readonly Lazy<ImageTexture> WhitePixel = new(() =>
    {
        var img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        img.SetPixel(0, 0, Colors.White);
        return ImageTexture.CreateFromImage(img);
    });

    private static readonly Lazy<ShaderMaterial> RifleShine = new(() => CreateFoil(chamber: true, portrait: true));

    internal static ShaderMaterial CreateFoil(bool chamber, bool portrait = false, bool fade = false, bool clove = false)
    {
        var material = new ShaderMaterial
        {
            Shader = ResourceLoader.Load<Shader>("res://StSValoMod/shaders/ultimate_card_frame.gdshader")
        };
        material.SetShaderParameter("chamber", chamber);
        material.SetShaderParameter("fade", fade);
        material.SetShaderParameter("clove", clove);
        material.SetShaderParameter("portrait", portrait);
        return material;
    }

    private static void SaveOriginal(CanvasItem node) =>
        OriginalStyles.GetValue(node, static n => new(n.SelfModulate, n.Material));

    private static void RestoreOriginal(CanvasItem node)
    {
        if (!OriginalStyles.TryGetValue(node, out var saved)) return;
        node.Material = saved.Material;
        node.SelfModulate = saved.Tint;
        OriginalStyles.Remove(node);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCard), "Reload")]
    private static void AfterReload(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Model == null || __instance.Body == null) return;

        bool isNightmare = __instance.Model is NightmareCard;
        bool isAncient = __instance.Model.Rarity == CardRarity.Ancient;
        bool isChamberUlt = __instance.Model is TourDeForce;

        if (isNightmare && __instance.Visibility == ModelVisibility.Visible)
        {
            string portrait = isAncient ? "%AncientPortrait" : "%Portrait";
            __instance.GetNode<TextureRect>(portrait).Material = isAncient ? AncientChains.Value : Chains.Value;
        }

        // NCard resets portrait materials on reload. Leave its hidden-card blur intact.
        if (isChamberUlt && __instance.Visibility == ModelVisibility.Visible)
            __instance.GetNode<TextureRect>("%AncientPortrait").Material = RifleShine.Value;

        if (isAncient || isChamberUlt || __instance.Model is BespokeWeapon)
            ApplyFullArtFrame(__instance);

        ApplyNightmareChrome(__instance, isNightmare);

        bool isUlt = __instance.Model is BladeStorm or Nightfall or NotDeadYet || isChamberUlt;
        var body = __instance.Body;
        var glow = body.GetNodeOrNull<NCardRareGlow>("UltGlow");

        if (isUlt)
        {
            if (glow == null)
            {
                glow = NCardRareGlow.Create();
                if (glow != null)
                {
                    glow.Name = "UltGlow";
                    glow.Modulate = new Color(1f, 0.95f, 0.85f, 0f);
                    body.AddChild(glow);
                    body.MoveChild(glow, 1);
                }
            }
        }
        else if (glow != null)
        {
            glow.QueueFree();
        }

        var sparkles = __instance.GetNodeOrNull<GpuParticles2D>("CardContainer/CardSparkles");
        if (sparkles != null)
        {
            sparkles.Visible = isUlt || isNightmare;
            sparkles.Modulate = isUlt
                ? __instance.Model is NotDeadYet ? new Color("5eead4")
                    : __instance.Model is Nightfall ? new Color("d58bff")
                    : isChamberUlt
                    ? new Color(1f, 0.88f, 0.55f, 0.9f)
                    : new Color(0.82f, 0.96f, 1f, 0.9f)
                : isNightmare
                    ? new Color(1f, 0.16f, 0.44f, 0.92f)
                    : new Color(1f, 1f, 1f, 0.752941f);
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCard), "UpdatePortrait")]
    private static void AfterUpdatePortrait(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Model == null || __instance.Body == null) return;
        bool isNightmare = __instance.Model is NightmareCard;
        bool isAncient = __instance.Model.Rarity == CardRarity.Ancient;
        if (isNightmare && __instance.Visibility == ModelVisibility.Visible)
        {
            string portrait = isAncient ? "%AncientPortrait" : "%Portrait";
            __instance.GetNode<TextureRect>(portrait).Material = isAncient ? AncientChains.Value : Chains.Value;
        }
        ApplyNightmareBanner(__instance, isNightmare && !isAncient);
    }

    private static void ApplyNightmareBanner(NCard card, bool apply)
    {
        var banner = card.GetNodeOrNull<TextureRect>("%TitleBanner");
        var border = card.GetNodeOrNull<TextureRect>("%PortraitBorder");
        if (apply)
        {
            if (banner != null)
            {
                banner.Material = NightmareBanner.Value;
                banner.SelfModulate = Colors.White;
            }
            if (border != null)
            {
                border.Material = NightmareBanner.Value;
                border.SelfModulate = Colors.White;
            }
        }
        else if (card.Model != null)
        {
            // NCard.UpdatePortrait sets BannerMaterial itself before our postfix; only clear if Nightmare leaked.
            if (banner != null && banner.Material == NightmareBanner.Value)
                banner.Material = card.Model.BannerMaterial;
            if (border != null && border.Material == NightmareBanner.Value)
                border.Material = card.Model.BannerMaterial;
        }
    }

    private static void ApplyNightmareChrome(NCard card, bool isNightmare)
    {
        bool isAncient = card.Model?.Rarity == CardRarity.Ancient;
        ApplyNightmareBanner(card, isNightmare && !isAncient);
        var plaque = card.GetNodeOrNull<NinePatchRect>("%TypePlaque");
        var body = card.Body!;
        var aura = body.GetNodeOrNull<TextureRect>("NightmareAura");

        if (isNightmare)
        {
            if (plaque != null)
            {
                SaveOriginal(plaque);
                plaque.SelfModulate = NightmarePlaqueTint;
            }
            if (aura == null)
            {
                aura = new TextureRect
                {
                    Name = "NightmareAura",
                    Texture = WhitePixel.Value,
                    Material = NightmareAuraMaterial.Value,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Size = new Vector2(380f, 512f),
                    Position = new Vector2(-190f, -256f),
                    ShowBehindParent = true
                };
                body.AddChild(aura);
                body.MoveChild(aura, 0);
            }
            aura.Visible = card.Visibility == ModelVisibility.Visible;
        }
        else
        {
            if (plaque != null) RestoreOriginal(plaque);
            if (aura != null) aura.QueueFree();
        }
    }

    // Ancient cards bypass FrameMaterial. Restore both nodes when a pooled card changes owner.
    private static void ApplyFullArtFrame(NCard card)
    {
        bool isNightmare = card.Model is NightmareCard;
        void Tint(CanvasItem node, float opacity, bool isBorder)
        {
            if (card.Model is ChamberCard or JettCardBase or FadeCard or CloveCard)
            {
                SaveOriginal(node);
                bool ultimate = card.Model is TourDeForce;
                if (isNightmare)
                {
                    node.Material = isBorder ? NightmareFrame.Value : NightmareBanner.Value;
                    node.SelfModulate = Colors.White;
                }
                else
                {
                    var original = OriginalStyles.GetValue(node, static n => new(n.SelfModulate, n.Material));
                    node.Material = ultimate ? card.Model.FrameMaterial : original.Material;
                    node.SelfModulate = new Color(ultimate ? Colors.White : card.Model.Pool.DeckEntryCardColor * 1.65f, opacity);
                }
            }
            else
            {
                RestoreOriginal(node);
            }
        }
        Tint(card.GetNode<TextureRect>("%AncientBanner"), 1f, isBorder: false);
        Tint(card.GetNode<TextureRect>("%AncientBorder"), 1.8f, isBorder: true);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCard), "UpdateTitleLabel")]
    private static void AfterUpdateTitle(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Model == null) return;
        var label = __instance.GetNodeOrNull<Label>("%TitleLabel");
        if (label == null) return;

        bool isUlt = __instance.Model is BladeStorm or TourDeForce or Nightfall or NotDeadYet;
        bool isNightmare = __instance.Model is NightmareCard;
        if (isUlt || isNightmare)
        {
            OriginalTitles.GetValue(label, static l => new(
                l.HasThemeColorOverride("font_color"),
                l.GetThemeColor("font_color"),
                l.HasThemeColorOverride("font_outline_color"),
                l.GetThemeColor("font_outline_color")));
            label.AddThemeColorOverride("font_color", isNightmare ? NightmareTitleColor : UltTitleColor);
            label.AddThemeColorOverride("font_outline_color", isNightmare
                ? NightmareOutlineColor
                : __instance.Model is TourDeForce ? ChamberOutlineColor
                : __instance.Model is NotDeadYet ? new Color("6e1040")
                : __instance.Model is Nightfall ? new Color("47116c") : JettOutlineColor);
        }
        else if (OriginalTitles.TryGetValue(label, out var saved))
        {
            if (saved.HasFont) label.AddThemeColorOverride("font_color", saved.Font);
            else label.RemoveThemeColorOverride("font_color");
            if (saved.HasOutline) label.AddThemeColorOverride("font_outline_color", saved.Outline);
            else label.RemoveThemeColorOverride("font_outline_color");
            OriginalTitles.Remove(label);
        }
    }
}
