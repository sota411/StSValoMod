using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Fade;

public sealed class FadeCharacter : ValoCharacter<Nightfall, HauntEye>
{
    public const string CharacterId = "Fade";
    public static readonly Color AccentColor = new("8b5cf6");

    public override string PlaceholderID => "ironclad";
    public override Color NameColor => AccentColor;
    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 76;
    public override int UltThreshold => 8;

    public override ValoAgentRole AgentRole => ValoAgentRole.Initiator;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<FadeStrike>(),
        ModelDb.Card<FadeStrike>(),
        ModelDb.Card<FadeStrike>(),
        ModelDb.Card<FadeStrike>(),
        ModelDb.Card<FadeDefend>(),
        ModelDb.Card<FadeDefend>(),
        ModelDb.Card<FadeDefend>(),
        ModelDb.Card<LivingNightmare>(),
        ModelDb.Card<HauntEye>(),
        ModelDb.Card<Prowler>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<NightmaresEye>()
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<FadeCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<FadeRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<FadePotionPool>();

    public override string CustomIconTexturePath => "character_icon_fade.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_fade.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_fade_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_fade.png".CharacterUiPath();
    public override string CustomCharacterSelectBg => "fade_select.tscn".CharacterUiPath();
    public override string CustomEnergyCounterPath => "fade_energy.tscn".CharacterUiPath();
    public override string CustomVisualPath => "fade_combat.tscn".CharacterUiPath();
    public override string CustomRestSiteAnimPath => "fade_rest_site.tscn".CharacterUiPath();
    public override string CustomMerchantAnimPath => "fade_merchant.tscn".CharacterUiPath();
}
