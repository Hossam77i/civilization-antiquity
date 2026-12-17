using System;

namespace Game.Simulation.Trade
{
    /// <summary>
    /// Represents physical maritime and riverine port facilities.
    /// Manages berth capacity, loading/unloading rates, naval security, and blockades.
    /// </summary>
    public sealed class PortFacility
    {
        public uint PortId { get; set; }
        public uint SettlementId { get; set; }
        public uint KingdomId { get; set; }
        public string Name { get; set; }
        public PortQualityTier Tier { get; set; }
        public int BerthCapacity { get; set; }
        public float LoadingThroughputTonsPerDay { get; set; }
        public float WarehouseCapacityTons { get; set; }
        public int ShipRepairCapacity { get; set; }
        public bool HasShipyard { get; set; }
        public bool IsBlockaded { get; set; }
        public uint BlockadingKingdomId { get; set; }
        public int CurrentOccupancy { get; set; }
        public float TotalTonnageHandled { get; set; }
        public float NavalSecurityScore { get; set; } // 0.0f (pirate-infested) to 1.0f (heavily patrolled)

        public PortFacility() { }

        public PortFacility(
            uint portId,
            uint settlementId,
            uint kingdomId,
            string name,
            PortQualityTier tier,
            int berthCapacity,
            float dailyThroughputTons,
            float warehouseCapacityTons = 500f,
            bool hasShipyard = false,
            float navalSecurity = 0.50f)
        {
            PortId = portId;
            SettlementId = settlementId;
            KingdomId = kingdomId;
            Name = name ?? "Harbor Wharf";
            Tier = tier;
            BerthCapacity = Math.Max(2, berthCapacity);
            LoadingThroughputTonsPerDay = Math.Max(10f, dailyThroughputTons);
            WarehouseCapacityTons = Math.Max(50f, warehouseCapacityTons);
            ShipRepairCapacity = Math.Max(1, berthCapacity / 2);
            HasShipyard = hasShipyard;
            IsBlockaded = false;
            BlockadingKingdomId = 0;
            CurrentOccupancy = 0;
            TotalTonnageHandled = 0f;
            NavalSecurityScore = Math.Clamp(navalSecurity, 0.0f, 1.0f);
        }

        public void SetBlockade(bool blockaded, uint blockaderId = 0)
        {
            IsBlockaded = blockaded;
            BlockadingKingdomId = blockaded ? blockaderId : 0;
        }

        public void ProcessTonnage(float tons)
        {
            if (tons > 0f)
            {
                TotalTonnageHandled += tons;
            }
        }

        public void DevelopPort(float investmentDeben)
        {
            if (investmentDeben <= 0f) return;

            // Expand throughput and capacity
            LoadingThroughputTonsPerDay += investmentDeben * 0.05f;
            WarehouseCapacityTons += investmentDeben * 0.50f;

            // Upgrade Tier if thresholds met
            if (Tier == PortQualityTier.NaturalShelteredBay && TotalTonnageHandled > 2000f)
            {
                Tier = PortQualityTier.RiverEstuaryWharf;
                BerthCapacity += 2;
            }
            else if (Tier == PortQualityTier.RiverEstuaryWharf && TotalTonnageHandled > 8000f)
            {
                Tier = PortQualityTier.EngineeredBreakwaterHarbor;
                BerthCapacity += 4;
                HasShipyard = true;
            }
            else if (Tier == PortQualityTier.EngineeredBreakwaterHarbor && TotalTonnageHandled > 25000f)
            {
                Tier = PortQualityTier.DeepWaterPortComplex;
                BerthCapacity += 6;
            }
        }
    }
}
