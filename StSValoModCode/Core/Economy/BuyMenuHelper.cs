using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Relics;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Core.Economy;

public static class BuyMenuHelper
{
    public static async Task OpenBuyMenuAsync(Player player, PlayerChoiceContext choiceContext)
    {
        var combatState = player.Creature.CombatState;
        if (combatState == null) return;

        var creds = ValoPlayerData.GetCreds(player);
        bool hasOperatorUnlock = player.Relics.Any(r => r is IValoOperatorUnlockRelic);
        var options = new List<CardModel>
        {
            combatState.CreateCard<BuyEcoCard>(player)
        };

        if (creds.CanSelectWeapon(WeaponTier.Sheriff, hasOperatorUnlock)) options.Add(combatState.CreateCard<BuySheriffCard>(player));
        if (creds.CanSelectWeapon(WeaponTier.Vandal, hasOperatorUnlock)) options.Add(combatState.CreateCard<BuyVandalCard>(player));
        if (creds.CanSelectWeapon(WeaponTier.Operator, hasOperatorUnlock)) options.Add(combatState.CreateCard<BuyOperatorCard>(player));

        var prompt = new LocString("cards", "STSVALOMOD-BUY_MENU.prompt");
        prompt.Add("Creds", creds.Creds);
        var prefs = new CardSelectorPrefs(prompt, 1);

        var selectedList = (await CardSelectCmd.FromSimpleGrid(choiceContext, options, player, prefs)).ToList();
        var picked = selectedList.FirstOrDefault() ?? options.First();

        await ApplySelectionAsync(player, picked, choiceContext);
        ValoPlayerData.PersistCreds(player);
        await ValoCombatDirector.SyncHudPowersAsync(player, choiceContext);
    }

    private static async Task ApplySelectionAsync(Player player, CardModel picked, PlayerChoiceContext choiceContext)
    {
        var creds = ValoPlayerData.GetCreds(player);
        bool hasOperatorUnlock = player.Relics.Any(r => r is IValoOperatorUnlockRelic);
        ValoPlayerData.GetPending(player).Operator = false;
        await RemoveExistingWeaponsAsync(player);

        switch (picked)
        {
            case BuySheriffCard when creds.TrySpend(WeaponTier.Sheriff):
                await GrantWeaponAsync(player, WeaponTier.Sheriff, isPurchase: true, choiceContext);
                break;

            case BuyVandalCard when creds.TrySpend(WeaponTier.Vandal):
                await GrantWeaponAsync(player, WeaponTier.Vandal, isPurchase: true, choiceContext);
                break;

            case BuyOperatorCard when hasOperatorUnlock && creds.TrySpend(WeaponTier.Operator):
                await GrantWeaponAsync(player, WeaponTier.Operator, isPurchase: true, choiceContext);
                break;

            default:
                creds.Equip(WeaponTier.Eco);
                await PowerCmd.Apply<EcoWeaponPower>(choiceContext, player.Creature, 1m, player.Creature, null, silent: true);
                break;
        }
    }

    private static async Task RemoveExistingWeaponsAsync(Player player)
    {
        var creature = player.Creature;
        if (creature.HasPower<EcoWeaponPower>()) await PowerCmd.Remove<EcoWeaponPower>(creature);
        if (creature.HasPower<SheriffWeaponPower>()) await PowerCmd.Remove<SheriffWeaponPower>(creature);
        if (creature.HasPower<VandalWeaponPower>()) await PowerCmd.Remove<VandalWeaponPower>(creature);
        if (creature.HasPower<OperatorWeaponPower>()) await PowerCmd.Remove<OperatorWeaponPower>(creature);
    }

    private static async Task GrantWeaponAsync(Player player, WeaponTier tier, bool isPurchase, PlayerChoiceContext choiceContext)
    {
        var creature = player.Creature;
        switch (tier)
        {
            case WeaponTier.Sheriff:
                await PowerCmd.Apply<SheriffWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                break;
            case WeaponTier.Vandal:
                await PowerCmd.Apply<VandalWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                break;
            case WeaponTier.Operator:
                await PowerCmd.Apply<OperatorWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                await ValoCombatDirector.AddOrQueueOperatorShotAsync(player, purchase: true);
                break;
            default:
                await PowerCmd.Apply<EcoWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                return;
        }

        if (isPurchase && !ValoPlayerData.GetCreds(player).BuyBonusTriggeredThisCombat)
        {
            var buddy = player.Relics.OfType<RadiantGunBuddy>().FirstOrDefault();
            if (buddy != null)
            {
                ValoPlayerData.GetCreds(player).BuyBonusTriggeredThisCombat = true;
                buddy.Flash();
                await CardPileCmd.Draw(choiceContext, 2m, player);
                await ValoCombatDirector.AddUltDirectAsync(player, 2, choiceContext);
            }
        }
    }
}
