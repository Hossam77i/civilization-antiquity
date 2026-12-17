using Game.Time;

namespace Game.Economy.Commerce
{
    public enum TransportResponsibility : byte
    {
        SellerDelivers = 0,
        BuyerCollects = 1,
        ThirdPartyCarrier = 2
    }

    /// <summary>
    /// Discrete trade proposal exchanged between kingdoms, merchant houses, or temple estates.
    /// Can be directly accepted, rejected, or amended into a counter-offer.
    /// </summary>
    public sealed class TradeOffer
    {
        public uint OfferId { get; init; }
        public uint ProponentEntityId { get; init; }
        public uint CounterpartyEntityId { get; init; }
        public CommodityType Commodity { get; init; }
        public uint QuantityUnits { get; init; }
        public float UnitPrice { get; init; }
        public PaymentMethod PaymentTerms { get; init; }
        public TransportResponsibility TransportResponsibility { get; init; }
        public uint OriginMarketId { get; init; }
        public uint DestinationMarketId { get; init; }
        public HistoricalDate ProposedDate { get; init; }
        public HistoricalDate DeadlineDate { get; init; }
        public float PenaltyDeposit { get; init; }
        public byte NegotiationRound { get; init; } // Max rounds before deadlock

        public TradeOffer CreateCounterOffer(
            uint newOfferId,
            uint newQuantity,
            float newUnitPrice,
            HistoricalDate newDeadline,
            TransportResponsibility newTransport)
        {
            return new TradeOffer
            {
                OfferId = newOfferId,
                ProponentEntityId = this.CounterpartyEntityId, // Flip roles
                CounterpartyEntityId = this.ProponentEntityId,
                Commodity = this.Commodity,
                QuantityUnits = newQuantity,
                UnitPrice = newUnitPrice,
                PaymentTerms = this.PaymentTerms,
                TransportResponsibility = newTransport,
                OriginMarketId = this.OriginMarketId,
                DestinationMarketId = this.DestinationMarketId,
                ProposedDate = this.ProposedDate,
                DeadlineDate = newDeadline,
                PenaltyDeposit = this.PenaltyDeposit,
                NegotiationRound = (byte)(this.NegotiationRound + 1)
            };
        }
    }
}
