using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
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

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice("PLANT", Plant), Choice("CLEAR", Clear), Choice("SAVE", Save)];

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
    internal const int DefenseTurns = 3;
    internal static readonly int[] Thresholds = [30, 60, 100];
    private bool _detonated;
    private int _score;
    internal static bool Practicing(Player player) =>
        player.RunState.CurrentRoom is CombatRoom room && ValoRange.IsPractice(room);

    public override async Task BeforeCombatStart()
    {
        _detonated = false;
        _score = 0;
        _training.Clear();
        if (CombatManager.Instance.DebugOnlyGetState() is not { } state ||
            state.RunState.CurrentRoom is not CombatRoom room) return;
        if (ValoSpike.IsDefense(room)) CombatObjective.ShowObjective(false);
        if (!ValoRange.IsPractice(room)) return;
        CombatObjective.ShowObjective(true);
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
        {
            _score += result.UnblockedDamage;
            CombatObjective.Current?.UpdateValue(_score);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (!ValoRange.IsPractice(room) && !ValoSpike.IsDefense(room)) return;
        string result = "done";
        foreach (var (player, initial) in _training)
        {
            player.CanUseOrRemovePotions = initial.Potions;
            ValoPlayerData.GetCreds(player).LoadFromSave(initial.Creds);
            ValoPlayerData.PersistCreds(player);
            Reward? reward = _score switch
            {
                _ when _score >= Thresholds[2] && player.Deck.Cards.Any(c => c.IsUpgradable) => new CardUpgradeReward(player),
                _ when _score >= Thresholds[1] => new CardReward(CardCreationOptions.ForNonCombatWithDefaultOdds([player.Character.CardPool]), 3, player),
                _ when _score >= Thresholds[0] => new GoldReward(30, player),
                _ => null
            };
            if (reward != null) room.AddExtraReward(player, reward);
            if (LocalContext.IsMe(player)) result = reward switch
            {
                CardUpgradeReward => "upgrade",
                CardReward => "card",
                GoldReward => "gold",
                _ => "done"
            };
        }
        if (CombatObjective.Current is { } hud)
        {
            if (!_detonated) await hud.FinishAsync(result);
            hud.QueueFree();
        }
        _training.Clear();
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || CombatManager.Instance.DebugOnlyGetState() is not { } state ||
            state.RunState.CurrentRoom is not CombatRoom room || !ValoSpike.IsDefense(room) ||
            !state.Players.Any(p => p.Creature.IsAlive)) return;
        if (state.RoundNumber < DefenseTurns)
        {
            CombatObjective.Current?.UpdateValue(DefenseTurns - state.RoundNumber);
            return;
        }
        _detonated = true;
        if (CombatObjective.Current is { } hud) await hud.FinishAsync("detonated");
        foreach (var enemy in state.Enemies.Where(e => e.IsAlive).ToArray())
            await CreatureCmd.Escape(enemy);
    }
}
