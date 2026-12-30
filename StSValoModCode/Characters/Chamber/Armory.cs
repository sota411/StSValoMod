using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

internal static class Armory
{
    internal static BespokeWeapon[] Standard(int min, int max)
    {
        BespokeWeapon[] weapons =
        [
            // Cost 1 (15)
            ModelDb.Card<FinesseClassic>(), ModelDb.Card<NeoFrontierSheriff>(),
            ModelDb.Card<GlitchpopClassic>(), ModelDb.Card<AraxysShorty>(),
            ModelDb.Card<OniFrenzy>(), ModelDb.Card<SovereignGhost>(),
            ModelDb.Card<IonSpectre>(), ModelDb.Card<KuronamiMarshal>(),
            ModelDb.Card<OverdriveBucky>(), ModelDb.Card<SpectrumClassic>(),
            ModelDb.Card<GaiasVengeanceGhost>(), ModelDb.Card<SentinelsOfLightSheriff>(),
            ModelDb.Card<RuinationGhost>(), ModelDb.Card<PreludeToChaosStinger>(),
            ModelDb.Card<CryostasisClassic>(),
            // Cost 2 (6)
            ModelDb.Card<MagepunkGuardian>(), ModelDb.Card<ReconPhantom>(),
            ModelDb.Card<ReaverVandal>(), ModelDb.Card<ChronoVoidJudge>(),
            ModelDb.Card<MystbloomPhantom>(), ModelDb.Card<ForsakenVandal>(),
            // Cost 3 (3)
            ModelDb.Card<RgxOutlaw>(), ModelDb.Card<ProtocolBulldog>(),
            ModelDb.Card<SingularityAres>(),
            // Cost 4 (3)
            ModelDb.Card<OriginOperator>(), ModelDb.Card<PrimeOdin>(),
            ModelDb.Card<ElderflameOperator>()
        ];
        return weapons.Where(w => w.Tier >= min && w.Tier <= max).ToArray();
    }

    internal static BespokeWeapon RandomWeapon(Player player, int min, int max)
    {
        var options = Standard(min, max);
        return options[player.RunState.Rng.CombatCardGeneration.NextInt(options.Length)];
    }

    internal static async Task<CardModel?> Add(Player player, CardModel template, bool upgraded = false, int count = 1)
    {
        CardModel? last = null;
        var hand = PileType.Hand.GetPile(player);
        for (int i = 0; i < count && hand.Cards.Count < HandSpaceRules.MaxHandSize; i++)
        {
            var card = player.Creature.CombatState!.CreateCard(template, player);
            if (upgraded) CardCmd.Upgrade(card);
            var result = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
            if (result.success && result.cardAdded.Pile == hand) last = result.cardAdded;
        }
        return last;
    }

    internal static Task Keep(Player player, CardModel template, PlayerChoiceContext context) =>
        Deal(player, template, context, retain: true);

    internal static async Task Deal(Player player, CardModel template, PlayerChoiceContext context,
        int count = 1, bool retain = false, bool discount = false)
    {
        var pending = ValoPlayerData.GetTurnFlags(player).PendingWeapons;
        for (int i = 0; i < count; i++) pending.Enqueue((template, retain, discount));
        await DeliverPending(player, context);
    }

    internal static async Task DeliverPending(Player player, PlayerChoiceContext context)
    {
        var pending = ValoPlayerData.GetTurnFlags(player).PendingWeapons;
        while (player.PlayerCombatState!.Hand.Cards.Count < HandSpaceRules.MaxHandSize && pending.TryDequeue(out var item))
        {
            var card = await Add(player, item.Template);
            if (card == null) continue;
            if (item.Discount) card.EnergyCost.AddThisTurn(-1);
            if (item.Retain) await ChamberCombat.Retain(context, card);
        }
    }

    internal static async Task Choose(PlayerChoiceContext context, Player player, BespokeWeapon[] pool, bool upgraded, bool keep)
    {
        if (PileType.Hand.GetPile(player).Cards.Count >= HandSpaceRules.MaxHandSize) return;
        var options = new List<CardModel>();
        var available = pool.Length <= 3 ? pool : pool.TakeRandom(3, player.RunState.Rng.CombatCardGeneration);
        foreach (var template in available)
        {
            var card = player.Creature.CombatState!.CreateCard(template, player);
            if (upgraded) CardCmd.Upgrade(card);
            if (keep) CardCmd.ApplySingleTurnRetain(card);
            options.Add(card);
        }
        var selected = await CardSelectCmd.FromChooseACardScreen(context, options, player, canSkip: false);
        if (selected == null) return;
        var result = await CardPileCmd.AddGeneratedCardToCombat(selected, PileType.Hand, player);
        if (keep && result.success) await ChamberCombat.Retain(context, result.cardAdded);
    }
}
