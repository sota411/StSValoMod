using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Clove;

[HarmonyPatch(typeof(NHealthBar))]
internal static partial class CloveHealthBarPatch
{
    private const string OverlayName = "CloveBarrierOverlay";
    private const string GoalBarName = "CloveNdyGoalBar";
    private static readonly Color OverhealColor = new("f5f9ff");
    private static readonly Color OverhealTextColor = new("ffffff");
    private static readonly Color SpectralTextColor = new("a8fff2");

    // Palette tuned to match vanilla NHealthBar (scenes/combat/health_bar.tscn).
    private static readonly Color CreamText = new(1f, 0.964706f, 0.886275f, 1f);
    private static readonly Color GoalBgTint = new(0.10f, 0.20f, 0.24f, 0.88f);
    private static readonly Color GoalFillTint = new(0.24f, 0.72f, 0.68f, 1f);
    private static readonly Color GoalFillCompleteTint = new(0.92f, 0.72f, 0.25f, 1f);
    private static readonly Color GoalStrokeTint = new(0.58f, 0.88f, 0.84f, 0.78f);
    private static readonly Color GoalStrokeCompleteTint = new(1f, 0.90f, 0.52f, 0.98f);
    private static readonly Color GoalOutlineTint = new(0.05f, 0.26f, 0.27f, 1f);
    private static readonly Color GoalOutlineCompleteTint = new(0.38f, 0.22f, 0.04f, 1f);
    private static readonly Color TurnOutlineNormal = new(0.12f, 0.16f, 0.22f, 1f);
    private static readonly Color TurnOutlineUrgent = new(0.564706f, 0f, 0f, 1f);

