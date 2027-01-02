using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class CloveCharacter : ValoCharacter<NotDeadYet, Ruse>
{
    public const string CharacterId = "Clove";
    public static readonly Color AccentColor = new("ec4899");
    public static readonly Color SpectralColor = new("5eead4");
    public static readonly Color SmokeColor = new("7c3aed");

    public override string PlaceholderID => "ironclad";
    public override Color NameColor => AccentColor;
    public override CharacterGender Gender => CharacterGender.Neutral;
    public override int StartingHp => 40;
    public override int UltThreshold => 7;

    public override ValoAgentRole AgentRole => ValoAgentRole.Controller;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<CloveStrike>(),
        ModelDb.Card<CloveStrike>(),
        ModelDb.Card<CloveStrike>(),
        ModelDb.Card<CloveStrike>(),
        ModelDb.Card<CloveDefend>(),
        ModelDb.Card<CloveDefend>(),
        ModelDb.Card<CloveDefend>(),
        ModelDb.Card<PickMeUp>(),
        ModelDb.Card<Ruse>(),
        ModelDb.Card<ImmortalEssence>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<ButterflyRings>()
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<CloveCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<CloveRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<ClovePotionPool>();

    public override string CustomIconTexturePath => "character_icon_clove.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_clove.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_clove_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_clove.png".CharacterUiPath();
    public override string CustomCharacterSelectBg => "clove_select.tscn".CharacterUiPath();
    public override string CustomEnergyCounterPath => "clove_energy.tscn".CharacterUiPath();
    public override string CustomVisualPath => "clove_combat.tscn".CharacterUiPath();
    public override string CustomRestSiteAnimPath => "clove_rest_site.tscn".CharacterUiPath();
    public override string CustomMerchantAnimPath => "clove_merchant.tscn".CharacterUiPath();
}
