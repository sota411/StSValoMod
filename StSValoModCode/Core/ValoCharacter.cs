using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Core;

public abstract class ValoCharacter<TUlt, TSignature> : PlaceholderCharacterModel, IValoAgentCharacter
    where TUlt : CardModel
    where TSignature : CardModel
{
    public abstract ValoAgentRole AgentRole { get; }
    public override Color MapDrawingColor => NameColor;
    public abstract override string CustomIconTexturePath { get; }
    public virtual int UltThreshold => 7;
    public override int StartingGold => 99;
    protected virtual bool CanRecharge(Player player) => true;

    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    public override NCreatureVisuals CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromScene(ResourceLoader.Load<PackedScene>(CustomVisualPath));

    public async Task<bool> TryCreateUltCardInHandAsync(Player player, PlayerChoiceContext choiceContext)
    {
        var combatState = player.Creature.CombatState;
        var hand = player.PlayerCombatState?.Hand;
        if (combatState == null || hand == null || hand.Cards.Count >= HandSpaceRules.MaxHandSize)
        {
            return false;
        }

        var ult = combatState.CreateCard<TUlt>(player);
        var result = await CardPileCmd.AddGeneratedCardToCombat(ult, PileType.Hand, player);
        return result.success && result.cardAdded.Pile?.Type == PileType.Hand;
    }

    public bool HasSignatureCardInHandOrPlay(Player player)
    {
        var pcs = player.PlayerCombatState;
        if (pcs == null) return false;
        return pcs.Hand.Cards.Any(c => c is TSignature) || pcs.PlayPile.Cards.Any(c => c is TSignature);
    }

    public async Task<bool> TryRechargeSignatureCardAsync(Player player, PlayerChoiceContext choiceContext)
    {
        var combatState = player.Creature.CombatState;
        var pcs = player.PlayerCombatState;
        if (combatState == null || pcs == null) return false;
        if (!CanRecharge(player)) return false;
        if (HasSignatureCardInHandOrPlay(player)) return false;
        if (pcs.Hand.Cards.Count >= HandSpaceRules.MaxHandSize) return false;

        var existing = pcs.ExhaustPile.Cards.FirstOrDefault(c => c is TSignature)
                       ?? pcs.DiscardPile.Cards.FirstOrDefault(c => c is TSignature)
                       ?? pcs.DrawPile.Cards.FirstOrDefault(c => c is TSignature);
        if (existing != null)
        {
            var res = await CardPileCmd.Add(existing, PileType.Hand);
            return res.success;
        }

        if (AgentRole == ValoAgentRole.Initiator) return false;
        // Fallback only if zero copies exist anywhere in combat
        var created = combatState.CreateCard<TSignature>(player);
        var addRes = await CardPileCmd.AddGeneratedCardToCombat(created, PileType.Hand, player);
        return addRes.success && addRes.cardAdded.Pile?.Type == PileType.Hand;
    }
}
