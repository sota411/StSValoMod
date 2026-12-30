using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;

namespace StSValoMod.StSValoModCode.Core.Economy;

public abstract class ValoWeaponPowerBase : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class EcoWeaponPower : ValoWeaponPowerBase
{
}

public sealed class SheriffWeaponPower : ValoWeaponPowerBase
{
    private bool _usedThisTurn;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature == Owner) _usedThisTurn = false;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!_usedThisTurn && dealer == Owner && props.HasFlag(ValueProp.Move) && cardSource?.Type == CardType.Attack)
        {
            return 3m;
        }
        return 0m;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature == Owner && cardPlay.Card.Type == CardType.Attack)
        {
            _usedThisTurn = true;
        }
        return Task.CompletedTask;
    }
}

public sealed class VandalWeaponPower : ValoWeaponPowerBase
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer == Owner && props.HasFlag(ValueProp.Move) && cardSource?.Type == CardType.Attack)
        {
            return 2m;
        }
        return 0m;
    }
}

public sealed class OperatorWeaponPower : ValoWeaponPowerBase
{
    private bool _usedThisTurn;
    private int _lastExtraTurnRound = -1;
    private CardPlay? _activeFirstAttack;
    private int _airAtCardStart;

    private int CurrentAirborne => Owner.GetPower<AirbornePower>()?.Amount ?? 0;

    private int EffectiveAirborne(CardPlay? cardPlay) =>
        cardPlay != null && cardPlay == _activeFirstAttack
            ? Math.Max(_airAtCardStart, CurrentAirborne)
            : CurrentAirborne;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature == Owner)
        {
            _usedThisTurn = false;
            _activeFirstAttack = null;
            _airAtCardStart = 0;
        }
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (!_usedThisTurn && cardPlay.Card.Owner?.Creature == Owner && cardPlay.Card.Type == CardType.Attack)
        {
            _activeFirstAttack = cardPlay;
            _airAtCardStart = CurrentAirborne;
        }
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!_usedThisTurn && dealer == Owner && props.HasFlag(ValueProp.Move) && cardSource?.Type == CardType.Attack)
        {
            int air = EffectiveAirborne(cardPlay);
            if (air > 0) return air * 2m;
        }
        return 0m;
    }

    public override async Task BeforeDamageReceived(PlayerChoiceContext choiceContext, Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (_usedThisTurn || dealer != Owner || !props.HasFlag(ValueProp.Move) || cardSource?.Type != CardType.Attack)
        {
            return;
        }

        int air = _activeFirstAttack != null ? Math.Max(_airAtCardStart, CurrentAirborne) : CurrentAirborne;
        if (air <= 0) return;

        if (target.Block > 0)
        {
            await CreatureCmd.LoseBlock(choiceContext, target, target.Block, Owner);
        }

        int round = Owner.CombatState?.RoundNumber ?? 0;
        if (air >= 5 && _lastExtraTurnRound != round)
        {
            _lastExtraTurnRound = round;
            Flash();
            await PowerCmd.Apply<ExtraTurnPower>(choiceContext, Owner, 1m, Owner, null);
        }
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature == Owner && cardPlay.Card.Type == CardType.Attack)
        {
            _usedThisTurn = true;
            _activeFirstAttack = null;
            _airAtCardStart = 0;
        }
        return Task.CompletedTask;
    }
}
