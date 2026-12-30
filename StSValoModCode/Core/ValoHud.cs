using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.sts2.Core.Nodes.TopBar;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Core.Rules;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Core;

[HarmonyPatch]
internal static class ValoHud
{
    [HarmonyPostfix, HarmonyPatch(typeof(NTopBarGold), nameof(NTopBarGold.Initialize))]
    private static void AddCredits(NTopBarGold __instance, Player player)
    {
        if (player.Character is not IValoAgentCharacter) return;

        var bar = __instance.GetParent();
        var label = (Label)__instance.GetNode<Label>("%GoldLabel").Duplicate(0);
        var counter = Counter("valo_economy_power", 40, label);
        bar.AddChild(counter);
        bar.MoveChild(counter, __instance.GetIndex() + 1);
        var credits = ValoPlayerData.GetCreds(player);
        Track(counter, () => credits.Creds, value => value.ToString());
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCreatureStateDisplay), nameof(NCreatureStateDisplay.SetCreature))]
    private static void AddUltimate(NCreatureStateDisplay __instance, Creature creature)
    {
        if (creature.Player is not { Character: IValoAgentCharacter } player) return;

        var ult = ValoPlayerData.GetUlt(player);
        var label = new Label();
        label.AddThemeFontSizeOverride("font_size", 20);
        label.AddThemeColorOverride("font_color", new Color("e3d1ff"));
        label.AddThemeConstantOverride("outline_size", 5);
        label.AddThemeColorOverride("font_outline_color", new Color("081525"));
        var counter = Counter("ult_charge_power", 32, label, player.Character is Characters.Fade.FadeCharacter);
        var powers = __instance.GetNode<Control>("%PowerContainer");
        powers.AddChild(counter);
        counter.Position = new Vector2(-90, 2);
        TrackUltimate(counter, ult);

        var wind = ResourceLoader.Load<PackedScene>("wind.tscn".CharacterUiPath()).Instantiate<Control>();
        __instance.AddChild(wind);
        wind.Visible = creature.HasPower<AirbornePower>();
        creature.PowerApplied += OnPower;
        creature.PowerRemoved += OnPower;
        __instance.TreeExiting += () =>
        {
            creature.PowerApplied -= OnPower;
            creature.PowerRemoved -= OnPower;
        };

        void OnPower(MegaCrit.Sts2.Core.Models.PowerModel power)
        {
            if (power is AirbornePower) wind.Visible = creature.HasPower<AirbornePower>();
        }
    }

    private static HBoxContainer Counter(string icon, int size, Label label, bool fade = false)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        var key = fade ? "STSVALOMOD-FADE_ULT" : $"STSVALOMOD-{icon.ToUpperInvariant()}";
        row.MouseEntered += () =>
        {
            var table = fade ? "static_hover_tips" : "powers";
            var tip = new HoverTip(new LocString(table, key + ".title"), new LocString(table, key + ".description"));
            var offset = new Vector2(0, row.Size.Y + 12);
            NHoverTipSet.CreateAndShow(row, tip)?.SetAlignmentBelow(row.GlobalPosition + offset);
        };
        row.MouseExited += () => NHoverTipSet.Remove(row);
        row.AddChild(new TextureRect
        {
            Texture = ResourceLoader.Load<Texture2D>($"{icon}.png".PowerImagePath()),
            CustomMinimumSize = new Vector2(size, size),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        });
        label.Name = "Value";
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        row.AddChild(label);
        return row;
    }

    private static void Track(Control row, Func<int> read, Func<int, string> format)
    {
        var label = row.GetNode<Label>("Value");
        int last = read();
        label.Text = format(last);
        var timer = new Godot.Timer { WaitTime = 0.1, Autostart = true };
        timer.Timeout += () =>
        {
            int next = read();
            if (last == next) return;
            last = next;
            label.Text = format(next);
        };
        row.AddChild(timer);
    }

    private static void TrackUltimate(HBoxContainer row, UltChargeState ult)
    {
        var label = row.GetNode<Label>("Value");
        var icon = row.GetChild<TextureRect>(0);
        var halo = new TextureRect
        {
            Texture = icon.Texture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = new Color(0.45f, 0.85f, 1f, 0f),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }
        };
        halo.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        halo.OffsetLeft = -10;
        halo.OffsetTop = -10;
        halo.OffsetRight = 10;
        halo.OffsetBottom = 10;
        icon.AddChild(halo);

        bool wasFull = false;
        int lastCharge = -1;
        Tween? pulse = null;

        void Refresh()
        {
            int charge = ult.Charge;
            bool full = charge >= ult.Threshold;
            if (charge == lastCharge && full == wasFull) return;
            lastCharge = charge;
            label.Text = $"{charge}/{ult.Threshold}";
            if (full == wasFull) return;
            wasFull = full;
            if (full)
            {
                label.AddThemeColorOverride("font_color", new Color("fff1a8"));
                halo.Modulate = new Color(0.45f, 0.85f, 1f, 0.9f);
                pulse?.Kill();
                pulse = row.CreateTween().SetLoops();
                pulse.TweenProperty(halo, "modulate:a", 0.25f, 0.55f)
                    .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
                pulse.TweenProperty(halo, "modulate:a", 0.9f, 0.55f)
                    .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            }
            else
            {
                pulse?.Kill();
                pulse = null;
                label.AddThemeColorOverride("font_color", new Color("e3d1ff"));
                halo.Modulate = new Color(0.45f, 0.85f, 1f, 0f);
            }
        }

        Refresh();
        var timer = new Godot.Timer { WaitTime = 0.1, Autostart = true };
        timer.Timeout += Refresh;
        row.AddChild(timer);
        row.TreeExiting += () => pulse?.Kill();
    }
}
