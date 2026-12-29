using BaseLib.Abstracts;
using Godot;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class ChamberCardPool : CustomCardPoolModel
{
    public override string Title => ChamberCharacter.CharacterId;
    public override string BigEnergyIconPath => "charui/chamber_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/chamber_text_energy.png".ImagePath();
    public override Color ShaderColor => ChamberCharacter.AccentColor;
    public override float V => 1.5f;
    public override Color DeckEntryCardColor => ShaderColor;
    public override bool IsColorless => false;
}
