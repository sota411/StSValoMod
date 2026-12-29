using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Players;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Characters.Jett.Relics;

namespace StSValoMod.StSValoModCode.Characters.Jett;

public sealed class JettCharacter : ValoCharacter<BladeStorm, Tailwind>
{
    public const string CharacterId = "Jett";
    public static readonly Color AccentColor = new("38bdf8");

    public override string PlaceholderID => "silent";
    public override Color NameColor => AccentColor;
    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 68;

    public override ValoAgentRole AgentRole => ValoAgentRole.Duelist;

    protected override bool CanRecharge(Player player) => !player.Creature.HasPower<ForbiddenGatePower>();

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

    public override string CustomIconTexturePath => "character_icon_jett.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_jett.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_jett_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_jett.png".CharacterUiPath();
    public override string CustomCharacterSelectBg => "jett_select.tscn".CharacterUiPath();
    public override string CustomEnergyCounterPath => "jett_energy.tscn".CharacterUiPath();
    public override string CustomVisualPath => "jett_combat.tscn".CharacterUiPath();
    public override string CustomRestSiteAnimPath => "jett_rest_site.tscn".CharacterUiPath();
    public override string CustomMerchantAnimPath => "jett_merchant.tscn".CharacterUiPath();
}