    [HarmonyPostfix, HarmonyPatch("RefreshForeground")]
    private static void RefreshBarrier(NHealthBar __instance, Creature? ____creature, Control? ____hpForeground, Control? ____hpForegroundContainer)
    {
        if (!__instance.IsNodeReady() || ____hpForeground == null || ____hpForegroundContainer == null) return;

        var existing = ____hpForegroundContainer.GetNodeOrNull<BarrierOverlay>(OverlayName);
        var goalBar = __instance.GetNodeOrNull<NotDeadYetGoalBar>(GoalBarName);
        if (____creature is not { IsAlive: true, Player.Character: CloveCharacter })
        {
            if (existing != null) existing.Visible = false;
            if (goalBar != null) goalBar.SetCreature(null);
            return;
        }

        if (goalBar == null)
        {
            goalBar = new NotDeadYetGoalBar
            {
                Name = GoalBarName,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                ZIndex = 10
            };
            __instance.AddChild(goalBar);
        }
        var hpBarContainer = __instance.GetNodeOrNull<Control>("%HpBarContainer") ?? ____hpForegroundContainer;
        goalBar.SetCreature(____creature);
        goalBar.AnchorToBar(hpBarContainer);
        goalBar.Refresh();

        int overheal = ____creature.GetPowerAmount<OverhealPower>();
        if (overheal <= 0)
        {
            if (existing != null) existing.Visible = false;
            return;
        }

        // Keep ____hpForeground.Material untouched so InterceptPreview's shader never collides.
        if (existing == null)
        {
            existing = new BarrierOverlay
            {
                Name = OverlayName,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            existing.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            ____hpForegroundContainer.AddChild(existing);
        }

        existing.UpdateValues(____creature.MaxHp, overheal);
        existing.Visible = true;
    }

    [HarmonyPostfix, HarmonyPatch("RefreshText")]
    private static void RefreshBarrierText(NHealthBar __instance, Creature? ____creature, MegaLabel? ____hpLabel)
    {
        if (!__instance.IsNodeReady() || ____hpLabel == null) return;
        if (____creature is not { IsAlive: true, Player.Character: CloveCharacter }) return;

        int overheal = ____creature.GetPowerAmount<OverhealPower>();
        bool intangible = ____creature.HasPower<IntangiblePower>();
        bool suspended = ____creature.HasPower<NotDeadYetPower>();
        if (overheal <= 0 && !intangible && !suspended) return;

        string suffix = overheal > 0 ? $" (+{overheal})" : string.Empty;
        ____hpLabel.AddThemeColorOverride("font_color", suspended || intangible ? SpectralTextColor : OverhealTextColor);
        ____hpLabel.SetTextAutoSize($"{____creature.CurrentHp}/{____creature.MaxHp}{suffix}");
    }

    private sealed partial class BarrierOverlay : Control
    {
        private int _maxHp;
        private int _overheal;

        public void UpdateValues(int maxHp, int overheal)
        {
            int safeMax = Math.Max(1, maxHp);
            int safeOverheal = Math.Max(0, overheal);
            if (_maxHp == safeMax && _overheal == safeOverheal) return;
            _maxHp = safeMax;
            _overheal = safeOverheal;
            QueueRedraw();
        }

        public override void _Draw()
        {
            float width = Size.X;
            float height = Size.Y;
            if (width <= 0f || height <= 0f || _overheal <= 0) return;

            float stripHeight = Math.Max(4f, height * 0.28f);
            float y = height - stripHeight;
            float segWidth = Math.Min(width, width * _overheal / _maxHp);
            if (segWidth < 4f) segWidth = Math.Min(width, 4f);
            DrawRect(new Rect2(0f, y, segWidth, stripHeight), new Color(OverhealColor, 0.94f));
        }
    }

    private sealed partial class NotDeadYetGoalBar : Control
    {
        private const float BarHeight = 16f;
        private const float GapAboveBar = 24f;

        private Creature? _creature;
        private Godot.Timer? _timer;
        private NinePatchRect? _bg;
        private NinePatchRect? _stroke;
        private Control? _fillClip;
        private NinePatchRect? _fill;
        private TextureRect? _swordIcon;
        private TextureRect? _clockIcon;
        private Label? _damageLabel;
        private Label? _turnsLabel;
        private int _damage = -1;
        private int _goal = -1;
        private int _turns = -1;
        private bool _active;

        public override void _Ready()
        {
            var bgTex = ResourceLoader.Load<Texture2D>("res://images/ui/combat/health_bar_bg.png");
            var maskTex = ResourceLoader.Load<Texture2D>("res://images/ui/combat/health_bar.png");
            var fillTex = ResourceLoader.Load<Texture2D>("res://images/ui/combat/health_bar_fill.png");
            var strokeTex = ResourceLoader.Load<Texture2D>("res://images/ui/combat/health_bar_stroke.png");
            var swordTex = ResourceLoader.Load<Texture2D>("res://images/packed/statistics_screen/stats_swords.png");
            var clockTex = ResourceLoader.Load<Texture2D>("res://images/packed/statistics_screen/stats_clock.png");
            var font = ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres")
                ?? ResourceLoader.Load<Font>("res://themes/kreon_bold_shared.tres");

            _bg = new NinePatchRect
            {
                Texture = bgTex,
                PatchMarginLeft = 9,
                PatchMarginRight = 9,
                Modulate = GoalBgTint,
                MouseFilter = MouseFilterEnum.Ignore
            };
            _bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _bg.OffsetLeft = 1f;
            _bg.OffsetRight = -1f;
            AddChild(_bg);

            var mask = new NinePatchRect
            {
                Texture = maskTex,
                PatchMarginLeft = 6,
                PatchMarginRight = 6,
                ClipChildren = ClipChildrenMode.Only,
                TextureFilter = TextureFilterEnum.Linear,
                MouseFilter = MouseFilterEnum.Ignore
            };
            mask.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            mask.OffsetLeft = 5f;
            mask.OffsetTop = 3f;
            mask.OffsetRight = -5f;
            mask.OffsetBottom = -3f;
            AddChild(mask);

            _fillClip = new Control
            {
                ClipContents = true,
                MouseFilter = MouseFilterEnum.Ignore
            };
            mask.AddChild(_fillClip);

            _fill = new NinePatchRect
            {
                Texture = fillTex,
                PatchMarginLeft = 6,
                PatchMarginRight = 6,
                SelfModulate = GoalFillTint,
                TextureFilter = TextureFilterEnum.Linear,
                MouseFilter = MouseFilterEnum.Ignore
            };
            _fillClip.AddChild(_fill);

            _stroke = new NinePatchRect
            {
                Texture = strokeTex,
                PatchMarginLeft = 9,
                PatchMarginRight = 9,
                Modulate = GoalStrokeTint,
                MouseFilter = MouseFilterEnum.Ignore
            };
            _stroke.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _stroke.OffsetLeft = 1f;
            _stroke.OffsetRight = -1f;
            AddChild(_stroke);

            _damageLabel = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore
            };
            _damageLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _damageLabel.OffsetTop = -7f;
            _damageLabel.OffsetBottom = 7f;
            _damageLabel.AddThemeFontOverride("font", font);
            _damageLabel.AddThemeFontSizeOverride("font_size", 20);
            _damageLabel.AddThemeColorOverride("font_color", CreamText);
            _damageLabel.AddThemeColorOverride("font_outline_color", GoalOutlineTint);
            _damageLabel.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.28f));
            _damageLabel.AddThemeConstantOverride("outline_size", 11);
            _damageLabel.AddThemeConstantOverride("shadow_offset_x", 4);
            _damageLabel.AddThemeConstantOverride("shadow_offset_y", 3);
            AddChild(_damageLabel);

            // Mirror vanilla BlockContainer placement: hand-drawn crossed swords overlapping the left cap.
            _swordIcon = new TextureRect
            {
                Texture = swordTex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = new Vector2(36f, 36f),
                Position = new Vector2(-18f, -10f),
                MouseFilter = MouseFilterEnum.Ignore
            };
            AddChild(_swordIcon);

