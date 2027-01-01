using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace StSValoMod.StSValoModCode.Events;

public sealed class ValoNightMarket() : AgentEvent("night_market")
{
    internal sealed record Offer(AbstractModel Item, int Price, int Discount)
    {
        internal bool Sold;
        internal int BasePrice => Price * 100 / (100 - Discount);
    }

    private Offer[] _offers = [];
    internal bool Inspecting { get; private set; }
    internal IReadOnlyList<Offer> Offers => _offers;
    internal bool CanAfford(Offer offer) => Agent.Gold >= offer.Price;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var pool = Agent.Character.CardPool.GetUnlockedCards(Agent.UnlockState, Agent.RunState.CardMultiplayerConstraint).ToList();
        var stock = new List<Offer>();
        void AddCard(CardRarity rarity, int price, int min, int max)
        {
            var card = Rng.NextItem(pool.Where(c => c.Rarity == rarity))!;
            pool.Remove(card);
            int discount = Rng.NextInt(min, max + 1) * 10;
            stock.Add(new Offer(card, price * (100 - discount) / 100, discount));
        }
        AddCard(CardRarity.Common, 50, 2, 4);
        AddCard(CardRarity.Common, 50, 2, 4);
        AddCard(CardRarity.Uncommon, 80, 2, 5);
        AddCard(CardRarity.Uncommon, 80, 2, 5);
        AddCard(CardRarity.Rare, 150, 1, 3);
        var bag = RelicGrabBag.FromSerializable(Agent.RelicGrabBag.ToSerializable());
        if (bag.PullFromFront(RelicRarity.Common, Agent.RunState) is { } relic)
        {
            int discount = Rng.NextInt(1, 5) * 10;
            stock.Add(new Offer(relic, 150 * (100 - discount) / 100, discount));
        }
        else AddCard(CardRarity.Rare, 150, 1, 3);
        _offers = stock.ToArray();
        for (int i = _offers.Length - 1; i > 0; i--)
        {
            int j = Rng.NextInt(i + 1);
            (_offers[i], _offers[j]) = (_offers[j], _offers[i]);
        }
        return Options();
    }

    private EventOption[] Options() =>
        Inspecting
            ? [Slot(0), Slot(1), Slot(2), Slot(3), Slot(4), Slot(5), Leave()]
            : [Choice("OPEN", Open), Leave()];

    private Task Open()
    {
        Inspecting = true;
        return Refresh();
    }

    private Task Refresh()
    {
        SetEventState(Inspecting ? PageDescription("OPEN") : InitialDescription, Options());
        return Task.CompletedTask;
    }

    private EventOption Slot(int index)
    {
        var offer = _offers[index];
        if (offer.Sold) return Choice("SOLD", null);
        var buy = Choice("BUY", Agent.Gold >= offer.Price ? () => Buy(offer) : null);
        if (offer.Item is CardModel card)
        {
            buy.Title.Add("Item", card.Title);
            buy.HoverTips = HoverTipFactory.FromCardWithCardHoverTips(card);
        }
        else
        {
            var relic = (RelicModel)offer.Item;
            buy.Title.Add("Item", relic.Title);
            buy.HoverTips = [relic.HoverTip];
        }
        buy.Description.Add("Price", offer.Price);
        buy.Description.Add("Discount", offer.Discount);
        return buy;
    }

    private async Task Buy(Offer offer)
    {
        if (offer.Sold || Agent.Gold < offer.Price) throw new InvalidOperationException("Invalid market purchase.");
        offer.Sold = true;
        await PlayerCmd.LoseGold(offer.Price, Agent, GoldLossType.Spent);
        if (offer.Item is CardModel card)
            CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(Agent.RunState.CreateCard(card, Agent), PileType.Deck));
        else
            await RelicCmd.Obtain(((RelicModel)offer.Item).ToMutable(), Agent);
        if (_offers.Count(item => item.Sold) == 2)
        {
            Inspecting = false;
            await Finish("DONE");
        }
        else await Refresh();
    }
}
