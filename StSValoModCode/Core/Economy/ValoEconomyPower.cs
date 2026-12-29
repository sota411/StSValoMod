using MegaCrit.Sts2.Core.Entities.Powers;

namespace StSValoMod.StSValoModCode.Core.Economy;

public sealed class ValoEconomyPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}
