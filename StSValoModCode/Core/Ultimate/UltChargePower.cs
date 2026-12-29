using MegaCrit.Sts2.Core.Entities.Powers;

namespace StSValoMod.StSValoModCode.Core.Ultimate;

public sealed class UltChargePower : StSValoModPower
{
    protected override bool IsVisibleInternal => false;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}
