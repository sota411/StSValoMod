using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Patches.Content;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

[Pool(typeof(ChamberCardPool))]
public abstract class ChamberCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : CustomCardModel(cost, type, rarity, target)
{
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    protected override string PortraitPngPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;

    protected IReadOnlyList<CardModel> Hand => PileType.Hand.GetPile(Owner).Cards;
    protected CombatTurnFlags Flags => ValoPlayerData.GetTurnFlags(Owner);
    protected int Value(string name) => DynamicVars[name].IntValue;
    protected Task Block(CardPlay play) => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected Task<T?> Gain<T>(PlayerChoiceContext context, int amount) where T : PowerModel =>
        PowerCmd.Apply<T>(context, Owner.Creature, amount, Owner.Creature, this);

    protected async Task<bool> Attack(PlayerChoiceContext context, CardPlay play, int hits = 1, decimal? damage = null)
    {
        var attack = DamageCmd.Attack(damage ?? DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play);
        switch (TargetType)
        {
            case TargetType.AllEnemies: attack.TargetingAllOpponents(CombatState!); break;
            case TargetType.RandomEnemy: attack.TargetingRandomOpponents(CombatState!); break;
            default: attack.Targeting(play.Target ?? throw new InvalidOperationException("Missing shot target.")); break;
        }
        await attack.WithHitFx("vfx/vfx_attack_slash").Execute(context);
        return attack.Results.SelectMany(hit => hit).Any(result => result.WasBlockBroken);
    }

    protected async Task<DamageResult> Pierce(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var results = await CreatureCmd.Damage(context, play.Target, DynamicVars.Damage, Owner.Creature, this, play);
        return results.First(r => r.OriginalTarget == play.Target);
    }

    protected Task Credit(PlayerChoiceContext context, int amount) => ChamberCombat.Credit(Owner, amount, context);
}

public abstract class BespokeWeapon(int tier, TargetType target = TargetType.AnyEnemy, CardType? type = null)
    : ChamberCard(tier, type ?? (target == TargetType.Self ? CardType.Skill : CardType.Attack), CardRarity.Token, target)
{
    [CustomEnum] public static CardTag Bespoke;
    protected override HashSet<CardTag> CanonicalTags => [Bespoke];

    private static LocString Rule(string key) => new("static_hover_tips", $"STSVALOMOD-BESPOKE_WEAPON.{key}");
    internal static LocString TagName => Rule("title");
    internal static HoverTip RuleTip => new(TagName, Rule("description"));

    protected virtual IEnumerable<IHoverTip> WeaponHoverTips => [];
    protected sealed override IEnumerable<IHoverTip> ExtraHoverTips =>
        [ShouldRetainThisTurn ? new HoverTip(Rule("retainedTitle"), Rule("retainedDescription")) : RuleTip, ..WeaponHoverTips];

    public int Tier => EnergyCost.Canonical;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal, CardKeyword.Exhaust];
    private bool _handEffectUsed;

    internal async Task ResolveHandEffect(PlayerChoiceContext context)
    {
        if (_handEffectUsed) return;
        _handEffectUsed = true;
        await InHand(context);
    }

    internal virtual Task InHand(PlayerChoiceContext context) => Task.CompletedTask;

    protected async Task Expose(PlayerChoiceContext context, int self)
    {
        var enemy = CombatState!.HittableEnemies.MaxBy(c => c.CurrentHp);
        if (enemy != null) await PowerCmd.Apply<VulnerablePower>(context, enemy, 2, Owner.Creature, this);
        if (self > 0) await Gain<VulnerablePower>(context, self);
    }
}
