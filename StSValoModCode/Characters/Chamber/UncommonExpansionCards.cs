using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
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

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class RetakePrep() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<DefenseCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        if (Flags.Defense.ReachedTwoThisTurn) await CardPileCmd.Draw(context, 2, Owner);
    }

    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(3);
}

public sealed class CrossSetup() : ChamberCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<TrademarkPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Hit", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<CrossSetupPower>(context, Value("Hit"));
    }

    protected override void OnUpgrade() => DynamicVars["Hit"].UpgradeValueBy(3);
}

public sealed class FullBuy() : ChamberCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool IsPlayable => Owner != null && BlackCardPower.CanPay(Owner, 1000);
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!await BlackCardPower.Pay(Owner, 1000, context)) return;
        for (int i = 0; i < 2; i++)
            await Armory.Deal(Owner, Armory.RandomWeapon(Owner, 1, 4), context, discount: true);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class ForceBuy() : ChamberCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool IsPlayable => Owner != null && BlackCardPower.CanPay(Owner, Value("Price"));
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Price", 500)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!await BlackCardPower.Pay(Owner, Value("Price"), context)) return;
        await Armory.Deal(Owner, Armory.RandomWeapon(Owner, 1, 4), context);
        await Gain<VulnerablePower>(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars["Price"].UpgradeValueBy(-250);
}

public sealed class MoneyGame() : ChamberCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Creds", 250), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<MoneyGamePower>(context, Value("Creds"));
    }

    protected override void OnUpgrade() => DynamicVars["Creds"].UpgradeValueBy(250);
}

public sealed class QuickDraw() : ChamberCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(4, ValueProp.Move), new IntVar("Bonus", 8)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        bool fired = CombatManager.Instance.History.CardPlaysStarted.Any(e =>
            e.Actor == Owner.Creature && e.CardPlay.Card is HeadhunterRound && e.HappenedThisTurn(CombatState!));
        await Attack(context, play);
        if (fired && play.Target!.IsAlive) await Attack(context, play, damage: Value("Bonus"));
    }

    protected override void OnUpgrade() => DynamicVars["Bonus"].UpgradeValueBy(4);
}

public sealed class HoldTheAngle() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(10, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue + 3 * Hand.Count(c => c.ShouldRetainThisTurn), ValueProp.Move, play);
    }

    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(3);
}

public sealed class SpareMagazine() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool IsPlayable => Owner != null && Hand.Any(c => c is BespokeWeapon);
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var prefs = new CardSelectorPrefs(new LocString("cards", "STSVALOMOD-SPARE_MAGAZINE.prompt"), 1);
        var chosen = await CardSelectCmd.FromHand(context, Owner, prefs, c => c is BespokeWeapon, this);
        if (chosen.FirstOrDefault() is not { } source) return;
        var copy = source.CreateClone();
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner);
        if (copy.Pile?.Type == PileType.Hand) await ChamberCombat.Retain(context, copy);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class RepositionTrap() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<TrademarkPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move), new IntVar("Bonus", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Gain<TrademarkPower>(context, 1);
        await Gain<TrapDamagePower>(context, Value("Bonus"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(2);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

public sealed class SlowingSnare() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<DefenseCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Turns", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var enemy = play.Target!;
        await PowerCmd.Apply<WeakPower>(context, enemy, Value("Turns"), Owner.Creature, this);
        await PowerCmd.Apply<VulnerablePower>(context, enemy, Value("Turns"), Owner.Creature, this);
        if (enemy.Monster!.IntendsToAttack) await ChamberCombat.Defend(Owner, context, trap: false);
    }

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(1);
}

public sealed class EcoPunish() : ChamberCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new IntVar("Counter", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        bool marked = CombatState!.HittableEnemies.Any(ChamberCombat.Marked);
        await Attack(context, play);
        if (marked) await Gain<InterceptPower>(context, Value("Counter"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Counter"].UpgradeValueBy(2);
    }
}

public sealed class EcoUpset() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Limit", 500), new EnergyVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (ValoPlayerData.GetCreds(Owner).Creds > Value("Limit")) return;
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
        await CardPileCmd.Draw(context, 2, Owner);
    }

    protected override void OnUpgrade() => DynamicVars["Limit"].UpgradeValueBy(500);
}

public sealed class KingdomPrototype() : ChamberCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Armory.Keep(Owner, Armory.RandomWeapon(Owner, 1, 4), context);
    }

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(4);
}

