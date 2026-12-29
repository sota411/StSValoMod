using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class ChamberCharacter : ValoCharacter<TourDeForce, Rendezvous>
{
    public const string CharacterId = "Chamber";
    public static readonly Color AccentColor = new("efb848");

    public override string PlaceholderID => "ironclad";
    public override Color NameColor => AccentColor;
    public override CharacterGender Gender => CharacterGender.Masculine;
    public override int StartingHp => 72;

    public override ValoAgentRole AgentRole => ValoAgentRole.Sentinel;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<ChamberStrike>(),
        ModelDb.Card<ChamberStrike>(),
        ModelDb.Card<ChamberStrike>(),
        ModelDb.Card<ChamberStrike>(),
        ModelDb.Card<ChamberDefend>(),
        ModelDb.Card<ChamberDefend>(),
        ModelDb.Card<ChamberDefend>(),
        ModelDb.Card<ChamberDefend>(),
        ModelDb.Card<Rendezvous>(),
        ModelDb.Card<Trademark>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<BespokePocketWatch>()
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<ChamberCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<ChamberRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<ChamberPotionPool>();

    public override string CustomIconTexturePath => "character_icon_chamber.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_chamber.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_chamber_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_chamber.png".CharacterUiPath();
    public override string CustomCharacterSelectBg => "chamber_select.tscn".CharacterUiPath();
    public override string CustomEnergyCounterPath => "chamber_energy.tscn".CharacterUiPath();
    public override string CustomVisualPath => "chamber_combat.tscn".CharacterUiPath();
    public override string CustomRestSiteAnimPath => "chamber_rest_site.tscn".CharacterUiPath();
    public override string CustomMerchantAnimPath => "chamber_merchant.tscn".CharacterUiPath();
}
