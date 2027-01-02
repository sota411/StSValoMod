using Godot;

namespace StSValoMod.StSValoModCode.Core.Ultimate;

internal static class AgentCutIn
{
    public const string TexturePath = "res://StSValoMod/images/charui/ult_cutin.png";
    public const string ShaderPath = "res://StSValoMod/shaders/ult_cutin.gdshader";

    public const string ChamberTexture = "res://StSValoMod/images/charui/chamber_cutin.png";
    public const string ChamberShader = "res://StSValoMod/shaders/chamber_cutin.gdshader";

    private static readonly (string Clip, float GainDb)[] JettVoices =
    [
        ("mitenayo.mp3", 4.6f), // Match the English clip's loudness.
        ("watch_this.mp3", 0f)
    ];

    private static readonly (string Clip, float GainDb)[] ChamberVoices =
    [
        ("kiete_moraouka.mp3", 11.6f), // Match Jett's -19.0 LUFS target (from -30.6 LUFS, peak -20.8 -> -9.2 dBFS).
        ("they_are_so_dead.mp3", 1.5f) // Match Jett's -19.0 LUFS target (from -20.5 LUFS, peak -8.1 -> -6.6 dBFS).
    ];

    private static readonly (string Clip, float GainDb)[] FadeVoices =
    [
        ("nightmare_take_them.mp3", -2.7f) // Match Jett/Chamber's -19.0 LUFS target (from -16.3 LUFS, peak -5.0 -> -7.7 dBFS).
    ];

    private static readonly (string Clip, float GainDb)[] CloveVoices =
    [
        ("clove_not_dead_yet_ally.mp3", 7.5f),
        ("clove_not_dead_yet_enemy.mp3", 6.5f)
    ];

    public static void Play(CanvasItem game, bool chamber, bool fade = false, bool clove = false)
    {
        var texturePath = clove ? "res://StSValoMod/images/charui/clove_cutin.png"
            : fade ? "res://StSValoMod/images/charui/fade_cutin.png"
            : chamber ? ChamberTexture : TexturePath;
        var shaderPath = clove ? "res://StSValoMod/shaders/clove_cutin.gdshader"
            : fade ? "res://StSValoMod/shaders/fade_cutin.gdshader"
            : chamber ? ChamberShader : ShaderPath;
        var texture = ResourceLoader.Load<Texture2D>(texturePath);
        var jett = chamber || fade || clove ? null : ResourceLoader.Load<Texture2D>("res://StSValoMod/images/charui/jett_full.png");
        var shader = ResourceLoader.Load<Shader>(shaderPath);
        if (texture == null || (!fade && !chamber && !clove && jett == null) || shader == null)
        {
            GD.PushError("Could not load the ultimate cut-in.");
            return;
        }

        var layer = new CanvasLayer { Layer = 100 };
        var material = new ShaderMaterial { Shader = shader };
        if (jett != null) material.SetShaderParameter("jett", jett);
        layer.AddChild(new TextureRect
        {
            Texture = texture,
            Material = material,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = game.GetViewportRect().Size,
            MouseFilter = Control.MouseFilterEnum.Ignore
        });
        game.AddChild(layer);
        PlayVoice(game, clove ? CloveVoices : fade ? FadeVoices : chamber ? ChamberVoices : JettVoices);

        const float duration = 1.35f;
        var tween = layer.CreateTween();
        tween.TweenMethod(Callable.From<float>(t => material.SetShaderParameter("elapsed", t)), 0f, duration, duration);
        tween.TweenCallback(Callable.From(layer.QueueFree));
    }

    private static void PlayVoice(CanvasItem game, ReadOnlySpan<(string Clip, float GainDb)> clips)
    {
        if (clips.IsEmpty) return;
        var (clip, gainDb) = clips[Random.Shared.Next(clips.Length)];
        var path = $"res://StSValoMod/audio/{clip}";
        var stream = AudioStreamMP3.LoadFromBuffer(Godot.FileAccess.GetFileAsBytes(path));
        if (stream == null)
        {
            GD.PushError($"Could not load the ultimate voice line: {path}");
            return;
        }

        // Attach to game root so lines outlast the 0.88s cut-in layer.
        var voice = new AudioStreamPlayer { Stream = stream, Bus = "SFX", VolumeDb = gainDb };
        voice.Finished += voice.QueueFree;
        game.AddChild(voice);
        voice.Play();
    }
}
