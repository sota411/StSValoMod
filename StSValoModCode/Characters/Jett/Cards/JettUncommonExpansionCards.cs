using MegaCrit.Sts2.Core.CardSelection;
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
using StSValoMod.StSValoModCode.Core.Roles;
using StSValoMod.StSValoModCode.Core.Rules;
using StSValoMod.StSValoModCode.Core.Ultimate;

namespace StSValoMod.StSValoModCode.Characters.Jett.Cards;

// === UNCOMMON EXPANSION (+25 -> Total 38 Uncommon) ===

// U1: 追い打ちの刃 (Follow-Through Blade)
public sealed class FollowThroughBlade() : JettCardBase(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move),
        new IntVar("BonusDamage", 2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Kunai>()];
    protected override bool ShouldGlowGoldInternal => Owner != null && ValoPlayerData.GetTurnFlags(Owner).KunaiPlayedThisTurn > 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        int kunaiPlayed = ValoPlayerData.GetTurnFlags(Owner).KunaiPlayedThisTurn;
        decimal dmg = DynamicVars.Damage.BaseValue + kunaiPlayed * DynamicVars["BonusDamage"].BaseValue;
        await DamageCmd.Attack(dmg).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars["BonusDamage"].UpgradeValueBy(1m);
    }
}

// U2: 狙い澄まし (Focused Aim)
public sealed class FocusedAim() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<VulnerablePower>(1m),
        new PowerVar<VigorPower>(6m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<VulnerablePower>(),
        HoverTipFactory.FromPower<AirbornePower>(),
        HoverTipFactory.FromPower<VigorPower>()
    ];

    protected override bool ShouldGlowGoldInternal => Owner?.Creature?.HasPower<AirbornePower>() == true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, cardPlay.Target, DynamicVars.Vulnerable.BaseValue, Owner.Creature, this);
        if (await AirbornePower.ConsumeAsync(choiceContext, Owner.Creature, 1) > 0)
        {
            await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Vulnerable.UpgradeValueBy(1m);
        DynamicVars["VigorPower"].UpgradeValueBy(3m);
    }
}

// U3: 濃い煙幕 (Thick Smoke)
public sealed class ThickSmoke() : JettCardBase(2, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(12m, ValueProp.Move),
        new PowerVar<WeakPower>(2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        if (CombatState != null)
        {
            var enemies = CombatState.Creatures.Where(c => c.IsEnemy && c.IsAlive);
            await PowerCmd.Apply<WeakPower>(choiceContext, enemies, DynamicVars.Weak.BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(4m);
        DynamicVars.Weak.UpgradeValueBy(1m);
    }
}

// U4: スリフティ (Thrifty)
public sealed class ThriftyMindset() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar(1),
        new CardsVar(1),
        new BlockVar(7m, ValueProp.Move)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<EcoWeaponPower>()];
    protected override bool ShouldGlowGoldInternal => Owner != null && ValoPlayerData.GetCreds(Owner).EquippedWeapon == WeaponTier.Eco;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (ValoPlayerData.GetCreds(Owner).EquippedWeapon == WeaponTier.Eco)
        {
            await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        }
        else
        {
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Energy.UpgradeValueBy(1m);
        DynamicVars.Block.UpgradeValueBy(3m);
    }
}

// U5: 双牙の連撃 (Twin Fang)
public sealed class TwinFang() : JettCardBase(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4m, ValueProp.Move),
        new IntVar("HitCount", 2m)
    ];

    protected override bool ShouldGlowGoldInternal => Owner != null && ValoPlayerData.GetTurnFlags(Owner).DiscardedThisTurn;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        int hits = DynamicVars["HitCount"].IntValue + (ValoPlayerData.GetTurnFlags(Owner).DiscardedThisTurn ? 1 : 0);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, cardPlay)
            .Targeting(cardPlay.Target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

// U6: 高所からの狙撃 (High Ground Shot)
public sealed class HighGroundShot() : JettCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14m, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<AirbornePower>()];
    protected override bool ShouldGlowGoldInternal => Owner?.Creature?.HasPower<AirbornePower>() == true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        if (Owner.Creature.HasPower<AirbornePower>())
        {
            await CreatureCmd.Damage(choiceContext, cardPlay.Target, DynamicVars.Damage.BaseValue,
                ValueProp.Move | ValueProp.Unblockable, Owner.Creature, this, cardPlay);
        }
        else
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_heavy_blunt").Execute(choiceContext);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5m);
}

