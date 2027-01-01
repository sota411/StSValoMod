using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Relics;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Jett.Powers;

public sealed class GaleOverdrivePower : TemporaryStrengthPower, ICustomPower
{
    public override AbstractModel OriginModel => ModelDb.Card<GaleOverdrive>();
    public string CustomPackedIconPath => ModelDb.Power<StrengthPower>().PackedIconPath;
    public string CustomBigIconPath => ModelDb.Power<StrengthPower>().ResolvedBigIconPath;
}

public sealed class AirbornePower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.HasFlag(ValueProp.Move) || cardSource?.Type != CardType.Attack)
        {
            return 0m;
        }
        bool hasBoots = Owner.Player?.Relics.Any(r => r is UpdraftBoots) ?? false;
        return AirborneRules.AttackBonus(Amount, hasBoots);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Amount <= 0) return;
        bool drift = Owner.HasPower<DriftTurnPower>();
        bool perm = Owner.HasPower<EyeOfTheStormPower>();
        int next = AirborneRules.DecayAtTurnEnd(Amount, drift, perm);
        if (next < Amount)
        {
            await PowerCmd.ModifyAmount(choiceContext, this, next - Amount, Owner, null, silent: true);
            await GaleMomentumPower.OnAirborneLostAsync(choiceContext, Owner);
        }
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power != this || amount <= 0m) return;
        var player = Owner.Player;
        if (player == null) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        if (AirborneRules.CanGrantUlt(Amount > 0, flags.GainedAirborneThisTurn))
        {
            flags.GainedAirborneThisTurn = true;
            await ValoCombatDirector.AddUltDirectAsync(player, 1, choiceContext);
        }

        var riding = Owner.GetPower<WindRidingPower>();
        if (riding != null && flags.WindRidingTriggersThisTurn < 2)
        {
            flags.WindRidingTriggersThisTurn++;
            await CreatureCmd.GainBlock(Owner, riding.Amount, ValueProp.Unpowered, null, fast: true);
        }
    }

    public static async Task GrantAsync(PlayerChoiceContext choiceContext, Creature owner, int amount, CardModel? source)
    {
        if (amount <= 0) return;
        await PowerCmd.Apply<AirbornePower>(choiceContext, owner, amount, owner, source);
    }

    public static async Task<int> ConsumeAsync(PlayerChoiceContext choiceContext, Creature owner, int requested)
    {
        var air = owner.GetPower<AirbornePower>();
        if (air == null || air.Amount <= 0 || requested <= 0) return 0;

        var (next, consumed) = AirborneRules.Consume(air.Amount, requested);
        if (consumed <= 0) return 0;

        if (next <= 0)
        {
            await PowerCmd.Remove(air);
        }
        else
        {
            await PowerCmd.ModifyAmount(choiceContext, air, -consumed, owner, null, silent: true);
        }

        await GaleMomentumPower.OnAirborneLostAsync(choiceContext, owner);
        return consumed;
    }

    public static async Task<int> ConsumeAllAsync(PlayerChoiceContext choiceContext, Creature owner)
    {
        var air = owner.GetPower<AirbornePower>();
        if (air == null || air.Amount <= 0) return 0;
        return await ConsumeAsync(choiceContext, owner, air.Amount);
    }
}

public sealed class DriftTurnPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldScaleInMultiplayer => false;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player) await PowerCmd.Remove(this);
    }
}

public sealed class TailwindBoostPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer == Owner && props.HasFlag(ValueProp.Move) && cardSource?.Type == CardType.Attack)
        {
            return Amount;
        }
        return 0m;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature == Owner && cardPlay.Card.Type == CardType.Attack)
        {
            await PowerCmd.Remove(this);
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player) await PowerCmd.Remove(this);
    }
}

public sealed class TempAttackBonusPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer == Owner && props.HasFlag(ValueProp.Move) && cardSource?.Type == CardType.Attack)
        {
            return Amount;
        }
        return 0m;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player) await PowerCmd.Remove(this);
    }
}

