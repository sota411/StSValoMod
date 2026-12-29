using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Ultimate;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class UpgradeBuy() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1);
        var options = Armory.Standard(1, 3);
        var chosen = await CardSelectCmd.FromHand(context, Owner, prefs, c => options.Any(w => w.Id == c.Id), this);
        if (chosen.FirstOrDefault() is not BespokeWeapon original) return;
        int next = original.Tier + 1;
        var replacement = CombatState!.CreateCard(Armory.RandomWeapon(Owner, next, next), Owner);
        var result = await CardCmd.Transform(original, replacement);
        if (result is { success: true }) await ChamberCombat.Retain(context, result.Value.cardAdded);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class RegentsRight() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<FallingStarSovereignGun>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Armory.Add(Owner, ModelDb.Card<FallingStarSovereignGun>(), IsUpgraded);
    }
}

public sealed class NecrobindersPhylactery() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<OstyDoomRifle>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Armory.Add(Owner, ModelDb.Card<OstyDoomRifle>(), IsUpgraded);
    }
}

public sealed class JettsGale() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<TailwindTwinGuns>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Armory.Add(Owner, ModelDb.Card<TailwindTwinGuns>(), IsUpgraded);
    }
}

public sealed class SiteAnchor() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Factor", 4)];
    public override bool GainsBlock => true;

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var card = await ChamberCombat.SelectToKeep(context, Owner, this);
        if (card != null)
            await CreatureCmd.GainBlock(Owner.Creature, card.EnergyCost.GetResolved() * Value("Factor"), ValueProp.Move, play);
    }

    protected override void OnUpgrade() => DynamicVars["Factor"].UpgradeValueBy(2);
}

public sealed class SlowField() : ChamberCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Shield", 4)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<TrademarkPower>(), HoverTipFactory.FromPower<InterceptPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<SlowFieldPower>(context, Value("Shield"));
    }

    protected override void OnUpgrade() => DynamicVars["Shield"].UpgradeValueBy(2);
}

public sealed class JointVenture() : ChamberCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Counter", 3)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<JointVenturePower>(context, Value("Counter"));
    }

    protected override void OnUpgrade() => DynamicVars["Counter"].UpgradeValueBy(2);
}

public sealed class FirstClass() : ChamberCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Limit", 1), new IntVar("Shield", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var protection = await Gain<FirstClassPower>(context, Value("Limit"));
        if (protection != null) protection.BlockPerDebuff = Math.Max(protection.BlockPerDebuff, Value("Shield"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Limit"].UpgradeValueBy(1);
        DynamicVars["Shield"].UpgradeValueBy(2);
    }
}

public sealed class BestGun() : ChamberCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip, HoverTipFactory.FromPower<UltChargePower>()];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Reduction", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var prefs = new CardSelectorPrefs(new LocString("cards", "STSVALOMOD-BEST_GUN.prompt"), 1);
        var weapons = await CardSelectCmd.FromHand(context, Owner, prefs, c => c is BespokeWeapon, this);
        weapons.FirstOrDefault()?.EnergyCost.AddThisTurn(-Value("Reduction"));
        await ValoCombatDirector.AddUltDirectAsync(Owner, 1, context);
    }

    protected override void OnUpgrade() => DynamicVars["Reduction"].UpgradeValueBy(1);
}

public sealed class PreAim() : ChamberCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Move), new IntVar("Bonus", 5)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play, damage: DynamicVars.Damage.BaseValue + Hand.Count(c => c.ShouldRetainThisTurn) * Value("Bonus"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

public sealed class AnotherMe() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => IsUpgraded ? [] : [CardKeyword.Exhaust];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(10, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<Rendezvous>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        if (Owner.Character is ChamberCharacter agent && Flags.Defense.TryRecharge())
            await ValoCombatDirector.QueueOrRechargeSignatureAsync(Owner, agent, context);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(4);
        RemoveKeyword(CardKeyword.Exhaust);
    }
}

public sealed class CallMe() : ChamberCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [BespokeWeapon.RuleTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(11, ValueProp.Move), new IntVar("Creds", 500)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await Attack(context, play);
        if (!ValoPlayerData.GetCreds(Owner).IsPaidWeaponEquipped && !Hand.Any(c => c is BespokeWeapon)) return;
        await Credit(context, Value("Creds"));
        await CardPileCmd.Draw(context, 1, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Creds"].UpgradeValueBy(500);
    }
}

public sealed class GlassCannon() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<OriginOperator>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<VulnerablePower>(context, 1);
        var rifle = await Armory.Add(Owner, ModelDb.Card<OriginOperator>());
        if (IsUpgraded && rifle != null) await ChamberCombat.Retain(context, rifle);
    }
}
