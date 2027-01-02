using StSValoMod.StSValoModCode.Characters.Fade;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Clove;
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
        var creature = player.Creature;
        var options = new List<CardModel>();
        var choices = new Dictionary<CardModel, (WeaponTier Tier, PowerModel Power)>();
        void Offer<TCard, TPower>(WeaponTier tier)
            where TCard : ValoBuyOptionCard where TPower : ValoWeaponPowerBase
        {
            var card = combatState.CreateCard<TCard>(player);
            card.Unavailable = !creds.CanSelectWeapon(tier, hasOperatorUnlock);
            options.Add(card);
            choices.Add(card, (tier, ModelDb.Power<TPower>()));
        }

        if (player.Character is FadeCharacter)
        {
            Offer<FadeBuyEco, FadeEcoPower>(WeaponTier.Eco);
            Offer<FadeBuyFrenzy, FadeFrenzyPower>(WeaponTier.Frenzy);
            Offer<FadeBuyBulldog, FadeBulldogPower>(WeaponTier.Bulldog);
            Offer<FadeBuyOdin, FadeOdinPower>(WeaponTier.Odin);
        }
        else if (player.Character is CloveCharacter)
        {
            Offer<CloveBuyEco, CloveEcoPower>(WeaponTier.Eco);
            Offer<CloveBuyShorty, CloveShortyPower>(WeaponTier.Shorty);
            Offer<CloveBuySpectre, CloveSpectrePower>(WeaponTier.Spectre);
            Offer<CloveBuyJudge, CloveJudgePower>(WeaponTier.Judge);
        }
        else if (player.Character is ChamberCharacter)
        {
            Offer<ChamberBuyEco, ChamberEcoPower>(WeaponTier.Eco);
            Offer<ChamberBuyGhost, ChamberGhostPower>(WeaponTier.Ghost);
            Offer<ChamberBuyPhantom, ChamberPhantomPower>(WeaponTier.Phantom);
            Offer<ChamberBuyOperator, ChamberOperatorPower>(WeaponTier.Operator);
        }
        else
        {
            Offer<BuyEcoCard, EcoWeaponPower>(WeaponTier.Eco);
            Offer<BuySheriffCard, SheriffWeaponPower>(WeaponTier.Sheriff);
            Offer<BuyVandalCard, VandalWeaponPower>(WeaponTier.Vandal);
            Offer<BuyOperatorCard, OperatorWeaponPower>(WeaponTier.Operator);
        }

        var prompt = new LocString("cards", hasOperatorUnlock ? "STSVALOMOD-BUY_MENU.prompt" :
            player.Character is FadeCharacter ? "STSVALOMOD-BUY_MENU.odin" :
            player.Character is CloveCharacter ? "STSVALOMOD-BUY_MENU.judge" :
            "STSVALOMOD-BUY_MENU.operator");
        prompt.Add("Creds", creds.Creds);
        var prefs = new CardSelectorPrefs(prompt, 1);

        var selectedList = (await CardSelectCmd.FromSimpleGrid(choiceContext, options, player, prefs)).ToList();
        var picked = selectedList.FirstOrDefault() ?? options.First();

        var (tier, power) = choices[picked];
        if (!creds.CanSelectWeapon(tier, hasOperatorUnlock) || !creds.TrySpend(tier)) throw new InvalidOperationException("Unaffordable weapon selection.");
        ValoPlayerData.GetPending(player).Operator = false;
        foreach (var equipped in creature.Powers.OfType<ValoWeaponPowerBase>().ToArray())
            await PowerCmd.Remove(equipped);
        await PowerCmd.Apply(choiceContext, power.ToMutable(), creature, 1, creature, null, silent: true);

        if (picked is ChamberBuyEco) creds.AddCreds(250);
        if (picked is ChamberBuyGhost) await Armory.Deal(player, ModelDb.Card<HeadhunterRound>(), choiceContext);
        if (picked is CloveBuyShorty) await CloveCombat.GainOverhealAsync(player, CloveRules.ShortyStartingOverheal, choiceContext);

        if (creds.IsPaidWeaponEquipped && !creds.BuyBonusTriggeredThisCombat &&
            player.GetRelic<RadiantGunBuddy>() is { } buddy)
        {
            creds.BuyBonusTriggeredThisCombat = true;
            buddy.Flash();
            await CardPileCmd.Draw(choiceContext, 2m, player);
            await ValoCombatDirector.AddUltDirectAsync(player, 2, choiceContext);
        }
        ValoPlayerData.PersistCreds(player);
        await ValoCombatDirector.SyncHudPowersAsync(player, choiceContext);
    }
}
