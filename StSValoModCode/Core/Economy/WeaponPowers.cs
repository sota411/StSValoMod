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

namespace StSValoMod.StSValoModCode.Core.Economy;

public abstract class ValoWeaponPowerBase : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class EcoWeaponPower : ValoWeaponPowerBase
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
        if (!_usedThisTurn && dealer == Owner && props.HasFlag(ValueProp.Move) &&
            cardSource?.Type == CardType.Attack && cardSource.TargetType == TargetType.AnyEnemy)
        {
            return 6m;
        }
        return 0m;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature == Owner && cardPlay.Card.Type == CardType.Attack &&
            cardPlay.Card.TargetType == TargetType.AnyEnemy)
        {
            _usedThisTurn = true;
        }
        return Task.CompletedTask;
    }
}

public sealed class SpectreWeaponPower : ValoWeaponPowerBase
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer == Owner && props.HasFlag(ValueProp.Move) && cardSource?.Type == CardType.Attack &&
            cardSource.EnergyCost.GetResolved() <= 1)
        {
            return 2m;
        }
        return 0m;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature == Owner && cardPlay.Card.Type == CardType.Attack &&
            cardPlay.Card.EnergyCost.GetResolved() <= 1)
        {
            await CreatureCmd.GainBlock(Owner, 1m, ValueProp.Unpowered, null, fast: true);
        }
    }
}

public sealed class VandalWeaponPower : ValoWeaponPowerBase
{
    private bool _ultBonusUsedThisTurn;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature == Owner) _ultBonusUsedThisTurn = false;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer == Owner && props.HasFlag(ValueProp.Move) && cardSource?.Type == CardType.Attack)
        {
            return 4m;
        }
        return 0m;
    }

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (_ultBonusUsedThisTurn || dealer != Owner || result.UnblockedDamage < 15) return;
        var player = Owner.Player;
        if (player == null) return;
        _ultBonusUsedThisTurn = true;
        await ValoCombatDirector.AddUltDirectAsync(player, 1, choiceContext);
    }
}

public sealed class PhantomWeaponPower : ValoWeaponPowerBase
{
    private bool _firstSkillUsedThisTurn;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature == Owner) _firstSkillUsedThisTurn = false;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.HasFlag(ValueProp.Move) || cardSource?.Type != CardType.Attack)
        {
            return 0m;
        }
        bool debuffed = target != null && target.Powers.Any(p => p.Type == PowerType.Debuff);
        return debuffed ? 6m : 3m;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_firstSkillUsedThisTurn || cardPlay.Card.Owner?.Creature != Owner || cardPlay.Card.Type != CardType.Skill)
        {
            return;
        }
        _firstSkillUsedThisTurn = true;
        await CreatureCmd.GainBlock(Owner, 3m, ValueProp.Unpowered, null, fast: true);
    }
}

public sealed class OperatorWeaponPower : ValoWeaponPowerBase
{
    // Operator reload is handled in deterministic priority order by ValoCombatDirector
}
