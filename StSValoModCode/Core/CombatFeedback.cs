using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Fade;

namespace StSValoMod.StSValoModCode.Core;

internal static class CombatFeedback
{
    private static readonly string[] Streaks = ["KILL", "DOUBLE KILL", "TRIPLE KILL", "QUADRA KILL", "ACE"];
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
        int tier = Math.Min(Streaks.Length, count) - 1;
        var audio = new AudioStreamPlayer
        {
            Bus = "SFX", Stream = Chime.Value, VolumeDb = -8,
            PitchScale = new[] { 1f, 1.125f, 1.25f, 1.5f, 2f }[tier]
        };
        room.AddChild(audio);
        audio.Finished += audio.QueueFree;
        audio.Play();

        var parent = room.Ui;
        var label = parent.GetNodeOrNull<Label>("ValoStreak");
        if (label != null)
        {
            parent.RemoveChild(label);
            label.QueueFree();
        }
        var color = new Color(player.Character switch
        {
            FadeCharacter => "ee94ff", ChamberCharacter => "ffce67", _ => "75ffeb"
        });
        label = new Label
        {
            Name = "ValoStreak", Text = Streaks[tier] + "\n" + new string('◆', tier + 1),
            MouseFilter = Control.MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        label.AddThemeFontSizeOverride("font_size", 30);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", new Color("091122"));
        label.AddThemeConstantOverride("outline_size", 9);
        parent.AddChild(label);
        label.SetAnchorsPreset(Control.LayoutPreset.Center);
        label.SetOffsetsPreset(Control.LayoutPreset.Center);
        label.Position = parent.Size * new Vector2(0.5f, 0.62f) - label.Size / 2;
        label.PivotOffset = label.Size / 2;
        label.Scale = Vector2.One * 1.35f;
        var tween = label.CreateTween();
        tween.TweenProperty(label, "scale", Vector2.One, 0.15).SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(label, "modulate:a", 0f, 0.25).SetDelay(0.55);
        tween.TweenCallback(Callable.From(label.QueueFree));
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
            var start = local * source.VfxSpawnPosition;
            foreach (var enemy in enemies)
            {
                if (FadeCombat.TrailAmount(player, enemy) != high || room.GetCreatureNode(enemy) is not { } target) continue;
                var end = local * target.VfxSpawnPosition;
                var curve = new Curve2D();
                curve.AddPoint(start, default, new Vector2((end.X - start.X) * 0.32f, 90));
                curve.AddPoint(end, new Vector2((start.X - end.X) * 0.32f, -55));
                var line = curve.GetBakedPoints();
                ink.DrawPolyline(line, new Color("220d39aa"), 6, true);
                ink.DrawPolyline(line, new Color("c975f4cd"), 2, true);
            }
        };
        var timer = new Godot.Timer { WaitTime = 0.1, Autostart = true };
        timer.Timeout += ink.QueueRedraw;
        ink.AddChild(timer);
    }
}
