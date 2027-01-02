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
        bool isFade = player.Character is Characters.Fade.FadeCharacter;
        bool isClove = player.Character is Characters.Clove.CloveCharacter;
        var counter = Counter("ult_charge_power", 0, null, isFade ? "STSVALOMOD-FADE_ULT" : isClove ? "STSVALOMOD-CLOVE_ULT" : null);
        counter.Name = "UltDiamonds";
        var powers = __instance.GetNode<Control>("%PowerContainer");
        powers.AddChild(counter);
        counter.Position = new Vector2(-ult.Threshold * 15 - 8, 6);
        TrackUltimate(counter, ult, isClove);
        CombatFeedback.AttachTrail(__instance, player);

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

    private static HBoxContainer Counter(string icon, int size, Label? label, string? tipOverride = null)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        var key = tipOverride ?? $"STSVALOMOD-{icon.ToUpperInvariant()}";
        row.MouseEntered += () =>
        {
            var table = tipOverride != null ? "static_hover_tips" : "powers";
            var tip = new HoverTip(new LocString(table, key + ".title"), new LocString(table, key + ".description"));
            var offset = new Vector2(0, row.Size.Y + 12);
            NHoverTipSet.CreateAndShow(row, tip)?.SetAlignmentBelow(row.GlobalPosition + offset);
        };
        row.MouseExited += () => NHoverTipSet.Remove(row);
        if (label == null) return row;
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

    private static void TrackUltimate(HBoxContainer row, UltChargeState ult, bool clove = false)
    {
        var meter = new Control
        {
            CustomMinimumSize = new Vector2(15 * ult.Threshold, 24),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        row.AddChild(meter);
        int charge = ult.Charge;
        meter.Draw += () =>
        {
            for (int i = 0; i < ult.Threshold; i++)
            {
                var center = new Vector2(8 + i * 15, 12);
                bool filled = i < charge;
                var color = clove
                    ? (charge == ult.Threshold ? new Color("5eead4") : new Color("ec4899"))
                    : (charge == ult.Threshold ? new Color("ffe78c") : new Color("80fff0"));
                Vector2[] diamond = [center + Vector2.Up * 9, center + Vector2.Right * 6,
                    center + Vector2.Down * 9, center + Vector2.Left * 6];
                if (filled) meter.DrawCircle(center, 10, new Color(color, 0.22f));
                meter.DrawColoredPolygon(diamond, filled ? color : new Color("0c1d29"));
                Vector2[] rim = [..diamond, diamond[0]];
                meter.DrawPolyline(rim, new Color("06121b"), 3f, true);
                meter.DrawPolyline(rim, filled ? Colors.White : new Color("93a4ad"), 1.3f, true);
            }
        };
        var timer = new Godot.Timer { WaitTime = 0.08, Autostart = true };
        timer.Timeout += () =>
        {
            if (charge == ult.Charge) return;
            charge = ult.Charge;
            meter.QueueRedraw();
        };
        row.AddChild(timer);
    }
}