            // Matching hand-drawn clock icon overlapping the right cap with remaining turns.
            _clockIcon = new TextureRect
            {
                Texture = clockTex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = new Vector2(34f, 34f),
                MouseFilter = MouseFilterEnum.Ignore
            };
            AddChild(_clockIcon);

            _turnsLabel = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Position = new Vector2(0f, -1f),
                Size = new Vector2(34f, 34f),
                MouseFilter = MouseFilterEnum.Ignore
            };
            _turnsLabel.AddThemeFontOverride("font", font);
            _turnsLabel.AddThemeFontSizeOverride("font_size", 20);
            _turnsLabel.AddThemeColorOverride("font_color", CreamText);
            _turnsLabel.AddThemeColorOverride("font_outline_color", TurnOutlineNormal);
            _turnsLabel.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.30f));
            _turnsLabel.AddThemeConstantOverride("outline_size", 11);
            _turnsLabel.AddThemeConstantOverride("shadow_offset_x", 3);
            _turnsLabel.AddThemeConstantOverride("shadow_offset_y", 2);
            _clockIcon.AddChild(_turnsLabel);

            LayoutOverlays();

            _timer = new Godot.Timer { WaitTime = 0.08, Autostart = true };
            _timer.Timeout += Refresh;
            AddChild(_timer);
        }

        public void SetCreature(Creature? creature)
        {
            if (_creature == creature) return;
            _creature = creature;
            _damage = -1;
            _goal = -1;
            _turns = -1;
            _active = false;
            Visible = false;
        }

        public void AnchorToBar(Control barContainer)
        {
            float targetWidth = Math.Max(180f, barContainer.Size.X);
            float targetX = barContainer.Position.X;
            float targetY = barContainer.Position.Y - BarHeight - GapAboveBar;
            if (Math.Abs(Position.X - targetX) > 0.5f ||
                Math.Abs(Position.Y - targetY) > 0.5f ||
                Math.Abs(Size.X - targetWidth) > 0.5f ||
                Math.Abs(Size.Y - BarHeight) > 0.5f)
            {
                Position = new Vector2(targetX, targetY);
                Size = new Vector2(targetWidth, BarHeight);
                LayoutOverlays();
            }
        }

        private void LayoutOverlays()
        {
            if (_clockIcon != null)
            {
                _clockIcon.Position = new Vector2(Size.X - 16f, -9f);
            }
            UpdateFillWidth();
        }

        private void UpdateFillWidth()
        {
            if (_fillClip == null || _fill == null) return;
            float innerW = Math.Max(0f, Size.X - 10f);
            float innerH = Math.Max(0f, Size.Y - 6f);
            float progress = _active ? CloveRules.ComputeNotDeadYetProgress(_damage, _goal) : 0f;
            _fillClip.Position = Vector2.Zero;
            _fillClip.Size = new Vector2(innerW * progress, innerH);
            _fill.Position = new Vector2(0f, -4f);
            _fill.Size = new Vector2(innerW, innerH + 8f);
        }

        public void Refresh()
        {
            if (_creature is not { IsAlive: true, Player: { Character: CloveCharacter } player })
            {
                if (Visible) Visible = false;
                _active = false;
                return;
            }

            var ndy = _creature.GetPower<NotDeadYetPower>();
            if (ndy == null)
            {
                if (Visible) Visible = false;
                _active = false;
                return;
            }

            int damage = ValoPlayerData.GetTurnFlags(player).NotDeadYetDamageDealt;
            int goal = CloveRules.ActDamageGoal(player.RunState.CurrentActIndex);
            int turns = Math.Max(0, ndy.Amount);

            if (_active && _damage == damage && _goal == goal && _turns == turns && Visible) return;

            _active = true;
            _damage = damage;
            _goal = goal;
            _turns = turns;
            Visible = true;

            bool complete = damage >= goal;
            if (_fill != null)
                _fill.SelfModulate = complete ? GoalFillCompleteTint : GoalFillTint;
            if (_stroke != null)
                _stroke.Modulate = complete ? GoalStrokeCompleteTint : GoalStrokeTint;
            if (_damageLabel != null)
            {
                _damageLabel.Text = $"{damage}/{goal}";
                _damageLabel.AddThemeColorOverride("font_outline_color", complete ? GoalOutlineCompleteTint : GoalOutlineTint);
            }
            if (_turnsLabel != null)
            {
                _turnsLabel.Text = turns.ToString();
                _turnsLabel.AddThemeColorOverride("font_outline_color", turns <= 1 ? TurnOutlineUrgent : TurnOutlineNormal);
            }
            UpdateFillWidth();
        }
    }
}
