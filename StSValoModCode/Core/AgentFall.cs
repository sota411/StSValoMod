using Godot;

namespace StSValoMod.StSValoModCode.Core;

internal static class AgentFall
{
    // Ground anchors keep the boots, then the knees, planted.
    private static readonly (double Time, int X, int Y)[] JettPoses =
    [
        (0.00, 201, 409), (0.10, 182, 409), (0.19, 156, 410),
        (0.26, 163, 401), (0.39, 139, 400), (0.47, 119, 395),
        (0.55, 119, 369), (0.62, 104, 369), (0.75, 102, 368)
    ];

    private static readonly (double Time, int X, int Y)[] FadePoses =
    [
        (0.00, 240, 479), (0.10, 225, 479), (0.19, 212, 479),
        (0.26, 213, 479), (0.39, 201, 479), (0.47, 188, 479),
        (0.55, 178, 479), (0.62, 166, 479), (0.75, 146, 479)
    ];

    private static readonly (double Time, int X, int Y)[] ClovePoses =
    [
        (0.00, 235, 478), (0.10, 212, 478), (0.19, 206, 478),
        (0.26, 214, 478), (0.39, 204, 478), (0.47, 186, 477),
        (0.55, 178, 477), (0.62, 172, 478), (0.75, 152, 478)
    ];

    private static readonly (double Time, int X, int Y)[] ChamberPoses =
    [
        (0.00, 251, 464), (0.10, 226, 464), (0.19, 209, 464),
        (0.26, 224, 463), (0.39, 200, 461), (0.47, 161, 459),
        (0.55, 160, 422), (0.62, 143, 414), (0.75, 126, 412)
    ];

    public static Action? Play(Node2D rig, bool chamber, bool immediate = false)
    {
        bool clove = rig.IsInGroup("CloveRig");
        bool fade = rig.IsInGroup("FadeRig");
        var poses = clove ? ClovePoses : fade ? FadePoses : chamber ? ChamberPoses : JettPoses;
        var file = clove ? "clove_fall.png" : fade ? "fade_fall.png" : chamber ? "chamber_fall.png" : "jett_fall.png";
        var sheet = ResourceLoader.Load<Texture2D>($"res://StSValoMod/images/charui/{file}");
        if (sheet == null)
        {
            GD.PushError($"Could not load {file}.");
            return null;
        }

        var sprite = new Sprite2D
        {
            Texture = sheet, Hframes = 3, Vframes = 3, Centered = false,
            Scale = Vector2.One * (chamber || fade || clove ? 0.74f : 0.8f)
        };
        rig.AddChild(sprite);
        var parts = rig.GetChildren().OfType<MeshInstance2D>().Where(part => part.Visible).ToArray();
        foreach (var part in parts)
            part.Hide();

        var shadow = rig.GetNode<Sprite2D>("Shadow");
        var originalShadow = shadow.Transform;
        var tween = rig.CreateTween().SetParallel();
        tween.TweenProperty(shadow, "position:x", 72f, 0.36).SetDelay(0.26);
        tween.TweenProperty(shadow, "scale:x", 1.55f, 0.36).SetDelay(0.26);
        for (int i = 0; i < poses.Length; i++)
        {
            int frame = i;
            var pose = poses[i];
            tween.TweenCallback(Callable.From(() =>
            {
                sprite.Frame = frame;
                sprite.Offset = new Vector2(-pose.X, -pose.Y);
            })).SetDelay(pose.Time);
        }
        if (immediate) tween.CustomStep(poses[^1].Time + 0.01);

        return () =>
        {
            if (tween.IsValid()) tween.Kill();
            sprite.Hide();
            sprite.QueueFree();
            shadow.Transform = originalShadow;
            foreach (var part in parts)
                part.Show();
        };
    }
}
