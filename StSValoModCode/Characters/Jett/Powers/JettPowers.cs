using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Relics;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Jett.Powers;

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

    public override decimal ModifyHpLostBeforeOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (target != Owner || Amount <= 0 || !props.HasFlag(ValueProp.Move) || amount <= 0m)
        {
            return amount;
        }
        var (reduced, _) = AirborneRules.MitigateIncomingAttack((int)amount, Amount);
        return reduced;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Amount <= 0 || !props.HasFlag(ValueProp.Move) || result.TotalDamage <= 0)
        {
            return;
        }
        await PowerCmd.ModifyAmount(choiceContext, this, -1m, Owner, null, silent: true);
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
        }
    }

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        var player = Owner.Player;
        if (player == null) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        flags.GainedAirborneThisTurn = true;

        var riding = Owner.GetPower<WindRidingPower>();
        if (riding != null && flags.WindRidingTriggersThisTurn < 2)
        {
            flags.WindRidingTriggersThisTurn++;
            var ctx = new ThrowingPlayerChoiceContext();
            await CreatureCmd.GainBlock(Owner, riding.Amount, ValueProp.Unpowered, null, fast: true);
            await CardPileCmd.Draw(ctx, 1m, player);
        }
    }

    public static async Task GrantAsync(PlayerChoiceContext choiceContext, Creature owner, int amount, CardModel? source)
    {
        if (amount <= 0) return;
        await PowerCmd.Apply<AirbornePower>(choiceContext, owner, amount, owner, source);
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

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.HasFlag(ValueProp.Move) || cardSource?.Type != CardType.Attack)
        {
            return 0m;
        }
        // Applies once if card is Kunai OR 0-cost Attack (never double-counted)
        if (cardSource is Kunai || cardSource.EnergyCost.GetResolved() == 0)
        {
            return Amount;
        }
        return 0m;
    }
}

public sealed class KunaiTurnBonusPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer == Owner && props.HasFlag(ValueProp.Move) && cardSource is Kunai)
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
    public int BlockAmount { get; set; }

    public void AddStack(int dmg, int blk)
    {
        DamageAmount += dmg;
        BlockAmount += blk;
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
