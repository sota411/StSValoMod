using StSValoMod.StSValoModCode.Core.Rules;
using Xunit;

namespace StSValoMod.Tests;

public class CloveTests
{
    [Theory]
    [InlineData(15, 15, 15, 0, 0)]
    [InlineData(10, 15, 10, 5, 0)]
    [InlineData(20, 12, 12, 0, 8)]
    [InlineData(15, 0, 0, 0, 15)]
    [InlineData(0, 10, 0, 10, 0)]
    [InlineData(0, 0, 0, 0, 0)]
    [InlineData(-5, 10, 0, 10, 0)]
    [InlineData(10, -3, 0, 0, 10)]
    public void Overheal_ComputeAbsorption_HandlesExactOverflowSurplusZeroAndNegative(
        int current, int incoming, int expectedAbsorbed, int expectedOverflow, int expectedRemaining)
    {
        Assert.Equal(
            (expectedAbsorbed, expectedOverflow, expectedRemaining),
            CloveRules.ComputeOverhealAbsorption(current, incoming));
    }

    [Fact]
    public void Overheal_ConstantsAndBlockToOverhealToHpChain_DoNotDecayAcrossTurns()
    {
        Assert.Equal(10, CloveRules.StartingOverheal);
        Assert.Equal(15, CloveRules.ChrysalisStartingOverheal);
        Assert.Equal(6, CloveRules.ShortyStartingOverheal);
        Assert.Equal(10, CloveRules.ReviveBonusOverheal);

        int hp = 40;
        int block = 7;
        int overheal = CloveRules.StartingOverheal;
        int incoming = 25;

        int blocked = Math.Min(block, incoming);
        int afterBlock = incoming - blocked;
        var (absorbed, overflow, remaining) = CloveRules.ComputeOverhealAbsorption(overheal, afterBlock);
        hp -= overflow;

        Assert.Equal(7, blocked);
        Assert.Equal(10, absorbed);
        Assert.Equal(8, overflow);
        Assert.Equal(0, remaining);
        Assert.Equal(32, hp);

        // No turn-end decay rule: zero incoming damage preserves full Overheal.
        var idleTurn = CloveRules.ComputeOverhealAbsorption(12, 0);
        Assert.Equal((0, 0, 12), idleTurn);
    }

    [Theory]
    [InlineData(0, 10, 40, 10)]
    [InlineData(35, 10, 40, 5)]
    [InlineData(40, 10, 40, 0)]
    [InlineData(45, 10, 40, 0)]
    [InlineData(10, 0, 40, 0)]
    [InlineData(10, -5, 40, 0)]
    [InlineData(20, 20, 35, 15)]
    [InlineData(0, 50, 0, 0)]
    public void ComputeCappedOverhealGain_CapsAtMaxHp(int current, int gain, int maxHp, int expected)
    {
        Assert.Equal(expected, CloveRules.ComputeCappedOverhealGain(current, gain, maxHp));
    }

    [Theory]
    [InlineData(-1, 40)]
    [InlineData(0, 40)]
    [InlineData(1, 55)]
    [InlineData(2, 65)]
    [InlineData(3, 65)]
    public void ActDamageGoal_ReturnsExpectedThresholdByAct(int actIndex, int expected)
    {
        Assert.Equal(expected, CloveRules.ActDamageGoal(actIndex));
    }

    [Theory]
    [InlineData(false, false, 10)]
    [InlineData(false, true, 15)]
    [InlineData(true, false, 15)]
    [InlineData(true, true, 20)]
    public void ComputeNotDeadYetOverhealOnEnter_CombinesChrysalisAndUpgrade(
        bool hasChrysalis, bool upgraded, int expected)
    {
        Assert.Equal(2, CloveRules.NotDeadYetIntangibleTurns);
        Assert.Equal(expected, CloveRules.ComputeNotDeadYetOverhealOnEnter(hasChrysalis, upgraded));
    }

    [Theory]
    [InlineData(-5, 40, 0f)]
    [InlineData(0, 40, 0f)]
    [InlineData(20, 40, 0.5f)]
    [InlineData(40, 40, 1f)]
    [InlineData(60, 40, 1f)]
    [InlineData(10, 0, 1f)]
    public void ComputeNotDeadYetProgress_ClampsToZeroOne(int damageDealt, int damageGoal, float expected)
    {
        Assert.Equal(expected, CloveRules.ComputeNotDeadYetProgress(damageDealt, damageGoal), precision: 4);
    }

