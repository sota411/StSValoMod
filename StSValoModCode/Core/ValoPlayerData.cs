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

    public const int IntelMap = 1;
    public const int IntelInfo = 2;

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
    private static int IntelAct(Player player) => (player.RunState.CurrentActIndex + 1) << 2;

    public static int GetIntel(Player player)
    {
        int value = IntelStates[player];
        return (value & ~(IntelMap | IntelInfo)) == IntelAct(player) ? value & (IntelMap | IntelInfo) : 0;
    }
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
        int value = IntelAct(player) | GetIntel(player) | intel;
        IntelStates[player] = value;
        foreach (var relic in player.Relics) SavedIntelField[relic] = value;
    }

    private static int LoadIntel(Player player)
    {
        int value = 0;
        foreach (var relic in player.Relics) value |= SavedIntelField[relic];
        // Older saves only recorded the two purchase flags.
        return value is > 0 and <= 3 ? IntelAct(player) | value : value;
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
    public bool FirstBloodUsed { get; set; }
    public int SlowTriggers { get; set; }
    public int DebuffsStopped { get; set; }
    public bool PlayedSkillThisTurn { get; set; }
    public bool DiscardedThisTurn { get; set; }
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

    public void ResetCombat()
    {
        Defense = new();
        Recon = new();
        Unsealed = 0;
        PendingRounds = 0;
        PendingWeapons.Clear();
        ResetTurn();
        PendingOperatorReloadTurn = 0;
    }

    public void ResetTurn()
    {
        Defense.ResetTurn();
        Recon.ResetTurn();
        UnsealedThisTurn = 0;
        HushMoneyUsed = false;
        PrecisionUsed = DiscountUsed = false;
        EndTurnDamage = 0;
        ResolvingKeptWeapons = Intercepting = Retained = PlayedRendezvous = FirstBloodUsed = false;
        VipDraws = SlowTriggers = DebuffsStopped = 0;
        PlayedSkillThisTurn = false;
        DiscardedThisTurn = false;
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
    }
}
