using MegaCrit.Sts2.Core.Commands;
using StSValoMod.StSValoModCode.Characters.Chamber;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Economy;
using StSValoMod.StSValoModCode.Core.Rules;
using StSValoMod.StSValoModCode.Core.Ultimate;

namespace StSValoMod.StSValoModCode.Characters.Jett.Cards;

// === RARE EXPANSION (+20 -> Total 27 Rare) ===

// R1: 疾風連撃 (Gale Flurry)
public sealed class GaleFlurry() : JettCardBase(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5m, ValueProp.Move),
        new IntVar("HitCount", 3m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<AirbornePower>(),
        HoverTipFactory.FromPower<UltChargePower>()
    ];

    protected override bool ShouldGlowGoldInternal => Owner?.Creature?.HasPower<AirbornePower>() == true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool airborne = Owner.Creature.HasPower<AirbornePower>();
        int hits = DynamicVars["HitCount"].IntValue;
        var cmd = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, cardPlay)
            .Targeting(cardPlay.Target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);

        if (airborne)
        {
            int actualHits = cmd.Results.SelectMany(list => list).Count();
            if (actualHits > 0)
            {
                await ValoCombatDirector.AddUltDirectAsync(Owner, actualHits, choiceContext);
            }
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

// R2: 壁抜き (Wallbang)
public sealed class PiercingRound() : JettCardBase(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(28m, ValueProp.Move | ValueProp.Unblockable),
        new IntVar("Creds", 500m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ValoEconomyPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        bool eligible = ValoCombatDirector.IsEligibleEnemy(target);
        await CreatureCmd.Damage(choiceContext, target, DynamicVars.Damage, Owner.Creature, this, cardPlay);

        if (eligible && ValoCombatDirector.WasKilledByCard(this, target))
        {
            ValoPlayerData.GetCreds(Owner).AddCreds(DynamicVars["Creds"].IntValue);
            ValoPlayerData.PersistCreds(Owner);
            await ValoCombatDirector.SyncHudPowersAsync(Owner, choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(8m);
        DynamicVars["Creds"].UpgradeValueBy(500m);
    }
}

// R3: 風の残響 (Wind Echo)
public sealed class WindEcho() : JettCardBase(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BurstPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// R4: とどめの刃 (Finishing Edge)
public sealed class ExecutionersEdge() : JettCardBase(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(18m),
        new ExtraDamageVar(18m),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (_, target) =>
            target != null && target.CurrentHp * 2 <= target.MaxHp ? 1m : 0m)
    ];

    protected override bool ShouldGlowGoldInternal =>
        CombatState?.HittableEnemies.Any(e => e.CurrentHp * 2 <= e.MaxHp) == true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_heavy_blunt").Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["CalculationBase"].UpgradeValueBy(6m);
        DynamicVars["ExtraDamage"].UpgradeValueBy(6m);
    }
}

// R5: 雲隠れ (Cloud Cover)
public sealed class CloudCover() : JettCardBase(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<BufferPower>(1m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<BufferPower>(),
        HoverTipFactory.FromPower<AirbornePower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BufferPower>(choiceContext, Owner.Creature, DynamicVars["BufferPower"].BaseValue, Owner.Creature, this);
        await AirbornePower.ConsumeAllAsync(choiceContext, Owner.Creature);
    }

    protected override void OnUpgrade() => DynamicVars["BufferPower"].UpgradeValueBy(1m);
}

// R6: フルバイ強行 (Full Buy Blitz)
public sealed class FullBuyBlitz() : JettCardBase(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<StrengthPower>(2m),
        new EnergyVar(2)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<ValoEconomyPower>(),
        HoverTipFactory.FromPower<StrengthPower>()
    ];

    protected override bool IsPlayable => Owner != null && BlackCardPower.CanPay(Owner, 1000);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!await BlackCardPower.Pay(Owner, 1000, choiceContext)) return;

        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars.Strength.BaseValue, Owner.Creature, this);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Strength.UpgradeValueBy(1m);
}

// R7: 孤高の一撃 (Lone Precision)
public sealed class DeadlyPrecision() : JettCardBase(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14m, ValueProp.Move)];

    protected override bool ShouldGlowGoldInternal =>
        Owner?.PlayerCombatState?.Hand.Cards.Any(c => c != this && c.Type == CardType.Attack) == false;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool onlyAttack = Owner.PlayerCombatState?.Hand.Cards.Any(c => c != this && c.Type == CardType.Attack) != true;
        decimal dmg = onlyAttack ? DynamicVars.Damage.BaseValue * 2m : DynamicVars.Damage.BaseValue;
        await DamageCmd.Attack(dmg).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_heavy_blunt").Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5m);
}

