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
        var counter = Counter("ult_charge_power", 32, label);
        var powers = __instance.GetNode<Control>("%PowerContainer");
        powers.AddChild(counter);
        counter.Position = new Vector2(-90, 2);
        Track(counter, () => ult.Charge, value => $"{value}/{ult.Threshold}");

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

    private static HBoxContainer Counter(string icon, int size, Label label)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        var key = $"STSVALOMOD-{icon.ToUpperInvariant()}";
        row.MouseEntered += () =>
        {
            var tip = new HoverTip(new LocString("powers", key + ".title"), new LocString("powers", key + ".description"));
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
}
