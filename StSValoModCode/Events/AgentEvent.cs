using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Runs;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Events;

public abstract class AgentEvent(string portrait, bool wide = false) : CustomEventModel
{
    protected Player Agent => Owner ?? throw new InvalidOperationException("Event has not started.");
    public override string CustomInitialPortraitPath =>
        $"res://StSValoMod/images/{(wide ? "events" : "card_portraits/big")}/{portrait}.png";

    public override void OnRoomEnter()
    {
        base.OnRoomEnter();
        if (NEventRoom.Instance?.Layout is not { } layout) return;
        var shade = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>("res://StSValoMod/shaders/event_portrait.gdshader") };
        shade.SetShaderParameter("centered_art", !wide);
        // The vanilla portrait is fixed-size and letterboxes before the shader runs.
        var portrait = layout.GetNode<TextureRect>("%Portrait");
        portrait.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        portrait.OffsetTop = -layout.OffsetTop;
        portrait.OffsetBottom = -layout.OffsetBottom;
        portrait.PivotOffset = portrait.Size / 2;
        portrait.StretchMode = TextureRect.StretchModeEnum.Scale;
        portrait.Material = shade;
    }

    public override bool IsAllowed(IRunState runState) =>
        runState.Players.All(p => p.Character is IValoAgentCharacter);

    protected EventOption Choice(string key, Func<Task>? action) =>
        new(this, action, $"{Id.Entry}.pages.INITIAL.options.{key}");

    protected EventOption Leave() => Choice("LEAVE", () => Finish("LEAVE"));

    protected Task Finish(string page)
    {
        SetEventFinished(PageDescription(page));
        return Task.CompletedTask;
    }
}

public sealed class ValoLab() : AgentEvent("radianite_upgrade")
{
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice("INJECT", Agent.Creature.MaxHp > 5 && Agent.Deck.Cards.Count(c => c.IsUpgradable) >= 2 ? Inject : null),
        Choice("STEAL", Steal), Leave()
    ];

    private async Task Inject()
    {
        var selected = await CardSelectCmd.FromDeckForUpgrade(Agent, new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 2));
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Agent.Creature, 5, null);
        foreach (var card in selected) CardCmd.Upgrade(card);
        await Finish("INJECT");
    }

    private async Task Steal()
    {
        var options = CardCreationOptions.ForNonCombatWithUniformOdds([Agent.Character.CardPool], c => c.Rarity == CardRarity.Rare)
            .WithFlags(CardCreationFlags.NoRarityModification | CardCreationFlags.NoCardPoolModifications);
        var card = CardFactory.CreateForReward(Agent, 1, options).Single().Card;
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck));
        await CardPileCmd.AddCurseToDeck<Injury>(Agent);
        await Finish("STEAL");
    }
}

public sealed class ValoOmega() : AgentEvent("cracked_reflection")
{
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice("COPY", Agent.Deck.Cards.Any(c => c.Type != CardType.Quest) ? Copy : null),
        Choice("CHANGE", Agent.Deck.Cards.Any(c => c.IsTransformable) ? Change : null), Leave()
    ];

    private async Task Copy()
    {
        var prefs = new CardSelectorPrefs(L10NLookup(Id.Entry + ".prompt"), 1);
        var card = (await CardSelectCmd.FromDeckGeneric(Agent, prefs, c => c.Type != CardType.Quest)).Single();
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(Agent.RunState.CloneCard(card), PileType.Deck));
        await Finish("COPY");
    }

    private async Task Change()
    {
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1);
        var card = (await CardSelectCmd.FromDeckForTransformation(Agent, prefs)).Single();
        await CardCmd.TransformToRandom(card, Rng, CardPreviewStyle.EventLayout);
        await Finish("CHANGE");
    }
}

public sealed class ValoKilljoy() : AgentEvent("killjoy", wide: true)
{
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice("TEST", Agent.GetRelic<AlarmPrototype>() == null ? Test : null), Choice("PARTS", Parts), Leave()];

    private async Task Test()
    {
        await RelicCmd.Obtain<AlarmPrototype>(Agent);
        await Finish("TEST");
    }

    private async Task Parts()
    {
        await PlayerCmd.GainGold(65, Agent);
        await Finish("PARTS");
    }
}

public sealed class ValoCypher() : AgentEvent("cypher", wide: true)
{
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice("MAP", Agent.Gold >= 65 ? Map : null), Choice("LOOT", Agent.Gold >= 75 ? Info : null), Leave()];

    private Task Map() => BuyIntel(65, ValoPlayerData.IntelMap, "MAP");
    private Task Info() => BuyIntel(75, ValoPlayerData.IntelInfo, "LOOT");

    private async Task BuyIntel(int price, int intel, string page)
    {
        if (Agent.Gold < price) throw new InvalidOperationException("Not enough gold for Cypher's intel.");
        await PlayerCmd.LoseGold(price, Agent, GoldLossType.Spent);
        ValoPlayerData.AddIntel(Agent, intel);
        await Finish(page);
    }
}
