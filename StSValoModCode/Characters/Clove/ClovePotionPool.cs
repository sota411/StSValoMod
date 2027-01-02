using BaseLib.Abstracts;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Clove;

public sealed class ClovePotionPool : CustomPotionPoolModel
{
    public override string BigEnergyIconPath => "charui/clove_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/clove_text_energy.png".ImagePath();
}
