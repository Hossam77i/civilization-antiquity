using System;

namespace Game.Simulation.Military
{
    /// <summary>
    /// Logistical supply depot situated in or near a settlement or strategic fortress.
    /// Stores bulk provisions, potable water, weapons, and ammunition to support active field armies.
    /// </summary>
    public sealed class MilitarySupplyDepot
    {
        public uint DepotId { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; init; }

        public float RationsStock { get; set; }        // In bushel / grain units
        public float WaterStock { get; set; }          // Cistern reserves in cubic units
        public uint WeaponsStock { get; set; }
        public uint AmmunitionStock { get; set; }
        public float MaxCapacity { get; init; }

        public MilitarySupplyDepot(
            uint depotId,
            uint kingdomId,
            uint settlementId,
            string name,
            float rationsStock = 5000f,
            float waterStock = 2000f,
            uint weaponsStock = 500,
            uint ammunitionStock = 10000,
            float maxCapacity = 20000f)
        {
            DepotId = depotId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            RationsStock = Math.Max(0f, rationsStock);
            WaterStock = Math.Max(0f, waterStock);
            WeaponsStock = weaponsStock;
            AmmunitionStock = ammunitionStock;
            MaxCapacity = Math.Max(1000f, maxCapacity);
        }

        public void DepositRations(float amount)
        {
            if (amount <= 0f) return;
            RationsStock = Math.Min(MaxCapacity, (float)Math.Round(RationsStock + amount, 2));
        }

        public void DepositWater(float amount)
        {
            if (amount <= 0f) return;
            WaterStock = Math.Min(MaxCapacity, (float)Math.Round(WaterStock + amount, 2));
        }

        public void DepositWeapons(uint count)
        {
            WeaponsStock += count;
        }

        public void DepositAmmunition(uint count)
        {
            AmmunitionStock += count;
        }

        public bool TryRequisition(float requestedRations, float requestedWater, uint requestedAmmunition, out float rationsSupplied, out float waterSupplied, out uint ammoSupplied)
        {
            rationsSupplied = Math.Min(RationsStock, requestedRations);
            RationsStock -= rationsSupplied;

            waterSupplied = Math.Min(WaterStock, requestedWater);
            WaterStock -= waterSupplied;

            ammoSupplied = Math.Min(AmmunitionStock, requestedAmmunition);
            AmmunitionStock -= ammoSupplied;

            return rationsSupplied > 0f || waterSupplied > 0f;
        }
    }
}
