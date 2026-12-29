using StSValoMod.StSValoModCode.Core.Roles;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Economy;

namespace StSValoMod.StSValoModCode.Characters.Jett.Cards;

// === RARE (7) ===

public sealed class AceClutch() : JettCardBase(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(24m, ValueProp.Move),
        new IntVar("Bonus", 5m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        bool eligible = ValoCombatDirector.IsEligibleEnemy(target);
        var cmd = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_heavy_blunt").Execute(choiceContext);

        bool triggered = cmd.Results.SelectMany(list => list).Any(r => (eligible && r.WasTargetKilled) || r.UnblockedDamage >= 18);
        if (triggered)
        {
            await PlayerCmd.GainEnergy(2m, Owner);
            await PowerCmd.Apply<TempAttackBonusPower>(choiceContext, Owner.Creature, DynamicVars["Bonus"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(8m);
        DynamicVars["Bonus"].UpgradeValueBy(2m);
    }
}

public sealed class EyeOfTheStorm() : JettCardBase(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<AirbornePower>(),
        HoverTipFactory.FromCard<Kunai>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<EyeOfTheStormPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class RadiantReflex() : JettCardBase(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        var flags = ValoPlayerData.GetTurnFlags(Owner);
        if (flags.FreeCardsRemainingThisTurn > 0)
        {
            flags.FreeCardsRemainingThisTurn--;
        }
        flags.FreeCardSource = this;
        flags.FreeCardsRemainingThisTurn += 2;
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1m);
}

public sealed class UnlimitedBlades() : JettCardBase(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Bonus", 4m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Kunai>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await ValoCombatDirector.AddKunaiToHandAsync(Owner, 5);
        await PowerCmd.Apply<KunaiTurnBonusPower>(choiceContext, Owner.Creature, DynamicVars["Bonus"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Bonus"].UpgradeValueBy(2m);
}

public sealed class JettDiff() : JettCardBase(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<DuelistEntryPower>(),
        HoverTipFactory.FromCard<Tailwind>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<JettDiffPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SkyHigh() : JettCardBase(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(26m, ValueProp.Move),
        new BlockVar(7m, ValueProp.Move),
        new CardsVar(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<AirbornePower>()];

    public override bool TryModifyEnergyCostInCombat(MegaCrit.Sts2.Core.Models.CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card != this || Owner?.Creature == null) return false;
        if (Owner.Creature.HasPower<AirbornePower>())
        {
            modifiedCost = 1m;
            return true;
        }
        return false;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState != null)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState).WithHitFx("vfx/vfx_heavy_blunt").Execute(choiceContext);
        }

        var air = Owner.Creature.GetPower<AirbornePower>();
        if (air != null && air.Amount > 0)
        {
            int consumed = air.Amount;
            await PowerCmd.Remove(air);
            await CreatureCmd.GainBlock(Owner.Creature, consumed * DynamicVars.Block.BaseValue, ValueProp.Move, cardPlay);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(9m);
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}

public sealed class BuyForTeam() : JettCardBase(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<ValoEconomyPower>(),
        HoverTipFactory.FromPower<PlatingPower>()
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Creds", 1500m)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ValoPlayerData.GetCreds(Owner).AddCreds((int)DynamicVars["Creds"].BaseValue);
        ValoPlayerData.PersistCreds(Owner);
        await BuyMenuHelper.OpenBuyMenuAsync(Owner, choiceContext, isInitialCombatBuy: false);
        await CardPileCmd.Draw(choiceContext, 1m, Owner);

        if (CombatState != null && CombatState.Players.Count > 1)
        {
            foreach (var ally in CombatState.Players)
            {
                if (ally != Owner && ally.Creature.IsAlive)
                {
                    await PowerCmd.Apply<PlatingPower>(choiceContext, ally.Creature, 4m, Owner.Creature, this);
                }
            }
        }
    }

    protected override void OnUpgrade() => DynamicVars["Creds"].UpgradeValueBy(700m);
}
