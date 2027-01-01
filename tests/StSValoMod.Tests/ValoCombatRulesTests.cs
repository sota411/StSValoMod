using StSValoMod.StSValoModCode.Core.Rules;
using Xunit;

namespace StSValoMod.Tests;

public class ValoCombatRulesTests
{
    [Theory]
    [InlineData(76, 76, 2, 0, 74)]
    [InlineData(76, 76, 1, 1, 76)]
    [InlineData(76, 75, 0, 0, 75)]
    [InlineData(22, 75, 0, 0, 22)]
    [InlineData(1, 76, 4, 0, 0)]
    public void NightmarePreview_ClampsLossToCurrentAndMaximumHp(int hp, int maxHp, int damage, int block, int expected)
        => Assert.Equal(expected, NightmareRules.RemainingHp(hp, maxHp, damage, block));

    [Fact]
    public void Defense_SharesTwoReturnsAndKeepsProgressBetweenTurns()
    {
        var defense = new DefenseState();
        Assert.False(defense.Trigger());
        defense.ResetTurn();
        Assert.True(defense.Trigger());
        Assert.True(defense.TryRecharge());
        Assert.False(defense.Trigger());
        Assert.False(defense.Trigger());
        Assert.False(defense.TryRecharge());
        Assert.Equal(0, defense.Count);
        defense.ResetTurn();
        Assert.True(defense.TryRecharge());
    }

    [Fact]
    public void Creds_InitialAndVictoryRewards_RespectCaps()
    {
        var state = new CredsState();
        Assert.Equal(1000, state.Creds);

        // Victory rewards: regular +1000, elite +2000, boss +3000
        state.AddVictoryReward(VictoryType.Regular);
        Assert.Equal(2000, state.Creds);
        state.AddVictoryReward(VictoryType.Elite);
        Assert.Equal(4000, state.Creds);

        // Total Creds cap at 4000
        state.AddVictoryReward(VictoryType.Boss);
        Assert.Equal(4000, state.Creds);
    }

    [Theory]
    [InlineData(WeaponTier.Ghost, 1000)]
    [InlineData(WeaponTier.Phantom, 2000)]
    public void ChamberPurchase_RequiresFullPriceAndCountsAsPaid(WeaponTier tier, int price)
    {
        var state = new CredsState(price - 1);
        Assert.False(state.CanSelectWeapon(tier, false));
        Assert.False(state.TrySpend(tier));
        state.AddCreds(1);
        Assert.True(state.CanSelectWeapon(tier, false));
        Assert.True(state.TrySpend(tier));
        Assert.Equal(0, state.Creds);
        Assert.Equal(tier, state.EquippedWeapon);
        Assert.True(state.IsPaidWeaponEquipped);
    }

    [Fact]
    public void Creds_WeaponCostsAndSpending_RespectOperatorUnlockAndSingleCombat()
    {
        Assert.Equal(0, CredsState.GetWeaponCost(WeaponTier.Eco));
        Assert.Equal(1000, CredsState.GetWeaponCost(WeaponTier.Sheriff));
        Assert.Equal(2000, CredsState.GetWeaponCost(WeaponTier.Vandal));
        Assert.Equal(3000, CredsState.GetWeaponCost(WeaponTier.Operator));

        var state = new CredsState(startingCreds: 1000);
        Assert.True(state.CanAfford(WeaponTier.Sheriff));
        Assert.False(state.CanAfford(WeaponTier.Vandal));
        Assert.False(state.CanAfford(WeaponTier.Operator));
        Assert.False(state.TrySpend(WeaponTier.Vandal));
        Assert.Equal(1000, state.Creds);

        Assert.True(state.TrySpend(WeaponTier.Sheriff));
        Assert.Equal(0, state.Creds);
        Assert.Equal(WeaponTier.Sheriff, state.EquippedWeapon);
        Assert.True(state.IsPaidWeaponEquipped);

        state.SetCredsForTest(3000);
        // Operator requires BOTH 3000 Creds AND Orobas relic unlock
        Assert.False(state.CanSelectWeapon(WeaponTier.Operator, hasOperatorUnlock: false));
        Assert.True(state.CanSelectWeapon(WeaponTier.Operator, hasOperatorUnlock: true));

        Assert.True(state.TrySpend(WeaponTier.Vandal));
        Assert.Equal(1000, state.Creds);
        Assert.Equal(WeaponTier.Vandal, state.EquippedWeapon);
        Assert.True(state.IsPaidWeaponEquipped);

        // Weapons reset at the start of each combat.
        state.ResetCombatCounters();
        Assert.Equal(WeaponTier.Eco, state.EquippedWeapon);
        Assert.False(state.IsPaidWeaponEquipped);

        state.SetCredsForTest(3000);
        Assert.True(state.TrySpend(WeaponTier.Operator));
        Assert.Equal(WeaponTier.Operator, state.EquippedWeapon);
        Assert.Equal(0, state.Creds);

        // Save round-trip preserves Creds only (clamped to MaxCreds).
        state.SetCredsForTest(3500);
        var loaded = new CredsState();
        loaded.LoadFromSave(3500);
        Assert.Equal(3500, loaded.Creds);
        Assert.Equal(WeaponTier.Eco, loaded.EquippedWeapon);

        loaded.LoadFromSave(4500);
        Assert.Equal(4000, loaded.Creds);
    }

