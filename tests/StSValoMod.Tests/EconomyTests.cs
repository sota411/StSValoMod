using StSValoMod.StSValoModCode.Core.Rules;
using Xunit;

namespace StSValoMod.Tests;

public class EconomyTests
{
    [Theory]
    [InlineData(WeaponTier.Sheriff)]
    [InlineData(WeaponTier.Ghost)]
    [InlineData(WeaponTier.Frenzy)]
    public void RegularWinAndRepeatedCardIncomeCannotFundEveryBuy(WeaponTier tier)
    {
        var state = new CredsState();
        Assert.True(state.TrySpend(tier));
        Assert.Equal(250, state.AddCardIncome(250));
        Assert.Equal(250, state.AddCardIncome(1000));
        Assert.True(state.TrySpendAmount(250));
        Assert.Equal(0, state.AddCardIncome(250));
        Assert.Equal(250, state.AddVictoryReward(VictoryType.Regular));
        Assert.Equal(500, state.Creds);
        state.ResetCombatCounters();
        Assert.False(state.CanAfford(tier));
        Assert.Equal(500, state.AddCardIncome(500));
        Assert.True(state.CanAfford(tier));
    }

    [Fact]
    public void CardLimitIsPersonalAndDoesNotReduceEcoOrEventRewards()
    {
        var a = new CredsState(0);
        var b = new CredsState(0);
        Assert.Equal(500, a.AddCardIncome(1500));
        Assert.Equal(250, a.AddCreds(250));
        Assert.Equal(500, a.AddVictoryReward(VictoryType.Elite));
        Assert.Equal(1250, a.Creds);
        Assert.Equal(500, b.AddCardIncome(500));
        Assert.Equal(1000, b.AddVictoryReward(VictoryType.Boss));
        Assert.Equal(1500, b.Creds);
    }
}
