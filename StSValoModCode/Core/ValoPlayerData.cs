using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Core;

public static class ValoPlayerData
{
    private static readonly SavedSpireField<RelicModel, int> SavedCredsField =
        new(() => CredsState.StartingCreds, "ValoCreds");

    private static readonly SavedSpireField<RelicModel, int> SavedVersionField =
        new(() => 0, "ValoSaveVersion");

    public const int IntelMap = IntelRules.Map;
    public const int IntelInfo = IntelRules.Info;

    private static readonly SavedSpireField<RelicModel, int> SavedIntelField =
        new(() => 0, "ValoIntel");

    private static readonly SpireField<Player, int> SaveRevisions = new(() => 0);

    private static readonly SpireField<Player, CredsState> CredsStates =
        new(player =>
        {
            var state = new CredsState();
            var anchor = GetLatestSaveAnchor(player);
            if (anchor != null)
            {
                state.LoadFromSave(SavedCredsField[anchor]);
                SaveRevisions[player] = SavedVersionField[anchor];
            }
            return state;
        });

    private static readonly SpireField<Player, EntryFlaggerState> EntryStates = new(() => new EntryFlaggerState());
    private static readonly SpireField<Player, int> IntelStates = new(LoadIntel);
    private static readonly SpireField<Player, UltChargeState> UltStates =
        new(player => new UltChargeState(player.Character is IValoAgentCharacter agent ? agent.UltThreshold : 6));
    private static readonly SpireField<Player, PendingCardReturns> PendingReturns = new(() => new PendingCardReturns());
    private static readonly SpireField<Player, CombatTurnFlags> TurnFlags = new(() => new CombatTurnFlags());

    public static CredsState GetCreds(Player player) => CredsStates[player]!;
    public static EntryFlaggerState GetEntry(Player player) => EntryStates[player]!;

    public static int GetIntel(Player player) => IntelRules.Restore(IntelStates[player]);
    public static UltChargeState GetUlt(Player player) => UltStates[player]!;
    public static PendingCardReturns GetPending(Player player) => PendingReturns[player]!;
    public static CombatTurnFlags GetTurnFlags(Player player) => TurnFlags[player]!;

    public static void PersistCreds(Player player)
    {
        if (player.Relics.Count == 0) return;
        var state = GetCreds(player);
        int nextRevision = SaveRevisions[player] + 1;
        SaveRevisions[player] = nextRevision;
        // Mirror across all owned relics so removing/trading any single relic (e.g. starter slot) cannot lose saved Creds/weapon.
        foreach (var relic in player.Relics)
        {
            SavedCredsField[relic] = state.Creds;
            SavedVersionField[relic] = nextRevision;
        }
    }

    public static void AddIntel(Player player, int intel)
    {
        int value = IntelRules.Merge(IntelStates[player], intel);
        IntelStates[player] = value;
        foreach (var relic in player.Relics) SavedIntelField[relic] = value;
    }

    private static int LoadIntel(Player player)
    {
        int value = 0;
        foreach (var relic in player.Relics) value |= SavedIntelField[relic];
        // Older saves may also contain per-act bits; only the purchased flags persist.
        return IntelRules.Restore(value);
    }

    private static RelicModel? GetLatestSaveAnchor(Player player)
    {
        RelicModel? best = null;
        int bestVersion = 0;
        foreach (var relic in player.Relics)
        {
            int version = SavedVersionField[relic];
            if (version > bestVersion)
            {
                bestVersion = version;
                best = relic;
            }
        }
        return best;
    }
}

public sealed class CombatTurnFlags
{
    public ReconState Recon { get; private set; } = new();
    public int Unsealed { get; set; }
    public int UnsealedThisTurn { get; set; }
    public bool HushMoneyUsed { get; set; }
    public DefenseState Defense { get; private set; } = new();
    public Queue<(CardModel Template, bool Retain, bool Discount)> PendingWeapons { get; } = new();
    public bool PrecisionUsed { get; set; }
    public bool DiscountUsed { get; set; }
    public int EndTurnDamage { get; set; }
    public int PendingRounds { get; set; }
    public bool ResolvingKeptWeapons { get; set; }
    public bool Intercepting { get; set; }
    public int VipDraws { get; set; }
    public bool Retained { get; set; }
    public bool PlayedRendezvous { get; set; }
    public int SlowTriggers { get; set; }
    public int DebuffsStopped { get; set; }
    public bool PlayedSkillThisTurn { get; set; }
    public int DiscardsThisTurn { get; set; }
    public bool DiscardedThisTurn => DiscardsThisTurn > 0;
    public bool UsedTailwindThisTurn { get; set; }
    public bool GainedAirborneThisTurn { get; set; }
    public int WindRidingTriggersThisTurn { get; set; }
    public int BladeStormRefillsThisTurn { get; set; }
    public int KillsThisTurn { get; set; }
    public int KunaiPlayedThisTurn { get; set; }
    public int KunaiReloadedThisTurn { get; set; }
    public int HonedBladesTriggersThisTurn { get; set; }
    public bool UnleashedGaleDrawUsedThisTurn { get; set; }
    public bool NextAttackBuffActive { get; set; }
    public int FreeCardsRemainingThisTurn { get; set; }
    public CardModel? FreeCardSource { get; set; }
    public int CardsPlayedThisTurn { get; set; }
    public int BreachTempoTriggersThisTurn { get; set; }
    public bool PhantomStepUsedThisTurn { get; set; }
    public int PendingOperatorReloadTurn { get; set; }
    public ControlState Control { get; private set; } = new();
    public bool OverhealSpentThisTurn { get; set; }
    public int OverhealSpendCount { get; set; }
    public int ExhaustTriggersThisTurn { get; set; }
    public bool DefyDeathTriggeredThisCombat { get; set; }
    public bool NotDeadYetRevivedThisCombat { get; set; }
    public int NotDeadYetDamageDealt { get; set; }
    public List<CardModel> BanishedDefenseCards { get; } = [];
    public bool BanishingDefense { get; set; }
    public bool ShortyUsedThisTurn { get; set; }
    public int SpectreTriggersThisTurn { get => _spectreTriggers; set => _spectreTriggers = value; }
    public int JudgeTriggersThisTurn { get => _judgeTriggers; set => _judgeTriggers = value; }
    public int MetalWingsTriggersThisTurn { get => _metalWingsTriggers; set => _metalWingsTriggers = value; }
    public int SoulFuelTriggersThisTurn { get => _soulFuelTriggers; set => _soulFuelTriggers = value; }
    public int RestlessAshTriggersThisTurn { get => _restlessAshTriggers; set => _restlessAshTriggers = value; }
    public int CrimsonCocoonTriggersThisTurn { get => _crimsonCocoonTriggers; set => _crimsonCocoonTriggers = value; }
    public int MothQueenTriggersThisTurn { get => _mothQueenTriggers; set => _mothQueenTriggers = value; }
    public bool EdinburghGrimoireUsedThisCombat { get; set; }
    public bool HourglassShardUsedThisTurn { get; set; }
    public int BeyondTheGraveTriggersThisTurn { get; set; }
    public int LeithMuralTriggersThisTurn { get; set; }
    public int NextAttackBonusDamage { get; set; }
    public bool DirectHpLossActive { get; set; }

