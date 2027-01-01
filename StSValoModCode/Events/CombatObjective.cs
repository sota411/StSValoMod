using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;

namespace StSValoMod.StSValoModCode.Events;

internal sealed partial class CombatObjective : Control
{
    private static readonly Color Ink = new("291c17"), Red = new("8b1712");
    private bool _range, _exploding;
    private int _value;
    private float _time;
    private Label _counter = null!, _result = null!;
    private Control? _scores;
    private readonly List<TextureRect> _tiers = [];

    internal static CombatObjective? Current => NCombatRoom.Instance?.GetNodeOrNull<CombatObjective>("ValoObjective");

    internal static void ShowObjective(bool range)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room) return;
        var hud = new CombatObjective { Name = "ValoObjective", _range = range, MouseFilter = MouseFilterEnum.Ignore };
        room.AddChild(hud);
        hud.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        hud.Build();
    }

    private string TextFor(string key, int amount = 0)
    {
        var text = new LocString("events", $"STSVALOMOD-VALO_{(_range ? "RANGE" : "SPIKE")}.ui.{key}");
        text.Add("Amount", amount);
        return text.GetFormattedText();
    }

    private void Build()
    {
        var font = ResourceLoader.Load<Font>(LocManager.Instance.Language == "jpn"
            ? "res://themes/fonts/jpn/noto_sans_cjkjp_bold_shared.tres" : "res://themes/kreon_bold_shared.tres");
        T Place<T>(T node, int x, int y, int width, int height) where T : Control
        {
            node.MouseFilter = MouseFilterEnum.Ignore;
            (_scores ?? this).AddChild(node);
            node.AnchorLeft = node.AnchorRight = 0.5f;
            node.OffsetLeft = x;
            node.OffsetRight = x + width;
            node.OffsetTop = y;
            node.OffsetBottom = y + height;
            return node;
        }
        TextureRect Art(string path, int x, int y, int w, int h) => Place(new TextureRect
        {
            Texture = ResourceLoader.Load<Texture2D>($"res://images/{path}.png"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize
        }, x, y, w, h);

        Label Caption(int x, int width, int size)
        {
            var label = Place(new Label { HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center }, x, 158, width, 58);
            label.AddThemeFontOverride("font", font);
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", Ink);
            label.AddThemeConstantOverride("outline_size", 0);
            return label;
        }

        Art("ui/reward_screen/reward_banner", -280, 152, 560, 101);
        _result = Caption(-210, 420, 30);
        _counter = _result;
        if (_range)
        {
            _result.Hide();
            _scores = new Control { MouseFilter = MouseFilterEnum.Ignore };
            AddChild(_scores);
            _scores.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            string[] icons = ["packed/intents/attack/intent_attack_2", "ui/reward_screen/reward_icon_money",
                "ui/reward_screen/reward_icon_card", "ui/reward_screen/reward_icon_card_upgrade"];
            for (int i = 0; i < icons.Length; i++)
            {
                int x = (2 * i - 3) * 50;
                var icon = Art(icons[i], x - 44, 167, 40, 40);
                var number = Caption(x - 4, 52, i == 0 ? 27 : 23);
                if (i == 0) _counter = number;
                else
                {
                    _tiers.Add(icon);
                    number.Text = EventCombatRules.Thresholds[i - 1].ToString();
                }
            }
        }
        UpdateValue(_range ? 0 : EventCombatRules.DefenseTurns);
    }

    internal void UpdateValue(int value)
    {
        if (_range && EventCombatRules.Thresholds.Any(t => _value < t && value >= t))
            SfxCmd.Play("event:/sfx/buff", 0.55f);
        _value = value;
        _counter.Text = TextFor("counter", value);
        _counter.AddThemeColorOverride("font_color", _range || value == 1 ? Red : Ink);
        for (int i = 0; i < _tiers.Count; i++)
            _tiers[i].Modulate = value >= EventCombatRules.Thresholds[i] ? Colors.White : new Color(0.34f, 0.31f, 0.29f, 0.6f);
        _counter.PivotOffset = _counter.Size * 0.5f;
        _counter.Scale = Vector2.One * 1.14f;
        _counter.CreateTween().TweenProperty(_counter, "scale", Vector2.One, 0.18);
        QueueRedraw();
    }

    internal async Task FinishAsync(string result)
    {
        if (SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant) return;
        if (_range)
        {
            _scores!.Hide();
            _result.Show();
        }
        _result.Text = TextFor(result);
        _result.AddThemeColorOverride("font_color", Red);
        if (result == "detonated")
        {
            var material = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>("res://StSValoMod/shaders/spike_detonation.gdshader") };
            material.SetShaderParameter("aspect", Size.X / Size.Y);
            var blast = new ColorRect { Material = material, ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore };
            AddChild(blast);
            blast.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            float duration = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? 0.9f : 1.85f;
            var tween = CreateTween();
            tween.TweenMethod(Callable.From<float>(t => material.SetShaderParameter("progress", t)), 0f, 1f, duration);
            await Cmd.CustomScaledWait(0.207f, 0.425f, ignoreCombatEnd: true);
            _exploding = true;
            _value = 0;
            QueueRedraw();
            NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
            SfxCmd.Play("event:/sfx/enemy/enemy_attacks/magi_knight/magi_knight_attack_bomb");
            await Cmd.CustomScaledWait(0.72f, 1.45f, ignoreCombatEnd: true);
            blast.QueueFree();
            return;
        }
        else SfxCmd.Play("event:/sfx/buff", 0.7f);
        await Cmd.CustomScaledWait(0.6f, 1.25f, ignoreCombatEnd: true);
    }

    public override void _Process(double delta)
    {
        if (_range || _exploding) return;
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_range || _exploding) return;
        var origin = Size * new Vector2(0.5f, 0.63f);
        float pulse = _time * (5 - _value) * 0.5f % 1;
        var light = _value == 1 ? new Color("ff5b64") : new Color("87faff");
        var metal = new Color("20222b");
        DrawSetTransform(origin, 0, new Vector2(1, 0.35f));
        DrawCircle(Vector2.Zero, 190, new Color(Colors.White, 0.06f));
        DrawArc(Vector2.Zero, 190, 0, Mathf.Tau, 128, new Color(Colors.White, 0.8f), 4, true);
        DrawArc(Vector2.Zero, 190 * (1-pulse), 0, Mathf.Tau, 96, new Color(Colors.White, pulse*0.6f), 3, true);
        DrawSetTransform(origin);
        for (int i = 1; i <= 16; i++)
            DrawCircle(new(0,-55), 12 + i * 5, new Color(light, 0.05f * (1-pulse)));
        DrawColoredPolygon([new(-32,-31),new(32,-31),new(28,-10),new(9,3),new(-9,3),new(-28,-10)], metal);
        DrawRect(new Rect2(-17,-99,34,78), metal);
        DrawRect(new Rect2(-10,-94,20,66), light);
        DrawRect(new Rect2(-6,-94,12,66), light.Lerp(Colors.White,0.65f));
        DrawLine(new(-12,-61), new(12,-61), metal, 2);
        foreach (int side in new[] {-1,1})
        {
            DrawColoredPolygon([new(0,-12),new(side*23,-18),new(side*32,-34),new(side*12,-29),new(0,-31)], new Color("454555"));
            DrawLine(new(side*23,-31),new(side*21,-19),light,3);
        }
        DrawSetTransform(origin + new Vector2(0,-98), 0, new Vector2(1,0.35f));
        DrawCircle(Vector2.Zero, 22, metal);
        DrawArc(Vector2.Zero, 22, 0, Mathf.Pi, 32, light, 6, true);
        DrawLine(Vector2.Zero,new(0,-30),metal,6);
    }
}
