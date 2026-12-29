using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Characters.Jett.Relics;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Core.Economy;

public static class BuyMenuHelper
{
    public static async Task OpenBuyMenuAsync(Player player, PlayerChoiceContext choiceContext, bool isInitialCombatBuy)
    {
        var combatState = player.Creature.CombatState;
        if (combatState == null) return;

        var creds = ValoPlayerData.GetCreds(player);
        var options = new List<CardModel>();

        if (isInitialCombatBuy && creds.HasCarriedPaidWeapon)
        {
            if (creds.Creds >= CredsState.KeepRepairCost)
            {
                options.Add(combatState.CreateCard<BuyKeepRepairCard>(player));
            }
            options.Add(combatState.CreateCard<BuyKeepNoRepairCard>(player));
        }

        options.Add(combatState.CreateCard<BuyEcoCard>(player));
        if (creds.CanAfford(WeaponTier.Sheriff)) options.Add(combatState.CreateCard<BuySheriffCard>(player));
        if (creds.CanAfford(WeaponTier.Spectre)) options.Add(combatState.CreateCard<BuySpectreCard>(player));
        if (creds.CanAfford(WeaponTier.Vandal)) options.Add(combatState.CreateCard<BuyVandalCard>(player));
        if (creds.CanAfford(WeaponTier.Phantom)) options.Add(combatState.CreateCard<BuyPhantomCard>(player));
        if (creds.CanAfford(WeaponTier.Operator)) options.Add(combatState.CreateCard<BuyOperatorCard>(player));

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
        await RemoveExistingWeaponsAsync(player);

        switch (picked)
        {
            case BuyKeepRepairCard:
                if (creds.TrySpendKeepRepair())
                {
                    await GrantWeaponKitAsync(player, creds.EquippedWeapon, grantShield: true, isPurchase: true, choiceContext);
                }
                else
                {
                    creds.EquipCarriedWithoutRepair();
                    await GrantWeaponKitAsync(player, creds.EquippedWeapon, grantShield: false, isPurchase: false, choiceContext);
                }
                break;

            case BuyKeepNoRepairCard:
                creds.EquipCarriedWithoutRepair();
                await GrantWeaponKitAsync(player, creds.EquippedWeapon, grantShield: false, isPurchase: false, choiceContext);
                break;

            case BuySheriffCard when creds.TrySpend(WeaponTier.Sheriff):
                await GrantWeaponKitAsync(player, WeaponTier.Sheriff, grantShield: true, isPurchase: true, choiceContext);
                break;

            case BuySpectreCard when creds.TrySpend(WeaponTier.Spectre):
                await GrantWeaponKitAsync(player, WeaponTier.Spectre, grantShield: true, isPurchase: true, choiceContext);
                break;

            case BuyVandalCard when creds.TrySpend(WeaponTier.Vandal):
                await GrantWeaponKitAsync(player, WeaponTier.Vandal, grantShield: true, isPurchase: true, choiceContext);
                break;

            case BuyPhantomCard when creds.TrySpend(WeaponTier.Phantom):
                await GrantWeaponKitAsync(player, WeaponTier.Phantom, grantShield: true, isPurchase: true, choiceContext);
                break;

            case BuyOperatorCard when creds.TrySpend(WeaponTier.Operator):
                await GrantWeaponKitAsync(player, WeaponTier.Operator, grantShield: true, isPurchase: true, choiceContext);
                break;

            default:
                creds.Equip(WeaponTier.Eco);
                await PowerCmd.Apply<EcoWeaponPower>(choiceContext, player.Creature, 1m, player.Creature, null, silent: true);
                await CardPileCmd.Draw(choiceContext, 1m, player);
                break;
        }
    }

    private static async Task RemoveExistingWeaponsAsync(Player player)
    {
        var creature = player.Creature;
        if (creature.HasPower<EcoWeaponPower>()) await PowerCmd.Remove<EcoWeaponPower>(creature);
        if (creature.HasPower<SheriffWeaponPower>()) await PowerCmd.Remove<SheriffWeaponPower>(creature);
        if (creature.HasPower<SpectreWeaponPower>()) await PowerCmd.Remove<SpectreWeaponPower>(creature);
        if (creature.HasPower<VandalWeaponPower>()) await PowerCmd.Remove<VandalWeaponPower>(creature);
        if (creature.HasPower<PhantomWeaponPower>()) await PowerCmd.Remove<PhantomWeaponPower>(creature);
        if (creature.HasPower<OperatorWeaponPower>()) await PowerCmd.Remove<OperatorWeaponPower>(creature);
    }

    private static async Task GrantWeaponKitAsync(Player player, WeaponTier tier, bool grantShield, bool isPurchase, PlayerChoiceContext choiceContext)
    {
        var creature = player.Creature;
        switch (tier)
        {
            case WeaponTier.Sheriff:
                await PowerCmd.Apply<SheriffWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                if (grantShield) await GrantLightShieldAsync(creature, choiceContext);
                break;
            case WeaponTier.Spectre:
                await PowerCmd.Apply<SpectreWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                if (grantShield) await GrantLightShieldAsync(creature, choiceContext);
                break;
            case WeaponTier.Vandal:
                await PowerCmd.Apply<VandalWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                if (grantShield) await GrantHeavyShieldAsync(creature, choiceContext);
                break;
            case WeaponTier.Phantom:
                await PowerCmd.Apply<PhantomWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                if (grantShield) await GrantHeavyShieldAsync(creature, choiceContext);
                break;
            case WeaponTier.Operator:
                await PowerCmd.Apply<OperatorWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                if (grantShield) await GrantLightShieldAsync(creature, choiceContext);
                await ValoCombatDirector.AddOrQueueOperatorShotAsync(player, choiceContext);
                break;
            default:
                await PowerCmd.Apply<EcoWeaponPower>(choiceContext, creature, 1m, creature, null, silent: true);
                await CardPileCmd.Draw(choiceContext, 1m, player);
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

    private static async Task GrantLightShieldAsync(MegaCrit.Sts2.Core.Entities.Creatures.Creature creature, PlayerChoiceContext choiceContext)
    {
        await PowerCmd.Apply<PlatingPower>(choiceContext, creature, 4m, creature, null, silent: true);
        await CreatureCmd.GainBlock(creature, 4m, ValueProp.Unpowered, null, fast: true);
    }

    private static async Task GrantHeavyShieldAsync(MegaCrit.Sts2.Core.Entities.Creatures.Creature creature, PlayerChoiceContext choiceContext)
    {
        await PowerCmd.Apply<PlatingPower>(choiceContext, creature, 7m, creature, null, silent: true);
        await CreatureCmd.GainBlock(creature, 8m, ValueProp.Unpowered, null, fast: true);
    }
}
