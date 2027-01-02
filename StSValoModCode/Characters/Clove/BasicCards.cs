using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class CloveStrike() : CloveCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Attack(context, play);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class CloveDefend() : CloveCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Block(play);

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class PickMeUp() : CloveCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy), ITranscendenceCard
{
    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<ButterflyAscension>();
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [OverhealTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(5, ValueProp.Move), new IntVar("Overheal", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await GainOverheal(context, Value("Overheal"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Overheal"].UpgradeValueBy(2);
    }
}

public sealed class Ruse() : CloveCard(0, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [Afterlife];
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [AfterlifeTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(3, ValueProp.Move), new IntVar("AfterlifeBlock", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Block(play);

    internal override Task OnAfterlife(PlayerChoiceContext context) => AfterlifeBlock(Value("AfterlifeBlock"));

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["AfterlifeBlock"].UpgradeValueBy(1);
    }
}

public sealed class ImmortalEssence() : CloveCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [OverhealTip, HoverTipFactory.FromPower<ControlCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Overheal", 5)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainOverheal(context, Value("Overheal"));
        if (await TrySpendOverheal(context, 2))
            await Draw(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars["Overheal"].UpgradeValueBy(3);
}
