namespace StSValoMod.StSValoModCode.Core.Rules;

public enum WeaponTier
{
    Eco = 0,
    Sheriff = 1,
    Vandal = 2,
    Operator = 3,
    Ghost = 4,
    Phantom = 5,
    Frenzy = 6,
    Bulldog = 7,
    Odin = 8,
    Shorty = 9,
    Spectre = 10,
    Judge = 11
}

public enum VictoryType
{
    Regular,
    Elite,
    Boss
}

public enum PendingReturnKind
{
    None,
    Ult,
    Operator,
    Tailwind
}

public static class IntelRules
{
    public const int Map = 1;
    public const int Info = 2;
    private const int All = Map | Info;

    public static int Merge(int current, int purchased) => (current | purchased) & All;

    public static int Restore(int saved) => saved & All;
}

public readonly record struct KillRewardDecision(bool IsPrimary, bool GainsUlt);

public static class KillRewardRules
{
    public static KillRewardDecision ForPlayer(bool hasKiller, bool isAlive, bool isCredited, bool isSoloFallback)
    {
        if (!isAlive || (!hasKiller && !isSoloFallback)) return new KillRewardDecision(false, false);
        return new KillRewardDecision(isCredited || isSoloFallback, GainsUlt: true);
    }
}

public sealed class CredsState
{
    public const int StartingCreds = 1000;
    public const int MaxCreds = 4000;

    public int Creds { get; private set; }
    public WeaponTier EquippedWeapon { get; private set; } = WeaponTier.Eco;
    public bool BuyBonusTriggeredThisCombat { get; set; }
    public bool InitialBuyCompletedThisCombat { get; set; }

    public CredsState(int startingCreds = StartingCreds)
    {
        Creds = ClampCreds(startingCreds);
    }

    public static int GetWeaponCost(WeaponTier tier) => tier switch
    {
        WeaponTier.Eco => 0,
        WeaponTier.Sheriff or WeaponTier.Ghost or WeaponTier.Frenzy or WeaponTier.Shorty => 1000,
        WeaponTier.Vandal or WeaponTier.Phantom or WeaponTier.Bulldog or WeaponTier.Spectre => 2000,
        WeaponTier.Operator or WeaponTier.Odin or WeaponTier.Judge => 3000,
        _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, null)
    };

    public static int GetVictoryBaseReward(VictoryType type) => type switch
    {
        VictoryType.Regular => 250,
        VictoryType.Elite => 500,
        VictoryType.Boss => 1000,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public bool IsPaidWeaponEquipped => EquippedWeapon != WeaponTier.Eco;

    public void ResetCombatCounters()
    {
        CardIncome = 0;
        BuyBonusTriggeredThisCombat = false;
        InitialBuyCompletedThisCombat = false;
        EquippedWeapon = WeaponTier.Eco;
    }

    public const int CardIncomeCap = 500;
    public int CardIncome { get; private set; }

    public int AddCardIncome(int amount)
    {
        int gained = AddCreds(Math.Min(amount, CardIncomeCap - CardIncome));
        CardIncome += gained;
        return gained;
    }

    public int AddCreds(int amount)
    {
        if (amount <= 0) return 0;
        int before = Creds;
        Creds = ClampCreds(Creds + amount);
        return Creds - before;
    }

    public int AddVictoryReward(VictoryType type)
    {
        return AddCreds(GetVictoryBaseReward(type));
    }

    public bool CanAfford(WeaponTier tier) => Creds >= GetWeaponCost(tier);

    public bool CanSelectWeapon(WeaponTier tier, bool hasOperatorUnlock)
    {
        if (!hasOperatorUnlock && tier is WeaponTier.Operator or WeaponTier.Odin or WeaponTier.Judge) return false;
        return CanAfford(tier);
    }

    public bool TrySpend(WeaponTier tier)
    {
        int cost = GetWeaponCost(tier);
        if (Creds < cost) return false;
        Creds -= cost;
        EquippedWeapon = tier;
        return true;
    }

    public bool TrySpendAmount(int amount)
    {
        if (amount <= 0 || Creds < amount) return false;
        Creds -= amount;
        return true;
    }

    public void Equip(WeaponTier tier)
    {
        EquippedWeapon = tier;
    }

    public void LoadFromSave(int creds)
    {
        Creds = ClampCreds(creds);
    }

    public void SetCredsForTest(int creds) => Creds = ClampCreds(creds);

    private static int ClampCreds(int value) => Math.Clamp(value, 0, MaxCreds);
}

