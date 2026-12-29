using StSValoMod.StSValoModCode.Core.Rules;
using Xunit;

namespace StSValoMod.Tests;

public class ValoCombatRulesTests
{
    [Fact]
    public void Creds_InitialAndVictoryRewards_RespectCaps()
    {
        var state = new CredsState();
        Assert.Equal(800, state.Creds);

        // Kill cap: max +1000 per combat (+200 per non-minion kill)
        int gained = 0;
        for (int i = 0; i < 8; i++)
        {
            gained += state.AddKillReward(isEligibleEnemy: true);
        }
        Assert.Equal(1000, gained);
        Assert.Equal(1800, state.Creds);

        // Minions / non-eligible deaths give zero Creds
        state.ResetCombatCounters();
        Assert.Equal(0, state.AddKillReward(isEligibleEnemy: false));
        Assert.Equal(1800, state.Creds);

        // Eco bonus is +800; Boss victory +5000 + 800 = +5800 -> 7600
        state.AddVictoryReward(VictoryType.Boss, ecoActive: true);
        Assert.Equal(7600, state.Creds);

        // Total Creds cap at 9000
        state.AddVictoryReward(VictoryType.Elite, ecoActive: false);
        Assert.Equal(9000, state.Creds);
    }

    [Fact]
    public void Creds_SpendAndKeepWeapon_RequiresAliveVictoryPaidWeaponAndLowHpLoss()
    {
        var state = new CredsState(startingCreds: 2900);
        Assert.True(state.TrySpend(WeaponTier.Vandal));
        Assert.Equal(0, state.Creds);
        Assert.Equal(WeaponTier.Vandal, state.EquippedWeapon);

        // Kept when alive, victory, paid weapon, startHp - endHp <= 10
        Assert.True(state.EvaluateKeepWeapon(combatWon: true, playerAlive: true, combatStartHp: 68, combatEndHp: 58));
        Assert.Equal(WeaponTier.Vandal, state.CarriedWeapon);

        // Lost when HP lost > 10
        state.Equip(WeaponTier.Phantom);
        Assert.False(state.EvaluateKeepWeapon(combatWon: true, playerAlive: true, combatStartHp: 68, combatEndHp: 57));
        Assert.Equal(WeaponTier.Eco, state.CarriedWeapon);

        // Lost when player died or combat not won
        state.Equip(WeaponTier.Operator);
        Assert.False(state.EvaluateKeepWeapon(combatWon: true, playerAlive: false, combatStartHp: 68, combatEndHp: 68));
        Assert.False(state.EvaluateKeepWeapon(combatWon: false, playerAlive: true, combatStartHp: 68, combatEndHp: 68));

        // Eco is never carried as a paid weapon
        state.Equip(WeaponTier.Eco);
        Assert.False(state.EvaluateKeepWeapon(combatWon: true, playerAlive: true, combatStartHp: 68, combatEndHp: 68));

        // Keep-with-repair costs 400 Creds
        state.SetCredsForTest(500);
        state.Equip(WeaponTier.Vandal);
        Assert.True(state.EvaluateKeepWeapon(combatWon: true, playerAlive: true, combatStartHp: 68, combatEndHp: 65));
        Assert.True(state.TrySpendKeepRepair());
        Assert.Equal(100, state.Creds);
        Assert.Equal(WeaponTier.Vandal, state.EquippedWeapon);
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
    public void Airborne_AllAttackBonus_Mitigation_AndDecay()
    {
        Assert.Equal(3, AirborneRules.AttackBonus(stacks: 1, hasUpdraftBoots: false));
        Assert.Equal(5, AirborneRules.AttackBonus(stacks: 1, hasUpdraftBoots: true));
        Assert.Equal(0, AirborneRules.AttackBonus(stacks: 0, hasUpdraftBoots: true));

        var (reduced, remaining) = AirborneRules.MitigateIncomingAttack(rawDamage: 17, stacks: 2);
        Assert.Equal(11, reduced); // floor(17 * 0.7) = 11
        Assert.Equal(1, remaining);

        Assert.Equal(1, AirborneRules.DecayAtTurnEnd(stacks: 2, driftActive: false, permanent: false));
        Assert.Equal(2, AirborneRules.DecayAtTurnEnd(stacks: 2, driftActive: true, permanent: false));
        Assert.Equal(2, AirborneRules.DecayAtTurnEnd(stacks: 2, driftActive: false, permanent: true));
    }
}