// U7: 風切り (Wind Cut)
public sealed class WindCut() : JettCardBase(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9m, ValueProp.Move),
        new BlockVar(9m, ValueProp.Move)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<AirbornePower>()];
    protected override bool ShouldGlowGoldInternal => Owner?.Creature?.HasPower<AirbornePower>() == true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        if (await AirbornePower.ConsumeAsync(choiceContext, Owner.Creature, 1) > 0)
        {
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars.Block.UpgradeValueBy(3m);
    }
}

// U8: 投げ刃 (Blade Toss)
public sealed class BladeToss() : JettCardBase(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4m, ValueProp.Move),
        new IntVar("Count", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Kunai>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        await ValoCombatDirector.AddKunaiToHandAsync(Owner, DynamicVars["Count"].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars["Count"].UpgradeValueBy(1m);
    }
}

// U9: 煙の陽動 (Smoke Feint)
public sealed class SmokeFeint() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(2),
        new PowerVar<VigorPower>(4m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        int available = Owner.PlayerCombatState?.Hand.Cards.Count(c => c != this) ?? 0;
        int toDiscard = Math.Min(2, available);
        if (toDiscard <= 0) return;

        var prefs = new CardSelectorPrefs(CardSelectorPrefs.DiscardSelectionPrompt, toDiscard);
        var chosen = (await CardSelectCmd.FromHandForDiscard(choiceContext, Owner, prefs, null, this)).ToList();
        if (chosen.Count == 0) return;

        bool hasAttack = chosen.Any(c => c.Type == CardType.Attack);
        await CardCmd.Discard(choiceContext, chosen);
        if (hasAttack)
        {
            await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["VigorPower"].UpgradeValueBy(3m);
}

// U10: エントリーコール (Entry Call)
public sealed class EntrySignal() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new IntVar("Entry", 1m),
        new EnergyVar(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<DuelistEntryPower>(),
        HoverTipFactory.FromCard<Tailwind>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Character is IValoAgentCharacter agent)
        {
            int recharges = ValoPlayerData.GetEntry(Owner)
                .AddProgress(DynamicVars["Entry"].IntValue, Owner.Creature.HasPower<JettDiffPower>());
            for (int i = 0; i < recharges; i++)
            {
                await ValoCombatDirector.QueueOrRechargeSignatureAsync(Owner, agent, choiceContext);
            }
            await ValoCombatDirector.SyncHudPowersAsync(Owner, choiceContext);
        }
        await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, DynamicVars.Energy.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Entry"].UpgradeValueBy(1m);
}

// U11: 賞金稼ぎの一撃 (Bounty Strike)
public sealed class CreditSpike() : JettCardBase(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10m, ValueProp.Move),
        new IntVar("Creds", 500m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ValoEconomyPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        bool eligible = ValoCombatDirector.IsEligibleEnemy(target);
        var cmd = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);

        if (eligible && cmd.Results.SelectMany(list => list).Any(r => r.WasTargetKilled))
        {
            ValoPlayerData.GetCreds(Owner).AddCreds(DynamicVars["Creds"].IntValue);
            ValoPlayerData.PersistCreds(Owner);
            await ValoCombatDirector.SyncHudPowersAsync(Owner, choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars["Creds"].UpgradeValueBy(500m);
    }
}

