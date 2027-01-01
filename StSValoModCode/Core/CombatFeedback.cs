using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using StSValoMod.StSValoModCode.Characters.Fade;

namespace StSValoMod.StSValoModCode.Core;

internal static class CombatFeedback
{
    // Match the ULT voices at -19 LUFS. The loudest clip peaks at -0.9 dBTP.
    private static readonly float[] KillGainDb = [-1.5f, -2.5f, -1.9f, -1.1f, -4f];

    internal static void Kill(Player player, int count)
    {
        if (TestMode.IsOn || !LocalContext.IsMe(player) || NCombatRoom.Instance is not { } room) return;
        int tier = Math.Min(KillGainDb.Length, count) - 1;
        var path = $"res://StSValoMod/audio/kill_{tier + 1}.mp3";
        var stream = AudioStreamMP3.LoadFromBuffer(Godot.FileAccess.GetFileAsBytes(path));
        if (stream == null)
        {
            GD.PushError($"Could not load kill sound: {path}");
        }
        else
        {
            var audio = new AudioStreamPlayer { Bus = "SFX", Stream = stream, VolumeDb = KillGainDb[tier] };
            // The last kill can end the encounter before the sound finishes.
            NGame.Instance!.AddChild(audio);
            audio.Finished += audio.QueueFree;
            audio.Play();
        }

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
                    tier == KillGainDb.Length - 1 ? Colors.Gold : Colors.Aquamarine, 7, true);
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
