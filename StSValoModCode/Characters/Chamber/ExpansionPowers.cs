using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class TrapDamagePower : ChamberPower;
public sealed class InterceptDamagePower : ChamberPower;
public sealed class CrossSetupPower : ChamberPower;

public sealed class MoneyGamePower : ChamberPower
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner) && Owner.Player!.PlayerCombatState is { Energy: > 0 } state)
            await ChamberCombat.Credit(Owner.Player, Amount * state.Energy, context);
    }
}

public sealed class HeadLevelAimPower : ChamberPower
{
    private int _bonus;

    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player == Owner.Player && play.Card.Type == CardType.Attack)
            _bonus = play.Card is HeadhunterRound ? Amount : 0;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() && cardSource?.Type == CardType.Attack ? _bonus : 0;

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner)) _bonus = 0;
        return Task.CompletedTask;
    }
}

public sealed class ChambersAestheticPower : ChamberPower
{
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner.Player || !play.IsAutoPlay || play.Card is not BespokeWeapon) return;
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        await ValoCombatDirector.AddUltDirectAsync(play.Player, 1, context);
    }
}

public sealed class BonusRoundPower : ChamberPower
{
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player == Owner.Player && play.Card is BespokeWeapon or HeadhunterRound)
            await ChamberCombat.Credit(play.Player, Amount, context);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner)) await PowerCmd.Remove(this);
    }
}

public sealed class FabronsMasterpiecePower : ChamberPower;
public sealed class OneManArmyPower : ChamberPower;

public sealed class BlackCardPower : ChamberPower
{
    private static int Price(Player player, int price) => ValoPlayerData.GetTurnFlags(player).DiscountUsed
        ? price : Math.Max(0, price - player.Creature.GetPowerAmount<BlackCardPower>());

    internal static bool CanPay(Player player, int price) => ValoPlayerData.GetCreds(player).Creds >= Price(player, price);

    internal static async Task<bool> Pay(Player player, int price, PlayerChoiceContext context)
    {
        int cost = Price(player, price);
        if (cost > 0 && !ValoPlayerData.GetCreds(player).TrySpendAmount(cost)) return false;
        ValoPlayerData.GetTurnFlags(player).DiscountUsed = true;
        ValoPlayerData.PersistCreds(player);
        await ValoCombatDirector.SyncHudPowersAsync(player, context);
        return true;
    }
}

public sealed class AbsolutePerimeterPower : ChamberPower
{
    public int Counter { get; set; }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        int count = Owner.GetPowerAmount<DefenseCountPower>();
        if (count == 0) return;
        await CreatureCmd.GainBlock(Owner, count * Amount, ValueProp.Unpowered, null);
        await PowerCmd.Apply<InterceptPower>(context, Owner, count * Counter, Owner, null);
    }
}

public sealed class PrecisionEngineeringPower : ChamberPower
{
    private CardModel? _weapon;

    public override Task BeforeCardAutoPlayed(CardModel card, Creature? target, AutoPlayType type)
    {
        if (card.Owner == Owner.Player && card is BespokeWeapon && !ValoPlayerData.GetTurnFlags(card.Owner).PrecisionUsed)
            _weapon = card;
        return Task.CompletedTask;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card == _weapon ? playCount + Amount : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card == _weapon)
        {
            _weapon = null;
            ValoPlayerData.GetTurnFlags(card.Owner).PrecisionUsed = true;
        }
        return Task.CompletedTask;
    }
}

public sealed class GracefulExitPower : ChamberPower
{
    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && dealer is { IsEnemy: true, IsAlive: true } && props.IsPoweredAttack() &&
            result.WasFullyBlocked && result.BlockedDamage > 0)
            await ValoCombatDirector.DamageEnemyFromPowerAsync(Owner.Player!, dealer, Amount, context);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Enemy) await PowerCmd.Remove(this);
    }
}

public sealed class ArmsDealerPower : ChamberPower
{
    public override async Task AfterCardExhausted(PlayerChoiceContext context, CardModel card, bool causedByEthereal)
    {
        if (card.Owner != Owner.Player) return;
        await ChamberCombat.Credit(card.Owner, 250 * Amount, context);
        if (card is BespokeWeapon) await ValoCombatDirector.AddUltDirectAsync(card.Owner, Amount, context);
    }
}

public sealed class AmericanChamberPower : ChamberPower
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() && cardSource is BespokeWeapon or HeadhunterRound ? Amount : 0;

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext context, Player player)
    {
        if (player == Owner.Player) await PowerCmd.Apply<VulnerablePower>(context, Owner, 1, Owner, null);
    }
}

public sealed class TwinAnchorsPower : ChamberPower
{
    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext context, Player player)
    {
        if (player == Owner.Player) await PowerCmd.Apply<WeakPower>(context, Owner, 1, Owner, null);
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        var prefs = new CardSelectorPrefs(new LocString("cards", "STSVALOMOD-TWIN_ANCHORS.prompt"), 0, 2);
        var cards = await CardSelectCmd.FromHand(context, Owner.Player!, prefs, c => !c.ShouldRetainThisTurn, this);
        foreach (var card in cards) await ChamberCombat.Retain(context, card);
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}
