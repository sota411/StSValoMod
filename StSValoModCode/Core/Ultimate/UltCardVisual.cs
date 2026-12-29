using StSValoMod.StSValoModCode.Characters.Chamber;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;

namespace StSValoMod.StSValoModCode.Core.Ultimate;

[HarmonyPatch]
internal static class UltCardVisual
{
    private static readonly Color UltTitleColor = new("ffe9a8");
    private static readonly Color JettOutlineColor = new("0a6aa3");
    private static readonly Color ChamberOutlineColor = new("6e3f05");

    [HarmonyPostfix, HarmonyPatch(typeof(NCard), "Reload")]
    private static void AfterReload(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Model == null || __instance.Body == null) return;

        bool isChamberUlt = __instance.Model is TourDeForce;
        if (__instance.Model.Rarity == CardRarity.Ancient || isChamberUlt || __instance.Model is BespokeWeapon)
            ApplyFullArtFrame(__instance);

        bool isUlt = __instance.Model is BladeStorm || isChamberUlt;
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
                : isChamberUlt
                    ? new Color(1f, 0.88f, 0.55f, 0.9f)
                    : new Color(0.82f, 0.96f, 1f, 0.9f);
        }
    }

    // Ancient cards bypass FrameMaterial. Restore both nodes when a pooled card changes owner.
    private static void ApplyFullArtFrame(NCard card)
    {
        const string original = "stsvalomod_original_tint";
        void Tint(CanvasItem node, float opacity)
        {
            if (card.Model is ChamberCard or JettCardBase)
            {
                if (!node.HasMeta(original)) node.SetMeta(original, node.SelfModulate);
                node.SelfModulate = new Color(card.Model.Pool.DeckEntryCardColor * 1.65f, opacity);
            }
            else if (node.HasMeta(original))
            {
                node.SelfModulate = node.GetMeta(original).AsColor();
                node.RemoveMeta(original);
            }
        }
        Tint(card.GetNode<TextureRect>("%AncientBanner"), 1f);
        Tint(card.GetNode<TextureRect>("%AncientBorder"), 1.8f);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCard), "UpdateTitleLabel")]
    private static void AfterUpdateTitle(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Model is not (BladeStorm or TourDeForce)) return;
        var label = __instance.GetNode<Label>("%TitleLabel");
        label.AddThemeColorOverride("font_color", UltTitleColor);
        label.AddThemeColorOverride("font_outline_color", __instance.Model is TourDeForce ? ChamberOutlineColor : JettOutlineColor);
    }
}
