using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization;
using StSValoMod.StSValoModCode.Characters.Fade;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

[HarmonyPatch(typeof(NCard))]
internal static class WeaponVisual
{
    private static readonly Lazy<Shader> ImpactShader = new(() =>
        ResourceLoader.Load<Shader>("res://StSValoMod/shaders/weapon_impact.gdshader"));

    internal static void PunchThrough(BespokeWeapon weapon)
    {
        if (TestMode.IsOn || NCard.FindOnTable(weapon, PileType.Play) is not { Visibility: ModelVisibility.Visible } card ||
            !card.IsNodeReady() || card.Body == null) return;

        var portrait = card.GetNode<TextureRect>("%AncientPortrait");
        var impact = new ShaderMaterial { Shader = ImpactShader.Value };
        impact.SetShaderParameter("seed", Random.Shared.NextSingle());
        portrait.Material = impact;
        float delay = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Normal ? 0.20f : 0.06f;
        portrait.CreateTween().TweenMethod(Callable.From<float>(t => impact.SetShaderParameter("elapsed", t)),
            0f, 0.32f, 0.32f).SetDelay(delay);
    }

    [HarmonyPostfix, HarmonyPatch(nameof(NCard.UpdateVisuals))]
    private static void ShowRetained(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Body is not { } body) return;
        var glow = body.GetNodeOrNull<NCardRareGlow>("KeptWeaponGlow");
        bool kept = __instance.Model is BespokeWeapon { ShouldRetainThisTurn: true } &&
            __instance.DisplayingPile == PileType.Hand && __instance.Visibility == ModelVisibility.Visible;
        if (kept && glow == null)
        {
            glow = NCardRareGlow.Create();
            if (glow == null) return;
            glow.Name = "KeptWeaponGlow";
            body.AddChild(glow);
            body.MoveChild(glow, 1);
            glow.Modulate = new Color(1.6f, 1.02f, 0.22f);
        }
        if (glow != null) glow.Visible = kept;
    }

    // UpdateVisuals can switch piles without reloading the card.
    [HarmonyPostfix, HarmonyPatch(nameof(NCard.UpdateVisuals))]
    private static void ClearImpact(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Body == null || __instance.Model is not BespokeWeapon ||
            __instance.DisplayingPile == PileType.Play || !ImpactShader.IsValueCreated) return;

        var portrait = __instance.GetNode<TextureRect>("%AncientPortrait");
        if (portrait.Material is ShaderMaterial material && material.Shader == ImpactShader.Value)
            portrait.Material = null;
    }

    // The game sizes the plaque on the next frame. Keep its localized attack/skill label.
    [HarmonyPostfix, HarmonyPatch("UpdateTypePlaque")]
    private static void ShowCardTag(NCard __instance)
    {
        if (!__instance.IsNodeReady() || __instance.Body == null) return;
        var tag = __instance.Model switch
        {
            BespokeWeapon => BespokeWeapon.TagName,
            NightmareCard => new LocString("static_hover_tips", "STSVALOMOD-NIGHTMARE_CARD.title"),
            _ => null
        };
        if (tag == null) return;
        var label = __instance.GetNode<MegaLabel>("%TypeLabel");
        label.SetTextAutoSize($"{label.Text} · {tag.GetFormattedText()}");
    }

    // Preserve Token rarity for rewards and combat. Only the view uses the Ancient layout.
    [HarmonyPostfix, HarmonyPatch("Reload")]
    private static void ShowFullArt(NCard __instance)
    {
        var card = __instance;
        if (!card.IsNodeReady() || card.Body == null || card.Model is not (BespokeWeapon or TourDeForce)) return;

        card.GetNode<Control>("%PortraitBorder").Hide();
        card.GetNode<Control>("%Portrait").Hide();
        card.GetNode<Control>("%Frame").Hide();
        card.GetNode<Control>("%TitleBanner").Hide();
        card.GetNode<Control>("%AncientBanner").Show();
        var text = card.GetNode<TextureRect>("%AncientTextBg");
        var border = card.GetNode<TextureRect>("%AncientBorder");
        var portrait = card.GetNode<TextureRect>("%AncientPortrait");
        CardModel template = card.Model.Type == CardType.Skill ? ModelDb.Card<GoldenPerimeter>() : ModelDb.Card<RoyalSalvo>();
        text.Texture = template.AncientTextBg;
        border.Texture = template.AncientBorder;
        portrait.Texture = card.Model.Portrait;
        text.Show();
        border.Show();
        portrait.Show();
        var mask = card.Visibility == ModelVisibility.Visible ? "mask" : "mask_blur";
        card.GetNode<CanvasGroup>("%PortraitCanvasGroup").Material =
            PreloadManager.Cache.GetMaterial($"res://scenes/cards/card_canvas_group_{mask}_material.tres");
    }

    [HarmonyPostfix, HarmonyPatch(nameof(NCard.SetPortraitTexture))]
    private static void ShowInspectedArt(NCard __instance, Texture2D texture)
    {
        if (!__instance.IsNodeReady() || __instance.Body == null || __instance.Model is not (BespokeWeapon or TourDeForce)) return;
        __instance.GetNode<TextureRect>("%AncientPortrait").Texture = texture;
    }
}
