using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Time;

namespace Game.Simulation.Trade
{
    /// <summary>
    /// Represents physical storage facilities (granaries, warehouses, transit sheds).
    /// Enforces physical capacity constraints and commodity-specific spoilage rates.
    /// </summary>
    public sealed class StorageFacility
    {
        public uint FacilityId { get; set; }
        public uint SettlementId { get; set; }
        public uint KingdomId { get; set; }
        public string Name { get; set; }
        public StorageFacilityType Type { get; set; }
        public float CapacityTons { get; set; }
        public float SpoilageProtectionFactor { get; set; } // 0.0 (open air, no protection) to 1.0 (sealed silo)
        public float MaintenanceCostDeben { get; set; }
        public bool IsOperational { get; set; }
        public float IncomingReservedTons { get; set; }
        public float OutgoingReservedTons { get; set; }
        public float OverflowLostTons { get; set; }

        public float AvailableCapacityTons => Math.Max(0f, CapacityTons - TotalStoredTons - IncomingReservedTons);

        private readonly Dictionary<CommodityType, float> _storedStock = new(16);
        private readonly List<CommodityType> _cachedCommodityKeys = new(16);
        public IReadOnlyDictionary<CommodityType, float> StoredStock => _storedStock;

        public float TotalStoredTons
        {
            get
            {
                float sum = 0f;
                foreach (var kvp in _storedStock)
                {
                    sum += kvp.Value;
                }
                return sum;
            }
        }

        public StorageFacility() { }

        public StorageFacility(
            uint facilityId,
            uint settlementId,
            uint kingdomId,
            string name,
            StorageFacilityType type,
            float capacityTons,
            float spoilageProtection = 0.50f,
            float maintenanceDeben = 10f)
        {
            FacilityId = facilityId;
            SettlementId = settlementId;
            KingdomId = kingdomId;
            Name = name ?? "Storehouse";
            Type = type;
            CapacityTons = Math.Max(10f, capacityTons);
            SpoilageProtectionFactor = Math.Clamp(spoilageProtection, 0.0f, 0.95f);
            MaintenanceCostDeben = maintenanceDeben;
            IsOperational = true;
        }

        public float GetStock(CommodityType commodity)
        {
            return _storedStock.TryGetValue(commodity, out var amt) ? amt : 0f;
        }

        public bool ReserveIncoming(float tons)
        {
            if (tons <= 0f || !IsOperational) return false;
            if (AvailableCapacityTons < tons) return false;
            IncomingReservedTons += tons;
            return true;
        }

        public void ReleaseIncomingReservation(float tons)
        {
            if (tons <= 0f) return;
            IncomingReservedTons = Math.Max(0f, IncomingReservedTons - tons);
        }

        public float AddStock(CommodityType commodity, float amount)
        {
            if (amount <= 0f || !IsOperational) return 0f;

            float availableCapacity = CapacityTons - TotalStoredTons;
            if (availableCapacity <= 0f)
            {
                OverflowLostTons += amount;
                return 0f;
            }

            float accepted = Math.Min(amount, availableCapacity);
            if (accepted < amount) OverflowLostTons += (amount - accepted);
            if (_storedStock.TryGetValue(commodity, out var current))
            {
                _storedStock[commodity] = current + accepted;
            }
            else
            {
                _storedStock[commodity] = accepted;
            }

            return accepted;
        }

        public bool TryWithdrawStock(CommodityType commodity, float requested, out float withdrawn)
        {
            withdrawn = 0f;
            if (requested <= 0f || !IsOperational) return false;

            if (_storedStock.TryGetValue(commodity, out var current) && current > 0f)
            {
                withdrawn = Math.Min(requested, current);
                float remaining = current - withdrawn;
                if (remaining <= 0.001f)
                {
                    _storedStock.Remove(commodity);
                }
                else
                {
                    _storedStock[commodity] = remaining;
                }
                return true;
            }

            return false;
        }

        public static SpoilageCategory GetSpoilageCategory(CommodityType commodity)
        {
            return commodity switch
            {
                CommodityType.MeatPreserved or CommodityType.Dates or CommodityType.Wine or CommodityType.OliveOil => SpoilageCategory.ModeratelyPerishable,
                CommodityType.GrainEmmerWheat or CommodityType.GrainBarley => SpoilageCategory.ModeratelyPerishable,
                CommodityType.FlaxFiber or CommodityType.PapyrusReeds or CommodityType.LinenTextiles or CommodityType.HidesLeather or CommodityType.WoolRaw or CommodityType.CedarTimber => SpoilageCategory.DurableOrganic,
                CommodityType.CopperOre or CommodityType.CopperIngot or CommodityType.BronzeIngot or CommodityType.TinOre or CommodityType.TinIngot or CommodityType.SilverDeben or CommodityType.GoldUnits or CommodityType.LimestoneFlux or CommodityType.Pottery or CommodityType.BronzeTools or CommodityType.BronzeWeapons => SpoilageCategory.IndestructibleMineral,
                _ => SpoilageCategory.ModeratelyPerishable
            };
        }

        public float ApplyWeeklySpoilage()
        {
            if (!IsOperational || _storedStock.Count == 0) return 0f;

            float totalSpoiledTons = 0f;
            _cachedCommodityKeys.Clear();
            foreach (var k in _storedStock.Keys)
            {
                _cachedCommodityKeys.Add(k);
            }

            for (int i = 0; i < _cachedCommodityKeys.Count; i++)
            {
                var commodity = _cachedCommodityKeys[i];
                float stock = _storedStock[commodity];
                var cat = GetSpoilageCategory(commodity);

                float baseWeeklyRate = cat switch
                {
                    SpoilageCategory.HighlyPerishable => 0.035f,
                    SpoilageCategory.ModeratelyPerishable => 0.003f,
                    SpoilageCategory.DurableOrganic => 0.0005f,
                    SpoilageCategory.IndestructibleMineral => 0.0f,
                    _ => 0.002f
                };

                float effectiveRate = baseWeeklyRate * (1.0f - SpoilageProtectionFactor);
                if (effectiveRate > 0f && stock > 0f)
                {
                    float loss = stock * effectiveRate;
                    totalSpoiledTons += loss;
                    float remaining = stock - loss;
                    if (remaining <= 0.001f)
                    {
                        _storedStock.Remove(commodity);
                    }
                    else
                    {
                        _storedStock[commodity] = remaining;
                    }
                }
            }

            return totalSpoiledTons;
        }
    }
}
