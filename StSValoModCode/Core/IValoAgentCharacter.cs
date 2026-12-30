using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace StSValoMod.StSValoModCode.Core;

public enum ValoAgentRole
{
    Duelist,
    Controller,
    Sentinel,
    Initiator
}

public interface IValoAgentCharacter
{
    ValoAgentRole AgentRole { get; }
    int UltThreshold { get; }
    Task<bool> TryCreateUltCardInHandAsync(Player player, PlayerChoiceContext choiceContext);
    Task<bool> TryRechargeSignatureCardAsync(Player player, PlayerChoiceContext choiceContext);
    bool HasSignatureCardInHandOrPlay(Player player);
}

public interface IValoOperatorUnlockRelic
{
}