    [Theory]
    [InlineData(40, false, 20, 0)]
    [InlineData(35, false, 18, 0)]
    [InlineData(39, false, 20, 0)]
    [InlineData(2, false, 1, 0)]
    [InlineData(1, false, 1, 0)]
    [InlineData(0, false, 1, 0)]
    [InlineData(40, true, 0, 10)]
    [InlineData(35, true, 0, 10)]
    [InlineData(1, true, 0, 10)]
    public void ComputeReviveHeal_CeilsHalfMaxHpOnceThenGrantsBonusOverheal(
        int maxHp, bool alreadyHealed, int expectedHeal, int expectedBonusOverheal)
    {
        Assert.Equal((expectedHeal, expectedBonusOverheal), CloveRules.ComputeReviveHeal(maxHp, alreadyHealed));
    }

    [Theory]
    [InlineData(39, 40, false, false)]
    [InlineData(40, 40, false, true)]
    [InlineData(41, 40, false, true)]
    [InlineData(0, 40, true, true)]
    [InlineData(39, 40, true, true)]
    [InlineData(54, 55, false, false)]
    [InlineData(55, 55, false, true)]
    [InlineData(64, 65, false, false)]
    [InlineData(65, 65, false, true)]
    public void ShouldSurviveNotDeadYet_ChecksKillOrExactDamageGoal(
        int damageDealt, int damageGoal, bool killedEnemy, bool expected)
    {
        Assert.Equal(expected, CloveRules.ShouldSurviveNotDeadYet(damageDealt, damageGoal, killedEnemy));
    }

    [Fact]
    public void ControlState_EnforcesThresholdPerTurnCapAndReset()
    {
        var state = new ControlState();
        Assert.Equal(2, ControlState.DefaultThreshold);
        Assert.Equal(1, ControlState.AshenSovereignThreshold);
        Assert.Equal(1, ControlState.MaxReturnsPerTurn);

        Assert.False(state.AddProgress(0, ashenSovereign: false));
        Assert.False(state.AddProgress(-2, ashenSovereign: true));
        Assert.Equal(0, state.Count);

        Assert.False(state.AddProgress(1, ashenSovereign: false));
        Assert.Equal(1, state.Count);
        Assert.Equal(0, state.ReturnsThisTurn);

        Assert.True(state.AddProgress(1, ashenSovereign: false));
        Assert.Equal(0, state.Count);
        Assert.Equal(1, state.ReturnsThisTurn);

        // Excess progress after hitting the per-turn return cap is clamped to threshold - 1.
        Assert.False(state.AddProgress(1, ashenSovereign: false));
        Assert.Equal(1, state.Count);
        Assert.False(state.AddProgress(5, ashenSovereign: false));
        Assert.Equal(1, state.Count);
        Assert.False(state.TryConsumeReturn());

        // ResetTurn clears ReturnsThisTurn but keeps banked progress (1).
        state.ResetTurn();
        Assert.Equal(0, state.ReturnsThisTurn);
        Assert.Equal(1, state.Count);
        Assert.True(state.AddProgress(1, ashenSovereign: false));
        Assert.Equal(0, state.Count);
        Assert.Equal(1, state.ReturnsThisTurn);

        // Manual return shares the per-turn limit.
        state.ResetTurn();
        Assert.True(state.TryConsumeReturn());
        Assert.False(state.TryConsumeReturn());
        Assert.False(state.AddProgress(5, ashenSovereign: false));
        Assert.Equal(1, state.Count);

        // AshenSovereign lowers threshold to 1 while retaining the 1/turn cap.
        state.ResetCombat();
        Assert.Equal(0, state.Count);
        Assert.Equal(0, state.ReturnsThisTurn);
        Assert.True(state.AddProgress(1, ashenSovereign: true));
        Assert.Equal(0, state.Count);
        Assert.False(state.AddProgress(3, ashenSovereign: true));
        Assert.Equal(0, state.Count);
        state.ResetTurn();
        Assert.True(state.AddProgress(1, ashenSovereign: true));
    }

