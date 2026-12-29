using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

public abstract class ChamberPower : StSValoModPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldScaleInMultiplayer => false;
}

public sealed class DefenseCountPower : ChamberPower;
public sealed class TrademarkPower : ChamberPower;
public sealed class InterceptPower : ChamberPower;
public sealed class SlowFieldPower : ChamberPower;
public sealed class FabronArmoryPower : ChamberPower;

public sealed class JointVenturePower : ChamberPower
{
    public override async Task AfterCardExhausted(PlayerChoiceContext context, CardModel card, bool causedByEthereal)
    {
        if (card.Owner.Creature == Owner)
            await PowerCmd.Apply<InterceptPower>(context, Owner, Amount, Owner, null);
    }
}

public sealed class SiteLockPower : ChamberPower
{
    public int Installations { get; set; }
}

public sealed class FirstClassPower : ChamberPower
{
    public int BlockPerDebuff { get; set; }

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount,
        Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (target != Owner || amount == 0 || !canonicalPower.IsVisible ||
            canonicalPower.GetTypeForAmount(amount) != PowerType.Debuff ||
            ValoPlayerData.GetTurnFlags(Owner.Player!).DebuffsStopped >= Amount) return false;
        modifiedAmount = 0;
        return true;
    }

    public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
    {
        ValoPlayerData.GetTurnFlags(Owner.Player!).DebuffsStopped++;
        Flash();
        await CreatureCmd.GainBlock(Owner, BlockPerDebuff, ValueProp.Unpowered, null);
    }
}

public sealed class OriginOperatorPower : TemporaryStrengthPower, ICustomPower
{
    public override AbstractModel OriginModel => ModelDb.Card<OriginOperator>();
    public string CustomPackedIconPath => ModelDb.Power<StrengthPower>().PackedIconPath;
    public string CustomBigIconPath => ModelDb.Power<StrengthPower>().ResolvedBigIconPath;
}
