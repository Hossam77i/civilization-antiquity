using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Civics
{
    /// <summary>
    /// Pure deterministic evaluator for the 12 emergent urban specializations.
    /// Specialization is never pre-configured; it emerges from physical and institutional factors:
    /// workshops, crops, resource extraction, barracks, temples, markets, harbor infrastructure, and palaces.
    /// Implements hysteresis to prevent rapid oscillations between adjacent scores.
    /// Pure C# domain service; zero UnityEngine dependencies.
    /// </summary>
    public sealed class UrbanSpecializationEvaluator
    {
        private const float TransitionHysteresisMultiplier = 1.15f; // Must beat current specialization by 15%
        private const float MinimumSpecializationThreshold = 30.0f; // Absolute score required to specialize

        /// <summary>
        /// Evaluates all 12 specializations, updates the municipality score array,
        /// and transitions the specialization if a challenger maintains dominance across consecutive cycles.
        /// Zero managed allocations in steady state.
        /// </summary>
        public UrbanSpecializationType EvaluateSpecialization(
            MunicipalityState municipality,
            SettlementState settlement,
            PolityState polity,
            MarketState market,
            IEnumerable<FieldParcelState> parcels,
            SimulationChronicle chronicle = null,
            HistoricalDate currentDate = default)
        {
            if (municipality == null || settlement == null) return UrbanSpecializationType.UnspecializedTown;

            // 1. Reset and calculate scores for each of the 12 specializations
            for (int i = 0; i < municipality.SpecializationScores.Length; i++)
            {
                municipality.SpecializationScores[i] = 0f;
            }

            // Baseline unspecialized score
            municipality.SetSpecializationScore(UrbanSpecializationType.UnspecializedTown, 25.0f);

            // 1. Agricultural Granary Hub
            float agScore = CalculateAgriculturalScore(settlement, polity, market, parcels, municipality);
            municipality.SetSpecializationScore(UrbanSpecializationType.AgriculturalGranaryHub, agScore);

            // 2. Mining & Smelting Center
            float miningScore = CalculateMiningScore(settlement, market);
            municipality.SetSpecializationScore(UrbanSpecializationType.MiningAndSmeltingCenter, miningScore);

            // 3. Industrial Crafts Manufactory
            float craftsScore = CalculateIndustrialCraftsScore(settlement, municipality);
            municipality.SetSpecializationScore(UrbanSpecializationType.IndustrialCraftsManufactory, craftsScore);

            // 4. Maritime Harbor & Shipyard
            float maritimeScore = CalculateMaritimeScore(settlement, municipality, market);
            municipality.SetSpecializationScore(UrbanSpecializationType.MaritimeHarborAndShipyard, maritimeScore);

            // 5. Fortified Military Garrison
            float militaryScore = CalculateMilitaryScore(settlement, municipality, market);
            municipality.SetSpecializationScore(UrbanSpecializationType.FortifiedMilitaryGarrison, militaryScore);

            // 6. Scholarly & University Center
            float scholarlyScore = CalculateScholarlyScore(settlement);
            municipality.SetSpecializationScore(UrbanSpecializationType.ScholarlyAndUniversityCenter, scholarlyScore);

            // 7. Commercial & Financial Entrepôt
            float commercialScore = CalculateCommercialScore(settlement, market, municipality);
            municipality.SetSpecializationScore(UrbanSpecializationType.CommercialFinancialEntrepôt, commercialScore);

            // 8. Sacred Temple & Pilgrimage Site
            float templeScore = CalculateTempleScore(settlement, municipality);
            municipality.SetSpecializationScore(UrbanSpecializationType.SacredTemplePilgrimageSite, templeScore);

            // 9. Medical & Sanatorium Center
            float medicalScore = CalculateMedicalScore(settlement, municipality);
            municipality.SetSpecializationScore(UrbanSpecializationType.MedicalAndSanatoriumCenter, medicalScore);

            // 10. Cultural & Tourism Destination
            float culturalScore = CalculateCulturalScore(settlement, municipality);
            municipality.SetSpecializationScore(UrbanSpecializationType.CulturalAndTourismDestination, culturalScore);

            // 11. Administrative Capital Citadel
            float adminScore = CalculateAdministrativeScore(settlement, polity, municipality);
            municipality.SetSpecializationScore(UrbanSpecializationType.AdministrativeCapitalCitadel, adminScore);

            // 2. Find Dominant Challenger
            UrbanSpecializationType topCandidate = UrbanSpecializationType.UnspecializedTown;
            float topScore = municipality.GetSpecializationScore(UrbanSpecializationType.UnspecializedTown);

            for (int i = 1; i < 12; i++)
            {
                var type = (UrbanSpecializationType)i;
                float s = municipality.GetSpecializationScore(type);
                if (s > topScore)
                {
                    topScore = s;
                    topCandidate = type;
                }
            }

            municipality.DominantEmergingSpecialization = topCandidate;

            // 3. Hysteresis Check: Transition requires exceeding current specialization by margin
            UrbanSpecializationType current = municipality.CurrentSpecialization;
            float currentScore = municipality.GetSpecializationScore(current);

            bool shouldTransition = false;

            if (topCandidate == current)
            {
                // Current remains on top
                municipality.ConsecutiveDominanceCycles = 0;
                municipality.SpecializationConfidence = MathF.Min(1.0f, municipality.SpecializationConfidence + 0.05f);
            }
            else
            {
                // Challenger must beat current by 15% AND exceed the absolute threshold
                if (topScore >= MinimumSpecializationThreshold && topScore > (currentScore * TransitionHysteresisMultiplier))
                {
                    municipality.ConsecutiveDominanceCycles++;
                    if (municipality.ConsecutiveDominanceCycles >= 2)
                    {
                        shouldTransition = true;
                    }
                }
                else
                {
                    municipality.ConsecutiveDominanceCycles = 0;
                }
            }

            if (shouldTransition)
            {
                var previous = municipality.CurrentSpecialization;
                municipality.CurrentSpecialization = topCandidate;
                municipality.ConsecutiveDominanceCycles = 0;
                municipality.SpecializationConfidence = 0.65f;

                var eventType = previous == UrbanSpecializationType.UnspecializedTown
                    ? InternationalEventType.CitySpecializationEmergence
                    : InternationalEventType.CitySpecializationShifted;

                chronicle?.RecordEvent(
                    0,
                    eventType,
                    municipality.KingdomId,
                    municipality.KingdomId,
                    settlement.TerritoryId,
                    currentDate,
                    2,
                    $"{municipality.SettlementName} transitions urban specialization from {previous} to {topCandidate} (Emergent Score: {Math.Round(topScore, 1)}).");
            }

            return municipality.CurrentSpecialization;
        }

        #region Domain Calculators

        private static float CalculateAgriculturalScore(
            SettlementState settlement,
            PolityState polity,
            MarketState market,
            IEnumerable<FieldParcelState> parcels,
            MunicipalityState municipality)
        {
            float score = 0f;

            // 1. Parcels attached
            int parcelCount = 0;
            if (parcels != null)
            {
                foreach (var p in parcels)
                {
                    if (p.TerritoryId == settlement.TerritoryId)
                    {
                        parcelCount++;
                    }
                }
            }
            score += parcelCount * 6.0f;

            // 2. Grain in Granary / Market
            if (polity != null) score += MathF.Min(35f, polity.GranaryGrainTons * 0.05f);
            if (market != null && market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
            {
                score += MathF.Min(25f, grainRec.CurrentStock * 0.03f);
            }

            // 3. Granary Silo Infrastructure & Fringe Districts
            for (int i = 0; i < municipality.Infrastructures.Count; i++)
            {
                var infra = municipality.Infrastructures[i];
                if (infra.IsOperational && infra.Type == InfrastructureType.GranarySiloComplex)
                {
                    score += infra.OperationalCapacity * 0.08f;
                }
            }
            for (int i = 0; i < municipality.Districts.Count; i++)
            {
                var dist = municipality.Districts[i];
                if (dist.DistrictType == UrbanDistrictType.GranaryWarehouse || dist.DistrictType == UrbanDistrictType.AgriculturalFringe)
                {
                    score += 10.0f * dist.Level;
                }
            }

            // 4. Peasant & Farmer Cohorts
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Profession == ProfessionCategory.BasicAgriculturalLabor ||
                    cohort.Profession == ProfessionCategory.SpecialistAgronomistBotanist ||
                    cohort.Profession == ProfessionCategory.SpecialistAnimalBreeder)
                {
                    score += (cohort.Headcount * 0.03f);
                }
            }

            return score;
        }

        private static float CalculateMiningScore(SettlementState settlement, MarketState market)
        {
            float score = 0f;

            // 1. Smelting Workshops
            for (int i = 0; i < settlement.Workshops.Count; i++)
            {
                var ws = settlement.Workshops[i];
                if (ws.Name != null && ws.Name.Contains("Smelt", StringComparison.OrdinalIgnoreCase))
                {
                    score += 20.0f * ws.ToolEfficiencyMultiplier;
                }
            }

            // 2. Miner & Smelter Cohorts
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Profession == ProfessionCategory.MiningLabor || cohort.Profession == ProfessionCategory.CraftMetallurgist)
                {
                    score += (cohort.Headcount * 0.08f);
                }
            }

            // 3. Copper / Tin / Ore in Market
            if (market != null)
            {
                if (market.TryGetRecord(CommodityType.CopperOre, out var oreRec)) score += MathF.Min(20f, oreRec.CurrentStock * 0.1f);
                if (market.TryGetRecord(CommodityType.BronzeIngot, out var bronzeRec)) score += MathF.Min(25f, bronzeRec.CurrentStock * 0.15f);
            }

            return score;
        }

        private static float CalculateIndustrialCraftsScore(SettlementState settlement, MunicipalityState municipality)
        {
            float score = 0f;

            // 1. Workshop count and tiers
            for (int i = 0; i < settlement.Workshops.Count; i++)
            {
                var ws = settlement.Workshops[i];
                score += 15.0f * ws.ToolEfficiencyMultiplier;
            }

            // 2. Artisan Craft Quarter Districts
            for (int i = 0; i < municipality.Districts.Count; i++)
            {
                var dist = municipality.Districts[i];
                if (dist.DistrictType == UrbanDistrictType.ArtisanCraftQuarter)
                {
                    score += 15.0f * dist.Level;
                }
            }

            // 3. Artisan and Apprentice Cohorts
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Profession == ProfessionCategory.CraftCarpenter ||
                    cohort.Profession == ProfessionCategory.CraftMason ||
                    cohort.Profession == ProfessionCategory.CraftMetallurgist ||
                    cohort.Profession == ProfessionCategory.CraftShipbuilder)
                {
                    score += (cohort.Headcount * 0.10f);
                }
            }

            return score;
        }

        private static float CalculateMaritimeScore(SettlementState settlement, MunicipalityState municipality, MarketState market)
        {
            float score = 0f;

            // 1. Harbor Quay Infrastructure
            for (int i = 0; i < municipality.Infrastructures.Count; i++)
            {
                var infra = municipality.Infrastructures[i];
                if (infra.IsOperational && infra.Type == InfrastructureType.HarborQuayWharves)
                {
                    score += 30.0f * infra.Tier;
                }
            }

            // 2. Harbor Wharf Districts
            for (int i = 0; i < municipality.Districts.Count; i++)
            {
                var dist = municipality.Districts[i];
                if (dist.DistrictType == UrbanDistrictType.HarborWharf)
                {
                    score += 20.0f * dist.Level;
                }
            }

            // 3. Timber & Boat production
            if (market != null && market.TryGetRecord(CommodityType.CedarTimber, out var timberRec))
            {
                score += MathF.Min(20f, timberRec.CurrentStock * 0.1f);
            }

            return score;
        }

        private static float CalculateMilitaryScore(SettlementState settlement, MunicipalityState municipality, MarketState market)
        {
            float score = 0f;

            // 1. Barracks Districts & Defensive Walls
            for (int i = 0; i < municipality.Districts.Count; i++)
            {
                var dist = municipality.Districts[i];
                if (dist.DistrictType == UrbanDistrictType.MilitaryBarracks)
                {
                    score += 20.0f * dist.Level;
                }
            }

            for (int i = 0; i < municipality.Infrastructures.Count; i++)
            {
                var infra = municipality.Infrastructures[i];
                if (infra.IsOperational && infra.Type == InfrastructureType.DefensiveWallRamparts)
                {
                    score += 25.0f * infra.Tier;
                }
            }

            // 2. Formations garrisoned
            for (int i = 0; i < settlement.Formations.Count; i++)
            {
                var formation = settlement.Formations[i];
                score += (formation.TotalHeadcount * 0.12f);
                score += (formation.EquippedWeaponsCount * 0.05f);
            }

            // 3. Soldiers / Military instructors in cohorts
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Profession == ProfessionCategory.SpecialistMilitaryInstructor || cohort.AffiliatedFormationId > 0)
                {
                    score += (cohort.Headcount * 0.08f);
                }
            }

            return score;
        }

        private static float CalculateScholarlyScore(SettlementState settlement)
        {
            float score = 0f;

            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Profession == ProfessionCategory.SpecialistDiplomatScholar ||
                    cohort.Profession == ProfessionCategory.SpecialistScribeAdministrator)
                {
                    score += (cohort.Headcount * 0.25f);
                    score += (cohort.EducationProgress * 15f);
                }
            }

            return score;
        }

        private static float CalculateCommercialScore(SettlementState settlement, MarketState market, MunicipalityState municipality)
        {
            float score = 0f;

            // 1. Market Square Districts & Thoroughfares
            for (int i = 0; i < municipality.Districts.Count; i++)
            {
                var dist = municipality.Districts[i];
                if (dist.DistrictType == UrbanDistrictType.MarketSquare)
                {
                    score += 20.0f * dist.Level;
                }
            }

            for (int i = 0; i < municipality.Infrastructures.Count; i++)
            {
                var infra = municipality.Infrastructures[i];
                if (infra.IsOperational && infra.Type == InfrastructureType.PavedThoroughfareRoads)
                {
                    score += 15.0f * infra.Tier;
                }
            }

            // 2. Commercial / Logistics Cohorts
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Profession == ProfessionCategory.SpecialistScribeAdministrator)
                {
                    score += (cohort.Headcount * 0.15f);
                }
            }

            // 3. Market trading liquidity
            if (market != null)
            {
                score += MathF.Min(30f, market.RegisteredCommodities.Count * 4.0f);
            }

            return score;
        }

        private static float CalculateTempleScore(SettlementState settlement, MunicipalityState municipality)
        {
            float score = 0f;

            for (int i = 0; i < municipality.Districts.Count; i++)
            {
                var dist = municipality.Districts[i];
                if (dist.DistrictType == UrbanDistrictType.TemplePrecinct)
                {
                    score += 30.0f * dist.Level;
                }
            }

            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Profession == ProfessionCategory.SpecialistDiplomatScholar)
                {
                    score += (cohort.Headcount * 0.15f);
                }
            }

            return score;
        }

        private static float CalculateMedicalScore(SettlementState settlement, MunicipalityState municipality)
        {
            float score = 0f;

            // High sanitation index + abundant potable water
            score += municipality.OverallSanitationIndex * 35.0f;
            if (municipality.WaterStressIndex <= 0.05f) score += 20.0f;

            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Profession == ProfessionCategory.SpecialistPhysicianHealer)
                {
                    score += (cohort.Headcount * 0.35f);
                }
            }

            return score;
        }

        private static float CalculateCulturalScore(SettlementState settlement, MunicipalityState municipality)
        {
            float score = 0f;

            for (int i = 0; i < municipality.Infrastructures.Count; i++)
            {
                var infra = municipality.Infrastructures[i];
                if (infra.IsOperational && infra.Type == InfrastructureType.CivicForumPlaza)
                {
                    score += 25.0f * infra.Tier;
                }
            }

            score += municipality.PublicOrderIndex * 20.0f;

            return score;
        }

        private static float CalculateAdministrativeScore(SettlementState settlement, PolityState polity, MunicipalityState municipality)
        {
            float score = 0f;

            // Is Sovereign Capital?
            if (polity != null && polity.CapitalSettlementId == settlement.SettlementId)
            {
                score += 40.0f;
            }

            // Citadel Districts
            for (int i = 0; i < municipality.Districts.Count; i++)
            {
                var dist = municipality.Districts[i];
                if (dist.DistrictType == UrbanDistrictType.AdministrativeCitadel)
                {
                    score += 25.0f * dist.Level;
                }
            }

            // Bureaucrats & Scribes
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Profession == ProfessionCategory.SpecialistScribeAdministrator)
                {
                    score += (cohort.Headcount * 0.20f);
                }
            }

            return score;
        }

        #endregion
    }
}