// U12: 空中回収 (Airborne Recovery)
public sealed class AirborneReload() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Count", 1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<AirbornePower>()];
    protected override bool IsPlayable => Owner?.Creature?.HasPower<AirbornePower>() == true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (await AirbornePower.ConsumeAsync(choiceContext, Owner.Creature, 1) <= 0) return;

        var discardPile = PileType.Discard.GetPile(Owner);
        int available = discardPile.Cards.Count(c => c.Type == CardType.Attack);
        int pick = Math.Min(DynamicVars["Count"].IntValue, available);
        if (pick <= 0) return;

        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, pick);
        var chosen = (await CardSelectCmd.FromCombatPile(choiceContext, discardPile, Owner, prefs, c => c.Type == CardType.Attack)).ToList();
        foreach (var card in chosen)
        {
            if (Owner.PlayerCombatState != null && Owner.PlayerCombatState.Hand.Cards.Count >= HandSpaceRules.MaxHandSize)
            {
                break;
            }
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Count"].UpgradeValueBy(1m);
}

// U13: 防壁砕き (Shatter Shot)
public sealed class ShatterShot() : JettCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12m, ValueProp.Move)];
    protected override bool ShouldGlowGoldInternal => CombatState?.HittableEnemies.Any(e => e.Block > 0) == true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        decimal dmg = cardPlay.Target.Block > 0 ? DynamicVars.Damage.BaseValue * 2m : DynamicVars.Damage.BaseValue;
        await DamageCmd.Attack(dmg).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_heavy_blunt").Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}

// U14: 静かな滑空 (Silent Glide)
public sealed class SilentGlide() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(6m, ValueProp.Move),
        new IntVar("BonusAirborne", 1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<AirbornePower>()];
    protected override bool ShouldGlowGoldInternal => Owner != null && ValoPlayerData.GetTurnFlags(Owner).CardsPlayedThisTurn == 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool firstCard = ValoPlayerData.GetTurnFlags(Owner).CardsPlayedThisTurn == 0;
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        int airToGain = 1 + (firstCard ? DynamicVars["BonusAirborne"].IntValue : 0);
        await AirbornePower.GrantAsync(choiceContext, Owner.Creature, airToGain, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3m);
        DynamicVars["BonusAirborne"].UpgradeValueBy(1m);
    }
}

// U15: 刃の雨嵐 (Blade Barrage)
public sealed class BladeBarrage() : JettCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5m, ValueProp.Move),
        new IntVar("HitCount", 2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Kunai>()];
    protected override bool ShouldGlowGoldInternal => Owner?.PlayerCombatState?.Hand.Cards.Any(c => c is Kunai) == true;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState == null) return;
        bool hasKunai = Owner.PlayerCombatState?.Hand.Cards.Any(c => c is Kunai) == true;
        int hits = DynamicVars["HitCount"].IntValue + (hasKunai ? 1 : 0);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

// U16: 極限の集中 (Ultimate Focus)
public sealed class UltFocus() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Ult", 2m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<UltChargePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await ValoCombatDirector.AddUltDirectAsync(Owner, DynamicVars["Ult"].IntValue, choiceContext);
        if (Owner.PlayerCombatState?.Hand.Cards.Any(c => c != this) != true) return;

        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1);
        var chosen = (await CardSelectCmd.FromHand(choiceContext, Owner, prefs, null, this)).ToList();
        if (chosen.Count > 0)
        {
            await CardCmd.Exhaust(choiceContext, chosen[0]);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Ult"].UpgradeValueBy(1m);
}

