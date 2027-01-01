using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using StSValoMod.StSValoModCode.Characters.Fade;

namespace StSValoMod.StSValoModCode.Core;

internal static class CombatFeedback
{
    private static readonly float[] Pitches = [1f, 1.125f, 1.25f, 1.5f, 2f];
    private static readonly Lazy<AudioStreamWav> Chime = new(CreateChime);

    private static AudioStreamWav CreateChime()
    {
        const int rate = 24000;
        byte[] data = new byte[rate / 2];
        for (int i = 0; i < data.Length / 2; i++)
        {
            double t = (double)i / rate;
            double phase = Math.Tau * 523.25 * t;
            double sample = (Math.Sin(phase) + 0.4 * Math.Sin(phase * 2.01)) * Math.Exp(-22 * t) * Math.Min(1, t * 400);
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(2 * i), (short)(19000 * sample));
        }
        return new AudioStreamWav { MixRate = rate, Format = AudioStreamWav.FormatEnum.Format16Bits, Data = data };
    }

    internal static void Kill(Player player, int count)
    {
        if (TestMode.IsOn || !LocalContext.IsMe(player) || NCombatRoom.Instance is not { } room) return;
        int tier = Math.Min(Pitches.Length, count) - 1;
        var audio = new AudioStreamPlayer
        {
            Bus = "SFX", Stream = Chime.Value, VolumeDb = -8,
            PitchScale = Pitches[tier]
        };
        room.AddChild(audio);
        audio.Finished += audio.QueueFree;
        audio.Play();

        var parent = room.Ui;
        if (parent.GetNodeOrNull<Control>("ValoStreak") is { } previous)
        {
            parent.RemoveChild(previous);
            previous.QueueFree();
        }
        var medal = new TextureRect
        {
            Name = "ValoStreak", MouseFilter = Control.MouseFilterEnum.Ignore,
            Texture = ResourceLoader.Load<Texture2D>("res://StSValoMod/images/charui/kill_medal.png"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = Vector2.One * 148
        };
        parent.AddChild(medal);
        medal.PivotOffset = medal.Size / 2;
        medal.Position = parent.Size * new Vector2(0.5f, 0.64f) - medal.PivotOffset;
        medal.Draw += () =>
        {
            for (int i = 0; i <= tier; i++)
            {
                float angle = Mathf.Pi / 2 + (i - tier * 0.5f) * 0.34f;
                medal.DrawArc(medal.PivotOffset, 79, angle - 0.135f, angle + 0.135f, 12, Colors.Black, 12, true);
                medal.DrawArc(medal.PivotOffset, 79, angle - 0.12f, angle + 0.12f, 12,
                    tier == Pitches.Length - 1 ? Colors.Gold : Colors.Aquamarine, 7, true);
            }
        };
        medal.Scale = Vector2.One * 1.35f;
        var tween = medal.CreateTween();
        tween.TweenProperty(medal, "scale", Vector2.One, 0.15).SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(medal, "modulate:a", 0f, 0.25).SetDelay(0.55);
        tween.TweenCallback(Callable.From(medal.QueueFree));
    }

    internal static void AttachTrail(Control display, Player player)
    {
        if (player.Character is not FadeCharacter || !LocalContext.IsMe(player)) return;
        var ink = new Control { Name = "TrailThread", MouseFilter = Control.MouseFilterEnum.Ignore };
        display.AddChild(ink);
        ink.Draw += () =>
        {
            if (player.Creature.CombatState == null || !player.Creature.IsAlive ||
                NCombatRoom.Instance is not { } room || room.GetCreatureNode(player.Creature) is not { } source) return;
            var enemies = FadeCombat.Enemies(player);
            if (enemies.Length == 0) return;
            int high = enemies.Max(e => FadeCombat.TrailAmount(player, e));
            if (high == 0) return;
            var local = ink.GetGlobalTransform().AffineInverse();
            var start = local * source.GetBottomOfHitbox() + Vector2.Up * 18;
            foreach (var enemy in enemies)
            {
                if (FadeCombat.TrailAmount(player, enemy) != high || room.GetCreatureNode(enemy) is not { } target) continue;
                var end = local * target.GetBottomOfHitbox() + Vector2.Up * 18;
                float time = Time.GetTicksMsec() * 0.004f;
                var path = new Vector2[49];
                for (int strand = -1; strand <= 1; strand++)
                {
                    for (int i = 0; i < path.Length; i++)
                    {
                        float t = i / 48f;
                        float wave = Mathf.Sin(t * 24 - time + strand * 2);
                        float offset = Mathf.Sin(t * Mathf.Pi) * (wave * 7 + strand * 10 + Mathf.Sin(t * 9) * 8);
                        path[i] = start.Lerp(end, t) + Vector2.Down * offset;
                    }
                    ink.DrawPolyline(path, new Color("09091c"), strand == 0 ? 12 : 5, true);
                    ink.DrawPolyline(path, new Color("3444aa"), strand == 0 ? 4 : 1.5f, true);
                    for (int i = 0; i < 4; i++)
                    {
                        int at = ((int)(time * 4) + i * 12 + strand * 3 + 48) % 48;
                        ink.DrawCircle(path[at], strand == 0 ? 4 : 2, new Color("79dfff"));
                    }
                }
            }
        };
        var timer = new Godot.Timer { WaitTime = 0.05, Autostart = true };
        timer.Timeout += ink.QueueRedraw;
        ink.AddChild(timer);
    }
}
