using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Characters.Jett.Powers;

public sealed class ForbiddenGatePower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    private static bool GrantsDefense(CardModel card) =>
        card.GainsBlock || card.DynamicVars.ContainsKey("Block") ||
        card.DynamicVars.ContainsKey(nameof(PlatingPower)) || card is BuyForTeam;

    internal static bool ShouldExhaust(CardModel card) =>
        card.Pile?.Type is PileType.Hand or PileType.Draw or PileType.Discard && GrantsDefense(card);

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        card.Owner.Creature != Owner || !GrantsDefense(card);

    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (card.Owner.Creature == Owner && ShouldExhaust(card))
            await CardCmd.Exhaust(new BlockingPlayerChoiceContext(), card);
    }

    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
        => target == Owner ? 0m : 1m;

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        bool prevent = target == Owner && canonicalPower is PlatingPower && amount > 0;
        modifiedAmount = prevent ? 0m : amount;
        return prevent;
    }
}

public sealed class NumberOneDuelistPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
        => target == Owner && cardSource != null && !props.HasFlag(ValueProp.Unpowered) ? 0.5m : 1m;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || cardSource == null || !props.IsPoweredAttack()) return 1m;

        // Null on both sides means a preview before the first play.
        var first = CombatManager.Instance.History.CardPlaysStarted
            .FirstOrDefault(e => e.Actor == Owner && e.HappenedThisTurn(CombatState))?.CardPlay;
        return first == cardPlay ? 2m : 1m;
    }
}
