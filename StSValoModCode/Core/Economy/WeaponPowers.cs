using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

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
            return 4m;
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
            return 3m;
        }
        return 0m;
    }
}

public sealed class OperatorWeaponPower : ValoWeaponPowerBase
{
    // Operator reload is handled in deterministic priority order by ValoCombatDirector
}
