using MegaCrit.Sts2.Core.Entities.Powers;

namespace StSValoMod.StSValoModCode.Core.Roles;

public sealed class DuelistEntryPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}
