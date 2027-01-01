using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace StSValoMod.StSValoModCode.Events;

[HarmonyPatch(typeof(NEventLayout))]
internal static class ValoNightMarketHook
{
    [HarmonyPostfix, HarmonyPatch(nameof(NEventLayout.AddOptions))]
    private static void Attach(NEventLayout __instance)
    {
        if (Traverse.Create(__instance).Field("_event").GetValue() is not ValoNightMarket market) return;
        if (NEventRoom.Instance is not { } room) return;
        __instance.Visible = false;
        var screen = room.GetNodeOrNull<ValoNightMarketScreen>("ValoNightMarketScreen");
        if (screen == null)
        {
            screen = new ValoNightMarketScreen { Name = "ValoNightMarketScreen" };
            room.AddChild(screen);
            screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            screen.Initialize(market);
        }
        screen.Refresh();
    }
}

internal sealed partial class ValoNightMarketScreen : Control
{
    private const string LocPrefix = "STSVALOMOD-VALO_NIGHT_MARKET.ui.";
    private static readonly Color Navy = Color.FromHtml("#0A121D");
    private static readonly Color PanelBg = Color.FromHtml("#101B28");
    private static readonly Color IconBg = Color.FromHtml("#0A111B");
    private static readonly Color Cream = Color.FromHtml("#F5F2E9");
    private static readonly Color Gold = Color.FromHtml("#F1C453");
    private static readonly Color Coral = Color.FromHtml("#FF4655");
    private static readonly Color Teal = Color.FromHtml("#3CE8D1");
    private static readonly Color Muted = Color.FromHtml("#8A9BA8");
    private static readonly Color Line = Color.FromHtml("#2B4154");
    private static readonly Color Dim = Color.FromHtml("#7D8A99");
    private static readonly Color DisabledText = Color.FromHtml("#6F8190");

    private ValoNightMarket _market = null!;
    private Font _fontBold = null!;
    private Font _fontMedium = null!;
    private Font _fontLogo = null!;
    private HBoxContainer _cardRow = null!;
    private HBoxContainer _footer = null!;
    private PanelContainer _resultPanel = null!;
    private Label _resultLabel = null!;
    private readonly List<Button> _cardButtons = [];
    private bool _busy;
    private bool _revealedOnce;

    public void Initialize(ValoNightMarket market)
    {
        _market = market;
        bool jp = LocManager.Instance.Language == "jpn";
        _fontBold = LoadFont(jp ? "res://themes/fonts/jpn/noto_sans_cjkjp_bold_shared.tres" : "res://themes/kreon_bold_shared.tres");
        _fontMedium = LoadFont(jp ? "res://themes/fonts/jpn/noto_sans_cjkjp_medium_shared.tres" : "res://themes/kreon_regular_shared.tres");
        _fontLogo = LoadFont("res://themes/kreon_bold_glyph_space_two.tres");
        MouseFilter = MouseFilterEnum.Stop;
        Build();
    }

    private static Font LoadFont(string path) => ResourceLoader.Load<Font>(path) ?? ThemeDB.FallbackFont;

