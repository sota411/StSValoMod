using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Economy;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public abstract class ClovePower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class OverhealPower : ClovePower
{
    private int _pendingAbsorb;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [CloveCard.OverhealTip];

    private bool DeferToIntangible => Owner.HasPower<IntangiblePower>();

    private decimal ComputeAbsorb(Creature target, decimal amount, DamagePreviewTiming timing)
    {
        if (timing == DamagePreviewTiming.None) _pendingAbsorb = 0;
        if (target != Owner || amount <= 0m || Amount <= 0) return amount;
        if (Owner.Player is { } player && ValoPlayerData.GetTurnFlags(player).DirectHpLossActive) return amount;

        int incoming = (int)Math.Ceiling(amount);
        var (absorbed, overflow, _) = CloveRules.ComputeOverhealAbsorption(Amount, incoming);
        if (absorbed <= 0) return amount;
        if (timing == DamagePreviewTiming.None) _pendingAbsorb = absorbed;
        return Math.Max(0m, overflow);
    }

    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (timing == DamagePreviewTiming.None) _pendingAbsorb = 0;
        if (DeferToIntangible) return amount;
        return ComputeAbsorb(target, amount, timing);
    }

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (!DeferToIntangible) return amount;
        return ComputeAbsorb(target, amount, timing);
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        int absorbed = _pendingAbsorb;
        _pendingAbsorb = 0;
        if (absorbed <= 0 || Owner.Player is not { } player) return;

        int remaining = Math.Max(0, Amount - absorbed);
        Flash();
        if (remaining <= 0)
        {
            await PowerCmd.Remove(this);
            await CloveCombat.CheckHourglassShardAsync(player);
        }
        else
        {
            SetAmount(remaining, silent: false);
        }
    }
}

public sealed class ControlCountPower : ClovePower;

public sealed class NotDeadYetPower : ClovePower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [CloveCard.NotDeadYetTip];
}

public sealed class MetalWingsPower : ClovePower;
public sealed class LeithMuralPower : ClovePower;
public sealed class SoulFuelPower : ClovePower;
public sealed class HollowVeilPower : ClovePower;
public sealed class RestlessAshPower : ClovePower;
public sealed class MetamorphosisPower : ClovePower;
public sealed class BeyondTheGravePower : ClovePower;
public sealed class CrimsonCocoonPower : ClovePower;
public sealed class MothQueenPower : ClovePower;
public sealed class AshenSovereignPower : ClovePower;
public sealed class ScottishGritPower : ClovePower;
public sealed class SovereignSmokePower : ClovePower;

public sealed class DefyDeathPower : ClovePower
{
    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants) =>
        side == CombatSide.Enemy ? PowerCmd.Remove(this) : Task.CompletedTask;
}

public sealed class EternalBloomPower : ClovePower
{
    public int KeepCap { get; set; }

    public override bool ShouldClearBlock(Creature creature) => creature != Owner || KeepCap <= 0;

    public override Task AfterPreventingBlockClear(AbstractModel preventer, Creature creature)
    {
        if (preventer != this || KeepCap <= 0) return Task.CompletedTask;
        if (creature.Block > KeepCap)
        {
            creature.LoseBlockInternal(creature.Block - KeepCap);
        }
        Flash();
        return Task.CompletedTask;
    }
}

public sealed class UndyingGrinPower : ClovePower
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && Owner.HasPower<NotDeadYetPower>() && props.HasFlag(ValueProp.Move) &&
        cardSource?.Type == CardType.Attack
            ? Amount
            : 0m;
}

public abstract class CloveBuyOption() : ValoBuyOptionCard(0);
public sealed class CloveBuyEco() : CloveBuyOption;
public sealed class CloveBuyShorty() : CloveBuyOption;
public sealed class CloveBuySpectre() : CloveBuyOption;
public sealed class CloveBuyJudge() : CloveBuyOption;

public sealed class CloveEcoPower : ValoWeaponPowerBase
{
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        bool free = card is CloveCard { FreeWithEco: true } && card.Owner == Owner.Player;
        modifiedCost = free ? 0m : originalCost;
        return free;
    }
}

public sealed class CloveShortyPower : ValoWeaponPowerBase
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || Owner.Player is not { } player) return 0m;
        if (!props.HasFlag(ValueProp.Move) || cardSource?.Type != CardType.Attack) return 0m;
        if (ValoPlayerData.GetTurnFlags(player).ShortyUsedThisTurn) return 0m;
        return Owner.GetPowerAmount<OverhealPower>() > 0 ? 3m : 0m;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature == Owner && cardPlay.Card.Type == CardType.Attack &&
            Owner.Player is { } player && Owner.GetPowerAmount<OverhealPower>() > 0)
        {
            ValoPlayerData.GetTurnFlags(player).ShortyUsedThisTurn = true;
        }
        return Task.CompletedTask;
    }
}

public sealed class CloveSpectrePower : ValoWeaponPowerBase
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.HasFlag(ValueProp.Move) || cardSource?.Type != CardType.Attack) return 0m;
        return Owner.GetPowerAmount<OverhealPower>() > 0 ? 2m : 0m;
    }
}

public sealed class CloveJudgePower : ValoWeaponPowerBase;
