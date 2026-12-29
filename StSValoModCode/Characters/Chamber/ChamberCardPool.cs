using BaseLib.Abstracts;
using Godot;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public sealed class ChamberCardPool : CustomCardPoolModel
{
    public override string Title => ChamberCharacter.CharacterId;
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
    public override string CardFrameMaterialPath => "card_frame_blue";
    public override Color ShaderColor => new("efb848");
    public override Color DeckEntryCardColor => new("efb848");
    public override bool IsColorless => false;
}