public sealed class BladeStormStancePower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class HonedBladesPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class KunaiTurnBonusPower : StSValoModPower
{
    private int _usedThisTurn;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature == Owner)
        {
            _usedThisTurn = 0;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not Kunai || cardPlay.Card.Owner?.Creature != Owner) return;
        if (_usedThisTurn >= Amount) return;
        var player = Owner.Player;
        if (player == null) return;
        _usedThisTurn++;
        await ValoCombatDirector.AddKunaiToHandAsync(player, 1);
    }
}

public sealed class WindRidingPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class SlipstreamPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public int DamageAmount { get; set; }

    public void AddStack(int dmg)
    {
        DamageAmount += dmg;
    }
}

public sealed class EyeOfTheStormPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldScaleInMultiplayer => false;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        await AirbornePower.GrantAsync(choiceContext, Owner, 1, null);
        await ValoCombatDirector.AddKunaiToHandAsync(player, 1);
    }
}

public sealed class JettDiffPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class DelayedKunaiPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        int count = Amount;
        await PowerCmd.Remove(this);
        if (count > 0)
        {
            await ValoCombatDirector.AddKunaiToHandAsync(player, count);
        }
    }
}

public sealed class SpareBladePower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Amount <= 0) return;
        var hand = player.PlayerCombatState?.Hand;
        if (hand != null && !hand.Cards.Any(c => c is Kunai))
        {
            await ValoCombatDirector.AddKunaiToHandAsync(player, Amount);
        }
    }
}

public sealed class GaleMomentumPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public static async Task OnAirborneLostAsync(PlayerChoiceContext choiceContext, Creature owner)
    {
        var power = owner.GetPower<GaleMomentumPower>();
        if (power == null || power.Amount <= 0 || owner.Player == null) return;
        await ValoCombatDirector.DamageRandomEnemyFromPowerAsync(owner.Player, power.Amount, choiceContext);
    }
}

public sealed class FocusSightPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Amount <= 0) return Task.CompletedTask;
        var hand = Owner.Player?.PlayerCombatState?.Hand;
        if (hand == null) return Task.CompletedTask;

        foreach (var card in hand.Cards)
        {
            if (card is Kunai)
            {
                card.DynamicVars.Damage.BaseValue += Amount;
            }
        }
        return Task.CompletedTask;
    }
}

public sealed class VeilOfMistPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (Amount <= 0 || amount <= 0m) return;
        if (applier == Owner && power is WeakPower && power.Owner != Owner)
        {
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
        }
    }
}

public sealed class AllOrNothingPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Amount <= 0) return;
        await AirbornePower.GrantAsync(choiceContext, Owner, Amount, null);
    }

    public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || cardSource == null || cardSource.Owner?.Creature != Owner || !props.HasFlag(ValueProp.Move))
        {
            return 0m;
        }
        return -2m;
    }
}

public sealed class BountyContractPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class HeavyImpactPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Amount <= 0 || Owner.Player == null) return;
        if (cardPlay.Card.Owner?.Creature != Owner || cardPlay.Card.Type != CardType.Attack) return;
        if (cardPlay.Resources.EnergyValue >= 2)
        {
            await ValoCombatDirector.DamageAllEnemiesFromPowerAsync(Owner.Player, Amount, choiceContext);
        }
    }
}

public sealed class BreachTempoPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class PhantomStepPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class StormAscensionPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public int RequiredAirborne { get; set; } = 3;

    public void UpdateThreshold(int threshold)
    {
        if (threshold > 0 && threshold < RequiredAirborne)
        {
            RequiredAirborne = threshold;
        }
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Amount <= 0 || Owner.Player == null) return;
        int currentAir = Owner.GetPower<AirbornePower>()?.Amount ?? 0;
        if (currentAir >= RequiredAirborne)
        {
            await ValoCombatDirector.AddUltDirectAsync(Owner.Player, Amount, choiceContext);
        }
    }
}