// R8: 嵐の急降下 (Storm Dive)
public sealed class StormDive() : JettCardBase(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14m, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<AirbornePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState != null)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState).WithHitFx("vfx/vfx_heavy_blunt").Execute(choiceContext);
        }

        int current = Owner.Creature.GetPower<AirbornePower>()?.Amount ?? 0;
        int targetTotal = AirborneRules.DoubleOrInit(current);
        int delta = targetTotal - current;
        if (delta > 0)
        {
            await AirbornePower.GrantAsync(choiceContext, Owner.Creature, delta, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5m);
}

// R9: 刃の竜巻 (Knife Tempest)
public sealed class KnifeTempest() : JettCardBase(0, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override bool HasEnergyCostX => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6m, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Kunai>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int x = ResolveEnergyXValue();
        if (x <= 0) return;

        if (CombatState != null)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(x).FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        }
        await ValoCombatDirector.AddKunaiToHandAsync(Owner, x);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

// R10: 即応の一手 (Zero Delay)
public sealed class ZeroDelay() : JettCardBase(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FreeAttackPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        if (IsUpgraded)
        {
            await CardPileCmd.Draw(choiceContext, 1m, Owner);
        }
    }

    protected override void OnUpgrade()
    {
    }
}

// R11: オフアングル (Off-Angle)
public sealed class PerfectAngle() : JettCardBase(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(11m, ValueProp.Move),
        new IntVar("BonusDamage", 11m)
    ];

    protected override bool ShouldGlowGoldInternal =>
        Owner != null && ValoPlayerData.GetTurnFlags(Owner).CardsPlayedThisTurn < 3;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        // CardsPlayedThisTurn increments in AfterCardPlayed, so < 3 means this play is at most the 3rd card played this turn.
        bool earlyPlay = ValoPlayerData.GetTurnFlags(Owner).CardsPlayedThisTurn < 3;
        decimal dmg = DynamicVars.Damage.BaseValue + (earlyPlay ? DynamicVars["BonusDamage"].BaseValue : 0m);
        await DamageCmd.Attack(dmg).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_heavy_blunt").Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars["BonusDamage"].UpgradeValueBy(4m);
    }
}

// R12: 捨身の構え (Drop the Guard)
public sealed class DropTheGuard() : JettCardBase(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int currentBlock = Owner.Creature.Block;
        if (currentBlock > 0)
        {
            await CreatureCmd.LoseBlock(choiceContext, Owner.Creature, currentBlock, Owner.Creature);
            await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, currentBlock, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// R13: 背水の陣 (All or Nothing)
public sealed class AllOrNothing() : JettCardBase(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<AirbornePower>(2m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<AirbornePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<AllOrNothingPower>(choiceContext, Owner.Creature, DynamicVars["AirbornePower"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["AirbornePower"].UpgradeValueBy(1m);
}

// R14: 賞金契約 (Bounty Contract)
public sealed class BountyContract() : JettCardBase(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Creds", 500m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ValoEconomyPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BountyContractPower>(choiceContext, Owner.Creature, DynamicVars["Creds"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Creds"].UpgradeValueBy(500m);
}

// R15: 重撃の余波 (Heavy Impact)
public sealed class HeavyImpact() : JettCardBase(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6m, ValueProp.Unpowered)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<HeavyImpactPower>(choiceContext, Owner.Creature, DynamicVars.Damage.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

// R16: 突破の勢い (Breach Momentum)
public sealed class BreachTempo() : JettCardBase(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BreachTempoPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// R17: 霧の歩法 (Mist Step)
public sealed class PhantomStep() : JettCardBase(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6m, ValueProp.Unpowered)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<PhantomStepPower>(choiceContext, Owner.Creature, DynamicVars.Block.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);
}

// R18: 嵐の高み (Storm Ascension)
public sealed class StormAscension() : JettCardBase(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Threshold", 3m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<AirbornePower>(),
        HoverTipFactory.FromPower<UltChargePower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<StormAscensionPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
        var power = Owner.Creature.GetPower<StormAscensionPower>();
        power?.UpdateThreshold(DynamicVars["Threshold"].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars["Threshold"].UpgradeValueBy(-1m);
}

// R19: ワンタップ (One Tap)
public sealed class FinalSpark() : JettCardBase(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(22m, ValueProp.Move),
        new IntVar("Ult", 3m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<UltChargePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_heavy_blunt").Execute(choiceContext);
        await ValoCombatDirector.AddUltDirectAsync(Owner, DynamicVars["Ult"].IntValue, choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(8m);
        DynamicVars["Ult"].UpgradeValueBy(1m);
    }
}

// R20: 暴風の解放 (Gale Overdrive)
public sealed class GaleOverdrive() : JettCardBase(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<StrengthPower>(4m),
        new PowerVar<AirbornePower>(2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<AirbornePower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<GaleOverdrivePower>(choiceContext, Owner.Creature,
            DynamicVars.Strength.BaseValue, Owner.Creature, this);
        await AirbornePower.GrantAsync(choiceContext, Owner.Creature, DynamicVars["AirbornePower"].IntValue, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Strength.UpgradeValueBy(2m);
        DynamicVars["AirbornePower"].UpgradeValueBy(1m);
    }
}
