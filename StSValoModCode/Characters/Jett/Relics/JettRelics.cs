using StSValoMod.StSValoModCode.Core.Ultimate;
using MegaCrit.Sts2.Core.HoverTips;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using StSValoMod.StSValoModCode.Characters.Jett.Powers;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Extensions;

namespace StSValoMod.StSValoModCode.Characters.Jett.Relics;

[Pool(typeof(JettRelicPool))]
public abstract class JettRelicBase : CustomRelicModel
{
    public override string PackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();
    protected override string PackedIconOutlinePath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();
    protected override string BigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();
}

public sealed class WindwalkersCrest : JettRelicBase
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<AirbornePower>()
    ];

    public override RelicRarity Rarity => RelicRarity.Starter;

    public override async Task BeforeCombatStart()
    {
        if (Owner?.Creature == null) return;
        Flash();
        await PowerCmd.Apply<AirbornePower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature, null);
    }
}

public sealed class SpareKunaiHolster : JettRelicBase
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Kunai>(upgrade: true)];

    public override RelicRarity Rarity => RelicRarity.Common;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || player.PlayerCombatState?.TurnNumber != 1) return;
        Flash();
        await ValoCombatDirector.AddKunaiToHandAsync(player, 2, upgraded: true);
    }
}

public sealed class UpdraftBoots : JettRelicBase
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<AirbornePower>()
    ];

    public override RelicRarity Rarity => RelicRarity.Uncommon;

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Owner?.PlayerCombatState?.TurnNumber != 1) return;
        if (!Owner.Creature.HasPower<AirbornePower>())
        {
            Flash();
            await PowerCmd.Apply<AirbornePower>(choiceContext, Owner.Creature, 2m, Owner.Creature, null);
        }
    }
}

public sealed class RadiantGunBuddy : JettRelicBase
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<UltChargePower>()
    ];

    public override RelicRarity Rarity => RelicRarity.Rare;
}

public sealed class UnleashedGale : JettRelicBase
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner) return;
        Flash();
        await PlayerCmd.GainEnergy(1m, player);
    }
}
