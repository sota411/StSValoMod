using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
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
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;
}

public sealed class TrailPower : MarkPower;

public sealed class NightmareDecayPower : MarkPower
{
    private bool _executing;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && delta < 0 ? CheckExecution() : Task.CompletedTask;

    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource) => power == this && amount > 0 ? CheckExecution() : Task.CompletedTask;

    private async Task CheckExecution()
    {
        if (_executing || Applier?.Player is not { } player || !NightmareRules.Executes(Owner.CurrentHp, Amount)) return;
        _executing = true;
        try { await ValoCombatDirector.ExecuteEnemyAsync(player, Owner); }
        finally { _executing = false; }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Applier == null) return;
        bool locked = Applier.HasPower<FadeOdinPower>() && Owner.GetPowerInstances<TrailPower>().Any(p => p.Applier == Applier);
        int left = NightmareRules.Remaining(Amount, Applier.HasPower<HazeOfIstanbulPower>(), locked);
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
        target != null && FadeCombat.Marked(Owner.Player!, target) ? 3 : 0;
}
