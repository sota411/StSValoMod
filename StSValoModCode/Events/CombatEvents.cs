using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Events;

public sealed class ValoSpike() : AgentEvent("defuse_under_fire")
{
    public override bool IsShared => true;

    private EncounterModel Defender => Agent.RunState.Act switch
    {
        Overgrowth => ModelDb.Encounter<ByrdonisElite>(),
        Underdocks => ModelDb.Encounter<TerrorEelElite>(),
        Hive => ModelDb.Encounter<EntomancerElite>(),
        Glory => ModelDb.Encounter<MechaKnightElite>(),
        _ => Agent.RunState.Act.PullNextEncounter(RoomType.Elite)
    };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var plant = Choice("PLANT", Plant);
        plant.Description.Add("Enemy", Defender.Title);
        return [plant, Choice("CLEAR", Clear), Choice("SAVE", Save)];
    }

    private Task Plant()
    {
        // Elite room rewards already include a relic, even when the enemies escape.
        EnterCombatWithoutExitingEvent(Defender, [], false);
        return Task.CompletedTask;
    }

    private Task Clear()
    {
        EnterCombatWithoutExitingEvent(Agent.RunState.Act.PullNextEncounter(RoomType.Monster), [new GoldReward(30, Agent)], false);
        return Task.CompletedTask;
    }

    private Task Save()
    {
        ValoPlayerData.GetCreds(Agent).AddCreds(500);
        ValoPlayerData.PersistCreds(Agent);
        return Finish("SAVE");
    }

    internal static bool IsDefense(CombatRoom room) =>
        room.ParentEventId == ModelDb.Event<ValoSpike>().Id && room.RoomType == RoomType.Elite;
}

public sealed class ValoRange() : AgentEvent("headshot_angle")
{
    public override bool IsShared => true;
    internal static bool IsPractice(CombatRoom room) => room.ParentEventId == ModelDb.Event<ValoRange>().Id;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => [Choice("START", Start), Leave()];

    private Task Start()
    {
        EnterCombatWithoutExitingEvent(ModelDb.Encounter<BattlewornDummyEventV3Encounter>(), [], true);
        return Task.CompletedTask;
    }

    public override async Task Resume(AbstractRoom room)
    {
        var combat = (CombatRoom)room;
        await Finish("DONE");
        if (combat.ExtraRewards.TryGetValue(Agent, out var rewards))
            await RewardsCmd.OfferCustom(Agent, rewards.ToList());
    }
}

public sealed class EventCombatRules() : CustomSingletonModel(HookType.Combat)
{
    private readonly Dictionary<Player, (int Creds, bool Potions)> _training = new();
    private int _score;
    internal static bool Practicing(Player player) =>
        player.RunState.CurrentRoom is CombatRoom room && ValoRange.IsPractice(room);

    public override async Task BeforeCombatStart()
    {
        _score = 0;
        _training.Clear();
        if (CombatManager.Instance.DebugOnlyGetState() is not { } state ||
            state.RunState.CurrentRoom is not CombatRoom room || !ValoRange.IsPractice(room)) return;
        foreach (var player in state.Players)
        {
            _training.Add(player, (ValoPlayerData.GetCreds(player).Creds, player.CanUseOrRemovePotions));
            player.CanUseOrRemovePotions = false;
        }
        var timer = state.Enemies.Single().GetPower<BattlewornDummyTimeLimitPower>();
        if (timer != null) await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), timer, 1 - timer.Amount, null, null);
    }

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing) =>
        target.Player is { } player && Practicing(player) ? 0 : amount;

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (_training.Count > 0 && target.IsEnemy && result.Receiver == target)
            _score += result.UnblockedDamage;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        if (!ValoRange.IsPractice(room)) return Task.CompletedTask;
        foreach (var (player, initial) in _training)
        {
            player.CanUseOrRemovePotions = initial.Potions;
            ValoPlayerData.GetCreds(player).LoadFromSave(initial.Creds);
            ValoPlayerData.PersistCreds(player);
            if (_score >= 100 && player.Deck.Cards.Any(c => c.IsUpgradable))
                room.AddExtraReward(player, new CardUpgradeReward(player));
            else if (_score >= 60)
                room.AddExtraReward(player, new CardReward(CardCreationOptions.ForNonCombatWithDefaultOdds([player.Character.CardPool]), 3, player));
            else if (_score >= 30)
                room.AddExtraReward(player, new GoldReward(30, player));
        }
        _training.Clear();
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || CombatManager.Instance.DebugOnlyGetState() is not { RoundNumber: >= 3 } state ||
            state.RunState.CurrentRoom is not CombatRoom room || !ValoSpike.IsDefense(room) ||
            !state.Players.Any(p => p.Creature.IsAlive)) return;
        SfxCmd.Play("event:/sfx/block_break");
        foreach (var enemy in state.Enemies.Where(e => e.IsAlive).ToArray())
            await CreatureCmd.Escape(enemy);
    }
}
