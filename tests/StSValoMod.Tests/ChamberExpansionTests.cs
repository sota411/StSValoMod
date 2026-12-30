using StSValoMod.StSValoModCode.Core.Rules;
using Xunit;

namespace StSValoMod.Tests;

public class ChamberExpansionTests
{
    [Fact]
    public void RetakePrep_RemembersCompletedDefenseUntilTurnReset()
    {
        var defense = new DefenseState();
        defense.Trigger();
        defense.ResetTurn();
        Assert.False(defense.ReachedTwoThisTurn);
        defense.Trigger();
        Assert.Equal(0, defense.Count);
        Assert.True(defense.ReachedTwoThisTurn);
        defense.Trigger();
        Assert.True(defense.ReachedTwoThisTurn);
        defense.ResetTurn();
        Assert.False(defense.ReachedTwoThisTurn);
    }
}