    [Fact]
    public void EntryFlagger_DeduplicatesSingleHit_AndRespectsPerTurnCap()
    {
        var entry = new EntryFlaggerState();

        // Single hit that both breaks block AND deals >= 10 HP damage counts as +1 once
        Assert.Equal(0, entry.OnAttackHit(brokeBlock: true, hpLost: 14, isMine: true, jettDiffActive: false));
        Assert.Equal(1, entry.Count);

        // Teammate's hit does nothing (Co-op isolation)
        Assert.Equal(0, entry.OnAttackHit(brokeBlock: true, hpLost: 30, isMine: false, jettDiffActive: false));
        Assert.Equal(1, entry.Count);

        // Second qualifying hit -> 1 recharge
        Assert.Equal(1, entry.OnAttackHit(brokeBlock: false, hpLost: 10, isMine: true, jettDiffActive: false));
        Assert.Equal(1, entry.RechargesThisTurn);

        // 6x2 doesn't trigger single-hit threshold
        Assert.Equal(0, entry.OnAttackHit(brokeBlock: false, hpLost: 6, isMine: true, jettDiffActive: false));
        Assert.Equal(0, entry.OnAttackHit(brokeBlock: false, hpLost: 6, isMine: true, jettDiffActive: false));

        // Eligible kill (+2) -> 2nd recharge
        Assert.Equal(1, entry.OnKill(isEligibleEnemy: true, jettDiffActive: false));
        // SecondWind shares the 3/turn recharge cap
        Assert.True(entry.TryConsumeManualRecharge());
        Assert.Equal(3, entry.RechargesThisTurn);
        Assert.False(entry.TryConsumeManualRecharge());
        Assert.Equal(0, entry.OnKill(isEligibleEnemy: true, jettDiffActive: true));

        // Reset on new turn
        entry.ResetTurn();
        Assert.Equal(0, entry.RechargesThisTurn);
        Assert.Equal(1, entry.OnKill(isEligibleEnemy: true, jettDiffActive: false));
    }

    [Fact]
    public void UltCharge_ResetsOnlyAfterHandAdd_AndRespectsDedupeAndPending()
    {
        var ult = new UltChargeState(threshold: 6);
        // Hit with both block break and >= 10 HP damage only grants +1 once per turn
        Assert.False(ult.OnAttackHit(brokeBlock: true, hpLost: 15, isMine: true));
        Assert.Equal(1, ult.Charge);
        Assert.False(ult.OnAttackHit(brokeBlock: false, hpLost: 12, isMine: true));
        Assert.Equal(1, ult.Charge);

        // Teammate hit ignored
        Assert.False(ult.OnAttackHit(brokeBlock: true, hpLost: 20, isMine: false));
        Assert.Equal(1, ult.Charge);

        // Direct card +4 -> 5
        Assert.False(ult.AddDirect(4));
        Assert.Equal(5, ult.Charge);

        // Eligible kill +2 -> reaches cap 6, becomes PendingUlt until confirmed added to hand
        Assert.True(ult.OnKill(isEligibleEnemy: true));
        Assert.True(ult.PendingUlt);
        Assert.Equal(6, ult.Charge);
        Assert.True(ult.ConsumeReadyAnnouncement());
        Assert.False(ult.ConsumeReadyAnnouncement());

        // Confirm add only resets after hand addition succeeds
        Assert.False(ult.ConfirmUltAddedToHand(addedSuccessfully: false));
        Assert.True(ult.PendingUlt);
        Assert.Equal(6, ult.Charge);
        Assert.False(ult.ConsumeReadyAnnouncement());

        Assert.True(ult.ConfirmUltAddedToHand(addedSuccessfully: true));
        Assert.False(ult.PendingUlt);
        Assert.Equal(0, ult.Charge);

        // The next full charge can announce again
        Assert.False(ult.AddDirect(5));
        Assert.False(ult.ConsumeReadyAnnouncement());
        Assert.True(ult.AddDirect(1));
        Assert.True(ult.ConsumeReadyAnnouncement());
    }

