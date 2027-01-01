using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Events;

[HarmonyPatch(typeof(NMapPoint))]
internal static class CypherMapIntel
{
    private const string LocPrefix = "STSVALOMOD-VALO_CYPHER.intel.";

    [HarmonyPostfix, HarmonyPatch("OnFocus")]
    private static void ShowIntel(NMapPoint __instance, IRunState ____runState)
    {
        if (__instance.State == MapPointState.Traveled) return;
        var runState = ____runState;
        var player = LocalContext.GetMe(runState);
        if (player == null) return;
        int intel = ValoPlayerData.GetIntel(player);
        var point = __instance.Point;
        if (point.PointType is MapPointType.Monster or MapPointType.Elite && (intel & ValoPlayerData.IntelInfo) != 0)
        {
            ShowEnemies(__instance, runState);
            return;
        }
        HoverTip? tip = __instance.Point.PointType switch
        {
            MapPointType.Unknown when (intel & ValoPlayerData.IntelMap) != 0 => EventRelicsTip(player),
            MapPointType.Treasure when (intel & ValoPlayerData.IntelMap) != 0 => TreasureRelicsTip(runState),
            _ => null
        };
        if (tip is not { } hoverTip) return;
        var shown = NHoverTipSet.CreateAndShow(__instance, hoverTip);
        if (shown == null) return;
        Callable.From(() => shown.SetAlignment(__instance, HoverTip.GetHoverTipAlignment(__instance))).CallDeferred();
    }

    private static HoverTip EventRelicsTip(Player player) => RelicsTip("event", player.RelicGrabBag, player.RunState);

    private static HoverTip TreasureRelicsTip(IRunState runState) => RelicsTip("treasure", runState.SharedRelicGrabBag, runState);

    private static HoverTip RelicsTip(string key, RelicGrabBag source, IRunState runState)
    {
        // Clone the bag so previewing candidates never consumes the real reward.
        var bag = RelicGrabBag.FromSerializable(source.ToSerializable());
        var description = Loc($"{key}_description");
        var rarities = new[] { ("Common", RelicRarity.Common), ("Uncommon", RelicRarity.Uncommon), ("Rare", RelicRarity.Rare) };
        foreach (var (name, rarity) in rarities)
        {
            var relic = bag.PullFromFront(rarity, runState);
            description.Add(name, relic == null ? "—" : $"[img=48x48]{relic.PackedIconPath}[/img] {relic.Title.GetFormattedText()}");
        }
        return new HoverTip(Loc($"{key}_title"), description) { ShouldOverrideTextOverflow = true };
    }

    private static void ShowEnemies(NMapPoint owner, IRunState run)
    {
        var groups = CypherEncounters.Preview(run, owner.Point, owner.State == MapPointState.Travelable).ToList();
        if (groups.Count == 0) return;
        var shown = NHoverTipSet.CreateAndShow(owner, new HoverTip(Loc(groups.Count > 1 ? "routes_title" : "enemies_title"), ""));
        if (shown == null) return;
        var flow = shown.GetNode<VFlowContainer>("textHoverTipContainer");
        var panel = flow.GetChild<Control>(0);
        var label = panel.GetNode<RichTextLabel>("%Description");
        var box = label.GetParent();
        foreach (var (paths, monsters) in groups)
        {
            if (groups.Count > 1)
            {
                var route = (RichTextLabel)label.Duplicate();
                route.Text = "[blue]" + string.Join("\n", paths.Select(Route).Distinct()) + "[/blue]";
                box.AddChild(route);
            }
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            box.AddChild(row);
            int size = System.Math.Min(groups.Count > 3 ? 64 : 102, 300 / monsters.Length);
            foreach (var monster in monsters) AddMonster(row, monster, size);
            var names = (RichTextLabel)label.Duplicate();
            names.Text = string.Join("\n", monsters.GroupBy(m => m.Id)
                .Select(g => g.First().Title.GetFormattedText() + (g.Count() > 1 ? $" ×{g.Count()}" : "")));
            box.AddChild(names);
        }
        label.Hide();
        // Native tips measure the text before the monster rows enter the layout.
        panel.Resized += () =>
        {
            float height = shown.GetViewportRect().Size.Y - 90;
            flow.Size = panel.Size;
            flow.Scale = Vector2.One * Mathf.Min(1, height / panel.Size.Y);
            shown.SetAlignment(owner, HoverTip.GetHoverTipAlignment(owner));
            if (flow.Scale.Y < 1) flow.GlobalPosition = new Vector2(flow.GlobalPosition.X, 80);
        };
    }

    private static string Route(MapPoint[] path)
    {
        var turns = new List<string>();
        for (int i = 1; i < path.Length; i++)
        {
            var children = path[i - 1].Children;
            if (children.Count < 2) continue;
            int index = children.Count(c => c.coord.col < path[i].coord.col);
            string direction = index == 0 ? "left" : index == children.Count - 1 ? "right" : "middle";
            turns.Add(Loc(direction).GetFormattedText());
        }
        return string.Join(" → ", turns);
    }

    private static void AddMonster(HBoxContainer row, MonsterModel monster, int size)
    {
        var slot = new Control { CustomMinimumSize = Vector2.One * size, ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddChild(slot);
        var visual = monster.CreateVisuals();
        slot.AddChild(visual);
        monster.Rng = new MegaCrit.Sts2.Core.Random.Rng(0);
        if (visual.SpineBody != null) monster.GenerateAnimator(visual.SpineBody);
        visual.SetUpSkin(monster);
        visual.UpdatePhobiaMode(monster);
        var bounds = visual.Bounds.GetRect();
        float scale = size * 0.86f / Mathf.Max(bounds.Size.X, bounds.Size.Y);
        visual.Scale = Vector2.One * scale;
        visual.Position = Vector2.One * (size / 2f) - bounds.GetCenter() * scale;
    }

    private static LocString Loc(string key) => new("events", LocPrefix + key);
}
