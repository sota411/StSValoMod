namespace StSValoMod.StSValoModCode.Core.Rules;

public enum WeaponTier
{
    Eco = 0,
    Sheriff = 1,
    Spectre = 2,
    Vandal = 3,
    Phantom = 4,
    Operator = 5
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

public sealed class CredsState
{
    public const int StartingCreds = 800;
    public const int MaxCreds = 9000;
    public const int KillRewardAmount = 200;
    public const int MaxKillRewardPerCombat = 1000;
    public const int KeepRepairCost = 400;
    public const int KeepHpLossThreshold = 10;
    public const int EcoVictoryBonus = 800;

    public int Creds { get; private set; }
    public int KillRewardEarnedThisCombat { get; private set; }
    public WeaponTier EquippedWeapon { get; private set; } = WeaponTier.Eco;
    public WeaponTier CarriedWeapon { get; private set; } = WeaponTier.Eco;
    public bool BuyBonusTriggeredThisCombat { get; set; }
    public bool InitialBuyCompletedThisCombat { get; set; }
    public int CombatStartHp { get; set; }

    public CredsState(int startingCreds = StartingCreds)
    {
        Creds = ClampCreds(startingCreds);
    }

    public static int GetWeaponCost(WeaponTier tier) => tier switch
    {
        WeaponTier.Eco => 0,
        WeaponTier.Sheriff => 800,
        WeaponTier.Spectre => 1600,
        WeaponTier.Vandal => 2900,
        WeaponTier.Phantom => 2900,
        WeaponTier.Operator => 4700,
        _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, null)
    };

    public static int GetVictoryBaseReward(VictoryType type) => type switch
    {
        VictoryType.Regular => 3000,
        VictoryType.Elite => 4000,
        VictoryType.Boss => 5000,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public bool IsPaidWeaponEquipped => EquippedWeapon != WeaponTier.Eco;
    public bool HasCarriedPaidWeapon => CarriedWeapon != WeaponTier.Eco;

    public void ResetCombatCounters()
    {
        KillRewardEarnedThisCombat = 0;
        BuyBonusTriggeredThisCombat = false;
        InitialBuyCompletedThisCombat = false;
        EquippedWeapon = WeaponTier.Eco;
    }

    public int AddCreds(int amount)
    {
        if (amount <= 0) return 0;
        int before = Creds;
        Creds = ClampCreds(Creds + amount);
        return Creds - before;
    }

    public int AddKillReward(bool isEligibleEnemy)
    {
        if (!isEligibleEnemy) return 0;
        int remainingCap = MaxKillRewardPerCombat - KillRewardEarnedThisCombat;
        if (remainingCap <= 0) return 0;

        int raw = Math.Min(KillRewardAmount, remainingCap);
        KillRewardEarnedThisCombat += raw;
        return AddCreds(raw);
    }

    public int AddVictoryReward(VictoryType type, bool ecoActive)
    {
        int total = GetVictoryBaseReward(type) + (ecoActive ? EcoVictoryBonus : 0);
        return AddCreds(total);
    }

    public bool CanAfford(WeaponTier tier) => Creds >= GetWeaponCost(tier);

    public bool TrySpend(WeaponTier tier)
    {
        int cost = GetWeaponCost(tier);
        if (Creds < cost) return false;
        Creds -= cost;
        EquippedWeapon = tier;
        return true;
    }

    public bool TrySpendKeepRepair()
    {
        if (!HasCarriedPaidWeapon || Creds < KeepRepairCost) return false;
        Creds -= KeepRepairCost;
        EquippedWeapon = CarriedWeapon;
        return true;
    }

    public void EquipCarriedWithoutRepair()
    {
        EquippedWeapon = HasCarriedPaidWeapon ? CarriedWeapon : WeaponTier.Eco;
    }

    public void Equip(WeaponTier tier)
    {
        EquippedWeapon = tier;
    }

    public bool EvaluateKeepWeapon(bool combatWon, bool playerAlive, int combatStartHp, int combatEndHp)
    {
        int hpLost = Math.Max(0, combatStartHp - combatEndHp);
        bool keep = combatWon && playerAlive && IsPaidWeaponEquipped && hpLost <= KeepHpLossThreshold;
        CarriedWeapon = keep ? EquippedWeapon : WeaponTier.Eco;
        return keep;
    }

    public void LoadFromSave(int creds, WeaponTier carriedWeapon)
    {
        Creds = ClampCreds(creds);
        CarriedWeapon = carriedWeapon;
    }

    public void SetCredsForTest(int creds) => Creds = ClampCreds(creds);

    private static int ClampCreds(int value) => Math.Clamp(value, 0, MaxCreds);
}

public sealed class EntryFlaggerState
{
    public const int DefaultThreshold = 2;
    public const int JettDiffThreshold = 1;
    public const int MaxRechargesPerTurn = 3;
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

        // Prevent banking excess progress beyond cap so hitting cap doesn't dump 3 instant recharges next turn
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
    private bool _readyAnnounced;

    public UltChargeState(int threshold = 6)
    {
        if (threshold <= 0) throw new ArgumentOutOfRangeException(nameof(threshold));
        Threshold = threshold;
    }

    public void ResetCombat()
    {
        Charge = 0;
        PendingUlt = false;
        BonusTriggerUsedThisTurn = false;
        _readyAnnounced = false;
    }

    public void ResetTurn()
    {
        BonusTriggerUsedThisTurn = false;
    }

    public bool OnAttackHit(bool brokeBlock, int hpLost, bool isMine)
    {
        if (!isMine || BonusTriggerUsedThisTurn) return false;
        if (!brokeBlock && hpLost < SingleHitHpThreshold) return false;
        BonusTriggerUsedThisTurn = true;
        return AddDirect(1);
    }

    public bool OnDirectBlockBreak(bool isMine)
    {
        if (!isMine || BonusTriggerUsedThisTurn) return false;
        BonusTriggerUsedThisTurn = true;
        return AddDirect(1);
    }

    public bool OnKill(bool isEligibleEnemy)
    {
        if (!isEligibleEnemy) return false;
        return AddDirect(2);
    }

    public bool AddDirect(int amount)
    {
        if (amount <= 0) return PendingUlt;
        Charge = Math.Min(Threshold, Charge + amount);
        if (Charge >= Threshold)
        {
            PendingUlt = true;
        }
        return PendingUlt;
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
        return hasUpdraftBoots ? 5 : 3;
    }

    public static (int reducedDamage, int remainingStacks) MitigateIncomingAttack(int rawDamage, int stacks)
    {
        if (stacks <= 0 || rawDamage <= 0) return (Math.Max(0, rawDamage), Math.Max(0, stacks));
        int reduced = (int)Math.Floor(rawDamage * 0.7m);
        return (reduced, stacks - 1);
    }

    public static int DecayAtTurnEnd(int stacks, bool driftActive, bool permanent)
    {
        if (stacks <= 0) return 0;
        if (driftActive || permanent) return stacks;
        return Math.Max(0, stacks - 1);
    }
}