    [Fact]
    public void HandPriorityAndKunaiCap_FollowDeterministicOrder()
    {
        var pending = new PendingCardReturns { Ult = true, Operator = true, Tailwind = true };

        // No room -> nothing dequeued
        Assert.Equal(PendingReturnKind.None, pending.DequeueNext(handCount: 10));
        // Order: ULT -> Operator -> Tailwind
        Assert.Equal(PendingReturnKind.Ult, pending.DequeueNext(handCount: 9));
        Assert.Equal(PendingReturnKind.Operator, pending.DequeueNext(handCount: 9));
        Assert.Equal(PendingReturnKind.Tailwind, pending.DequeueNext(handCount: 9));
        Assert.Equal(PendingReturnKind.None, pending.DequeueNext(handCount: 9));

        // Kunai spawn count capped by remaining hand space
        Assert.Equal(0, HandSpaceRules.ComputeSpawnCount(requested: 4, currentHandCount: 10));
        Assert.Equal(2, HandSpaceRules.ComputeSpawnCount(requested: 5, currentHandCount: 8));
        Assert.Equal(4, HandSpaceRules.ComputeSpawnCount(requested: 4, currentHandCount: 3));
    }

    [Fact]
    public void Airborne_AllAttackBonus_AndDecay()
    {
        Assert.Equal(2, AirborneRules.AttackBonus(stacks: 1, hasUpdraftBoots: false));
        Assert.Equal(4, AirborneRules.AttackBonus(stacks: 1, hasUpdraftBoots: true));
        Assert.Equal(0, AirborneRules.AttackBonus(stacks: 0, hasUpdraftBoots: true));

        Assert.Equal(1, AirborneRules.DecayAtTurnEnd(stacks: 2, driftActive: false, permanent: false));
        Assert.Equal(2, AirborneRules.DecayAtTurnEnd(stacks: 2, driftActive: true, permanent: false));
        Assert.Equal(2, AirborneRules.DecayAtTurnEnd(stacks: 2, driftActive: false, permanent: true));
    }

    [Fact]
    public void KunaiReload_IncludesKillingKunai_AndNeverGoesNegative()
    {
        Assert.Equal(1, KunaiReloadRules.ComputeReloadCount(kunaiPlayedThisTurn: 0, kunaiReloadedThisTurn: 0));
        Assert.Equal(1, KunaiReloadRules.ComputeReloadCount(kunaiPlayedThisTurn: 1, kunaiReloadedThisTurn: 1));
        Assert.Equal(2, KunaiReloadRules.ComputeReloadCount(kunaiPlayedThisTurn: 1, kunaiReloadedThisTurn: 0));
        Assert.Equal(1, KunaiReloadRules.ComputeReloadCount(kunaiPlayedThisTurn: 2, kunaiReloadedThisTurn: 2));
        Assert.Equal(0, KunaiReloadRules.ComputeReloadCount(kunaiPlayedThisTurn: 0, kunaiReloadedThisTurn: 1));
    }

    [Fact]
    public void Creds_TrySpendAmount_ValidatesBalanceAndClamps()
    {
        var state = new CredsState(startingCreds: 1000);
        Assert.False(state.TrySpendAmount(1500));
        Assert.Equal(1000, state.Creds);

        Assert.True(state.TrySpendAmount(1000));
        Assert.Equal(0, state.Creds);
        Assert.False(state.TrySpendAmount(1000));
    }

    [Fact]
    public void Airborne_ConsumeAndDoubleOrInit_HandleZeroAndPositiveStacks()
    {
        Assert.Equal((0, 0), AirborneRules.Consume(currentStacks: 0, requested: 1));
        Assert.Equal((2, 1), AirborneRules.Consume(currentStacks: 3, requested: 1));
        Assert.Equal((0, 3), AirborneRules.Consume(currentStacks: 3, requested: 5));

        Assert.Equal(1, AirborneRules.DoubleOrInit(currentStacks: 0));
        Assert.Equal(6, AirborneRules.DoubleOrInit(currentStacks: 3));
    }
}
