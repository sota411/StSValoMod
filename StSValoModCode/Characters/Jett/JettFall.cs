using Godot;

namespace StSValoMod.StSValoModCode.Characters.Jett;

internal static class JettFall
{
    // Ground anchors in each 418px cell keep the boots, then the knees, planted.
    private static readonly (double Time, int X, int Y)[] Poses =
    [
        (0.00, 201, 409), (0.10, 182, 409), (0.19, 156, 410),
        (0.26, 163, 401), (0.39, 139, 400), (0.47, 119, 395),
        (0.55, 119, 369), (0.62, 104, 369), (0.75, 102, 368)
    ];

    public static Action? Play(Node2D rig, bool immediate = false)
    {
        var sheet = ResourceLoader.Load<Texture2D>("res://StSValoMod/images/charui/jett_fall.png");
        if (sheet == null)
        {
            GD.PushError("Could not load the Jett fall animation.");
            return null;
        }

        var sprite = new Sprite2D
        {
            Texture = sheet, Hframes = 3, Vframes = 3, Centered = false,
            Scale = Vector2.One * 0.8f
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
        for (int i = 0; i < Poses.Length; i++)
        {
            int frame = i;
            var pose = Poses[i];
            tween.TweenCallback(Callable.From(() =>
            {
                sprite.Frame = frame;
                sprite.Offset = new Vector2(-pose.X, -pose.Y);
            })).SetDelay(pose.Time);
        }
        if (immediate) tween.CustomStep(Poses[^1].Time + 0.01);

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
