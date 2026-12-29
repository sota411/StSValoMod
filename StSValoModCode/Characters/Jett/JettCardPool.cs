using BaseLib.Abstracts;
using Godot;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Jett;

public sealed class JettCardPool : CustomCardPoolModel
{
    public override string Title => JettCharacter.CharacterId;
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
    public override Color ShaderColor => JettCharacter.AccentColor;
    public override float V => 1.5f;
    public override Color DeckEntryCardColor => ShaderColor;
    public override bool IsColorless => false;
}
