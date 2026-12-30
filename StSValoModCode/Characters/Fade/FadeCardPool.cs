using BaseLib.Abstracts;
using Godot;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Fade;

public sealed class FadeCardPool : CustomCardPoolModel
{
    public override string Title => FadeCharacter.CharacterId;
    public override string BigEnergyIconPath => "charui/fade_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/fade_text_energy.png".ImagePath();
    public override Color ShaderColor => FadeCharacter.AccentColor;
    public override float V => 1.5f;
    public override Color DeckEntryCardColor => ShaderColor;
    public override bool IsColorless => false;
}