    private void Build()
    {
        var background = new ColorRect { Color = Navy, MouseFilter = MouseFilterEnum.Stop };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var art = new TextureRect
        {
            Texture = ResourceLoader.Load<Texture2D>("res://StSValoMod/images/card_portraits/big/night_market.png"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            Modulate = new Color(1, 1, 1, 0.30f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(art);
        art.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var veil = new ColorRect { Color = new Color(0.035f, 0.06f, 0.095f, 0.78f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        AddChild(new ColorRect { Color = Coral, Position = new Vector2(-60, 150), Size = new Vector2(520, 10), RotationDegrees = -8, MouseFilter = MouseFilterEnum.Ignore });
        AddChild(new ColorRect { Color = new Color(1f, 0.275f, 0.333f, 0.28f), Position = new Vector2(1450, -50), Size = new Vector2(14, 650), RotationDegrees = 26, MouseFilter = MouseFilterEnum.Ignore });
        AddChild(new ColorRect { Color = Coral, Position = new Vector2(100, 96), Size = new Vector2(8, 112), MouseFilter = MouseFilterEnum.Ignore });

        var logo = MakeLabel("NIGHT MARKET", _fontLogo, 72, Cream);
        logo.Position = new Vector2(126, 78);
        logo.Size = new Vector2(1000, 94);
        logo.VerticalAlignment = VerticalAlignment.Center;
        AddChild(logo);
        var subtitle = MakeLabel(_market.Title.GetFormattedText(), _fontBold, 30, Gold);
        subtitle.Position = new Vector2(128, 168);
        subtitle.Size = new Vector2(1000, 40);
        AddChild(subtitle);
        var tagline = MakeLabel(Loc("tagline"), _fontMedium, 22, Muted);
        tagline.Position = new Vector2(128, 208);
        tagline.Size = new Vector2(1300, 32);
        AddChild(tagline);

        var limit = new PanelContainer { Position = new Vector2(1450, 100), Size = new Vector2(370, 54), MouseFilter = MouseFilterEnum.Ignore };
        limit.AddThemeStyleboxOverride("panel", Box(Color.FromHtml("#0E1925"), Coral, 2, 3, 8));
        var limitText = MakeLabel(Loc("limit"), _fontBold, 22, Cream);
        limitText.HorizontalAlignment = HorizontalAlignment.Center;
        limitText.VerticalAlignment = VerticalAlignment.Center;
        limit.AddChild(limitText);
        AddChild(limit);
        AddChild(new ColorRect { Color = Line, Position = new Vector2(100, 240), Size = new Vector2(1720, 2), MouseFilter = MouseFilterEnum.Ignore });

        _cardRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Position = new Vector2(100, 270), Size = new Vector2(1720, 600), MouseFilter = MouseFilterEnum.Ignore };
        _cardRow.AddThemeConstantOverride("separation", 18);
        AddChild(_cardRow);

        _resultPanel = new PanelContainer { Visible = false, Position = new Vector2(360, 300), Size = new Vector2(1200, 550), MouseFilter = MouseFilterEnum.Ignore };
        _resultPanel.AddThemeStyleboxOverride("panel", Box(Color.FromHtml("#0C1723EE"), Line, 2, 4, 36));
        _resultLabel = MakeLabel("", _fontBold, 30, Cream);
        _resultLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _resultLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _resultLabel.VerticalAlignment = VerticalAlignment.Center;
        _resultPanel.AddChild(_resultLabel);
        AddChild(_resultPanel);

        _footer = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Position = new Vector2(100, 905), Size = new Vector2(1720, 80) };
        _footer.AddThemeConstantOverride("separation", 24);
        AddChild(_footer);
    }

    public void Refresh()
    {
        if (_market == null) return;
        Clear(_cardRow);
        Clear(_footer);
        _cardButtons.Clear();
        if (_market.IsFinished)
        {
            _cardRow.Visible = false;
            _resultPanel.Visible = true;
            _resultLabel.Text = _market.Description?.GetFormattedText() ?? string.Empty;
            var proceed = AddFooterButton(Loc("leave"), true, () =>
            {
                _ = NEventRoom.Proceed();
                return Task.CompletedTask;
            });
            GrabFocusLater(proceed);
            return;
        }

        _resultPanel.Visible = false;
        _cardRow.Visible = true;
        bool revealed = _market.Inspecting;
        if (revealed && !_revealedOnce)
        {
            _revealedOnce = true;
            _cardRow.Modulate = new Color(1, 1, 1, 0);
            CreateTween().TweenProperty(_cardRow, "modulate", Colors.White, 0.28f);
        }
        for (int i = 0; i < _market.Offers.Count; i++)
            _cardRow.AddChild(BuildCard(i, _market.Offers[i], revealed));

        if (!revealed)
        {
            var inspect = AddFooterButton(Loc("enter"), true, () => ChooseAsync(0));
            AddFooterButton(Loc("leave"), false, () => ChooseAsync(1));
            WirePair(inspect, _footer.GetChild<Button>(1));
            GrabFocusLater(inspect);
        }
        else
        {
            var leave = AddFooterButton(Loc("leave"), false, () => ChooseAsync(_market.CurrentOptions.Count - 1));
            var first = _cardButtons.FirstOrDefault(b => !b.Disabled) ?? leave;
            GrabFocusLater(first);
            WireCardFocus();
        }
    }

    private Control BuildCard(int index, ValoNightMarket.Offer offer, bool revealed)
    {
        bool sold = offer.Sold;
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(270, 600), MouseFilter = MouseFilterEnum.Pass };
        var style = CardStyle(revealed && !sold ? PanelBg : Color.FromHtml("#0C1621"), revealed && !sold ? Coral : Line, revealed && !sold ? 4 : 2);
        panel.AddThemeStyleboxOverride("panel", style);
        if (revealed && sold) panel.Modulate = new Color(1, 1, 1, 0.5f);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 14);
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddThemeConstantOverride("margin_top", 16);
        margin.AddThemeConstantOverride("margin_bottom", 16);
        panel.AddChild(margin);
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        margin.AddChild(column);

        var package = MakeLabel(Loc("package", ("Number", (index + 1).ToString("00"))), _fontBold, 18, Muted);
        column.AddChild(package);

        var iconHolder = new PanelContainer { CustomMinimumSize = new Vector2(0, 220), MouseFilter = MouseFilterEnum.Stop };
        iconHolder.AddThemeStyleboxOverride("panel", Box(IconBg, Color.FromHtml("#223445"), 1, 4, 6));
        column.AddChild(iconHolder);
        if (!revealed)
        {
            var question = MakeLabel("?", _fontLogo, 72, Coral);
            question.HorizontalAlignment = HorizontalAlignment.Center;
            question.VerticalAlignment = VerticalAlignment.Center;
            iconHolder.AddChild(question);
        }
        else
        {
            var icon = new TextureRect
            {
                Texture = offer.Item switch
                {
                    CardModel card => card.Portrait,
                    RelicModel relic => relic.BigIcon ?? relic.Icon,
                    _ => null
                },
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Stop
            };
            iconHolder.AddChild(icon);
            AttachItemTips(icon, offer.Item);
        }

        string title = "？？？";
        if (revealed)
            title = offer.Item switch
            {
                CardModel card => card.Title,
                RelicModel relic => relic.Title.GetFormattedText(),
                _ => string.Empty
            };
        var name = MakeLabel(title, _fontBold, 23, revealed ? RarityColor(offer.Item) : DisabledText);
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        name.HorizontalAlignment = HorizontalAlignment.Center;
        name.VerticalAlignment = VerticalAlignment.Center;
        name.CustomMinimumSize = new Vector2(0, 64);
        column.AddChild(name);

        if (!revealed)
        {
            var hidden = MakeLabel("？ ？ ？", _fontLogo, 28, Muted);
            hidden.HorizontalAlignment = HorizontalAlignment.Center;
            column.AddChild(hidden);
            var spacer = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            column.AddChild(spacer);
            var tag = MakeLabel("NIGHT MARKET", _fontLogo, 16, new Color(Coral, 0.75f));
            tag.HorizontalAlignment = HorizontalAlignment.Center;
            column.AddChild(tag);
            return panel;
        }

        string currency = Loc("currency");
        var discount = MakeLabel(Loc("discount", ("Discount", offer.Discount.ToString())), _fontBold, 34, Coral);
        discount.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(discount);

        var original = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            Text = $"[center][color=#7D8A99][s]{offer.BasePrice} {currency}[/s][/color][/center]",
            CustomMinimumSize = new Vector2(0, 30),
            MouseFilter = MouseFilterEnum.Ignore
        };
        original.AddThemeFontOverride("normal_font", _fontMedium);
        original.AddThemeFontSizeOverride("normal_font_size", 20);
        column.AddChild(original);

        var price = MakeLabel($"{offer.Price} {currency}", _fontBold, 32, Gold);
        price.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(price);
        var gap = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        column.AddChild(gap);

        bool poor = !sold && !_market.CanAfford(offer);
        bool disabled = sold || poor || _busy;
        var buy = new Button
        {
            Text = sold ? Loc("sold") : poor ? Loc("poor") : Loc("buy"),
            Disabled = disabled,
            FocusMode = disabled ? FocusModeEnum.None : FocusModeEnum.All,
            CustomMinimumSize = new Vector2(0, 56),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleButton(buy, !disabled, 22);
        int slot = index;
        buy.Pressed += () => { _ = ChooseAsync(slot); };
        column.AddChild(buy);
        _cardButtons.Add(buy);
        return panel;
    }

    private async Task ChooseAsync(int index)
    {
        if (_busy || _market.IsFinished) return;
        var options = _market.CurrentOptions;
        if (index < 0 || index >= options.Count || options[index].IsLocked) return;
        _busy = true;
        SetButtonsDisabled(true);
        try
        {
            RunManager.Instance.EventSynchronizer.ChooseLocalOption(index);
            await RunManager.Instance.EventSynchronizer.AwaitPendingOptionTasks();
        }
        catch (Exception ex)
        {
            GD.PushError($"Night Market option failed: {ex}");
        }
        finally
        {
            _busy = false;
        }
        Refresh();
    }

    private void SetButtonsDisabled(bool disabled)
    {
        foreach (var button in _cardButtons) button.Disabled = disabled;
        foreach (var child in _footer.GetChildren())
            if (child is Button button) button.Disabled = disabled;
    }

    private void AttachItemTips(Control owner, AbstractModel item)
    {
        IEnumerable<IHoverTip> tips = item switch
        {
            CardModel card => HoverTipFactory.FromCardWithCardHoverTips(card),
            RelicModel relic => [relic.HoverTip],
            _ => []
        };
        var list = tips.ToList();
        if (list.Count == 0) return;
        owner.MouseEntered += () =>
        {
            var shown = NHoverTipSet.CreateAndShow(owner, list);
            if (shown != null)
                Callable.From(() => shown.SetAlignment(owner, HoverTip.GetHoverTipAlignment(owner))).CallDeferred();
        };
        owner.MouseExited += () => NHoverTipSet.Remove(owner);
    }

    private Button AddFooterButton(string text, bool primary, Func<Task> action)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(340, 64),
            FocusMode = FocusModeEnum.All,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleButton(button, primary, 25);
        button.Pressed += () => { if (!_busy) _ = action(); };
        _footer.AddChild(button);
        return button;
    }

