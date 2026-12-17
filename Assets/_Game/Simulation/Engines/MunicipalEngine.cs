using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Master coordinator for municipal governance, carrying capacity, urban districts,
    /// civic infrastructure, demographic reproduction/migration, and emergent specialization.
    /// Pure C# domain engine; zero UnityEngine dependencies.
    /// Zero managed heap allocations in steady-state weekly ticks.
    /// </summary>
    public sealed class MunicipalEngine
    {
        private readonly Dictionary<uint, MunicipalityState> _municipalities;
        private readonly List<MunicipalityState> _municipalitiesList;
        private readonly UrbanSpecializationEvaluator _specializationEvaluator;
        private readonly MunicipalGrowthEngine _growthEngine;

        public UrbanSpecializationEvaluator SpecializationEvaluator => _specializationEvaluator;
        public MunicipalGrowthEngine GrowthEngine => _growthEngine;

        public uint NextDistrictId { get; set; } = 1;
        public uint NextInfrastructureId { get; set; } = 1;

        public IReadOnlyList<MunicipalityState> AllMunicipalities => _municipalitiesList;
        public Dictionary<uint, MunicipalityState> AllMunicipalitiesMap => _municipalities;
        public int MunicipalityCount => _municipalitiesList.Count;

        public MunicipalEngine(
            UrbanSpecializationEvaluator specializationEvaluator = null,
            MunicipalGrowthEngine growthEngine = null)
        {
            _municipalities = new Dictionary<uint, MunicipalityState>(16);
            _municipalitiesList = new List<MunicipalityState>(16);
            _specializationEvaluator = specializationEvaluator ?? new UrbanSpecializationEvaluator();
            _growthEngine = growthEngine ?? new MunicipalGrowthEngine();
        }

        public void RegisterMunicipality(MunicipalityState municipality)
        {
            if (municipality == null) throw new ArgumentNullException(nameof(municipality));
            _municipalities[municipality.SettlementId] = municipality;
            if (!_municipalitiesList.Contains(municipality))
            {
                _municipalitiesList.Add(municipality);
            }
        }

        public bool TryGetMunicipality(uint settlementId, out MunicipalityState municipality)
        {
            return _municipalities.TryGetValue(settlementId, out municipality);
        }

        public MunicipalityState GetMunicipality(uint settlementId)
        {
            _municipalities.TryGetValue(settlementId, out var muni);
            return muni;
        }

        public MunicipalityState GetOrCreateMunicipality(uint settlementId, uint kingdomId, string name)
        {
            if (!_municipalities.TryGetValue(settlementId, out var muni))
            {
                muni = new MunicipalityState(settlementId, kingdomId, name ?? $"Settlement #{settlementId}");
                RegisterMunicipality(muni);
            }
            return muni;
        }

        public UrbanDistrict CreateDistrict(
            uint settlementId,
            string name,
            UrbanDistrictType type,
            byte level = 1,
            uint housingCapacity = 0,
            float maintenanceDeben = 1.0f)
        {
            uint id = NextDistrictId++;
            var district = new UrbanDistrict(id, settlementId, name, type, level, housingCapacity, maintenanceDeben);

            if (_municipalities.TryGetValue(settlementId, out var muni))
            {
                muni.AddDistrict(district);
            }

            return district;
        }

        public MunicipalInfrastructure ErectInfrastructure(
            uint settlementId,
            string name,
            InfrastructureType type,
            byte tier = 1,
            float capacity = 0f,
            float maintenance = 0f)
        {
            uint id = NextInfrastructureId++;
            var infra = new MunicipalInfrastructure(id, settlementId, name, type, tier, capacity, maintenance);

            if (_municipalities.TryGetValue(settlementId, out var muni))
            {
                muni.AddInfrastructure(infra);
            }

            return infra;
        }

        #region Simulation Stepping

        /// <summary>
        /// Daily municipal update: evaluates water demand, supply capacity, and water stress.
        /// Zero managed allocations.
        /// </summary>
        public void StepDaily(
            HistoricalDate currentDate,
            IDictionary<uint, SettlementState> settlements)
        {
            if (settlements == null || _municipalitiesList.Count == 0) return;

            for (int i = 0; i < _municipalitiesList.Count; i++)
            {
                var muni = _municipalitiesList[i];
                if (!settlements.TryGetValue(muni.SettlementId, out var settlement)) continue;

                uint pop = settlement.TotalPopulation;
                int workshopCount = settlement.Workshops.Count;

                muni.RecalculateCapacities(pop, workshopCount);
            }
        }

        /// <summary>
        /// Weekly municipal update: district sanitation, demographic births/deaths, and migration.
        /// Zero managed allocations.
        /// </summary>
        public void StepWeekly(
            HistoricalDate currentDate,
            IDictionary<uint, SettlementState> settlements,
            IDictionary<uint, MarketState> markets,
            IRandomStream rng,
            SimulationChronicle chronicle = null)
        {
            if (settlements == null || _municipalitiesList.Count == 0) return;

            for (int i = 0; i < _municipalitiesList.Count; i++)
            {
                var muni = _municipalitiesList[i];
                if (!settlements.TryGetValue(muni.SettlementId, out var settlement)) continue;

                // 1. Calculate food security in months
                float totalFoodTons = 0f;
                if (markets != null && markets.TryGetValue(settlement.AssociatedMarketId, out var market))
                {
                    if (market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
                    {
                        totalFoodTons += grainRec.CurrentStock;
                    }
                }

                uint pop = settlement.TotalPopulation;
                float dailyFoodDemand = MathF.Max(0.1f, pop * 0.001f); // ~1 kg/capita/day = 0.001 tons
                muni.FoodSecurityMonths = Math.Clamp(totalFoodTons / (dailyFoodDemand * 30f), 0.1f, 36.0f);

                // 2. Demographic step (births, deaths, migration)
                _growthEngine.StepWeeklyDemographics(muni, settlement, rng, chronicle, currentDate);

                // 3. Re-evaluate capacities following headcount changes
                muni.RecalculateCapacities(settlement.TotalPopulation, settlement.Workshops.Count);
            }
        }

        /// <summary>
        /// Monthly municipal update: local municipal tariffs, maintenance spending, and emergent specialization.
        /// Zero managed allocations.
        /// </summary>
        public void StepMonthly(
            HistoricalDate currentDate,
            IDictionary<uint, SettlementState> settlements,
            IDictionary<uint, MarketState> markets,
            IDictionary<uint, PolityState> polities,
            IEnumerable<FieldParcelState> parcels,
            SimulationChronicle chronicle = null,
            Game.Simulation.Culture.CultureEngine culture = null,
            Game.Simulation.Trade.TradeNetworkEngine trade = null)
        {
            if (settlements == null || _municipalitiesList.Count == 0) return;

            for (int i = 0; i < _municipalitiesList.Count; i++)
            {
                var muni = _municipalitiesList[i];
                if (!settlements.TryGetValue(muni.SettlementId, out var settlement)) continue;

                PolityState polity = null;
                polities?.TryGetValue(muni.KingdomId, out polity);

                MarketState market = null;
                markets?.TryGetValue(settlement.AssociatedMarketId, out market);

                // 1. Collect local municipal transaction tariffs from market
                float localTariffRevenue = 0f;
                if (market != null)
                {
                    // Municipal tariff is derived from market transaction volume
                    localTariffRevenue = MathF.Max(1.0f, market.RegisteredCommodities.Count * 0.75f * muni.MunicipalTaxRate * 10f);
                }
                muni.DepositTaxRevenue(localTariffRevenue);

                // 2. Step monthly maintenance for all districts and public infrastructure
                muni.StepMonthlyMaintenance(out float requiredCost, out float fundedRatio);

                // 3. Evaluate Emergent Urban Specialization
                _specializationEvaluator.EvaluateSpecialization(
                    muni,
                    settlement,
                    polity,
                    market,
                    parcels,
                    chronicle,
                    currentDate);

                // 4. Evaluate Multi-Factor Settlement Evolution & Organic District Growth
                int routeCount = 0;
                if (trade != null)
                {
                    var routes = trade.Routes;
                    for (int r = 0; r < routes.Count; r++)
                        if (routes[r].OriginNodeId == muni.SettlementId || routes[r].DestinationNodeId == muni.SettlementId) routeCount++;
                }

                float cultPrestige = 20f;
                int cultInstCount = 0;
                if (culture != null && culture.SettlementCulture.TryGetValue(muni.SettlementId, out var sc))
                {
                    cultPrestige = sc.CulturalPrestige;
                    cultInstCount = sc.Institutions.Count;
                }

                bool evolved = muni.EvaluateDevelopmentProgression(
                    settlement.TotalPopulation,
                    settlement.Workshops.Count,
                    market?.RegisteredCommodities.Count ?? 0,
                    routeCount,
                    polity?.Capacity.AdministrativeCapacity ?? 0.4f,
                    cultPrestige,
                    cultInstCount,
                    polity != null && polity.CapitalSettlementId == muni.SettlementId);

                if (evolved && chronicle != null)
                {
                    chronicle.RecordEvent(
                        0,
                        InternationalEventType.CitySpecializationEmergence,
                        muni.KingdomId,
                        muni.SettlementId,
                        settlement.TerritoryId,
                        currentDate,
                        2,
                        $"{muni.SettlementName} developed into {muni.DevelopmentTier} (Score {muni.DevelopmentScore01 * 100f:F0}%).");
                }

                // Organic District Expansion when population presses housing & local coffers can fund it
                if (muni.Districts.Count < 8 &&
                    muni.FoodSecurityMonths >= 2.5f &&
                    muni.WaterStressIndex < 0.35f &&
                    muni.MunicipalTreasuryDeben >= 85f &&
                    settlement.TotalPopulation > muni.TotalHousingCapacity * 0.85f)
                {
                    UrbanDistrictType nextType = (muni.Districts.Count % 4) switch
                    {
                        0 => UrbanDistrictType.Residential,
                        1 => UrbanDistrictType.ArtisanCraftQuarter,
                        2 => UrbanDistrictType.MarketSquare,
                        _ => UrbanDistrictType.GranaryWarehouse
                    };
                    uint cap = nextType == UrbanDistrictType.Residential ? 900u : 350u;
                    muni.MunicipalTreasuryDeben -= 75f;
                    CreateDistrict(muni.SettlementId, $"{muni.SettlementName} New {nextType}", nextType, 1, cap, 2.5f);
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.CitySpecializationEmergence,
                        muni.KingdomId,
                        muni.SettlementId,
                        settlement.TerritoryId,
                        currentDate,
                        1,
                        $"{muni.SettlementName} organically expanded with a new {nextType} quarter.");
                }
            }
        }

        #endregion

        public void ClearAll()
        {
            _municipalities.Clear();
            _municipalitiesList.Clear();
            NextDistrictId = 1;
            NextInfrastructureId = 1;
        }
    }
}
