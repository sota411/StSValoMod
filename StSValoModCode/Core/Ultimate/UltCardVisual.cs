using StSValoMod.StSValoModCode.Characters.Fade;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;
using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;

namespace StSValoMod.StSValoModCode.Core.Ultimate;

[HarmonyPatch]
internal static class UltCardVisual
{
    private static readonly Color UltTitleColor = new("ffe9a8");
    private static readonly Color JettOutlineColor = new("0a6aa3");
    private static readonly Color ChamberOutlineColor = new("6e3f05");
    private sealed record FrameStyle(Color Tint, Material? Material);
    private static readonly ConditionalWeakTable<CanvasItem, FrameStyle> OriginalStyles = new();

    private static readonly Lazy<ShaderMaterial> Chains = new(() =>
    {
        var material = NightmareCard.CreateCurseMaterial();
        material.SetShaderParameter("portrait", true);
        return material;
    });

    private static readonly Lazy<ShaderMaterial> RifleShine = new(() => CreateFoil(chamber: true, portrait: true));

    internal static ShaderMaterial CreateFoil(bool chamber, bool portrait = false, bool fade = false)
    {
        var material = new ShaderMaterial
        {
            Shader = ResourceLoader.Load<Shader>("res://StSValoMod/shaders/ultimate_card_frame.gdshader")
        };
        material.SetShaderParameter("chamber", chamber);
        material.SetShaderParameter("fade", fade);
        material.SetShaderParameter("portrait", portrait);
        return material;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCard), "Reload")]
    private static void AfterReload(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Model == null || __instance.Body == null) return;

        if (__instance.Model is NightmareCard && __instance.Visibility == ModelVisibility.Visible)
        {
            string portrait = __instance.Model.Rarity == CardRarity.Ancient ? "%AncientPortrait" : "%Portrait";
            __instance.GetNode<TextureRect>(portrait).Material = Chains.Value;
        }

        bool isChamberUlt = __instance.Model is TourDeForce;
        // NCard resets portrait materials on reload. Leave its hidden-card blur intact.
        if (isChamberUlt && __instance.Visibility == ModelVisibility.Visible)
            __instance.GetNode<TextureRect>("%AncientPortrait").Material = RifleShine.Value;

        if (__instance.Model.Rarity == CardRarity.Ancient || isChamberUlt || __instance.Model is BespokeWeapon)
            ApplyFullArtFrame(__instance);

        bool isUlt = __instance.Model is BladeStorm or Nightfall || isChamberUlt;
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
            sparkles.Visible = isUlt;
            sparkles.Modulate = !isUlt
                ? new Color(1f, 1f, 1f, 0.752941f)
                : __instance.Model is Nightfall ? new Color("d58bff") : isChamberUlt
                    ? new Color(1f, 0.88f, 0.55f, 0.9f)
                    : new Color(0.82f, 0.96f, 1f, 0.9f);
        }
    }

    // Ancient cards bypass FrameMaterial. Restore both nodes when a pooled card changes owner.
    private static void ApplyFullArtFrame(NCard card)
    {
        void Tint(CanvasItem node, float opacity)
        {
            if (card.Model is ChamberCard or JettCardBase or FadeCard)
            {
                var original = OriginalStyles.GetValue(node, static n => new(n.SelfModulate, n.Material));
                bool ultimate = card.Model is TourDeForce;
                node.Material = ultimate ? card.Model.FrameMaterial : original.Material;
                node.SelfModulate = new Color(ultimate ? Colors.White : card.Model.Pool.DeckEntryCardColor * 1.65f, opacity);
            }
            else if (OriginalStyles.TryGetValue(node, out var saved))
            {
                node.Material = saved.Material;
                node.SelfModulate = saved.Tint;
                OriginalStyles.Remove(node);
            }
        }
        Tint(card.GetNode<TextureRect>("%AncientBanner"), 1f);
        Tint(card.GetNode<TextureRect>("%AncientBorder"), 1.8f);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCard), "UpdateTitleLabel")]
    private static void AfterUpdateTitle(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Model is not (BladeStorm or TourDeForce or Nightfall)) return;
        var label = __instance.GetNode<Label>("%TitleLabel");
        label.AddThemeColorOverride("font_color", UltTitleColor);
        label.AddThemeColorOverride("font_outline_color", __instance.Model is TourDeForce ? ChamberOutlineColor : __instance.Model is Nightfall ? new Color("47116c") : JettOutlineColor);
    }
}
