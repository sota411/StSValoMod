using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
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
    private static void ShowIntel(NMapPoint __instance)
    {
        if (__instance.State == MapPointState.Traveled) return;
        if (Traverse.Create(__instance).Field("_runState").GetValue<IRunState>() is not { } runState) return;
        var player = LocalContext.GetMe(runState);
        if (player == null) return;
        int intel = ValoPlayerData.GetIntel(player);
        HoverTip? tip = __instance.Point.PointType switch
        {
            MapPointType.Unknown when (intel & ValoPlayerData.IntelMap) != 0 => EventRelicsTip(player),
            MapPointType.Treasure when (intel & ValoPlayerData.IntelMap) != 0 => TreasureRelicsTip(runState),
            MapPointType.Monster when (intel & ValoPlayerData.IntelInfo) != 0 => EnemiesTip(runState),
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
            description.Add(name, bag.PullFromFront(rarity, runState)?.Title.GetFormattedText() ?? "—");
        return new HoverTip(Loc($"{key}_title"), description) { ShouldOverrideTextOverflow = true };
    }

    private static HoverTip EnemiesTip(IRunState runState)
    {
        var enemies = runState.Act.GetRoomsDebug().normalEncounters
            .SelectMany(e => e.AllPossibleMonsters)
            .DistinctBy(m => m.Id)
            .Select(m => m.Title.GetFormattedText());
        var description = Loc("enemies_description");
        description.Add("Enemies", string.Join(Loc("enemies_separator").GetFormattedText(), enemies));
        return new HoverTip(Loc("enemies_title"), description);
    }

    private static LocString Loc(string key) => new("events", LocPrefix + key);
}