    private void StyleButton(Button button, bool primary, int fontSize)
    {
        var normal = Box(primary ? Coral : Color.FromHtml("#172838"), primary ? Coral : Color.FromHtml("#3A556B"), 2, 3, 10);
        var hover = Box(primary ? Color.FromHtml("#FF6270") : Color.FromHtml("#20384C"), primary ? Color.FromHtml("#FFD5D8") : Coral, 2, 3, 10);
        var pressed = Box(primary ? Color.FromHtml("#D93644") : Color.FromHtml("#0E1E2C"), Coral, 2, 3, 10);
        var disabled = Box(Color.FromHtml("#14212E"), Color.FromHtml("#25394A"), 1, 3, 10);
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeStyleboxOverride("hover", hover);
        button.AddThemeStyleboxOverride("pressed", pressed);
        button.AddThemeStyleboxOverride("disabled", disabled);
        button.AddThemeStyleboxOverride("focus", hover);
        button.AddThemeColorOverride("font_color", Cream);
        button.AddThemeColorOverride("font_hover_color", Cream);
        button.AddThemeColorOverride("font_pressed_color", Cream);
        button.AddThemeColorOverride("font_focus_color", Cream);
        button.AddThemeColorOverride("font_disabled_color", DisabledText);
        button.AddThemeFontOverride("font", _fontBold);
        button.AddThemeFontSizeOverride("font_size", fontSize);
    }

