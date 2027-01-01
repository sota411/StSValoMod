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
using MegaCrit.Sts2.Core.Nodes.Cards;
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
    private static readonly Color Cream = Color.FromHtml("#F5F2E9");
    private static readonly Color Teal = Color.FromHtml("#3CE8D1");
    private static readonly Color Line = Color.FromHtml("#2B4154");
    private static readonly Color DisabledText = Color.FromHtml("#6F8190");

    private ValoNightMarket _market = null!;
    private Font _fontBold = null!;
    private HBoxContainer _cardRow = null!;
    private HBoxContainer _footer = null!;
    private PanelContainer _resultPanel = null!;
    private Label _resultLabel = null!;
    private readonly List<Button> _cardButtons = [];
    private bool _busy;
    private readonly HashSet<int> _revealed = [];

    public void Initialize(ValoNightMarket market)
    {
        _market = market;
        bool jp = LocManager.Instance.Language == "jpn";
        _fontBold = LoadFont(jp ? "res://themes/fonts/jpn/noto_sans_cjkjp_bold_shared.tres" : "res://themes/kreon_bold_shared.tres");
        MouseFilter = MouseFilterEnum.Stop;
        Build();
    }

    private static Font LoadFont(string path) => ResourceLoader.Load<Font>(path) ?? ThemeDB.FallbackFont;

    private void Build()
    {
        var art = new TextureRect
        {
            Texture = ResourceLoader.Load<Texture2D>("res://StSValoMod/images/charui/night_market_gallery.png"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Stop
        };
        AddChild(art);
        art.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var logo = MakeLabel("NIGHT.MARKET", _fontBold, 106, new Color("a2ebf2"));
        logo.HorizontalAlignment = HorizontalAlignment.Center;
        logo.Size = new Vector2(1200, 145);
        logo.Scale = new Vector2(0.68f, 1);
        logo.AnchorLeft = 0.5f;
        AddChild(logo);
        logo.Position = new Vector2(Size.X / 2 - 408, 98);
        var limit = MakeLabel(Loc("limit"), _fontBold, 27, Cream);
        limit.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(limit);
        limit.SetAnchorsPreset(LayoutPreset.CenterTop);
        limit.OffsetLeft = -500;
        limit.OffsetRight = 500;
        limit.OffsetTop = 235;
        limit.OffsetBottom = 278;

        _cardRow = Row(340, 480, 20);
        _footer = Row(877, 74, 24);
        _resultPanel = new PanelContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _resultPanel.AddThemeStyleboxOverride("panel", Box(new Color("0c1723ee"), Line, 2, 4, 36));
        _resultLabel = MakeLabel("", _fontBold, 30, Cream);
        _resultLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _resultLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _resultLabel.VerticalAlignment = VerticalAlignment.Center;
        _resultPanel.AddChild(_resultLabel);
        AddChild(_resultPanel);
        _resultPanel.SetAnchorsPreset(LayoutPreset.Center);
        _resultPanel.OffsetLeft = -600;
        _resultPanel.OffsetRight = 600;
        _resultPanel.OffsetTop = -190;
        _resultPanel.OffsetBottom = 190;
    }

    private HBoxContainer Row(float top, float height, int gap)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(row);
        row.SetAnchorsPreset(LayoutPreset.CenterTop);
        row.OffsetLeft = -850;
        row.OffsetRight = 850;
        row.OffsetTop = top;
        row.OffsetBottom = top + height;
        row.AddThemeConstantOverride("separation", gap);
        return row;
    }

    public void Refresh()
    {
        if (_busy) return;
        Clear(_cardRow);
        Clear(_footer);
        _cardButtons.Clear();
        _cardRow.Visible = !_market.IsFinished;
        _resultPanel.Visible = _market.IsFinished;
        if (_market.IsFinished)
        {
            _resultLabel.Text = _market.Description!.GetFormattedText();
            GrabFocusLater(AddFooterButton(Loc("leave"), true, () => NEventRoom.Proceed()));
            return;
        }

        for (int i = 0; i < _market.Offers.Count; i++)
        {
            var slot = new Control { CustomMinimumSize = new Vector2(260, 480), MouseFilter = MouseFilterEnum.Ignore };
            _cardRow.AddChild(slot);
            if (_revealed.Contains(i) || _market.Offers[i].Sold) BuildFront(slot, i);
            else BuildBack(slot, i);
        }
        if (_revealed.Count < _market.Offers.Count)
            AddFooterButton(Loc("all"), true, () => RevealAsync(null));
        var leave = AddFooterButton(Loc("leave"), false, () => ChooseAsync(_market.CurrentOptions.Count - 1));
        if (_footer.GetChildCount() == 2) WirePair(_footer.GetChild<Button>(0), leave);
        WireCardFocus();
        GrabFocusLater(_cardButtons.FirstOrDefault(b => !b.Disabled) ?? leave);
    }

    private async Task RevealAsync(int? index)
    {
        if (_busy || _market.IsFinished) return;
        if (!_market.Inspecting) await ChooseAsync(0);
        if (!_market.Inspecting || !IsInsideTree()) return;
        foreach (var i in Enumerable.Range(0, _market.Offers.Count))
        {
            if (index != null && i != index || !_revealed.Add(i)) continue;
            var slot = _cardRow.GetChild<Control>(i);
            var back = slot.GetChild<Button>(0);
            bool focus = back.HasFocus();
            back.Disabled = true;
            back.PivotOffset = back.Size / 2;
            var flip = back.CreateTween();
            flip.TweenProperty(back, "scale:x", 0f, 0.13).SetDelay(index == null ? i * 0.055 : 0);
            flip.TweenCallback(Callable.From(() =>
            {
                slot.RemoveChild(back);
                back.QueueFree();
                BuildFront(slot, i);
                slot.PivotOffset = slot.Size / 2;
                slot.Scale = new Vector2(0.01f, 1);
                slot.CreateTween().TweenProperty(slot, "scale:x", 1f, 0.21).SetTrans(Tween.TransitionType.Sine);
                WireCardFocus();
                if (focus && !_cardButtons[i].Disabled) _cardButtons[i].GrabFocus();
            }));
        }
        if (_revealed.Count == _market.Offers.Count && _footer.GetChildCount() == 2)
        {
            var all = _footer.GetChild<Button>(0);
            if (all.HasFocus()) _footer.GetChild<Button>(1).GrabFocus();
            all.QueueFree();
        }
    }

    private void BuildBack(Control slot, int index)
    {
        var back = new Button
        {
            Name = $"Flip{index}", Size = new Vector2(260, 390), Flat = true, ClipContents = true,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            TooltipText = Loc("package", ("Number", (index + 1).ToString()))
        };
        slot.AddChild(back);
        _cardButtons.Add(back);
        back.Pressed += () => _ = RevealAsync(index);
        back.Draw += () =>
        {
            var item = _market.Offers[index].Item;
            var tint = RarityColor(item);
            DrawCard(back, tint, back.IsHovered() || back.HasFocus());
            var center = back.Size / 2;
            for (int i = 0; i < 3; i++)
                DrawGem(back, center, 62 + 14 * i, new Color(tint, 0.72f - 0.26f * i), 4);
            DrawGem(back, center, 28, Cream, Sides(item));
            back.DrawLine(new(130, 0), new(130, 105), tint, 2);
            back.DrawLine(new(130, 285), new(130, 390), tint, 2);
        };
    }

    private static int Sides(AbstractModel item) => item switch
    {
        RelicModel => 5,
        CardModel { Rarity: CardRarity.Rare } => 3,
        CardModel { Rarity: CardRarity.Uncommon } => 4,
        _ => 32
    };

    private static void DrawGem(Control canvas, Vector2 center, float radius, Color tint, int sides)
    {
        Vector2 Point(int n) => center + Vector2.Up.Rotated(Mathf.Tau * n / sides + (sides == 3 ? Mathf.Pi : 0)) * radius;
        for (int i = 0; i < sides; i++) canvas.DrawLine(Point(i), Point(i + 1), tint, 3, true);
    }

    private static void DrawCard(Control card, Color tint, bool highlight)
    {
        var frame = new Rect2(Vector2.Zero, card.Size);
        card.DrawRect(frame, Navy.Lerp(tint, highlight ? 0.39f : 0.21f));
        for (int i = -400; i < 300; i += 54)
        {
            card.DrawLine(new(i,0), new(i+390,390), new Color(Cream, 0.065f), 1.5f, true);
            card.DrawLine(new(i,390), new(i+390,0), new Color(Cream, 0.065f), 1.5f, true);
        }
        card.DrawRect(frame, highlight ? Cream : tint, false, 4);
        foreach (int x in new[] { 0, 250 })
        foreach (int y in new[] { 0, 380 }) card.DrawRect(new Rect2(x, y, 10, 10), tint);
    }

    private static void Shade(Control label, Rect2 rect)
    {
        var shadow = new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0.55f), ShadowColor = new Color(0, 0, 0, 0.55f), ShadowSize = 14
        };
        shadow.SetCornerRadiusAll(12);
        var backdrop = new Panel { Position = rect.Position, Size = rect.Size,
            ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore };
        backdrop.AddThemeStyleboxOverride("panel", shadow);
        label.AddChild(backdrop);
    }

    private void BuildFront(Control slot, int index)
    {
        var offer = _market.Offers[index];
        var item = offer.Item;
        var tint = RarityColor(item);
        var card = new Control { Size = new Vector2(260,390), ClipContents = true, MouseFilter = MouseFilterEnum.Stop };
        slot.AddChild(card);
        var gold = ResourceLoader.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/top_bar/top_bar_gold.tres");
        card.Draw += () => DrawCard(card, tint, false);
        if (item is CardModel model)
        {
            var preview = NCard.Create(model)!;
            card.AddChild(preview);
            preview.UpdateVisuals(PileType.Deck, CardPreviewMode.Normal);
            preview.Scale = Vector2.One * (340f / NCard.defaultSize.Y);
            preview.Position = new Vector2(130, 215);
            preview.MouseFilter = MouseFilterEnum.Ignore;
            var name = preview.GetNode<Control>("%TitleLabel");
            Shade(name, new Rect2(0, 4, name.Size.X, name.Size.Y - 8));
        }
        else
        {
            var relic = (RelicModel)item;
            card.AddChild(new TextureRect
            {
                Texture = relic.BigIcon,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Position = new Vector2(3,80), Size = new Vector2(254,222),
                MouseFilter = MouseFilterEnum.Ignore
            });
            var title = MakeLabel(relic.Title.GetFormattedText(), _fontBold, 22, Cream);
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.VerticalAlignment = VerticalAlignment.Center;
            title.Position = new Vector2(10,300);
            title.Size = new Vector2(240,80);
            card.AddChild(title);
            Shade(title, new Rect2(6, 16, 228, 48));
        }
        AttachItemTips(card, item);
        var discount = MakeLabel(Loc("discount", ("Discount", offer.Discount.ToString())), _fontBold, 24, new Color("ff8589"));
        discount.Position = new Vector2(9,6);
        card.AddChild(discount);
        var price = MakeLabel(offer.Price.ToString(), _fontBold, 26, new Color("ffdb85"));
        price.Position = new Vector2(140,17);
        price.Size = new Vector2(74,32);
        price.HorizontalAlignment = HorizontalAlignment.Right;
        price.Draw += () => price.DrawTextureRect(gold, new Rect2(79, 0, 30, 30), false);
        card.AddChild(price);
        Shade(price, new Rect2(20, -13, 84, 40));

        var original = MakeLabel(offer.BasePrice.ToString(), _fontBold, 17, new Color("ff6868"));
        original.Position = new Vector2(160,0);
        original.Size = new Vector2(54,20);
        original.HorizontalAlignment = HorizontalAlignment.Right;
        card.AddChild(original);
        if (offer.Sold) card.Modulate = new Color(0.45f,0.45f,0.45f);
        bool poor = !_market.CanAfford(offer);
        var buy = new Button
        {
            Text = offer.Sold ? Loc("sold") : poor ? Loc("poor") : Loc("buy"),
            Disabled = offer.Sold || poor,
            Position = new Vector2(0,405), Size = new Vector2(260,58),
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleButton(buy, false, 22);
        buy.Pressed += () => { if (!buy.Disabled) _ = ChooseAsync(index); };
        slot.AddChild(buy);
        if (_cardButtons.Count == index) _cardButtons.Add(buy);
        else _cardButtons[index] = buy;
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
        var texture = ResourceLoader.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/popup_confirm_button.tres");
        StyleBoxTexture Style(Color tint) => new() { Texture = texture, ModulateColor = tint };
        var hover = Style(Colors.White * 1.35f);
        button.AddThemeStyleboxOverride("normal", Style(primary ? Colors.White : new Color("b7ccdf")));
        button.AddThemeStyleboxOverride("hover", hover);
        button.AddThemeStyleboxOverride("pressed", Style(new Color("a5abb6")));
        button.AddThemeStyleboxOverride("disabled", Style(new Color("686868")));
        button.AddThemeStyleboxOverride("focus", hover);
        button.AddThemeConstantOverride("outline_size", 4);
        button.AddThemeColorOverride("font_outline_color", Navy);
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

    private static Color RarityColor(AbstractModel item) => item switch
    {
        RelicModel => new Color("ffad61"),
        CardModel { Rarity: CardRarity.Uncommon } => Teal,
        CardModel { Rarity: CardRarity.Rare } => new Color("fc73b7"),
        _ => new Color("64b7fa")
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
