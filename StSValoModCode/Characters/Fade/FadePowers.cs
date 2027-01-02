using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Economy;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Fade;

public abstract class FadePower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

public sealed class BugInTheWebPower : FadePower;
public sealed class DeeperShadowPower : FadePower;
public sealed class FrayedNervesPower : FadePower;
public sealed class EndlessNightmarePower : FadePower;
public sealed class HazeOfIstanbulPower : FadePower;
public sealed class RedThreadPower : FadePower;
public sealed class BehindTheVeilPower : FadePower;
public sealed class RansomFundPower : FadePower;
public sealed class TwinGuardiansPower : FadePower;
public sealed class BindBreachPower : FadePower;
public sealed class BoathouseDuelPower : FadePower;
public sealed class ReconCountPower : FadePower;

public sealed class SeizePower : FadePower
{
    public override PowerType Type => PowerType.Debuff;
    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay) => target == Owner ? 0 : 1;

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants) =>
        side == CombatSide.Enemy ? PowerCmd.Remove(this) : Task.CompletedTask;
}

public abstract class MarkPower : FadePower
{
    public override PowerType Type => PowerType.Debuff;
}

public sealed class TrailPower : MarkPower;

public sealed class NightmareDecayPower : MarkPower
{
    private bool _executing;
    private Player? _attacker;
    private CardModel? _cardSource;

    // HP changes resolve before AfterDamageGiven. Only share credit for this hit.
    public override Task BeforeDamageReceived(PlayerChoiceContext context, Creature target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner)
        {
            _attacker = dealer?.Player ?? dealer?.PetOwner ?? cardSource?.Owner;
            _cardSource = cardSource;
        }
        return Task.CompletedTask;
    }

    public override Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (target == Owner)
        {
            _attacker = null;
            _cardSource = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && delta < 0 ? CheckExecution(_attacker, _cardSource) : Task.CompletedTask;

    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power != this || amount <= 0) return Task.CompletedTask;
        // Credit the last contributor, not the first player who created the shared stack.
        if (applier?.Player != null) Applier = applier;
        return CheckExecution(source: cardSource);
    }

    private async Task CheckExecution(Player? attacker = null, CardModel? source = null)
    {
        if (_executing || Applier?.Player is not { } player || !NightmareRules.Executes(Owner.CurrentHp, Amount)) return;
        _executing = true;
        try { await ValoCombatDirector.ExecuteEnemyAsync(attacker ?? player, Owner, source); }
        finally { _executing = false; }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Owner.CombatState is not { } state) return;
        var allies = state.Players.Where(p => p.Creature.IsAlive);
        bool locked = FadeCombat.Marked(Owner) && allies.Any(p => p.Creature.HasPower<FadeOdinPower>());
        bool haze = allies.Any(p => p.Creature.HasPower<HazeOfIstanbulPower>());
        int left = NightmareRules.Remaining(Amount, haze, locked);
        if (left != Amount) await PowerCmd.ModifyAmount(context, this, left - Amount, Applier, null);
    }
}

public abstract class FadeBuyOption() : ValoBuyOptionCard;
public sealed class FadeBuyEco() : FadeBuyOption;
public sealed class FadeBuyFrenzy() : FadeBuyOption;
public sealed class FadeBuyBulldog() : FadeBuyOption;
public sealed class FadeBuyOdin() : FadeBuyOption;

public sealed class FadeEcoPower : ValoWeaponPowerBase
{
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        bool free = card is ShadowEco && card.Owner == Owner.Player;
        modifiedCost = free ? 0 : originalCost;
        return free;
    }
}

public sealed class FadeFrenzyPower : ValoWeaponPowerBase;
public sealed class FadeOdinPower : ValoWeaponPowerBase;
public sealed class FadeBulldogPower : ValoWeaponPowerBase
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && cardSource?.Type == CardType.Attack && props.HasFlag(ValueProp.Move) &&
        target != null && FadeCombat.Marked(target) ? 3 : 0;
}