    public bool TryConsumeMetalWingsTrigger() => TryConsumeCap(ref _metalWingsTriggers, CloveRules.MetalWingsTriggerCap);
    public bool TryConsumeSoulFuelTrigger() => TryConsumeCap(ref _soulFuelTriggers, CloveRules.SoulFuelTriggerCap);
    public bool TryConsumeRestlessAshTrigger() => TryConsumeCap(ref _restlessAshTriggers, CloveRules.RestlessAshTriggerCap);
    public bool TryConsumeCrimsonCocoonTrigger() => TryConsumeCap(ref _crimsonCocoonTriggers, CloveRules.CrimsonCocoonCap);
    public bool TryConsumeMothQueenTrigger() => TryConsumeCap(ref _mothQueenTriggers, CloveRules.MothQueenTriggerCap);
    public bool TryConsumeSpectreTrigger() => TryConsumeCap(ref _spectreTriggers, CloveRules.SpectreTriggerCap);
    public bool TryConsumeJudgeTrigger() => TryConsumeCap(ref _judgeTriggers, CloveRules.JudgeTriggerCap);

    private int _metalWingsTriggers;
    private int _soulFuelTriggers;
    private int _restlessAshTriggers;
    private int _crimsonCocoonTriggers;
    private int _mothQueenTriggers;
    private int _spectreTriggers;
    private int _judgeTriggers;

    private static bool TryConsumeCap(ref int count, int cap) => CloveRules.TryConsumeTriggerCap(ref count, cap);

    public void ResetCombat()
    {
        Defense = new();
        Recon = new();
        Control = new();
        Unsealed = 0;
        PendingRounds = 0;
        PendingWeapons.Clear();
        DefyDeathTriggeredThisCombat = false;
        NotDeadYetRevivedThisCombat = false;
        NotDeadYetDamageDealt = 0;
        BanishedDefenseCards.Clear();
        BanishingDefense = false;
        EdinburghGrimoireUsedThisCombat = false;
        DirectHpLossActive = false;
        ResetTurn();
        PendingOperatorReloadTurn = 0;
    }

    public void ResetTurn()
    {
        Defense.ResetTurn();
        Recon.ResetTurn();
        Control.ResetTurn();
        UnsealedThisTurn = 0;
        HushMoneyUsed = false;
        PrecisionUsed = DiscountUsed = false;
        EndTurnDamage = 0;
        ResolvingKeptWeapons = Intercepting = Retained = PlayedRendezvous = false;
        VipDraws = SlowTriggers = DebuffsStopped = 0;
        PlayedSkillThisTurn = false;
        DiscardsThisTurn = 0;
        UsedTailwindThisTurn = false;
        GainedAirborneThisTurn = false;
        WindRidingTriggersThisTurn = 0;
        BladeStormRefillsThisTurn = 0;
        KillsThisTurn = 0;
        KunaiPlayedThisTurn = 0;
        KunaiReloadedThisTurn = 0;
        HonedBladesTriggersThisTurn = 0;
        UnleashedGaleDrawUsedThisTurn = false;
        NextAttackBuffActive = false;
        FreeCardsRemainingThisTurn = 0;
        FreeCardSource = null;
        CardsPlayedThisTurn = 0;
        BreachTempoTriggersThisTurn = 0;
        PhantomStepUsedThisTurn = false;
        OverhealSpentThisTurn = false;
        OverhealSpendCount = 0;
        ExhaustTriggersThisTurn = 0;
        ShortyUsedThisTurn = false;
        SpectreTriggersThisTurn = 0;
        JudgeTriggersThisTurn = 0;
        MetalWingsTriggersThisTurn = 0;
        SoulFuelTriggersThisTurn = 0;
        RestlessAshTriggersThisTurn = 0;
        CrimsonCocoonTriggersThisTurn = 0;
        MothQueenTriggersThisTurn = 0;
        HourglassShardUsedThisTurn = false;
        BeyondTheGraveTriggersThisTurn = 0;
        LeithMuralTriggersThisTurn = 0;
        NextAttackBonusDamage = 0;
    }
}
