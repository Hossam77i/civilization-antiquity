using System.Runtime.InteropServices;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Economy.Projects;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class EconomicContractsTests
    {
        [Test]
        public void CropVisualState_BytePackingAndLayout_IsExactlyTenBytes()
        {
            int structSize = Marshal.SizeOf<CropVisualState>();
            Assert.That(structSize, Is.EqualTo(10), "CropVisualState must be packed to exactly 10 bytes for minimal GPU memory transfer.");
        }

        [Test]
        public void CropVisualState_NormalizedProperties_MapAccuratelyToBytes()
        {
            var visual = new CropVisualState(
                cropId: 101,
                stage: CropGrowthStage.Flowering,
                growthProgress: 0.65f,
                plantHeight: 0.80f,
                canopyDensity: 0.75f,
                health: 0.90f,
                moistureStress: 0.15f,
                diseaseSeverity: 0.05f,
                harvestReadiness: 0.0f);

            Assert.That(visual.CropId, Is.EqualTo(101));
            Assert.That(visual.GrowthStage, Is.EqualTo((byte)CropGrowthStage.Flowering));
            Assert.That(visual.GrowthProgress, Is.EqualTo(0.65f).Within(0.01f));
            Assert.That(visual.PlantHeight, Is.EqualTo(0.80f).Within(0.01f));
            Assert.That(visual.CanopyDensity, Is.EqualTo(0.75f).Within(0.01f));
            Assert.That(visual.Health, Is.EqualTo(0.90f).Within(0.01f));
            Assert.That(visual.MoistureStress, Is.EqualTo(0.15f).Within(0.01f));
            Assert.That(visual.DiseaseSeverity, Is.EqualTo(0.05f).Within(0.01f));
            Assert.That(visual.HarvestReadiness, Is.EqualTo(0.0f).Within(0.01f));
        }

        [Test]
        public void FieldParcelState_CreationAndDefaults_InitializeCorrectly()
        {
            var parcel = FieldParcelState.CreateDefault(
                parcelId: 1001,
                territoryId: 1,
                settlementId: 10,
                soil: SoilType.AlluvialSilt);

            Assert.That(parcel.ParcelId, Is.EqualTo(1001u));
            Assert.That(parcel.SoilType, Is.EqualTo(SoilType.AlluvialSilt));
            Assert.That(parcel.GrowthStage, Is.EqualTo(CropGrowthStage.Fallow));
            Assert.That(parcel.NormalizedFertility, Is.GreaterThan(0.7f));
            Assert.That(parcel.NormalizedMoisture, Is.GreaterThan(0.5f));
            Assert.That(parcel.NormalizedSalinity, Is.LessThan(0.1f));
        }

        [Test]
        public void MarketPriceCalculator_ScarcityDrivesPriceHigher()
        {
            float baselinePrice = 10f;
            float standingInventory = 500f; // 5% liquid = 25 units
            float lowDemand = 20f;
            float highDemand = 250f;
            float supply = 10f;
            float elasticity = 1.8f;

            float cheapPrice = MarketPriceCalculator.CalculateSpotPrice(
                baselinePrice,
                dailyDemand: lowDemand,
                dailySupply: supply,
                standingInventory: standingInventory,
                elasticityExponent: elasticity,
                transactionTaxRate: 0.05f,
                securityRisk: 0.02f);

            float expensivePrice = MarketPriceCalculator.CalculateSpotPrice(
                baselinePrice,
                dailyDemand: highDemand,
                dailySupply: supply,
                standingInventory: standingInventory,
                elasticityExponent: elasticity,
                transactionTaxRate: 0.05f,
                securityRisk: 0.02f);

            Assert.That(expensivePrice, Is.GreaterThan(cheapPrice), "Severe scarcity must endogenously increase spot price.");
            Assert.That(expensivePrice, Is.GreaterThan(baselinePrice), "High demand with low supply must trade above baseline.");
        }

        [Test]
        public void MarketPriceCalculator_Clamping_PreventsNegativeOrInfinitePrices()
        {
            float priceInfiniteDemand = MarketPriceCalculator.CalculateSpotPrice(
                baselinePrice: 10f,
                dailyDemand: 1_000_000f,
                dailySupply: 0f,
                standingInventory: 0f,
                elasticityExponent: 2.0f,
                transactionTaxRate: 0f,
                securityRisk: 0f);

            float priceZeroDemand = MarketPriceCalculator.CalculateSpotPrice(
                baselinePrice: 10f,
                dailyDemand: 0f,
                dailySupply: 10_000f,
                standingInventory: 100_000f,
                elasticityExponent: 2.0f,
                transactionTaxRate: 0f,
                securityRisk: 0f);

            Assert.That(priceInfiniteDemand, Is.LessThanOrEqualTo(200f), "Spot price multiplier must be capped at 20x baseline.");
            Assert.That(priceZeroDemand, Is.GreaterThanOrEqualTo(1.0f), "Spot price multiplier must be floored at 0.1x baseline.");
        }

        [Test]
        public void LandedCostCalculator_CalculatesTotalCostAndArbitrageMargin()
        {
            // Purchase in Thebes @ 10 silver, moving 300km to Memphis by Nile barge (cost 0.02 / ton-km)
            // Weight = 100 kg per unit (0.10 tons)
            // Tariff = 5% (0.05)
            // Storage = 0.50 silver
            // Risk = 2% (0.02)
            var breakdown = LandedCostCalculator.Evaluate(
                purchasePricePerUnit: 10.0f,
                distanceKm: 300f,
                costPerTonKm: 0.02f,
                unitWeightKg: 100f,
                cumulativeTariffRate: 0.05f,
                handlingAndStoragePerUnit: 0.50f,
                routeLossRiskFactor: 0.02f);

            // Transport = 300 * 0.02 * 0.10 = 0.60
            // Tariff = 10 * 0.05 = 0.50
            // Storage = 0.50
            // Risk = 10 * 0.02 = 0.20
            // Total Landed = 10 + 0.60 + 0.50 + 0.50 + 0.20 = 11.80
            Assert.That(breakdown.PurchasePrice, Is.EqualTo(10.0f).Within(0.01f));
            Assert.That(breakdown.TransportCost, Is.EqualTo(0.60f).Within(0.01f));
            Assert.That(breakdown.TariffCost, Is.EqualTo(0.50f).Within(0.01f));
            Assert.That(breakdown.StorageHandlingCost, Is.EqualTo(0.50f).Within(0.01f));
            Assert.That(breakdown.RiskExpectedLoss, Is.EqualTo(0.20f).Within(0.01f));
            Assert.That(breakdown.TotalLandedCost, Is.EqualTo(11.80f).Within(0.01f));

            // If destination spot price in Memphis is 15.0 silver:
            float marginProfitable = LandedCostCalculator.CalculateArbitrageMargin(breakdown, 15.0f);
            Assert.That(marginProfitable, Is.EqualTo(3.20f).Within(0.01f), "Net profit margin must be positive (3.20 silver per unit).");

            // If destination spot price is 11.0 silver:
            float marginLoss = LandedCostCalculator.CalculateArbitrageMargin(breakdown, 11.0f);
            Assert.That(marginLoss, Is.EqualTo(-0.80f).Within(0.01f), "Margin must be negative when landed cost exceeds spot price.");
        }

        [Test]
        public void TradeOffer_CounterOffer_InvertsRolesAndIncrementsRounds()
        {
            var initialOffer = new TradeOffer
            {
                OfferId = 501,
                ProponentEntityId = 1,     // Kingdom A
                CounterpartyEntityId = 2,  // Kingdom B
                Commodity = CommodityType.GrainEmmerWheat,
                QuantityUnits = 1000,
                UnitPrice = 12.0f,
                PaymentTerms = PaymentMethod.SilverWeightDeben,
                TransportResponsibility = TransportResponsibility.SellerDelivers,
                OriginMarketId = 10,
                DestinationMarketId = 20,
                ProposedDate = new HistoricalDate(-1250, 2, 10),
                DeadlineDate = new HistoricalDate(-1250, 3, 10),
                PenaltyDeposit = 100f,
                NegotiationRound = 1
            };

            var counter = initialOffer.CreateCounterOffer(
                newOfferId: 502,
                newQuantity: 800,
                newUnitPrice: 14.5f,
                newDeadline: new HistoricalDate(-1250, 3, 20),
                newTransport: TransportResponsibility.BuyerCollects);

            Assert.That(counter.OfferId, Is.EqualTo(502u));
            Assert.That(counter.ProponentEntityId, Is.EqualTo(2u), "Kingdom B should now be proponent of the counter-offer.");
            Assert.That(counter.CounterpartyEntityId, Is.EqualTo(1u), "Kingdom A should now be counterparty.");
            Assert.That(counter.QuantityUnits, Is.EqualTo(800u));
            Assert.That(counter.UnitPrice, Is.EqualTo(14.5f));
            Assert.That(counter.TransportResponsibility, Is.EqualTo(TransportResponsibility.BuyerCollects));
            Assert.That(counter.NegotiationRound, Is.EqualTo(2), "Negotiation round must increment.");
        }

        [Test]
        public void ActiveTransitShipment_ApplyCasualtyLoss_ReducesRemainingCargo()
        {
            var shipment = new ActiveTransitShipment(
                shipmentId: 9001,
                contractId: 88,
                mode: TransportMode.PackDonkey,
                originMarketId: 10,
                destMarketId: 20,
                commodity: CommodityType.FlaxFiber,
                quantity: 500,
                initialEdgeId: 4,
                dispatchedDate: new HistoricalDate(-1250, 5, 1),
                escortSoldiers: 10,
                dailyGrainFeedKg: 25f);

            Assert.That(shipment.RemainingCargoQuantity, Is.EqualTo(500u));
            Assert.That(shipment.IsLostOrPlundered, Is.False);

            // Apply 20% loss from raider ambush
            shipment.ApplyCasualtyLoss(0.20f);
            Assert.That(shipment.RemainingCargoQuantity, Is.EqualTo(400u));
            Assert.That(shipment.IsLostOrPlundered, Is.False);

            // Apply 100% loss
            shipment.ApplyCasualtyLoss(1.0f);
            Assert.That(shipment.RemainingCargoQuantity, Is.EqualTo(0u));
            Assert.That(shipment.IsLostOrPlundered, Is.True);
        }

        [Test]
        public void ProjectState_ConstructionProgress_CalculatesCorrectly()
        {
            var def = new ProjectDefinition(
                definitionId: 1,
                identifier: "project.fayum_canal",
                displayName: "The Great Fayum Canal",
                category: InfrastructureCategory.IrrigationCanal,
                totalCapital: 50_000f,
                totalLaborHours: 100_000f,
                totalEngineeringHours: 10_000f,
                maintenanceRate: 0.02f);

            var project = new ProjectState(
                projectId: 7001,
                definitionId: 1,
                territoryId: 3,
                settlementId: 15,
                instanceName: "Fayum Basin Inundation Canal");

            Assert.That(project.CalculateConstructionProgress(def), Is.EqualTo(0f));

            project.CompletedLaborHours = 50_000f;       // 50% labor * 0.70 = 0.35
            project.CompletedEngineeringHours = 5_000f; // 50% engineering * 0.30 = 0.15
            // Total progress = 0.35 + 0.15 = 0.50 (50%)
            Assert.That(project.CalculateConstructionProgress(def), Is.EqualTo(0.50f).Within(0.001f));

            project.CompletedLaborHours = 100_000f;
            project.CompletedEngineeringHours = 10_000f;
            Assert.That(project.CalculateConstructionProgress(def), Is.EqualTo(1.0f).Within(0.001f));
        }
    }
}