    [Fact]
    public void UltCharge_OverhealSpent_RespectsPerTurnNaturalCapAndSuspendedDeathGuard()
    {
        var ult = new UltChargeState(threshold: 7);
        Assert.Equal(2, CloveRules.NaturalUltCapPerTurn);

        // First spend per turn grants +1; repeats in the same turn are ignored.
        Assert.False(ult.OnOverhealSpent());
        Assert.Equal(1, ult.Charge);
        Assert.False(ult.OnOverhealSpent());
        Assert.Equal(1, ult.Charge);

        // Shares the natural +2/turn cap with kills and hits (kill clamps from +2 to +1).
        Assert.False(ult.OnKill(isEligibleEnemy: true, isPrimary: true));
        Assert.Equal(2, ult.Charge);
        Assert.False(ult.OnAttackHit(brokeBlock: true, hpLost: 15, isMine: true));
        Assert.Equal(2, ult.Charge);

        // Direct ULT gain is separate from the natural cap.
        Assert.False(ult.AddDirect(3));
        Assert.Equal(5, ult.Charge);

        // ResetTurn restores both the per-turn Overheal flag and natural cap.
        ult.ResetTurn();
        ult.IsSuspendedDeath = true;
        Assert.False(ult.OnOverhealSpent());
        Assert.False(ult.OnKill(isEligibleEnemy: true, isPrimary: true));
        Assert.False(ult.OnAttackHit(brokeBlock: true, hpLost: 20, isMine: true));
        Assert.False(ult.OnDirectBlockBreak(isMine: true));
        Assert.False(ult.OnNightmare());
        Assert.False(ult.AddDirect(2));
        Assert.Equal(5, ult.Charge);

        // Guarded call must not consume the turn's Overheal trigger.
        ult.IsSuspendedDeath = false;
        Assert.False(ult.OnOverhealSpent());
        Assert.Equal(6, ult.Charge);
        Assert.False(ult.OnOverhealSpent());
        Assert.Equal(6, ult.Charge);

        // Hits threshold via shared natural cap and announces once.
        Assert.True(ult.OnKill(isEligibleEnemy: true, isPrimary: true));
        Assert.Equal(7, ult.Charge);
        Assert.True(ult.PendingUlt);
        Assert.True(ult.ConsumeReadyAnnouncement());
        Assert.False(ult.ConsumeReadyAnnouncement());

        // A turn where OnKill already consumed 2 natural points blocks OnOverhealSpent.
        ult.ResetCombat();
        Assert.False(ult.IsSuspendedDeath);
        Assert.False(ult.OnKill(isEligibleEnemy: true, isPrimary: true));
        Assert.Equal(2, ult.Charge);
        Assert.False(ult.OnOverhealSpent());
        Assert.Equal(2, ult.Charge);
    }

    [Theory]
    [InlineData(WeaponTier.Eco, 0, 0)]
    [InlineData(WeaponTier.Sheriff, 1, 1000)]
    [InlineData(WeaponTier.Vandal, 2, 2000)]
    [InlineData(WeaponTier.Operator, 3, 3000)]
    [InlineData(WeaponTier.Ghost, 4, 1000)]
    [InlineData(WeaponTier.Phantom, 5, 2000)]
    [InlineData(WeaponTier.Frenzy, 6, 1000)]
    [InlineData(WeaponTier.Bulldog, 7, 2000)]
    [InlineData(WeaponTier.Odin, 8, 3000)]
    [InlineData(WeaponTier.Shorty, 9, 1000)]
    [InlineData(WeaponTier.Spectre, 10, 2000)]
    [InlineData(WeaponTier.Judge, 11, 3000)]
    public void WeaponTier_EnumValuesAndCosts_MatchAllAgentsWithoutRegression(
        WeaponTier tier, int expectedId, int expectedCost)
    {
        Assert.Equal(expectedId, (int)tier);
        Assert.Equal(expectedCost, CredsState.GetWeaponCost(tier));
    }

    [Fact]
    public void CloveWeapons_SelectUnlockAndSpendBoundaries_PreserveExistingWeapons()
    {
        var creds = new CredsState(startingCreds: 999);
        Assert.False(creds.CanSelectWeapon(WeaponTier.Shorty, hasOperatorUnlock: false));
        creds.AddCreds(1);
        Assert.True(creds.CanSelectWeapon(WeaponTier.Shorty, hasOperatorUnlock: false));
        Assert.True(creds.TrySpend(WeaponTier.Shorty));
        Assert.Equal(0, creds.Creds);
        Assert.Equal(WeaponTier.Shorty, creds.EquippedWeapon);
        Assert.True(creds.IsPaidWeaponEquipped);

        creds.ResetCombatCounters();
        Assert.Equal(WeaponTier.Eco, creds.EquippedWeapon);
        Assert.False(creds.IsPaidWeaponEquipped);

        creds.SetCredsForTest(1999);
        Assert.False(creds.CanSelectWeapon(WeaponTier.Spectre, hasOperatorUnlock: false));
        creds.AddCreds(1);
        Assert.True(creds.CanSelectWeapon(WeaponTier.Spectre, hasOperatorUnlock: false));
        Assert.True(creds.TrySpend(WeaponTier.Spectre));
        Assert.Equal(0, creds.Creds);
        Assert.Equal(WeaponTier.Spectre, creds.EquippedWeapon);

        creds.SetCredsForTest(2999);
        Assert.False(creds.CanSelectWeapon(WeaponTier.Judge, hasOperatorUnlock: false));
        Assert.False(creds.CanSelectWeapon(WeaponTier.Judge, hasOperatorUnlock: true));
        creds.AddCreds(1);
        Assert.False(creds.CanSelectWeapon(WeaponTier.Judge, hasOperatorUnlock: false));
        Assert.True(creds.CanSelectWeapon(WeaponTier.Judge, hasOperatorUnlock: true));
        Assert.False(creds.CanSelectWeapon(WeaponTier.Operator, hasOperatorUnlock: false));
        Assert.True(creds.CanSelectWeapon(WeaponTier.Operator, hasOperatorUnlock: true));
        Assert.False(creds.CanSelectWeapon(WeaponTier.Odin, hasOperatorUnlock: false));
        Assert.True(creds.CanSelectWeapon(WeaponTier.Odin, hasOperatorUnlock: true));
        creds.SetCredsForTest(CredsState.MaxCreds);
        Assert.False(creds.CanSelectWeapon(WeaponTier.Judge, hasOperatorUnlock: false));
        Assert.True(creds.TrySpend(WeaponTier.Judge));
        Assert.Equal(1000, creds.Creds);
        Assert.Equal(WeaponTier.Judge, creds.EquippedWeapon);

        // Non-unlocked weapons stay selectable without Operator unlock.
        creds.SetCredsForTest(2000);
        foreach (var tier in new[]
                 {
                     WeaponTier.Eco, WeaponTier.Sheriff, WeaponTier.Vandal,
                     WeaponTier.Ghost, WeaponTier.Phantom, WeaponTier.Frenzy,
                     WeaponTier.Bulldog, WeaponTier.Shorty, WeaponTier.Spectre
                 })
        {
            Assert.True(creds.CanSelectWeapon(tier, hasOperatorUnlock: false));
        }
    }

