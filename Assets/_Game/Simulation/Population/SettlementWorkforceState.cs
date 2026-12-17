using System;

namespace Game.Simulation.Population
{
    public enum WorkforceFocusMode : byte
    {
        Balanced = 0,
        AgrarianHarvest = 1,
        IndustrialProduction = 2,
        MonumentCorvee = 3,
        CommerceAndTrade = 4,
        MilitaryDefense = 5
    }

    public enum WorkforceRole : byte
    {
        Farmers = 0,
        Laborers = 1,
        Artisans = 2,
        Merchants = 3,
        Soldiers = 4,
        Officials = 5,
        Specialists = 6,
        Priests = 7,
        Scribes = 8,
        Unassigned = 9
    }

    /// <summary>
    /// Authoritative, non-overlapping allocation of a settlement's active population across roles,
    /// plus differentiated occupational population needs & human capital indicators.
    /// Guarantees strict conservation: sum(all roles) + Unassigned == TotalPopulation.
    /// </summary>
    public sealed class SettlementWorkforceState
    {
        public WorkforceFocusMode FocusMode { get; set; } = WorkforceFocusMode.Balanced;

        public uint TotalWorkforce { get; private set; }
        public uint Farmers { get; private set; }
        public uint Laborers { get; private set; }
        public uint Artisans { get; private set; }
        public uint Merchants { get; private set; }
        public uint Soldiers { get; private set; }
        public uint Officials { get; private set; }
        public uint Specialists { get; private set; }
        public uint Priests { get; internal set; }
        public uint Scribes { get; internal set; }
        public uint Unassigned { get; private set; }

        public uint HousingCapacity { get; set; } = 6000;
        public float EmploymentRate01 => TotalWorkforce > 0 ? Math.Clamp((float)(TotalWorkforce - Unassigned) / TotalWorkforce, 0f, 1f) : 0f;
        public float FoodSecurityRatio { get; set; } = 1.0f;

        // Occupational & Societal Needs Satisfaction (v1.3.0)
        public float FoodNeed01 { get; set; } = 1.0f;
        public float HousingNeed01 { get; set; } = 0.90f;
        public float ClothingNeed01 { get; set; } = 0.85f;
        public float HouseholdGoodsNeed01 { get; set; } = 0.85f;
        public float ToolsNeed01 { get; set; } = 0.85f;
        public float CulturalNeed01 { get; set; } = 0.80f;
        public float SecurityNeed01 { get; set; } = 0.85f;
        public float OverallNeedSatisfaction01 { get; set; } = 0.88f;
        public float EducationLiteracyRate01 { get; set; } = 0.12f;
        public string PrimaryUnmetNeedToken { get; set; } = "Balanced";

        public uint TotalAllocated => Farmers + Laborers + Artisans + Merchants + Soldiers + Officials + Priests + Scribes + Specialists;

        private static readonly WorkforceRole[][] FocusOrders =
        {
            // Balanced
            new[] { WorkforceRole.Soldiers, WorkforceRole.Priests, WorkforceRole.Scribes, WorkforceRole.Specialists, WorkforceRole.Officials, WorkforceRole.Farmers, WorkforceRole.Artisans, WorkforceRole.Merchants, WorkforceRole.Laborers },
            // AgrarianHarvest
            new[] { WorkforceRole.Farmers, WorkforceRole.Soldiers, WorkforceRole.Artisans, WorkforceRole.Priests, WorkforceRole.Scribes, WorkforceRole.Specialists, WorkforceRole.Officials, WorkforceRole.Merchants, WorkforceRole.Laborers },
            // IndustrialProduction
            new[] { WorkforceRole.Artisans, WorkforceRole.Scribes, WorkforceRole.Specialists, WorkforceRole.Farmers, WorkforceRole.Merchants, WorkforceRole.Soldiers, WorkforceRole.Priests, WorkforceRole.Laborers, WorkforceRole.Officials },
            // MonumentCorvee
            new[] { WorkforceRole.Laborers, WorkforceRole.Scribes, WorkforceRole.Specialists, WorkforceRole.Farmers, WorkforceRole.Artisans, WorkforceRole.Priests, WorkforceRole.Soldiers, WorkforceRole.Officials, WorkforceRole.Merchants },
            // CommerceAndTrade
            new[] { WorkforceRole.Merchants, WorkforceRole.Artisans, WorkforceRole.Scribes, WorkforceRole.Farmers, WorkforceRole.Officials, WorkforceRole.Priests, WorkforceRole.Specialists, WorkforceRole.Soldiers, WorkforceRole.Laborers },
            // MilitaryDefense
            new[] { WorkforceRole.Soldiers, WorkforceRole.Artisans, WorkforceRole.Farmers, WorkforceRole.Officials, WorkforceRole.Laborers, WorkforceRole.Priests, WorkforceRole.Scribes, WorkforceRole.Specialists, WorkforceRole.Merchants }
        };

        public void AllocateByFocus(
            uint totalPopulation,
            uint reqFarmers,
            uint reqLaborers,
            uint reqArtisans,
            uint reqMerchants,
            uint reqSoldiers,
            uint reqOfficials,
            uint reqSpecialists,
            uint reqPriests = 0,
            uint reqScribes = 0)
        {
            TotalWorkforce = totalPopulation;
            uint remaining = totalPopulation;

            uint farmers = 0, laborers = 0, artisans = 0, merchants = 0, soldiers = 0, officials = 0, specialists = 0, priests = 0, scribes = 0;
            var order = FocusOrders[Math.Clamp((int)FocusMode, 0, FocusOrders.Length - 1)];

            for (int i = 0; i < order.Length; i++)
            {
                switch (order[i])
                {
                    case WorkforceRole.Farmers: farmers = Take(ref remaining, reqFarmers); break;
                    case WorkforceRole.Laborers: laborers = Take(ref remaining, reqLaborers); break;
                    case WorkforceRole.Artisans: artisans = Take(ref remaining, reqArtisans); break;
                    case WorkforceRole.Merchants: merchants = Take(ref remaining, reqMerchants); break;
                    case WorkforceRole.Soldiers: soldiers = Take(ref remaining, reqSoldiers); break;
                    case WorkforceRole.Officials: officials = Take(ref remaining, reqOfficials); break;
                    case WorkforceRole.Specialists: specialists = Take(ref remaining, reqSpecialists); break;
                    case WorkforceRole.Priests: priests = Take(ref remaining, reqPriests); break;
                    case WorkforceRole.Scribes: scribes = Take(ref remaining, reqScribes); break;
                }
            }

            Farmers = farmers;
            Laborers = laborers;
            Artisans = artisans;
            Merchants = merchants;
            Soldiers = soldiers;
            Officials = officials;
            Specialists = specialists;
            Priests = priests;
            Scribes = scribes;
            Unassigned = remaining;
        }

        public void SetAllocations(
            uint totalPopulation,
            uint farmers,
            uint laborers,
            uint artisans,
            uint merchants,
            uint soldiers,
            uint officials,
            uint specialists,
            uint priests = 0,
            uint scribes = 0)
        {
            FocusMode = WorkforceFocusMode.Balanced;
            AllocateByFocus(totalPopulation, farmers, laborers, artisans, merchants, soldiers, officials, specialists, priests, scribes);
        }

        private static uint Take(ref uint pool, uint requested)
        {
            uint assigned = Math.Min(pool, requested);
            pool -= assigned;
            return assigned;
        }
    }
}
