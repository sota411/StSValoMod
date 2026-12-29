using Godot;

namespace StSValoMod.StSValoModCode.Characters.Jett;

internal static class BladeStormCutIn
{
    public const string TexturePath = "res://StSValoMod/images/charui/ult_cutin.png";
    public const string ShaderPath = "res://StSValoMod/shaders/ult_cutin.gdshader";

    public static void Play(CanvasItem game)
    {
        var texture = ResourceLoader.Load<Texture2D>(TexturePath);
        var shader = ResourceLoader.Load<Shader>(ShaderPath);
        if (texture == null || shader == null)
        {
            GD.PushError("Could not load the Blade Storm cut-in.");
            return;
        }

        var layer = new CanvasLayer { Layer = 100 };
        var viewport = game.GetViewportRect().Size;
        var dim = new ColorRect
        {
            Size = viewport,
            Color = new Color(0.01f, 0.03f, 0.08f, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        var material = new ShaderMaterial { Shader = shader };
        var size = texture.GetSize();
        size *= Mathf.Min(viewport.X * 1.1f / size.X, viewport.Y * 0.9f / size.Y);
        var eyes = new TextureRect
        {
            Texture = texture,
            Material = material,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = size,
            Position = viewport * 0.5f - size * new Vector2(0.5f, 0.57f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        layer.AddChild(dim);
        layer.AddChild(eyes);
        game.AddChild(layer);

        var reveal = Callable.From<float>(value => material.SetShaderParameter("opening", value));
        var tween = layer.CreateTween();
        tween.TweenMethod(reveal, 0f, 1f, 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(dim, "color:a", 0.48f, 0.09);
        tween.TweenInterval(0.46);
        tween.TweenMethod(reveal, 1f, 0f, 0.10).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenProperty(dim, "color:a", 0f, 0.10);
        tween.TweenCallback(Callable.From(layer.QueueFree));
    }
}
