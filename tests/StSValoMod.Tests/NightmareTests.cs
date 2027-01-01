using StSValoMod.StSValoModCode.Core.Rules;
using Xunit;

namespace StSValoMod.Tests;

public class NightmareTests
{
    [Fact]
    public void ReconSharesManualLimitAndResetsPerPlayer()
    {
        var a = new ReconState();
        var b = new ReconState();
        Assert.False(a.Progress());
        Assert.True(a.Progress());
        Assert.False(a.TryReturn());
        Assert.False(a.Progress());
        Assert.False(a.Progress());
        Assert.False(a.TryReturn());
        Assert.Equal(0, b.Count);
        a.ResetTurn();
        Assert.True(a.Progress());
        Assert.False(b.Progress());
    }

    [Theory]
    [InlineData(1, 0, 0, false, 0)]
    [InlineData(1, 1, 0, false, 1)]
    [InlineData(1, 3, 0, false, 3)]
    [InlineData(1, 3, 2, true, 5)]
    [InlineData(1, 10, 0, false, 5)]
    [InlineData(2, 3, 2, true, 0)]
    [InlineData(2, 3, 0, false, 0)]
    public void TrailCapsAtFiveAndHazeOnlyAffectsDecay(int count, int trail, int haze, bool abyssal, int expected)
    {
        Assert.Equal(expected, NightmareRules.UnsealDecay(count, trail, haze, abyssal));
    }

    [Fact]
    public void ExecutionAndDecay()
    {
        Assert.False(NightmareRules.Executes(8, 7));
        Assert.True(NightmareRules.Executes(7, 7));
        Assert.False(NightmareRules.Executes(0, 7));
        Assert.Equal(5, NightmareRules.Remaining(7, false, false));
        Assert.Equal(6, NightmareRules.Remaining(10, false, false));
        Assert.Equal(0, NightmareRules.Remaining(0, false, false));
        Assert.Equal(1, NightmareRules.Remaining(2, false, false));
        Assert.Equal(4, NightmareRules.Remaining(6, false, false));
        Assert.Equal(10, NightmareRules.Remaining(10, false, true));
        Assert.Equal(6, NightmareRules.Remaining(7, true, false));
        Assert.Equal(7, NightmareRules.Remaining(7, true, true));
        Assert.Equal(0, NightmareRules.Remaining(1, false, false));
    }

    [Fact]
    public void HeavyPriceCapsBeforeOverflow()
    {
        Assert.Equal(new[] {1, 1, 2, 6, 24, 120, 720, 5040, 9999}, Enumerable.Range(0,9).Select(NightmareRules.Price));
        Assert.Equal(9999, NightmareRules.Price(int.MaxValue));
        Assert.Equal(0, NightmareRules.MaxHpLoss(1));
        Assert.Equal(1, NightmareRules.MaxHpLoss(2));
    }

    [Fact]
    public void PurchasesRespectUnlockAndCost()
    {
        var creds = new CredsState(3000);
        Assert.False(creds.CanSelectWeapon(WeaponTier.Odin, false));
        Assert.True(creds.CanSelectWeapon(WeaponTier.Odin, true));
        Assert.True(creds.TrySpend(WeaponTier.Frenzy));
        Assert.False(creds.CanSelectWeapon(WeaponTier.Odin, true));
        Assert.True(creds.TrySpend(WeaponTier.Bulldog));
        Assert.Equal(0, creds.Creds);
    }
}
