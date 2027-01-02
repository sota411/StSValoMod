namespace StSValoMod.StSValoModCode.Core.Rules;

public sealed class ControlState
{
    public const int DefaultThreshold = 2;
    public const int AshenSovereignThreshold = 1;
    public const int MaxReturnsPerTurn = 1;

    public int Count { get; private set; }
    public int ReturnsThisTurn { get; private set; }

    public void ResetCombat()
    {
        Count = 0;
        ReturnsThisTurn = 0;
    }

    public void ResetTurn()
    {
        ReturnsThisTurn = 0;
    }

    public bool AddProgress(int amount, bool ashenSovereign)
    {
        if (amount <= 0) return false;
        int threshold = ashenSovereign ? AshenSovereignThreshold : DefaultThreshold;
        Count += amount;

        if (Count >= threshold && ReturnsThisTurn < MaxReturnsPerTurn)
        {
            Count -= threshold;
            ReturnsThisTurn++;
            if (Count >= threshold)
            {
                Count = threshold - 1;
            }
            return true;
        }

        if (ReturnsThisTurn >= MaxReturnsPerTurn && Count >= threshold)
        {
            Count = threshold - 1;
        }

        return false;
    }

    public bool TryConsumeReturn()
    {
        if (ReturnsThisTurn >= MaxReturnsPerTurn) return false;
        ReturnsThisTurn++;
        return true;
    }
}

public static class CloveRules
{
    public const int StartingOverheal = 10;
    public const int ChrysalisStartingOverheal = 15;
    public const int ShortyStartingOverheal = 6;

    public const int NotDeadYetTurns = 2;
    public const int NotDeadYetIntangibleTurns = 2;
    public const int NotDeadYetBaseOverheal = 10;
    public const int NotDeadYetUpgradeOverhealBonus = 5;
    public const int NotDeadYetChrysalisOverhealBonus = 5;
    public const int ReviveBonusOverheal = 10;

    public const int NaturalUltCapPerTurn = 2;
    public const int MetalWingsTriggerCap = 3;
    public const int SoulFuelTriggerCap = 3;
    public const int RestlessAshTriggerCap = 4;
    public const int CrimsonCocoonCap = 3;
    public const int MothQueenTriggerCap = 4;
    public const int SpectreTriggerCap = 3;
    public const int JudgeTriggerCap = 5;

    public static int ActDamageGoal(int actIndex) => actIndex switch
    {
        <= 0 => 40,
        1 => 55,
        _ => 65
    };

    public static int ComputeCappedOverhealGain(int current, int gain, int maxHp)
    {
        int safeMax = Math.Max(0, maxHp);
        int safeCurrent = Math.Max(0, current);
        int safeGain = Math.Max(0, gain);
        return Math.Max(0, Math.Min(safeGain, safeMax - safeCurrent));
    }

    public static (int Absorbed, int Overflow, int Remaining) ComputeOverhealAbsorption(int current, int incoming)
    {
        int safeCurrent = Math.Max(0, current);
        int safeIncoming = Math.Max(0, incoming);
        int absorbed = Math.Min(safeCurrent, safeIncoming);
        return (absorbed, safeIncoming - absorbed, safeCurrent - absorbed);
    }

    public static (int Heal, int BonusOverheal) ComputeReviveHeal(int maxHp, bool alreadyHealed)
    {
        if (alreadyHealed)
        {
            return (0, ReviveBonusOverheal);
        }
        int safeMaxHp = Math.Max(1, maxHp);
        return ((safeMaxHp + 1) / 2, 0);
    }

    public static int ComputeNotDeadYetOverhealOnEnter(bool hasChrysalis, bool upgraded)
    {
        return NotDeadYetBaseOverheal
            + (upgraded ? NotDeadYetUpgradeOverhealBonus : 0)
            + (hasChrysalis ? NotDeadYetChrysalisOverhealBonus : 0);
    }

    public static float ComputeNotDeadYetProgress(int damageDealt, int damageGoal)
    {
        if (damageGoal <= 0) return 1f;
        return Math.Clamp((float)Math.Max(0, damageDealt) / damageGoal, 0f, 1f);
    }

    public static bool ShouldSurviveNotDeadYet(int damageDealt, int damageGoal, bool killedEnemy)
    {
        return killedEnemy || damageDealt >= damageGoal;
    }

    public static bool TryConsumeTriggerCap(ref int currentCount, int cap)
    {
        if (cap <= 0 || currentCount >= cap) return false;
        currentCount++;
        return true;
    }
}