// U17: バースト撃ち (Burst Fire)
public sealed class VandalBurst() : JettCardBase(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5m, ValueProp.Move),
        new IntVar("HitCount", 3m),
        new PowerVar<VulnerablePower>(2m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<VandalWeaponPower>(),
        HoverTipFactory.FromPower<VulnerablePower>()
    ];

    protected override bool ShouldGlowGoldInternal => Owner != null && ValoPlayerData.GetCreds(Owner).EquippedWeapon == WeaponTier.Vandal;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(DynamicVars["HitCount"].IntValue)
            .FromCard(this, cardPlay).Targeting(cardPlay.Target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);

        if (cardPlay.Target.IsAlive && ValoPlayerData.GetCreds(Owner).EquippedWeapon == WeaponTier.Vandal)
        {
            await PowerCmd.Apply<VulnerablePower>(choiceContext, cardPlay.Target, DynamicVars.Vulnerable.BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}

// U18: 置きエイム (Crosshair Placement)
public sealed class LongRangeSight() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(2),
        new PowerVar<VigorPower>(5m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<SheriffWeaponPower>(),
        HoverTipFactory.FromPower<OperatorWeaponPower>(),
        HoverTipFactory.FromPower<VigorPower>()
    ];

    protected override bool ShouldGlowGoldInternal =>
        Owner != null && ValoPlayerData.GetCreds(Owner).EquippedWeapon is WeaponTier.Sheriff or WeaponTier.Operator;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DrawCardsNextTurnPower>(choiceContext, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);
        if (ValoPlayerData.GetCreds(Owner).EquippedWeapon is WeaponTier.Sheriff or WeaponTier.Operator)
        {
            await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1m);
        DynamicVars["VigorPower"].UpgradeValueBy(3m);
    }
}

// U19: 追い風の構え (Tailwind Prep)
public sealed class TailwindPrep() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VigorPower>(4m)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromCard<Tailwind>(),
        HoverTipFactory.FromPower<VigorPower>()
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState != null && Owner.PlayerCombatState != null &&
            Owner.PlayerCombatState.Hand.Cards.Count < HandSpaceRules.MaxHandSize)
        {
            var tailwind = CombatState.CreateCard<Tailwind>(Owner);
            await CardPileCmd.AddGeneratedCardToCombat(tailwind, PileType.Hand, Owner);
        }
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, DynamicVars["VigorPower"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["VigorPower"].UpgradeValueBy(3m);
}

// U20: 突風の押し返し (Gale Push)
public sealed class GalePush() : JettCardBase(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5m, ValueProp.Move),
        new PowerVar<WeakPower>(1m)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState == null) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        var enemies = CombatState.Creatures.Where(c => c.IsEnemy && c.IsAlive);
        await PowerCmd.Apply<WeakPower>(choiceContext, enemies, DynamicVars.Weak.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars.Weak.UpgradeValueBy(1m);
    }
}

// U21: 刃の防壁 (Blade Guard)
public sealed class SharpRecovery() : JettCardBase(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5m, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Kunai>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var kunais = Owner.PlayerCombatState?.Hand.Cards.Where(c => c is Kunai && c != this).ToList() ?? [];
        int count = kunais.Count;
        foreach (var k in kunais)
        {
            await CardCmd.Exhaust(choiceContext, k);
        }
        if (count > 0)
        {
            await CreatureCmd.GainBlock(Owner.Creature, count * DynamicVars.Block.BaseValue, ValueProp.Move, cardPlay);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2m);
}

// U22: 風切りの構え (Spare Blade Stance)
public sealed class SpareBladeStance() : JettCardBase(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => IsUpgraded ? [CardKeyword.Innate] : [];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Kunai>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<SpareBladePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

// U23: 下降気流 (Downdraft)
public sealed class GaleMomentum() : JettCardBase(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5m, ValueProp.Unpowered)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<AirbornePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<GaleMomentumPower>(choiceContext, Owner.Creature, DynamicVars.Damage.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

// U24: 研ぎ澄まされた照準 (Sharpened Sight)
public sealed class FocusSight() : JettCardBase(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Bonus", 2m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Kunai>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FocusSightPower>(choiceContext, Owner.Creature, DynamicVars["Bonus"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Bonus"].UpgradeValueBy(1m);
}

// U25: 霧の帳 (Veil of Mist)
public sealed class VeilOfMist() : JettCardBase(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3m, ValueProp.Unpowered)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<VeilOfMistPower>(choiceContext, Owner.Creature, DynamicVars.Block.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2m);
}
