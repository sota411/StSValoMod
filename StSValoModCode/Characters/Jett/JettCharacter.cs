using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Characters.Jett.Relics;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Jett;

public sealed class JettCharacter : PlaceholderCharacterModel, IValoAgentCharacter
{
    public const string CharacterId = "Jett";
    public static readonly Color AccentColor = new("38bdf8");

    public override string PlaceholderID => "silent";
    public override Color NameColor => AccentColor;
    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 68;
    public override int StartingGold => 99;

    public ValoAgentRole AgentRole => ValoAgentRole.Duelist;
    public int UltThreshold => 7;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<JettStrike>(),
        ModelDb.Card<JettStrike>(),
        ModelDb.Card<JettStrike>(),
        ModelDb.Card<JettStrike>(),
        ModelDb.Card<JettDefend>(),
        ModelDb.Card<JettDefend>(),
        ModelDb.Card<JettDefend>(),
        ModelDb.Card<JettDefend>(),
        ModelDb.Card<Tailwind>(),
        ModelDb.Card<Cloudburst>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<WindwalkersCrest>()
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<JettCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<JettRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<JettPotionPool>();

    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    public override string CustomIconTexturePath => "character_icon_jett.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_jett.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_jett_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_jett.png".CharacterUiPath();
    public override string CustomCharacterSelectBg => "jett_select.tscn".CharacterUiPath();
    public override string CustomEnergyCounterPath => "jett_energy.tscn".CharacterUiPath();
    public override string CustomVisualPath => "jett_combat.tscn".CharacterUiPath();
    public override string CustomRestSiteAnimPath => "jett_rest_site.tscn".CharacterUiPath();
    public override string CustomMerchantAnimPath => "jett_merchant.tscn".CharacterUiPath();

    public override NCreatureVisuals CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(ResourceLoader.Load<PackedScene>(CustomVisualPath));

    public async Task<bool> TryCreateUltCardInHandAsync(Player player, PlayerChoiceContext choiceContext)
    {
        var combatState = player.Creature.CombatState;
        var hand = player.PlayerCombatState?.Hand;
        if (combatState == null || hand == null || hand.Cards.Count >= HandSpaceRules.MaxHandSize)
        {
            return false;
        }

        var ult = combatState.CreateCard<BladeStorm>(player);
        var result = await CardPileCmd.AddGeneratedCardToCombat(ult, PileType.Hand, player);
        return result.success && result.cardAdded.Pile?.Type == PileType.Hand;
    }

    public bool HasSignatureCardInHandOrPlay(Player player)
    {
        var pcs = player.PlayerCombatState;
        if (pcs == null) return false;
        return pcs.Hand.Cards.Any(c => c is Tailwind) || pcs.PlayPile.Cards.Any(c => c is Tailwind);
    }

    public async Task<bool> TryRechargeSignatureCardAsync(Player player, PlayerChoiceContext choiceContext)
    {
        var combatState = player.Creature.CombatState;
        var pcs = player.PlayerCombatState;
        if (combatState == null || pcs == null) return false;
        if (player.Creature.HasPower<ForbiddenGatePower>()) return false;
        if (HasSignatureCardInHandOrPlay(player)) return false;
        if (pcs.Hand.Cards.Count >= HandSpaceRules.MaxHandSize) return false;

        var existing = pcs.ExhaustPile.Cards.FirstOrDefault(c => c is Tailwind)
                       ?? pcs.DiscardPile.Cards.FirstOrDefault(c => c is Tailwind)
                       ?? pcs.DrawPile.Cards.FirstOrDefault(c => c is Tailwind);
        if (existing != null)
        {
            var res = await CardPileCmd.Add(existing, PileType.Hand);
            return res.success;
        }

        // Fallback only if zero copies exist anywhere in combat
        var created = combatState.CreateCard<Tailwind>(player);
        var addRes = await CardPileCmd.AddGeneratedCardToCombat(created, PileType.Hand, player);
        return addRes.success && addRes.cardAdded.Pile?.Type == PileType.Hand;
    }
}
