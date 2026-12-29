using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;

using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Jett;

namespace StSValoMod.StSValoModCode.Core;

[HarmonyPatch]
internal sealed class AgentMotion
{
    private static readonly ConditionalWeakTable<Creature, AgentMotion> Active = new();
    private readonly Node2D _rig;
    private readonly ShaderMaterial[] _parts;
    private readonly Dictionary<string, Tween> _tracks = [];
    private Action? _restorePose;

    private AgentMotion(Node2D rig)
    {
        _rig = rig;
        _parts = rig.GetChildren().OfType<MeshInstance2D>()
            .Select(mesh => (ShaderMaterial)mesh.Material).ToArray();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
    private static void Attach(NCreature __instance)
    {
        var creature = __instance.Entity;
        if (creature.Player?.Character is not (JettCharacter or ChamberCharacter)) return;

        var motion = new AgentMotion(__instance.Visuals.GetNode<Node2D>("%Visuals"));
        Active.AddOrUpdate(creature, motion);
        if (creature.Player.Character is JettCharacter)
        {
            creature.PowerApplied += motion.OnApplied;
            creature.PowerRemoved += motion.OnRemoved;
            motion.Set("airborne", creature.HasPower<AirbornePower>() ? 1f : 0f);
            motion.Set("blades", creature.HasPower<BladeStormStancePower>() ? 1f : 0f);
        }
        motion.Set("ult", 0f);
        creature.Died += motion.OnDied;
        creature.CurrentHpChanged += motion.OnHpChanged;
        if (creature.IsDead && creature.Player.RunState.Players.Count > 1)
            motion._restorePose = AgentFall.Play(motion._rig, creature.Player.Character is ChamberCharacter, immediate: true);
        __instance.TreeExiting += () =>
        {
            creature.PowerApplied -= motion.OnApplied;
            creature.PowerRemoved -= motion.OnRemoved;
            creature.Died -= motion.OnDied;
            creature.CurrentHpChanged -= motion.OnHpChanged;
            if (Active.TryGetValue(creature, out var current) && current == motion)
                Active.Remove(creature);
        };
    }

    private void OnDied(Creature creature)
    {
        if (creature.Player?.RunState is { Players.Count: > 1 } or { CurrentRoom.IsVictoryRoom: true })
            _restorePose ??= AgentFall.Play(_rig, creature.Player.Character is ChamberCharacter);
    }

    private void OnHpChanged(int previous, int current)
    {
        // Direct HP changes can revive a player without raising Creature.Revived.
        if (previous > 0 || current <= 0) return;
        _restorePose?.Invoke();
        _restorePose = null;
    }

    internal static void Attack(Creature creature)
    {
        if (Active.TryGetValue(creature, out var motion))
            motion.Pulse("strike", 0.13, 0.29);
    }

    internal static void Hit(Creature creature, bool blocked)
    {
        if (Active.TryGetValue(creature, out var motion))
            motion.Pulse("recoil", 0.07, 0.26, blocked ? 0.32f : 1f);
    }

    internal static void Ultimate(Creature creature)
    {
        if (!Active.TryGetValue(creature, out var motion)) return;
        var tween = motion.Track("ult");
        tween.TweenMethod(motion.Setter("ult"), 0f, 1f, 0.12);
        tween.TweenMethod(motion.Setter("ult"), 1f, 0f, 0.85).SetEase(Tween.EaseType.In);
    }

    private void OnApplied(PowerModel power)
    {
        if (power is AirbornePower)
        {
            Stop("landing");
            Set("landing", 0);
            Track("airborne").TweenMethod(Setter("airborne"), Value("airborne"), 1f, 0.32);
        }
        if (power is BladeStormStancePower)
            Track("blades").TweenMethod(Setter("blades"), Value("blades"), 1f, 0.22);
    }

    private void OnRemoved(PowerModel power)
    {
        if (power is AirbornePower)
        {
            var descent = Track("airborne");
            descent.TweenMethod(Setter("airborne"), Value("airborne"), 0f, 0.24).SetEase(Tween.EaseType.In);
            descent.TweenCallback(Callable.From(() => Pulse("landing", 0.07, 0.19)));
        }
        if (power is BladeStormStancePower)
            Track("blades").TweenMethod(Setter("blades"), Value("blades"), 0f, 0.2);
    }

    private void Pulse(string name, double rise, double fall, float peak = 1f)
    {
        var tween = Track(name);
        tween.TweenMethod(Setter(name), Value(name), peak, rise);
        tween.TweenMethod(Setter(name), peak, 0f, fall);
    }

    private void Stop(string name)
    {
        if (_tracks.Remove(name, out var previous) && previous.IsValid()) previous.Kill();
    }

    private Tween Track(string name)
    {
        Stop(name);
        var tween = _rig.CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        _tracks[name] = tween;
        return tween;
    }

    private float Value(string name) => _parts[0].GetShaderParameter(name).AsSingle();
    private Callable Setter(string name) => Callable.From<float>(value => Set(name, value));

    private void Set(string name, float value)
    {
        foreach (var part in _parts) part.SetShaderParameter(name, value);
    }
}
