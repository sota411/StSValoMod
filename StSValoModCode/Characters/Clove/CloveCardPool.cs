using BaseLib.Abstracts;
using Godot;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class CloveCardPool : CustomCardPoolModel
{
    public override string Title => CloveCharacter.CharacterId;
    public override string BigEnergyIconPath => "charui/clove_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/clove_text_energy.png".ImagePath();
    public override Color ShaderColor => CloveCharacter.AccentColor;
    public override float V => 1.5f;
    public override Color DeckEntryCardColor => ShaderColor;
    public override bool IsColorless => false;
}
