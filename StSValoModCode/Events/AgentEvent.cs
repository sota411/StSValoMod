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
        layout.GetNode<TextureRect>("%Portrait").Material = shade;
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
        [Choice("MAP", Agent.Gold >= 50 ? Map : null), Choice("LOOT", Agent.Gold >= 30 ? Loot : null), Leave()];

    private async Task Map()
    {
        var rooms = Agent.RunState.Act.GetRoomsDebug();
        var info = PageDescription("MAP");
        var candidate = Enumerable.Range(0, rooms.events.Count)
            .Select(i => rooms.events[(rooms.eventsVisited + i) % rooms.events.Count])
            .FirstOrDefault(e => e.Id != Id &&
                (Agent.RunState is not RunState state || !state.VisitedEventIds.Contains(e.Id)));
        info.Add("Event", candidate?.Title.GetFormattedText() ?? "—");
        info.Add("Normal", rooms.NextNormalEncounter.Title);
        info.Add("Elite", rooms.NextEliteEncounter.Title);
        await PlayerCmd.LoseGold(50, Agent, GoldLossType.Spent);
        SetEventFinished(info);
    }

    private async Task Loot()
    {
        // Never roll live rewards: opening the report must not consume the next relic.
        var saved = Agent.RelicGrabBag.ToSerializable();
        var info = PageDescription("LOOT");
        foreach (var rarity in new[] { RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare })
        {
            var candidate = RelicGrabBag.FromSerializable(saved).PullFromFront(rarity, Agent.RunState);
            info.Add(rarity.ToString(), candidate?.Title.GetFormattedText() ?? "—");
        }
        await PlayerCmd.LoseGold(30, Agent, GoldLossType.Spent);
        SetEventFinished(info);
    }
}
