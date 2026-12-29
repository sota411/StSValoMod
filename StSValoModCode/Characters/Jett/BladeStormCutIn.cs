using Godot;

namespace StSValoMod.StSValoModCode.Characters.Jett;

internal static class BladeStormCutIn
{
    public const string TexturePath = "res://StSValoMod/images/charui/ult_cutin.png";
    public const string ShaderPath = "res://StSValoMod/shaders/ult_cutin.gdshader";

    public static void Play(CanvasItem game)
    {
        var texture = ResourceLoader.Load<Texture2D>(TexturePath);
        var jett = ResourceLoader.Load<Texture2D>("res://StSValoMod/images/charui/jett_full.png");
        var shader = ResourceLoader.Load<Shader>(ShaderPath);
        if (texture == null || jett == null || shader == null)
        {
            GD.PushError("Could not load the Blade Storm cut-in.");
            return;
        }

        var layer = new CanvasLayer { Layer = 100 };
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("jett", jett);
        layer.AddChild(new TextureRect
        {
            Texture = texture,
            Material = material,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = game.GetViewportRect().Size,
            MouseFilter = Control.MouseFilterEnum.Ignore
        });
        game.AddChild(layer);

        const float duration = 0.88f;
        var tween = layer.CreateTween();
        tween.TweenMethod(Callable.From<float>(t => material.SetShaderParameter("elapsed", t)), 0f, duration, duration);
        tween.TweenCallback(Callable.From(layer.QueueFree));
    }
}
