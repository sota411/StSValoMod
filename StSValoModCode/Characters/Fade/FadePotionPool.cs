using BaseLib.Abstracts;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Fade;

public sealed class FadePotionPool : CustomPotionPoolModel
{
    public override string BigEnergyIconPath => "charui/fade_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/fade_text_energy.png".ImagePath();
}