public sealed class EntryFlaggerState
{
    public const int DefaultThreshold = 2;
    public const int JettDiffThreshold = 1;
    public const int MaxRechargesPerTurn = 1;
    public const int SingleHitHpThreshold = 10;

    public int Count { get; private set; }
    public int RechargesThisTurn { get; private set; }

    public void ResetCombat()
    {
        Count = 0;
        RechargesThisTurn = 0;
    }

    public void ResetTurn()
    {
        RechargesThisTurn = 0;
    }

    public int OnAttackHit(bool brokeBlock, int hpLost, bool isMine, bool jettDiffActive)
    {
        if (!isMine) return 0;
        if (!brokeBlock && hpLost < SingleHitHpThreshold) return 0;
        return AddProgress(1, jettDiffActive);
    }

    public int OnDirectBlockBreak(bool isMine, bool jettDiffActive)
    {
        if (!isMine) return 0;
        return AddProgress(1, jettDiffActive);
    }

    public int OnKill(bool isEligibleEnemy, bool jettDiffActive)
    {
        if (!isEligibleEnemy) return 0;
        return AddProgress(2, jettDiffActive);
    }

    public int AddProgress(int amount, bool jettDiffActive)
    {
        if (amount <= 0) return 0;
        int threshold = jettDiffActive ? JettDiffThreshold : DefaultThreshold;
        Count += amount;

        int triggered = 0;
        while (Count >= threshold && RechargesThisTurn < MaxRechargesPerTurn)
        {
            Count -= threshold;
            RechargesThisTurn++;
            triggered++;
        }

        // Prevent banking excess progress beyond cap so hitting cap doesn't trigger instant recharges next turn
        if (RechargesThisTurn >= MaxRechargesPerTurn && Count >= threshold)
        {
            Count = threshold - 1;
        }

        return triggered;
    }

    public bool TryConsumeManualRecharge()
    {
        if (RechargesThisTurn >= MaxRechargesPerTurn) return false;
        RechargesThisTurn++;
        return true;
    }
}

public sealed class UltChargeState
{
    public const int SingleHitHpThreshold = 10;

    public int Threshold { get; }
    public int Charge { get; private set; }
    public bool PendingUlt { get; private set; }
    public bool BonusTriggerUsedThisTurn { get; private set; }
    public bool IsSuspendedDeath { get; set; }
    private bool _readyAnnounced;
    private int _natural;
    private bool _nightmareUsed;
    private bool _overhealUsed;

    public UltChargeState(int threshold = 6)
    {
        if (threshold <= 0) throw new ArgumentOutOfRangeException(nameof(threshold));
        Threshold = threshold;
    }

    public void ResetCombat()
    {
        Charge = 0;
        PendingUlt = false;
        IsSuspendedDeath = false;
        _natural = 0;
        _nightmareUsed = false;
        _overhealUsed = false;
        BonusTriggerUsedThisTurn = false;
        _readyAnnounced = false;
    }

    public void ResetTurn()
    {
        _natural = 0;
        _nightmareUsed = false;
        _overhealUsed = false;
        BonusTriggerUsedThisTurn = false;
    }

    public bool OnAttackHit(bool brokeBlock, int hpLost, bool isMine)
    {
        if (IsSuspendedDeath || !isMine || BonusTriggerUsedThisTurn) return false;
        if (!brokeBlock && hpLost < SingleHitHpThreshold) return false;
        BonusTriggerUsedThisTurn = true;
        return AddNatural(1);
    }

    public bool OnDirectBlockBreak(bool isMine)
    {
        if (IsSuspendedDeath || !isMine || BonusTriggerUsedThisTurn) return false;
        BonusTriggerUsedThisTurn = true;
        return AddNatural(1);
    }

    public bool OnKill(bool isEligibleEnemy, bool isPrimary = true)
    {
        if (IsSuspendedDeath || !isEligibleEnemy) return false;
        return AddNatural(isPrimary ? 2 : 1);
    }

    public bool OnNightmare()
    {
        if (IsSuspendedDeath || _nightmareUsed) return false;
        _nightmareUsed = true;
        return AddNatural(1);
    }

