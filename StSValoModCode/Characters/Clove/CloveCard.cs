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
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Clove;

[Pool(typeof(CloveCardPool))]
public abstract class CloveCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : CustomCardModel(cost, type, rarity, target)
{
    [CustomEnum] public static CardTag Afterlife;

    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    protected override string PortraitPngPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;

    private static HoverTip Tip(string id) =>
        new(new LocString("static_hover_tips", $"STSVALOMOD-{id}.title"),
            new LocString("static_hover_tips", $"STSVALOMOD-{id}.description"));

    public static IHoverTip AfterlifeTip => Tip("AFTERLIFE");
    public static IHoverTip OverhealTip => Tip("OVERHEAL");
    public static IHoverTip NotDeadYetTip => Tip("NOT_DEAD_YET");
    public static IHoverTip CloveUltTip => Tip("CLOVE_ULT");

    public static bool IsAfterlifeCard(CardModel card) => card is CloveCard clove && clove.IsAfterlife;
    internal bool IsAfterlife => CanonicalTags.Contains(Afterlife) || Tags.Contains(Afterlife);
    internal virtual bool FreeWithEco => false;

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (IsAfterlife) yield return AfterlifeTip;
        }
    }

    internal virtual Task OnAfterlife(PlayerChoiceContext context) => Task.CompletedTask;

    protected CombatTurnFlags Flags => ValoPlayerData.GetTurnFlags(Owner);
    protected Creature[] Enemies => CloveCombat.Enemies(Owner);
    protected Creature? RandomEnemy => CloveCombat.RandomEnemy(Owner);
    protected int OverhealAmount => CloveCombat.GetOverheal(Owner);
    protected bool IsSuspendedDeath => Owner.Creature.HasPower<NotDeadYetPower>();
    protected int Value(string name) => DynamicVars[name].IntValue;

    protected Task Block(CardPlay? play) => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected Task GainBlock(int amount, CardPlay? play = null) =>
        amount > 0 ? CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Unpowered, play) : Task.CompletedTask;

    protected Task Draw(PlayerChoiceContext context, int count) =>
        count > 0 ? CardPileCmd.Draw(context, count, Owner) : Task.CompletedTask;

    protected Task Apply<T>(PlayerChoiceContext context, Creature? target, int amount) where T : PowerModel =>
        target is { IsAlive: true } && amount > 0
            ? PowerCmd.Apply<T>(context, target, amount, Owner.Creature, this)
            : Task.CompletedTask;

    protected async Task ApplyAll<T>(PlayerChoiceContext context, int amount) where T : PowerModel
    {
        if (amount <= 0) return;
        foreach (var enemy in Enemies)
        {
            if (enemy.IsAlive)
                await PowerCmd.Apply<T>(context, enemy, amount, Owner.Creature, this);
        }
    }

    protected Task GainOverheal(PlayerChoiceContext context, int amount) =>
        CloveCombat.GainOverhealAsync(Owner, amount, context);

    protected Task<bool> TrySpendOverheal(PlayerChoiceContext context, int amount) =>
        CloveCombat.TrySpendOverhealAsync(Owner, amount, context);

    protected Task<int> SpendUpToOverheal(PlayerChoiceContext context, int maxAmount) =>
        CloveCombat.SpendUpToOverhealAsync(Owner, maxAmount, context);

    protected Task<int> SpendAllOverheal(PlayerChoiceContext context) =>
        CloveCombat.SpendAllOverhealAsync(Owner, context);

    protected Task GainIntangible(PlayerChoiceContext context, int amount) =>
        CloveCombat.GainIntangibleAsync(Owner, amount, context);

    protected Task LoseRealHp(PlayerChoiceContext context, int amount) =>
        CloveCombat.DirectHpLossAsync(Owner, amount, this, context);

    protected Task GainUlt(PlayerChoiceContext context, int amount) =>
        CloveCombat.GainUltAsync(Owner, amount, context);

    protected Task Credit(PlayerChoiceContext context, int amount) =>
        CloveCombat.GainCredsAsync(Owner, amount, context);

    protected Task ReturnRuse(PlayerChoiceContext context) =>
        CloveCombat.TryReturnRuseAsync(Owner, context);

    protected Task TriggerAfterlife(PlayerChoiceContext context, int maxCount) =>
        CloveCombat.TriggerAfterlifeCardsAsync(Owner, context, maxCount, isTurnEnd: false);

    protected Task<int> ExhaustFromHand(PlayerChoiceContext context, int maxCount, bool optional = false,
        Func<CardModel, bool>? filter = null) =>
        CloveCombat.ExhaustFromHandAsync(Owner, context, maxCount, optional, filter, exclude: this);

    protected Task<int> MoveAfterlifeFromDiscardToExhaust(PlayerChoiceContext context, int maxCount) =>
        CloveCombat.MoveAfterlifeFromDiscardToExhaustAsync(Owner, maxCount);

    protected int CountExhaustPile() => Owner.PlayerCombatState?.ExhaustPile.Cards.Count ?? 0;

    protected int CountExhaustAfterlife(int cap = int.MaxValue) =>
        Math.Min(cap, Owner.PlayerCombatState?.ExhaustPile.Cards.Count(IsAfterlifeCard) ?? 0);

    protected async Task Attack(PlayerChoiceContext context, CardPlay? play, int hits = 1, decimal? damage = null,
        Creature? enemy = null, bool all = false)
    {
        if (Enemies.Length == 0 || hits <= 0) return;
        var attack = DamageCmd.Attack(damage ?? DynamicVars.Damage.BaseValue).WithHitCount(hits).FromCard(this, play);
        if (all || TargetType == TargetType.AllEnemies) attack.TargetingAllOpponents(CombatState!);
        else if ((enemy ?? play?.Target) is { IsAlive: true } target) attack.Targeting(target);
        else return;
        await attack.WithHitFx("vfx/vfx_attack_slash").Execute(context);
    }

    protected async Task AttackRandom(PlayerChoiceContext context, CardPlay? play, int hits = 1, decimal? damage = null)
    {
        if (hits <= 0) return;
        for (int i = 0; i < hits; i++)
        {
            if (RandomEnemy is not { IsAlive: true } target) break;
            await Attack(context, play, hits: 1, damage: damage, enemy: target);
        }
    }

    protected Task AfterlifeDamage(PlayerChoiceContext context, int damage) =>
        damage > 0 ? ValoCombatDirector.DamageRandomEnemyFromPowerAsync(Owner, damage, context) : Task.CompletedTask;

    protected Task AfterlifeBlock(int amount) =>
        amount > 0 ? CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Unpowered, null) : Task.CompletedTask;
}