public sealed class RendezvousRecall() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(9, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await ChamberCombat.SelectToKeep(context, Owner, this);
        await Gain<DrawCardsNextTurnPower>(context, 1);
    }

    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(3);
}

public sealed class HeadLevelAim() : ChamberCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Bonus", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<HeadLevelAimPower>(context, Value("Bonus"));
    }

    protected override void OnUpgrade() => DynamicVars["Bonus"].UpgradeValueBy(2);
}

public sealed class ArmoryInspection() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var pile = PileType.Exhaust.GetPile(Owner);
        if (!pile.Cards.Any(c => c is BespokeWeapon))
        {
            await Armory.Keep(Owner, Armory.RandomWeapon(Owner, 1, 2), context);
            return;
        }
        var prefs = new CardSelectorPrefs(new LocString("cards", "STSVALOMOD-ARMORY_INSPECTION.prompt"), 1);
        var chosen = await CardSelectCmd.FromCombatPile(context, pile, Owner, prefs, c => c is BespokeWeapon);
        if (chosen.FirstOrDefault() is not { } weapon) return;
        await CardPileCmd.Add(weapon, PileType.Hand);
        if (weapon.Pile?.Type == PileType.Hand) await ChamberCombat.Retain(context, weapon);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class ChambersAesthetic() : ChamberCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Shield", 5)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Gain<ChambersAestheticPower>(context, Value("Shield"));
    }

    protected override void OnUpgrade() => DynamicVars["Shield"].UpgradeValueBy(2);
}

public sealed class CounterPeek() : ChamberCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        bool attacked = CombatManager.Instance.History.Entries.OfType<CreatureAttackedEntry>().Any(e =>
            e.Actor.Side == CombatSide.Enemy && e.HappenedLastPlayerTurn(Owner) &&
            e.DamageResults.Any(r => r.Receiver == Owner.Creature));
        await Attack(context, play, damage: DynamicVars.Damage.BaseValue * (attacked ? 2 : 1));
    }

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(3);
}

public sealed class BonusRound() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [BespokeWeapon.RuleTip, HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Gain<BonusRoundPower>(context, 250);
    }

    protected override void OnUpgrade() => DynamicVars["Block"].UpgradeValueBy(3);
}

public sealed class WallPenetration() : ChamberCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(15, ValueProp.Move | ValueProp.Unblockable)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Pierce(context, play);
        if (play.Target!.IsAlive) await PowerCmd.Apply<VulnerablePower>(context, play.Target, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(5);
}

public sealed class InfoPlay() : ChamberCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<DefenseCountPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(5, ValueProp.Move), new IntVar("Extra", 0)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!play.Target!.Monster!.IntendsToAttack)
        {
            await Block(play);
            return;
        }
        await ChamberCombat.Defend(Owner, context, trap: false);
        await CardPileCmd.Draw(context, 2, Owner);
        if (IsUpgraded) await CreatureCmd.GainBlock(Owner.Creature, Value("Extra"), ValueProp.Move, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(3);
        DynamicVars["Extra"].UpgradeValueBy(3);
    }
}

public sealed class TriggerDiscipline() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        Flags.PendingRounds++;
        await Gain<EnergyNextTurnPower>(context, DynamicVars.Energy.IntValue);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class SpamThroughSmoke() : ChamberCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<HeadhunterRound>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play, 3);
        await Armory.Deal(Owner, ModelDb.Card<HeadhunterRound>(), context);
    }

    protected override void OnUpgrade() => DynamicVars["Damage"].UpgradeValueBy(2);
}

public sealed class VipEscort() : ChamberCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<InterceptPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(14, ValueProp.Move), new IntVar("Counter", 6)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Block(play);
        await Gain<InterceptPower>(context, Value("Counter"));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Block"].UpgradeValueBy(4);
        DynamicVars["Counter"].UpgradeValueBy(2);
    }
}

public sealed class Earth2Resonance() : ChamberCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Creds", 250)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int count = Hand.Count(c => c.ShouldRetainThisTurn);
        if (count == 0) return;
        await Credit(context, count * Value("Creds"));
        await ValoCombatDirector.AddUltDirectAsync(Owner, count, context);
    }

    protected override void OnUpgrade() => DynamicVars["Creds"].UpgradeValueBy(250);
}
