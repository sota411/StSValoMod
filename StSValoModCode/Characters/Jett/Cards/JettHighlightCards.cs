using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Characters.Jett.Cards;

public sealed class KoreanJett() : JettCardBase(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<AirbornePower>(1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<AirbornePower>(), HoverTipFactory.FromCard<Kunai>(IsUpgraded)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AirbornePower.GrantAsync(choiceContext, Owner.Creature, DynamicVars["AirbornePower"].IntValue, this);
        int exhausted = 0;
        foreach (var card in PileType.Hand.GetPile(Owner).Cards.ToArray())
        {
            if (card.Pile?.Type == PileType.Hand && await CardCmd.Exhaust(choiceContext, card) is { success: true })
                exhausted++;
        }
        await ValoCombatDirector.AddKunaiToHandAsync(Owner, exhausted, upgraded: IsUpgraded);
    }

    protected override void OnUpgrade() { } // The generated Kunai inherit the upgrade.
}

public sealed class ForbiddenGate() : JettCardBase(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<StrengthPower>(10m), new PowerVar<VulnerablePower>(5m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<VulnerablePower>(),
         HoverTipFactory.FromPower<PlatingPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var owner = Owner.Creature;
        await PowerCmd.Apply<ForbiddenGatePower>(choiceContext, owner, 1m, owner, this);
        await CreatureCmd.LoseBlock(choiceContext, owner, owner.Block, owner);
        await PowerCmd.Remove<PlatingPower>(owner);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, owner, DynamicVars.Vulnerable.BaseValue, owner, this);
        await PowerCmd.Apply<StrengthPower>(choiceContext, owner, DynamicVars.Strength.BaseValue, owner, this);
        foreach (var card in Owner.PlayerCombatState!.AllCards.ToArray())
        {
            if (ForbiddenGatePower.ShouldExhaust(card))
                await CardCmd.Exhaust(choiceContext, card);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class NumberOneDuelist() : JettCardBase(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NumberOneDuelistPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
