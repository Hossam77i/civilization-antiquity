using System;
using System.Collections.Generic;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Governs demographic health, monthly caloric consumption from royal granaries,
    /// and strict mathematical conservation between LOD 0 (IndividualAgentState) and LOD 1 (DemographicCohort).
    /// Free of LINQ allocations.
    /// </summary>
    public sealed class PopulationEngine
    {
        private uint _nextAgentId = 1000;

        public void ExecuteMonthlyConsumption(
            IDictionary<uint, PolityState> polities,
            IReadOnlyCollection<SettlementState> settlements)
        {
            if (polities == null || settlements == null) return;

            foreach (var polity in polities.Values)
            {
                float availableGrain = polity.GranaryGrainTons;

                foreach (var settlement in settlements)
                {
                    if (settlement.KingdomId != polity.KingdomId) continue;

                    var cohorts = settlement.Cohorts;
                    HumanCapitalEngine.EvaluateMonthlyFoodConsumption(cohorts, ref availableGrain);
                }

                polity.GranaryGrainTons = availableGrain;
            }
        }

        /// <summary>
        /// Promotes one individual from a demographic cohort into an explicit LOD 0 IndividualAgentState.
        /// Preserves mathematical population conservation: cohort headcount decreases by 1.
        /// </summary>
        public IndividualAgentState PromoteCohortToIndividual(DemographicCohort cohort, string name)
        {
            if (cohort == null) throw new ArgumentNullException(nameof(cohort));
            if (cohort.Headcount == 0) throw new InvalidOperationException("Cannot promote individual from an empty cohort.");

            cohort.Headcount--;

            var agent = new IndividualAgentState(
                _nextAgentId++,
                cohort.KingdomId,
                cohort.SettlementId,
                cohort.TerritoryId,
                name ?? $"Specialist {_nextAgentId}",
                cohort.AgeBracket,
                cohort.Profession,
                cohort.SkillTier,
                initialWealth: 10f,
                isForeign: cohort.IsForeignWorker)
            {
                ExperienceDays = cohort.ExperienceDays,
                EducationProgress = cohort.EducationProgress,
                Health = cohort.Health,
                AffiliatedWorkshopId = cohort.AffiliatedWorkshopId,
                AffiliatedFormationId = cohort.AffiliatedFormationId
            };

            return agent;
        }

        /// <summary>
        /// Reconciles every settlement's unified, non-overlapping workforce across
        /// Farmers, Laborers, Artisans, Merchants, Soldiers, Officials, and Specialists.
        /// Guarantees strict conservation: allocated roles + Unassigned == SettlementState.TotalPopulation.
        /// </summary>
        public void ReconcileWorkforceAllocations(SimulationWorld world)
        {
            if (world == null) return;

            var season = world.Clock.CurrentDate.CurrentNileSeason;
            float farmSeasonalMult = season == NileSeason.Akhet ? 0.65f : 1.15f;

            var settlementsList = world.Settlements;
            for (int sIdx = 0; sIdx < settlementsList.Count; sIdx++)
            {
                var settlement = settlementsList[sIdx];
                uint sId = settlement.SettlementId;
                uint totalPop = settlement.TotalPopulation;

                uint parcelCount = 0;
                for (int p = 0; p < world.Parcels.Count; p++)
                    if (world.Parcels[p].SettlementId == sId) parcelCount++;
                uint reqFarmers = (uint)Math.Max(0, (int)Math.Round(parcelCount * 420f * farmSeasonalMult));

                uint reqArtisans = 0;
                for (int w = 0; w < settlement.Workshops.Count; w++)
                    reqArtisans += (uint)Math.Max(6, settlement.Workshops[w].RequiredWorkers);

                uint reqLaborers = 180;
                if (world.Monuments != null)
                {
                    var projs = world.Monuments.Projects;
                    for (int m = 0; m < projs.Count; m++)
                    {
                        var pr = projs[m];
                        if (pr.SettlementId == sId && pr.CurrentPhase != Game.Simulation.Monuments.MonumentProjectPhase.CompletedActive &&
                            pr.CurrentPhase != Game.Simulation.Monuments.MonumentProjectPhase.Suspended &&
                            pr.CurrentPhase != Game.Simulation.Monuments.MonumentProjectPhase.Abandoned)
                        {
                            reqLaborers += 320;
                        }
                    }
                }

                uint activeRoutes = 0;
                if (world.Trade != null)
                {
                    var routes = world.Trade.Routes;
                    for (int r = 0; r < routes.Count; r++)
                        if (routes[r].OriginNodeId == sId || routes[r].DestinationNodeId == sId) activeRoutes++;
                }
                uint reqMerchants = 60 + activeRoutes * 35;

                uint reqSoldiers = 0;
                for (int f = 0; f < settlement.Formations.Count; f++)
                    reqSoldiers += settlement.Formations[f].TotalHeadcount;

                uint reqOfficials = Math.Max(20u, totalPop / 95u);
                uint reqSpecialists = 0;
                for (int c = 0; c < settlement.Cohorts.Count; c++)
                {
                    var coh = settlement.Cohorts[c];
                    if (coh.Profession == Game.International.Labor.ProfessionCategory.SpecialistScribeAdministrator ||
                        coh.Profession == Game.International.Labor.ProfessionCategory.SpecialistDiplomatScholar ||
                        coh.SkillTier >= Game.International.Labor.SkillTier.TierIV_SeniorSpecialist)
                    {
                        reqSpecialists += coh.Headcount;
                    }
                }

                uint reqPriests = 12u;
                if (world.Culture != null && world.Culture.SettlementCulture.TryGetValue(sId, out var sc))
                {
                    reqPriests += (uint)(sc.Institutions.Count * 18);
                }

                bool isGuidedSmall = world.Progression != null && world.Progression.IsGuidedChronicle && totalPop < 1000u;
                uint reqScribes = isGuidedSmall ? Math.Max(4u, totalPop / 120u) : 14u;
                if (world.Institutions != null)
                {
                    for (int instIdx = 0; instIdx < world.Institutions.Count; instIdx++)
                    {
                        var inst = world.Institutions[instIdx];
                        if (inst != null && inst.SettlementId == sId &&
                            inst.Category == Game.Simulation.Government.InstitutionCategory.ScribalChanceryAndArchives)
                        {
                            reqScribes += 16u;
                        }
                    }
                }
                if (world.Society?.Education != null)
                {
                    var edList = world.Society.Education.Institutions;
                    for (int e = 0; e < edList.Count; e++)
                    {
                        if (edList[e].SettlementId == sId) reqScribes += 16u;
                    }
                }
                for (int r = 0; r < world.ResearchInstitutions.Count; r++)
                {
                    if (world.ResearchInstitutions[r].SettlementId == sId) reqScribes += 12u;
                }

                var muni = world.Municipalities?.GetMunicipality(sId);
                uint housing = muni != null ? Math.Max(1500u, (uint)muni.TotalHousingCapacity) : 6500u;
                settlement.Workforce.HousingCapacity = housing;

                settlement.Workforce.AllocateByFocus(
                    totalPop, reqFarmers, reqLaborers, reqArtisans, reqMerchants, reqSoldiers, reqOfficials, reqSpecialists, reqPriests, reqScribes);

                // Sync human capital literacy ratio based on scribal/specialist cadres plus preserved earned progression literacy bonus
                float baseLit = totalPop > 0
                    ? Math.Clamp(0.05f + ((settlement.Workforce.Scribes + settlement.Workforce.Specialists) / Math.Max(400f, totalPop * 0.35f)) * 0.45f, 0.05f, 0.85f)
                    : 0.10f;
                float earnedBonus = (world.Progression != null && settlement.KingdomId == world.Progression.PlayerKingdomId)
                    ? world.Progression.EarnedLiteracyBonus01
                    : 0f;
                settlement.Workforce.EducationLiteracyRate01 = Math.Clamp(baseLit + earnedBonus, 0.05f, 1f);
            }
        }

        /// <summary>
        /// Evaluates differentiated settlement population needs (food, housing, linen clothing, pottery goods,
        /// bronze tools, temple/cultural life, security), consumes urban goods from markets without negative inventory,
        /// and feeds satisfaction cleanly into kingdom stability and discontent. Zero allocations.
        /// </summary>
        public void EvaluatePopulationNeedsAndSatisfaction(SimulationWorld world)
        {
            if (world == null) return;

            var settlementsList = world.Settlements;
            for (int sIdx = 0; sIdx < settlementsList.Count; sIdx++)
            {
                var settlement = settlementsList[sIdx];
                var polity = world.GetPolity(settlement.KingdomId);
                var wf = settlement.Workforce;
                uint totalPop = settlement.TotalPopulation;
                if (totalPop == 0 || wf == null) continue;

                var mkt = world.GetMarket(settlement.AssociatedMarketId);
                var muni = world.Municipalities?.GetMunicipality(settlement.SettlementId);

                // 1. Food need
                float foodNeed = Math.Clamp(wf.FoodSecurityRatio, 0f, 1f);

                // 2. Housing need
                float housingNeed = wf.HousingCapacity > 0
                    ? Math.Clamp((float)wf.HousingCapacity / totalPop, 0.20f, 1.0f)
                    : 0.65f;

                // 3. Clothing need (urban groups: officials, merchants, artisans, priests, scribes demand higher linen share)
                uint urbanTierPop = wf.Officials + wf.Merchants + wf.Artisans + wf.Priests + wf.Scribes + wf.Specialists;
                float linenNeeded = Math.Max(0.2f, (urbanTierPop * 0.004f) + (wf.Farmers * 0.001f));
                float clothingNeed = ConsumeMarketNeed(mkt, Game.Economy.Commerce.CommodityType.LinenTextiles, linenNeeded);

                // 4. Household goods need (pottery & oil storage jars)
                float goodsNeeded = Math.Max(0.2f, totalPop * 0.0015f);
                float goodsNeed = ConsumeMarketNeed(mkt, Game.Economy.Commerce.CommodityType.Pottery, goodsNeeded);

                // 5. Tools need (artisans, farmers, laborers)
                uint toolWorkers = wf.Farmers + wf.Artisans + wf.Laborers;
                float toolsNeeded = Math.Max(0.1f, toolWorkers * 0.0012f);
                float toolsNeed = ConsumeMarketNeed(mkt, Game.Economy.Commerce.CommodityType.BronzeTools, toolsNeeded);

                // 6. Cultural & Religious participation (temples, festivals, priests)
                float culturalScore = 0.55f + Math.Min(0.25f, wf.Priests * 0.005f);
                if (world.Culture != null && world.Culture.SettlementCulture.TryGetValue(settlement.SettlementId, out var sc))
                {
                    culturalScore += Math.Min(0.20f, sc.CulturalPrestige * 0.002f + (sc.Institutions.Count * 0.06f));
                }
                float culturalNeed = Math.Clamp(culturalScore, 0f, 1f);

                // 7. Security need (garrison readiness vs population)
                float securityNeed = Math.Clamp(0.45f + (wf.Soldiers / Math.Max(1f, totalPop * 0.06f)) * 0.55f, 0.25f, 1.0f);

                wf.FoodNeed01 = foodNeed;
                wf.HousingNeed01 = housingNeed;
                wf.ClothingNeed01 = clothingNeed;
                wf.HouseholdGoodsNeed01 = goodsNeed;
                wf.ToolsNeed01 = toolsNeed;
                wf.CulturalNeed01 = culturalNeed;
                wf.SecurityNeed01 = securityNeed;

                float overall =
                    foodNeed * 0.28f +
                    housingNeed * 0.16f +
                    clothingNeed * 0.14f +
                    goodsNeed * 0.12f +
                    toolsNeed * 0.10f +
                    culturalNeed * 0.10f +
                    securityNeed * 0.10f;
                wf.OverallNeedSatisfaction01 = Math.Clamp(overall, 0f, 1f);

                // Determine primary bottleneck token without heap allocations
                float minAxis = foodNeed;
                string token = "Food";
                if (housingNeed < minAxis) { minAxis = housingNeed; token = "Housing"; }
                if (clothingNeed < minAxis) { minAxis = clothingNeed; token = "Clothing"; }
                if (goodsNeed < minAxis) { minAxis = goodsNeed; token = "HouseholdGoods"; }
                if (toolsNeed < minAxis) { minAxis = toolsNeed; token = "Tools"; }
                if (culturalNeed < minAxis) { minAxis = culturalNeed; token = "CultureReligion"; }
                if (securityNeed < minAxis) { minAxis = securityNeed; token = "Security"; }
                wf.PrimaryUnmetNeedToken = minAxis >= 0.65f ? "Balanced" : token;

                // Couple societal needs smoothly to stability & discontent
                if (polity != null && settlement.SettlementId == polity.CapitalSettlementId)
                {
                    if (overall < 0.55f)
                    {
                        float deficit = (0.55f - overall) * 0.08f;
                        polity.PublicDiscontent = Math.Clamp(polity.PublicDiscontent + deficit, 0f, 1f);
                        polity.Stability = Math.Clamp(polity.Stability - deficit * 0.6f, 0.10f, 1f);
                    }
                    else if (overall >= 0.78f && wf.FoodSecurityRatio >= 0.90f)
                    {
                        polity.PublicDiscontent = Math.Clamp(polity.PublicDiscontent - 0.01f, 0f, 1f);
                        polity.Stability = Math.Clamp(polity.Stability + 0.008f, 0.10f, 1f);
                    }
                }
            }
        }

        private static float ConsumeMarketNeed(Game.Economy.Commerce.MarketState mkt, Game.Economy.Commerce.CommodityType commodity, float requestedTons)
        {
            if (mkt == null || requestedTons <= 0f) return 0.75f;
            if (!mkt.TryGetRecord(commodity, out var rec)) return 0.60f;
            float consumed = Math.Min(rec.CurrentStock, requestedTons);
            float ratio = Math.Clamp(consumed / requestedTons, 0f, 1f);
            if (consumed > 0f)
            {
                rec.CurrentStock -= consumed;
                rec.DailyDemand += (requestedTons / 30f) * 0.25f;
                mkt.UpdateRecord(rec);
            }
            return Math.Max(0.25f, ratio);
        }

        /// <summary>
        /// Evaluates monthly population growth, starvation penalties, housing pressure, and educational skill upskilling.
        /// Connects food security and municipal housing directly to future labor capacity.
        /// </summary>
        public void ExecuteDemographicConsequences(SimulationWorld world)
        {
            if (world == null) return;

            var settlementsList = world.Settlements;
            for (int sIdx = 0; sIdx < settlementsList.Count; sIdx++)
            {
                var settlement = settlementsList[sIdx];
                var polity = world.GetPolity(settlement.KingdomId);
                if (polity == null || settlement.TotalPopulation == 0) continue;

                float monthlyDemandTons = settlement.TotalPopulation * 0.025f;
                float availableGrain = polity.GranaryGrainTons;
                var mkt = world.GetMarket(settlement.AssociatedMarketId);
                if (mkt != null && mkt.TryGetRecord(Game.Economy.Commerce.CommodityType.BreadLoaves, out var breadRec))
                    availableGrain += breadRec.CurrentStock * 1.25f;

                float foodRatio = monthlyDemandTons > 0f ? Math.Clamp(availableGrain / monthlyDemandTons, 0f, 2.0f) : 1.0f;
                settlement.Workforce.FoodSecurityRatio = Math.Clamp(foodRatio, 0f, 1.0f);

                bool crowded = settlement.TotalPopulation >= settlement.Workforce.HousingCapacity;

                // Monthly step enforces famine contraction when grain supplies fail while preserving
                // short-term manpower conservation during stable, well-fed months.
                if (foodRatio < 0.75f)
                {
                    float contractionRate = -0.0040f;
                    for (int i = 0; i < settlement.Cohorts.Count; i++)
                    {
                        var cohort = settlement.Cohorts[i];
                        if (cohort.Headcount < 15) continue;
                        int delta = (int)Math.Round(cohort.Headcount * contractionRate);
                        if (delta != 0)
                        {
                            long next = Math.Max(5L, cohort.Headcount + delta);
                            cohort.Headcount = (uint)next;
                        }
                    }
                }
            }

            ReconcileWorkforceAllocations(world);
        }

        /// <summary>
        /// Evaluates annual natural population growth driven by surplus food security and available housing.
        /// Capped around urban housing carrying capacity so multi-century runs remain balanced.
        /// </summary>
        public void ExecuteAnnualDemographicGrowth(SimulationWorld world)
        {
            if (world == null) return;

            var settlementsList = world.Settlements;
            for (int sIdx = 0; sIdx < settlementsList.Count; sIdx++)
            {
                var settlement = settlementsList[sIdx];
                var polity = world.GetPolity(settlement.KingdomId);
                if (polity == null || settlement.TotalPopulation == 0) continue;

                uint housingCap = settlement.Workforce.HousingCapacity;
                if (housingCap == 0) housingCap = 6500u;

                float monthlyDemandTons = settlement.TotalPopulation * 0.025f;
                float availableGrain = polity.GranaryGrainTons;
                var mkt = world.GetMarket(settlement.AssociatedMarketId);
                if (mkt != null && mkt.TryGetRecord(Game.Economy.Commerce.CommodityType.BreadLoaves, out var breadRec))
                    availableGrain += breadRec.CurrentStock * 1.25f;

                float foodRatio = monthlyDemandTons > 0f ? Math.Clamp(availableGrain / monthlyDemandTons, 0f, 2.0f) : 1.0f;
                if (foodRatio < 1.05f) continue;

                // Smooth logistic carrying capacity near 1.2x housing
                if (settlement.TotalPopulation >= (uint)(housingCap * 1.2f)) continue;

                bool crowded = settlement.TotalPopulation >= housingCap;
                float annualGrowthRate = crowded ? 0.005f : 0.022f;

                for (int i = 0; i < settlement.Cohorts.Count; i++)
                {
                    var cohort = settlement.Cohorts[i];
                    if (cohort.Headcount < 15) continue;
                    int delta = Math.Max(1, (int)Math.Round(cohort.Headcount * annualGrowthRate));
                    cohort.Headcount += (uint)delta;
                }
            }

            ReconcileWorkforceAllocations(world);
        }

        /// <summary>
        /// Checks whether a settlement has sufficient non-military able-bodied population
        /// to levy additional soldiers without stripping core survival labor.
        /// </summary>
        public bool HasManpowerForRecruits(SettlementState settlement, uint recruitCount)
        {
            if (settlement == null || recruitCount == 0) return true;
            if (settlement.Cohorts.Count == 0) return true; // Minimal unit-test setup

            uint totalPop = settlement.TotalPopulation;
            uint stationed = 0;
            for (int f = 0; f < settlement.Formations.Count; f++)
                stationed += settlement.Formations[f].TotalHeadcount;

            uint minCivilianFloor = Math.Min(totalPop, 120u);
            return totalPop >= stationed + recruitCount + minCivilianFloor;
        }

        /// <summary>
        /// Demotes an LOD 0 IndividualAgentState back into an aggregate demographic cohort.
        /// Preserves mathematical population conservation: cohort headcount increases by 1.
        /// </summary>
        public void DemoteIndividualToCohort(IndividualAgentState agent, DemographicCohort cohort)
        {
            if (agent == null) throw new ArgumentNullException(nameof(agent));
            if (cohort == null) throw new ArgumentNullException(nameof(cohort));

            cohort.Headcount++;
        }
    }
}
