using StSValoMod.StSValoModCode.Characters.Fade;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;

using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Clove;
using StSValoMod.StSValoModCode.Characters.Jett;

namespace StSValoMod.StSValoModCode.Core;

[HarmonyPatch]
internal sealed class AgentMotion
{
    private const string CloveNormalTexturePath = "res://StSValoMod/images/charui/clove_full.png";
    private const string CloveNdyTexturePath = "res://StSValoMod/images/charui/clove_ndy.png";
    private static readonly ConditionalWeakTable<Creature, AgentMotion> Active = new();
    private readonly Node2D _rig;
    private readonly bool _chamber;
    private readonly bool _clove;
    private readonly ShaderMaterial[] _parts;
    private readonly MeshInstance2D? _cloveBody;
    private readonly Texture2D? _cloveNormalTex;
    private readonly Texture2D? _cloveNdyTex;
    private readonly Dictionary<string, Tween> _tracks = [];
    private Action? _restorePose;

    private AgentMotion(Node2D rig, bool chamber, bool clove)
    {
        _rig = rig;
        _chamber = chamber;
        _clove = clove;
        _parts = rig.GetChildren().OfType<MeshInstance2D>()
            .Select(mesh => (ShaderMaterial)mesh.Material).ToArray();
        if (_clove)
        {
            _cloveBody = rig.GetNodeOrNull<MeshInstance2D>("Body");
            _cloveNormalTex = ResourceLoader.Load<Texture2D>(CloveNormalTexturePath);
            _cloveNdyTex = ResourceLoader.Load<Texture2D>(CloveNdyTexturePath);
            if (_cloveNormalTex == null) GD.PushError($"Missing Clove portrait: {CloveNormalTexturePath}");
            if (_cloveNdyTex == null) GD.PushError($"Missing Clove NDY portrait: {CloveNdyTexturePath}");
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
    private static void Attach(NCreature __instance)
    {
        var creature = __instance.Entity;
        if (creature.Player?.Character is not (JettCharacter or ChamberCharacter or FadeCharacter or CloveCharacter)) return;

        bool isChamber = creature.Player.Character is ChamberCharacter;
        bool isClove = creature.Player.Character is CloveCharacter;
        var motion = new AgentMotion(__instance.Visuals.GetNode<Node2D>("%Visuals"), isChamber, isClove);
        Active.AddOrUpdate(creature, motion);
        if (creature.Player.Character is JettCharacter)
        {
            creature.PowerApplied += motion.OnApplied;
            creature.PowerRemoved += motion.OnRemoved;
            motion.Set("airborne", creature.HasPower<AirbornePower>() ? 1f : 0f);
            motion.Set("blades", creature.HasPower<BladeStormStancePower>() ? 1f : 0f);
        }
        else if (isClove)
        {
            creature.PowerApplied += motion.OnApplied;
            creature.PowerRemoved += motion.OnRemoved;
            motion.ApplyCloveForm(creature.HasPower<NotDeadYetPower>(), immediate: true);
        }
        motion.Set("ult", 0f);
        creature.Died += motion.OnDied;
        creature.CurrentHpChanged += motion.OnHpChanged;
        if (creature.IsDead)
            motion._restorePose = AgentFall.Play(motion._rig, motion._chamber, immediate: true);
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

    private void OnDied(Creature creature) => Fall();

    private void Fall() => _restorePose ??= AgentFall.Play(_rig, _chamber);

    private void OnHpChanged(int previous, int current)
    {
        // Synchronized HP updates may arrive without a death or revival event.
        if (current <= 0)
        {
            Fall();
            return;
        }
        if (previous > 0) return;
        _restorePose?.Invoke();
        _restorePose = null;
    }

    internal static void Attack(Creature creature)
    {
        if (!Active.TryGetValue(creature, out var motion)) return;
        if (!motion._chamber)
        {
            var swing = motion.Track("strike");
            var strike = motion.Setter("strike");
            swing.TweenMethod(strike, motion.Value("strike"), -0.32f, 0.08);
            swing.TweenMethod(strike, -0.32f, 1f, 0.12);
            swing.TweenMethod(strike, 1f, 0f, 0.31).SetEase(Tween.EaseType.InOut);
            return;
        }
        var shot = motion.Track("strike");
        shot.TweenMethod(motion.Setter("strike"), motion.Value("strike"), 1f, 0.22);
        motion.HoldAndRecover(shot);
    }

    private void HoldAndRecover(Tween shot)
    {
        shot.TweenCallback(Callable.From(() => Pulse("kick", 0.065, 0.21)));
        shot.TweenInterval(0.28);
        shot.TweenMethod(Setter("strike"), 1f, 0f, 0.46).SetEase(Tween.EaseType.InOut);
    }

    internal static async Task Intercept(Creature owner, Creature enemy)
    {
        if (!Active.TryGetValue(owner, out var motion) || !motion._chamber) return;
        motion.Track("strike").TweenMethod(motion.Setter("strike"), motion.Value("strike"), 0.6f, 0.15);
        await Cmd.CustomScaledWait(0.2f, 0.32f);
        if (!Active.TryGetValue(owner, out var current) || current != motion) return;
        var shot = motion.Track("strike");
        motion.Set("strike", 1f);
        motion.HoldAndRecover(shot);
        if (enemy.GetCreatureNode() is { } target)
            motion.TraceShot(target.VfxSpawnPosition);
    }

    private void TraceShot(Vector2 target)
    {
        // Muzzle in the firing frame, transformed by chamber_pose.gdshader.
        var tracer = new Line2D
        {
            Points = [new Vector2(160, -292), _rig.ToLocal(target)],
            Width = 5,
            DefaultColor = new Color("ffcb52"),
            Antialiased = true,
            ZIndex = 1
        };
        _rig.AddChild(tracer);
        var fade = tracer.CreateTween().SetParallel();
        fade.TweenProperty(tracer, "width", 0f, 0.32);
        fade.TweenProperty(tracer, "modulate:a", 0f, 0.32);
        fade.Chain().TweenCallback(Callable.From(tracer.QueueFree));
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
        if (_clove && power is NotDeadYetPower)
            ApplyCloveForm(suspended: true, immediate: false);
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
        if (_clove && power is NotDeadYetPower)
            ApplyCloveForm(suspended: false, immediate: false);
    }

    private void ApplyCloveForm(bool suspended, bool immediate)
    {
        if (_cloveBody != null)
        {
            var target = suspended ? _cloveNdyTex : _cloveNormalTex;
            if (target != null) _cloveBody.Texture = target;
        }
        Set("ndy_mode", suspended ? 1f : 0f);
        if (immediate)
            Set("spectral", suspended ? 1f : 0f);
        else
            Track("spectral").TweenMethod(Setter("spectral"), Value("spectral"), suspended ? 1f : 0f, suspended ? 0.25 : 0.3);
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
