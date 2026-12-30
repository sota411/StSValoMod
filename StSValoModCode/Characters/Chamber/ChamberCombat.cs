using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class ChamberCombat() : CustomSingletonModel(HookType.Combat)
{
    internal static async Task Credit(Player player, int amount, PlayerChoiceContext context)
    {
        ValoPlayerData.GetCreds(player).AddCreds(amount);
        ValoPlayerData.PersistCreds(player);
        await ValoCombatDirector.SyncHudPowersAsync(player, context);
    }

    internal static bool Marked(Creature enemy) => enemy.HasPower<WeakPower>() || enemy.HasPower<VulnerablePower>();

    internal static async Task StartTurn(Player player, PlayerChoiceContext context)
    {
        var flags = ValoPlayerData.GetTurnFlags(player);
        flags.ResolvingKeptWeapons = true;
        try
        {
            await FireWeapons(player, context);
        }
        finally
        {
            flags.ResolvingKeptWeapons = false;
        }
    }

    internal static async Task FireWeapons(Player player, PlayerChoiceContext context)
    {
        var hand = PileType.Hand.GetPile(player);
        foreach (var weapon in hand.Cards.OfType<BespokeWeapon>().ToArray())
        {
            if (weapon.Pile != hand) continue;
            if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead) break;
            var target = weapon.TargetType == TargetType.AnyEnemy
                ? player.Creature.CombatState!.HittableEnemies.OrderByDescending(Marked).ThenByDescending(e => e.CurrentHp).FirstOrDefault()
                : null;
            await CardCmd.AutoPlay(context, weapon, target);
        }
    }

    internal static async Task WeaponFired(Player player, PlayerChoiceContext context)
    {
        await Defend(player, context, trap: false);
        var flags = ValoPlayerData.GetTurnFlags(player);
        if (player.GetRelic<KingdomVipPass>() is not { } pass || flags.VipDraws >= 2) return;
        pass.Flash();
        flags.VipDraws++;
        await CreatureCmd.GainBlock(player.Creature, 4, ValueProp.Unpowered, null);
    }

    internal static async Task AfterDraw(Player player, PlayerChoiceContext context)
    {
        var flags = ValoPlayerData.GetTurnFlags(player);
        int army = player.Creature.GetPowerAmount<OneManArmyPower>();
        if (army > 0)
        {
            await PowerCmd.Apply<InterceptPower>(context, player.Creature, army * 5, player.Creature, null);
            await ValoCombatDirector.AddUltDirectAsync(player, army, context);
        }
        int rounds = flags.PendingRounds + army;
        flags.PendingRounds = 0;
        if (rounds > 0) await Armory.Deal(player, ModelDb.Card<HeadhunterRound>(), context, count: rounds);
        for (int i = 0; i < player.Creature.GetPowerAmount<FabronsMasterpiecePower>(); i++)
            await Armory.Keep(player, Armory.RandomWeapon(player, 1, 4), context);
        int draws = flags.VipDraws;
        if (draws > 0) await CardPileCmd.Draw(context, draws, player);
        var creature = player.Creature;
        for (int i = 0; i < creature.GetPowerAmount<FabronArmoryPower>(); i++)
            await Armory.Add(player, Armory.RandomWeapon(player, 1, 3));
        if (creature.GetPower<SiteLockPower>() is { } site)
        {
            await PowerCmd.Apply<TrademarkPower>(context, creature, site.Installations, creature, null);
            await PowerCmd.Apply<InterceptPower>(context, creature, site.Amount, creature, null);
        }
    }

    public override bool ShouldEtherealTrigger(CardModel card) => card is not BespokeWeapon || !card.ShouldRetainThisTurn;

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        foreach (var creature in participants)
        {
            if (creature.Player is not { } player || creature.IsDead) continue;
            var hand = PileType.Hand.GetPile(player);
            var flags = ValoPlayerData.GetTurnFlags(player);
            int rounds = hand.Cards.Count(c => c is TriggerDiscipline);
            if (rounds > 0)
            {
                flags.PendingRounds += rounds;
                await PowerCmd.Apply<EnergyNextTurnPower>(context, creature, rounds, creature, null);
            }
            if (flags.EndTurnDamage > 0) await DamageAll(player, flags.EndTurnDamage, context);
            var weapons = hand.Cards.OfType<BespokeWeapon>().ToArray();
            if (weapons.Length == 0) continue;
            if (player.PlayerCombatState?.TurnNumber == 1 && player.GetRelic<WeaponKeepCase>() is { } keeper)
            {
                keeper.Flash();
                foreach (var weapon in weapons) await Retain(context, weapon);
            }
            int keeps = creature.GetPowerAmount<FabronArmoryPower>();
            if (keeps > 0 && weapons.Any(w => !w.ShouldRetainThisTurn))
                await SelectToKeep(context, player, creature.GetPower<FabronArmoryPower>()!, keeps, c => c is BespokeWeapon && !c.ShouldRetainThisTurn);
            foreach (var weapon in weapons)
                if (weapon.Pile?.Type == PileType.Hand) await weapon.InHand(context);
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        foreach (var owner in participants)
            if (owner.Player is { } player && ValoPlayerData.GetTurnFlags(player).LoseBlockAtEnd)
                await CreatureCmd.LoseBlock(context, owner, owner.Block, owner);
    }

    private static async Task DamageAll(Player player, int amount, PlayerChoiceContext context)
    {
        foreach (var target in player.Creature.CombatState!.HittableEnemies.ToArray())
            if (target.IsAlive) await ValoCombatDirector.DamageEnemyFromPowerAsync(player, target, amount, context);
    }

    internal static async Task<CardModel?> SelectToKeep(PlayerChoiceContext context, Player player, AbstractModel source,
        int count = 1, Func<CardModel, bool>? filter = null)
    {
        var prefs = new CardSelectorPrefs(new LocString("cards", "STSVALOMOD-RENDEZVOUS.prompt"), count);
        var selected = (await CardSelectCmd.FromHand(context, player, prefs, filter, source)).ToArray();
        foreach (var card in selected) await Retain(context, card);
        return selected.FirstOrDefault();
    }

    internal static async Task Retain(PlayerChoiceContext context, CardModel card)
    {
        CardCmd.ApplySingleTurnRetain(card);
        await OnRetained(context, card.Owner);
    }

    public override Task AfterFlush(PlayerChoiceContext context, Player player, IReadOnlyCollection<CardModel> flushedCards,
        IReadOnlyCollection<CardModel> retainedCards) =>
        retainedCards.Count > 0 ? OnRetained(context, player) : Task.CompletedTask;

    private static async Task OnRetained(PlayerChoiceContext context, Player player)
    {
        if (player.Character is not ChamberCharacter) return;
        var flags = ValoPlayerData.GetTurnFlags(player);
        if (flags.Retained) return;
        flags.Retained = true;
        if (player.GetRelic<RadianiteCore>() is not { } core) return;
        core.Flash();
        await PowerCmd.Apply<InterceptPower>(context, player.Creature, 4, player.Creature, null);
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Enemy)
            foreach (var player in combatState.Players.Where(p => p.Character is ChamberCharacter))
                ValoPlayerData.GetUlt(player).ResetTurn();
        return Task.CompletedTask;
    }

    internal static decimal InterceptDamage(Creature owner, Creature enemy, int amount, bool expectTrap = false)
    {
        decimal damage = amount + owner.GetPowerAmount<InterceptDamagePower>();
        if (!owner.HasPower<SiteLockPower>()) return damage;
        if (enemy.GetPower<VulnerablePower>() is { } vulnerable)
            return damage * vulnerable.ModifyDamageMultiplicative(enemy, amount, ValueProp.Move, owner, null, null);

        // Trademark applies Weak, then Vulnerable, before the counter fires.
        return expectTrap && enemy.GetPowerAmount<ArtifactPower>() < 2
            ? damage * ModelDb.Power<VulnerablePower>().DynamicVars["DamageIncrease"].BaseValue
            : damage;
    }

    public override async Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker is not { IsEnemy: true, IsAlive: true } enemy) return;
        var context = new BlockingPlayerChoiceContext();
        foreach (var player in enemy.CombatState!.Players)
        {
            var owner = player.Creature;
            if (owner.IsDead || (command.SingleTarget != null && command.SingleTarget != owner)) continue;
            if (enemy.IsDead) break;
            if (owner.GetPower<TrademarkPower>() is { } trap)
            {
                await PowerCmd.Decrement(trap);
                await PowerCmd.Apply<WeakPower>(context, enemy, 1, owner, null);
                await PowerCmd.Apply<VulnerablePower>(context, enemy, 1, owner, null);
                await Defend(player, context, trap: true);
                if (owner.GetPower<CrossSetupPower>() is { } cross) await DamageAll(player, cross.Amount, context);
                if (enemy.IsAlive && owner.GetPower<TrapDamagePower>() is { } boost)
                    await ValoCombatDirector.DamageEnemyFromPowerAsync(player, enemy, boost.Amount, context);
                if (enemy.IsAlive && player.GetRelic<TrademarkSensor>() is { } sensor)
                {
                    sensor.Flash();
                    await ValoCombatDirector.DamageEnemyFromPowerAsync(player, enemy, 6, context);
                }
            }
            if (enemy.IsDead || owner.GetPower<InterceptPower>() is not { } counter) continue;
            var flags = ValoPlayerData.GetTurnFlags(player);
            int amount = counter.Amount;
            flags.Intercepting = true;
            try
            {
                await ValoCombatDirector.DamageEnemyFromPowerAsync(player, enemy, InterceptDamage(owner, enemy, amount), context);
            }
            finally
            {
                flags.Intercepting = false;
            }
            await PowerCmd.ModifyAmount(context, counter, amount / 2 - amount, owner, null);
            await Defend(player, context, trap: true);
        }
    }

    internal static async Task Defend(Player player, PlayerChoiceContext context, bool trap)
    {
        var flags = ValoPlayerData.GetTurnFlags(player);
        var owner = player.Creature;
        if (trap && owner.GetPower<SlowFieldPower>() is { } slow && flags.SlowTriggers < 3)
        {
            flags.SlowTriggers++;
            await CreatureCmd.GainBlock(owner, slow.Amount, ValueProp.Unpowered, null);
        }
        if (player.Character is not ChamberCharacter agent) return;
        if (flags.Defense.Trigger()) await ValoCombatDirector.QueueOrRechargeSignatureAsync(player, agent, context);
        if (flags.Defense.Count == 0) await PowerCmd.Remove<DefenseCountPower>(owner);
        else await PowerCmd.Apply<DefenseCountPower>(context, owner, 1, owner, null);
    }
}