    private Label MakeLabel(string text, Font font, int size, Color color)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontOverride("font", font);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private static StyleBoxFlat Box(Color background, Color border, int borderWidth, int radius, int padding)
    {
        var box = new StyleBoxFlat { BgColor = background, BorderColor = border };
        box.BorderWidthLeft = borderWidth;
        box.BorderWidthRight = borderWidth;
        box.BorderWidthTop = borderWidth;
        box.BorderWidthBottom = borderWidth;
        box.CornerRadiusTopLeft = radius;
        box.CornerRadiusTopRight = radius;
        box.CornerRadiusBottomLeft = radius;
        box.CornerRadiusBottomRight = radius;
        box.ContentMarginLeft = padding;
        box.ContentMarginRight = padding;
        box.ContentMarginTop = padding;
        box.ContentMarginBottom = padding;
        return box;
    }

    private static StyleBoxFlat CardStyle(Color background, Color border, int topWidth)
    {
        var box = Box(background, border, 1, 4, 0);
        box.BorderWidthTop = topWidth;
        return box;
    }

    private static Color RarityColor(AbstractModel item) => item switch
    {
        CardModel { Rarity: CardRarity.Uncommon } or RelicModel { Rarity: RelicRarity.Uncommon } => Teal,
        CardModel { Rarity: CardRarity.Rare } or RelicModel { Rarity: RelicRarity.Rare } => Gold,
        _ => Cream
    };

    private void WireCardFocus()
    {
        for (int i = 0; i < _cardButtons.Count; i++)
        {
            var button = _cardButtons[i];
            if (i > 0) button.FocusNeighborLeft = button.GetPathTo(_cardButtons[i - 1]);
            if (i + 1 < _cardButtons.Count) button.FocusNeighborRight = button.GetPathTo(_cardButtons[i + 1]);
        }
    }

    private static void WirePair(Button left, Button right)
    {
        left.FocusNeighborRight = left.GetPathTo(right);
        right.FocusNeighborLeft = right.GetPathTo(left);
    }

    private static void Clear(Node container)
    {
        foreach (Node child in container.GetChildren().ToList())
        {
            container.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static void GrabFocusLater(Control control)
    {
        Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(control) && control.IsInsideTree() && !control.IsQueuedForDeletion())
                control.GrabFocus();
        }).CallDeferred();
    }

    private static string Loc(string key)
    {
        return new LocString("events", LocPrefix + key).GetFormattedText();
    }

    private static string Loc(string key, params (string Name, string Value)[] variables)
    {
        var loc = new LocString("events", LocPrefix + key);
        foreach (var (name, value) in variables) loc.Add(name, value);
        return loc.GetFormattedText();
    }
}
