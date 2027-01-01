using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Fade;

public sealed class FadeStrike() : FadeCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
    }
}

public sealed class FadeDefend() : FadeCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
    }
}

public sealed class LivingNightmare() : NightmareCard(-1, CardType.Skill, CardRarity.Basic, TargetType.None)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 4)];

    internal override async Task OnUnsealed(PlayerChoiceContext context)
    {
        foreach (var enemy in Enemies)
        {
            await Decay(context, enemy, Value("Decay"));
        }
        await Draw(context, 1);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(2);
    }
}

public sealed class HauntEye() : FadeCard(0, CardType.Skill, CardRarity.Basic, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Trail", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await FadeCombat.Trail(Owner, context, Enemies, Value("Trail"), this);
        await Retrieve(context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Trail"].UpgradeValueBy(1);
    }
}

public sealed class Prowler() : FadeCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy), ITranscendenceCard
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate, CardKeyword.Retain];
    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<NightmareHound>();
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new IntVar("Bonus", 5), new IntVar("Amount", 1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Unseal(context, async () =>
        {
            await Attack(context, play, damage: Value("Bonus"));
            await Apply<WeakPower>(context, play.Target, Value("Amount"));
        });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
        DynamicVars["Bonus"].UpgradeValueBy(3);
        DynamicVars["Amount"].UpgradeValueBy(1);
    }
}
