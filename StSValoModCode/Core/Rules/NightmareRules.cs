namespace StSValoMod.StSValoModCode.Core.Rules;

public sealed class ReconState
{
    public int Count { get; private set; }
    public int Returns { get; private set; }
    public void ResetTurn() => Returns = 0;

    public bool Progress()
    {
        if (Count == 0)
        {
            Count = 1;
            return false;
        }
        if (!TryReturn()) return false;
        Count = 0;
        return true;
    }

    public bool TryReturn()
    {
        if (Returns >= 1) return false;
        Returns++;
        return true;
    }
}

public static class NightmareRules
{
    public static int UnsealDecay(int unsealedThisTurn, int trail, int haze, bool abyssal) =>
        unsealedThisTurn == 1 ? Math.Min(5, trail) + (abyssal ? 2 : 0) : 0;

    public static bool Executes(int hp, int decay) => hp > 0 && hp <= decay;
    public static int Remaining(int decay, bool haze, bool markedWithOdin)
    {
        if (markedWithOdin || decay == 0) return decay;
        if (haze) return decay - Math.Max(1, decay / 4);
        return decay - Math.Max(1, (int)(decay * 2L / 5));
    }

    public static int RemainingHp(int hp, int maxHp, int damage, int block) =>
        Math.Clamp(hp - Math.Max(0, damage - block), 0, maxHp);

    public static int MaxHpLoss(int maxHp) => maxHp > 1 ? 1 : 0;

    public static int Price(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count >= 8) return 9999;
        int damage = 1;
        for (int i = 2; i <= count; i++) damage *= i;
        return damage;
    }
}
