using Game.Time;

namespace Game.Economy.Commerce
{
    /// <summary>
    /// Binding legal trade agreement resulting from an accepted TradeOffer.
    /// Tracks fulfillment, in-transit shipments, and breach liabilities.
    /// </summary>
    public sealed class TradeContract
    {
        public uint ContractId { get; init; }
        public uint BuyerEntityId { get; init; }
        public uint SellerEntityId { get; init; }
        public CommodityType Commodity { get; init; }
        public uint TotalQuantity { get; init; }
        public uint DeliveredQuantity { get; set; }
        public float UnitPrice { get; init; }
        public PaymentMethod PaymentTerms { get; init; }
        public uint OriginMarketId { get; init; }
        public uint DestinationMarketId { get; init; }
        public HistoricalDate RatifiedDate { get; init; }
        public HistoricalDate DeadlineDate { get; init; }
        public ContractState State { get; set; }
        public uint ActiveShipmentId { get; set; }
        public float PenaltyDeposit { get; init; }

        public bool IsComplete => DeliveredQuantity >= TotalQuantity;
        public float TotalValue => TotalQuantity * UnitPrice;

        public static TradeContract FromAcceptedOffer(TradeOffer offer, uint contractId, HistoricalDate currentDate)
        {
            return new TradeContract
            {
                ContractId = contractId,
                BuyerEntityId = offer.TransportResponsibility == TransportResponsibility.BuyerCollects 
                    ? offer.ProponentEntityId 
                    : offer.CounterpartyEntityId,
                SellerEntityId = offer.TransportResponsibility == TransportResponsibility.BuyerCollects 
                    ? offer.CounterpartyEntityId 
                    : offer.ProponentEntityId,
                Commodity = offer.Commodity,
                TotalQuantity = offer.QuantityUnits,
                DeliveredQuantity = 0,
                UnitPrice = offer.UnitPrice,
                PaymentTerms = offer.PaymentTerms,
                OriginMarketId = offer.OriginMarketId,
                DestinationMarketId = offer.DestinationMarketId,
                RatifiedDate = currentDate,
                DeadlineDate = offer.DeadlineDate,
                State = ContractState.Accepted,
                ActiveShipmentId = 0,
                PenaltyDeposit = offer.PenaltyDeposit
            };
        }
    }
}
