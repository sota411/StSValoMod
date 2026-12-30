using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core.Economy;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class ChamberEcoPower : ValoWeaponPowerBase;

public abstract class ChamberFirstAttackPower : ValoWeaponPowerBase
{
    // Retained weapons can fire before the normal turn-start power callbacks.
    private int _usedTurn = -1;
    protected bool Available => Owner.Player!.PlayerCombatState?.TurnNumber != _usedTurn;
    protected void Consume() => _usedTurn = Owner.Player!.PlayerCombatState!.TurnNumber;

    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player == Owner.Player && play.Card.Type == CardType.Attack) Consume();
        return Task.CompletedTask;
    }
}

public sealed class ChamberGhostPower : ChamberFirstAttackPower
{
    public override async Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || !Available || cardSource?.Type != CardType.Attack || !props.IsPoweredAttack() ||
            !target.IsEnemy || result.UnblockedDamage < 12) return;
        Consume();
        if (target.IsAlive) await PowerCmd.Apply<WeakPower>(context, target, 1, Owner, cardSource);
    }
}

public sealed class ChamberPhantomPower : ValoWeaponPowerBase
{
    internal const int Bonus = 3;
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() && cardSource is BespokeWeapon ? Bonus : 0;

    public override async Task AfterFlush(PlayerChoiceContext context, Player player,
        IReadOnlyCollection<CardModel> flushedCards, IReadOnlyCollection<CardModel> retainedCards)
    {
        if (player != Owner.Player) return;
        int count = retainedCards.Count(card => card.ShouldRetainThisTurn);
        if (count > 0) await CreatureCmd.GainBlock(Owner, 2 * count, ValueProp.Unpowered, null);
    }
}

public sealed class ChamberOperatorPower : ChamberFirstAttackPower
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && Available && props.IsPoweredAttack() && cardSource?.Type == CardType.Attack ? 10 : 0;
}
