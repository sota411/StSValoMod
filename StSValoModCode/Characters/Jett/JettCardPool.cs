using BaseLib.Abstracts;
using Godot;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Jett;

public sealed class JettCardPool : CustomCardPoolModel
{
    public override string Title => JettCharacter.CharacterId;
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
    public override string CardFrameMaterialPath => "card_frame_blue";
    public override Color ShaderColor => new("38bdf8");
    public override Color DeckEntryCardColor => new("38bdf8");
    public override bool IsColorless => false;
}