    public bool OnOverhealSpent()
    {
        if (IsSuspendedDeath || _overhealUsed) return false;
        _overhealUsed = true;
        return AddNatural(1);
    }

    private bool AddNatural(int amount)
    {
        if (IsSuspendedDeath) return false;
        int gain = Math.Min(amount, 2 - _natural);
        _natural += gain;
        return gain > 0 && AddDirect(gain);
    }

    public bool AddDirect(int amount)
    {
        if (IsSuspendedDeath) return false;
        if (amount <= 0) return PendingUlt;
        Charge = Math.Min(Threshold, Charge + amount);
        if (Charge >= Threshold)
        {
            PendingUlt = true;
        }
        return PendingUlt;
    }

    public void ClearPending()
    {
        PendingUlt = false;
        Charge = 0;
        _readyAnnounced = false;
    }

    public bool ConfirmUltAddedToHand(bool addedSuccessfully)
    {
        if (!PendingUlt || !addedSuccessfully) return false;
        PendingUlt = false;
        Charge = 0;
        _readyAnnounced = false;
        return true;
    }

    public bool ConsumeReadyAnnouncement()
    {
        if (Charge < Threshold || _readyAnnounced) return false;
        _readyAnnounced = true;
        return true;
    }
}

public sealed class PendingCardReturns
{
    public bool Ult { get; set; }
    public bool Operator { get; set; }
    public bool Tailwind { get; set; }

    public void ResetCombat()
    {
        Ult = false;
        Operator = false;
        Tailwind = false;
    }

    public PendingReturnKind DequeueNext(int handCount)
    {
        if (handCount >= HandSpaceRules.MaxHandSize)
        {
            return PendingReturnKind.None;
        }

        if (Ult)
        {
            Ult = false;
            return PendingReturnKind.Ult;
        }
        if (Operator)
        {
            Operator = false;
            return PendingReturnKind.Operator;
        }
        if (Tailwind)
        {
            Tailwind = false;
            return PendingReturnKind.Tailwind;
        }
        return PendingReturnKind.None;
    }
}

public static class HandSpaceRules
{
    public const int MaxHandSize = 10;

    public static int ComputeSpawnCount(int requested, int currentHandCount)
    {
        if (requested <= 0) return 0;
        int free = MaxHandSize - Math.Max(0, currentHandCount);
        return Math.Clamp(requested, 0, Math.Max(0, free));
    }
}

public static class AirborneRules
{
    public static int AttackBonus(int stacks, bool hasUpdraftBoots)
    {
        if (stacks <= 0) return 0;
        return hasUpdraftBoots ? 2 : 1;
    }

    public static int DecayAtTurnEnd(int stacks, bool driftActive, bool permanent)
    {
        if (stacks <= 0) return 0;
        if (driftActive || permanent) return stacks;
        return Math.Max(0, stacks - 1);
    }

    public static (int NextStacks, int Consumed) Consume(int currentStacks, int requested)
    {
        if (currentStacks <= 0 || requested <= 0) return (Math.Max(0, currentStacks), 0);
        int consumed = Math.Min(currentStacks, requested);
        return (currentStacks - consumed, consumed);
    }

    public static int DoubleOrInit(int currentStacks)
    {
        return currentStacks <= 0 ? 1 : currentStacks * 2;
    }

    public static bool IsFirstGain(bool hasAirborne, bool alreadyGainedThisTurn)
    {
        return hasAirborne && !alreadyGainedThisTurn;
    }
}

public static class KunaiReloadRules
{
    // Includes the killing Kunai itself because AfterCardPlayed runs after AfterDeath.
    public static int ComputeReloadCount(int kunaiPlayedThisTurn, int kunaiReloadedThisTurn)
    {
        return kunaiReloadedThisTurn == 0 ? Math.Min(2, kunaiPlayedThisTurn + 1) : 0;
    }
}

public sealed class DefenseState
{
    public int Count { get; private set; }
    private int _returns;

    public bool ReachedTwoThisTurn { get; private set; }

    public void ResetTurn()
    {
        _returns = 0;
        ReachedTwoThisTurn = false;
    }

    public bool Trigger()
    {
        if (++Count < 2) return false;
        Count = 0;
        ReachedTwoThisTurn = true;
        return TryRecharge();
    }

    public bool TryRecharge()
    {
        if (_returns >= 1) return false;
        _returns++;
        return true;
    }
}
