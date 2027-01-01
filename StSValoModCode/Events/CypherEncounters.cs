using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Modifiers;
using MegaCrit.Sts2.Core.Odds;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace StSValoMod.StSValoModCode.Events;

internal static class CypherEncounters
{
    // The game selects the encounter by visit count, then rolls its slots on the destination floor.
    public static IEnumerable<(List<MapPoint[]> Paths, MonsterModel[] Monsters)> Preview(
        IRunState run, MapPoint target, bool travelable)
    {
        var rooms = run.Act.GetRoomsDebug();
        bool elite = target.PointType == MapPointType.Elite;
        var encounters = elite ? rooms.eliteEncounters : rooms.normalEncounters;
        int visited = elite ? rooms.eliteEncountersVisited : rooms.normalEncountersVisited;
        var start = run.CurrentMapPoint ?? run.Map.StartingMapPoint;
        var ancestors = target.GetAllAncestors();
        var path = new List<MapPoint> { start };

        IEnumerable<MapPoint[]> Paths(MapPoint point)
        {
            if (point == target)
            {
                yield return path.ToArray();
                yield break;
            }
            foreach (var child in point.Children.Where(ancestors.Contains).OrderBy(p => p.coord.col))
            {
                path.Add(child);
                foreach (var route in Paths(child)) yield return route;
                path.RemoveAt(path.Count - 1);
            }
        }

        var paths = travelable ? new[] { new[] { start, target } } : Paths(start);
        var type = elite ? RoomType.Elite : RoomType.Monster;
        foreach (var group in paths.GroupBy(p => (Index: (visited + CountBefore(run, p, type)) % encounters.Count,
                     Floor: run.TotalFloor + p.Length - 1)))
        {
            var encounter = encounters[group.Key.Index].ToMutable();
            encounter.DebugSetRng(run.Rng.Seed + (ulong)group.Key.Floor + StringHelper.GetDeterministicHashCode(encounter.Id.Entry));
            encounter.GenerateMonstersWithSlots(run);
            // Some skins depend on the slot. Creating a detached creature avoids live combat rolls.
            foreach (var (monster, slot) in encounter.MonstersWithSlots)
                _ = new Creature(monster, CombatSide.Enemy, slot);
            yield return (group.ToList(), encounter.MonstersWithSlots.Select(slot => slot.Item1).ToArray());
        }
    }

    private static int CountBefore(IRunState run, MapPoint[] path, RoomType type)
    {
        // Unknown rooms advance the same encounter queues. Replay their rolls on a private copy.
        UnknownMapPointOdds? odds = null;
        bool shop = run.CurrentMapPointHistoryEntry?.HasRoomOfType(RoomType.Shop) == true;
        int count = 0;
        for (int i = 1; i < path.Length - 1; i++)
        {
            var point = path[i];
            RoomType room;
            if (point.PointType == MapPointType.Unknown)
            {
                if (odds == null)
                {
                    var rng = new Rng(run.Rng.UnknownMapPoint.ToSerializable());
                    odds = RunOddsSet.FromSerializable(run.Odds.ToSerializable(), rng).UnknownMapPoint;
                    if (run.Modifiers.OfType<DeadlyEvents>().Any()) odds.SetBaseOdds(RoomType.Elite, 0.1f);
                }
                var blacklist = RunManager.BuildRoomTypeBlacklist(null, point.Children);
                if (shop) blacklist.Add(RoomType.Shop);
                room = odds.Roll(blacklist, run);
            }
            else
            {
                room = point.PointType switch
                {
                    MapPointType.Monster => RoomType.Monster,
                    MapPointType.Elite => RoomType.Elite,
                    MapPointType.Shop => RoomType.Shop,
                    _ => RoomType.Unassigned
                };
            }
            if (room == type) count++;
            shop = room == RoomType.Shop;
        }
        return count;
    }
}