    [Theory]
    [InlineData("JudgeTriggerCap", CloveRules.JudgeTriggerCap, 5)]
    [InlineData("SpectreTriggerCap", CloveRules.SpectreTriggerCap, 3)]
    [InlineData("CrimsonCocoonCap", CloveRules.CrimsonCocoonCap, 3)]
    [InlineData("MetalWingsTriggerCap", CloveRules.MetalWingsTriggerCap, 3)]
    [InlineData("SoulFuelTriggerCap", CloveRules.SoulFuelTriggerCap, 3)]
    [InlineData("RestlessAshTriggerCap", CloveRules.RestlessAshTriggerCap, 4)]
    [InlineData("MothQueenTriggerCap", CloveRules.MothQueenTriggerCap, 4)]
    public void TryConsumeTriggerCap_AllowsExactlyCapTimes(string name, int cap, int expectedCap)
    {
        Assert.False(string.IsNullOrEmpty(name));
        Assert.Equal(expectedCap, cap);
        int count = 0;
        for (int i = 0; i < cap; i++)
        {
            Assert.True(CloveRules.TryConsumeTriggerCap(ref count, cap));
            Assert.Equal(i + 1, count);
        }

        Assert.False(CloveRules.TryConsumeTriggerCap(ref count, cap));
        Assert.Equal(cap, count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TryConsumeTriggerCap_RejectsNonPositiveCap(int cap)
    {
        int count = 0;
        Assert.False(CloveRules.TryConsumeTriggerCap(ref count, cap));
        Assert.Equal(0, count);
    }

    [Fact]
    public void CardIncomeCapAndPendingReturns_Preserve500CapAndHandSize10Compatibility()
    {
        var creds = new CredsState(startingCreds: 1000);
        Assert.Equal(500, CredsState.CardIncomeCap);
        Assert.Equal(300, creds.AddCardIncome(300));
        Assert.Equal(200, creds.AddCardIncome(300));
        Assert.Equal(0, creds.AddCardIncome(100));
        Assert.Equal(500, creds.CardIncome);
        Assert.Equal(1500, creds.Creds);

        creds.ResetCombatCounters();
        Assert.Equal(0, creds.CardIncome);
        creds.SetCredsForTest(3800);
        Assert.Equal(200, creds.AddCardIncome(500));
        Assert.Equal(CredsState.MaxCreds, creds.Creds);
        Assert.Equal(200, creds.CardIncome);

        var pending = new PendingCardReturns { Ult = true, Operator = true, Tailwind = true };
        Assert.Equal(PendingReturnKind.None, pending.DequeueNext(handCount: HandSpaceRules.MaxHandSize));
        Assert.Equal(PendingReturnKind.Ult, pending.DequeueNext(handCount: 9));
        Assert.Equal(PendingReturnKind.Operator, pending.DequeueNext(handCount: 9));
        Assert.Equal(PendingReturnKind.Tailwind, pending.DequeueNext(handCount: 9));
        Assert.Equal(PendingReturnKind.None, pending.DequeueNext(handCount: 9));

        pending.Ult = true;
        pending.ResetCombat();
        Assert.Equal(PendingReturnKind.None, pending.DequeueNext(handCount: 0));
        Assert.Equal(0, HandSpaceRules.ComputeSpawnCount(requested: 1, currentHandCount: 10));
        Assert.Equal(1, HandSpaceRules.ComputeSpawnCount(requested: 3, currentHandCount: 9));
    }
}
