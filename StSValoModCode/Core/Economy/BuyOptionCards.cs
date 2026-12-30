namespace StSValoMod.StSValoModCode.Core.Economy;

public sealed class BuyEcoCard() : ValoBuyOptionCard(0) { }
public sealed class BuySheriffCard() : ValoBuyOptionCard(0) { }
public sealed class BuyVandalCard() : ValoBuyOptionCard(0) { }
public sealed class BuyOperatorCard() : ValoBuyOptionCard(0) { }

public abstract class ChamberBuyOption() : ValoBuyOptionCard(0);
public sealed class ChamberBuyEco() : ChamberBuyOption;
public sealed class ChamberBuyGhost() : ChamberBuyOption;
public sealed class ChamberBuyPhantom() : ChamberBuyOption;
public sealed class ChamberBuyOperator() : ChamberBuyOption;
