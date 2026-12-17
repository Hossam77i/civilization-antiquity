using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Projects;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.International.Research;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Master government engine orchestrating state capacity accumulation, cadastral tax assessment,
    /// obligation collection, treasury budgeting, public infrastructure execution, and political stability.
    /// Strictly deterministic; enforces zero managed heap allocations during steady-state weekly steps.
    /// </summary>
    public sealed class GovernmentEngine
    {
        public const float StandardDailyCorveeHoursPerWorker = 8f;
        public const float DefaultMaxReachKm = 400f;

        private readonly Dictionary<uint, float> _lastAssessedMiningTonsByKingdom = new(8);

        public IReadOnlyDictionary<uint, float> LastAssessedMiningTonsByKingdom => _lastAssessedMiningTonsByKingdom;

        public void SetAssessedMiningTons(uint kingdomId, float tons) => _lastAssessedMiningTonsByKingdom[kingdomId] = tons;

        public void ClearAssessedMiningTons() => _lastAssessedMiningTonsByKingdom.Clear();

        #region Weekly Cadence: Infrastructure & Public Works Progress

        /// <summary>
        /// Weekly execution: Advances active public infrastructure projects funded by government capital.
        /// Zero allocations.
        /// </summary>
        public void ExecuteWeeklyStep(
            IList<ProjectState> publicProjects,
            IReadOnlyDictionary<ushort, ProjectDefinition> projectDefinitions,
            IDictionary<uint, PolityState> polities,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            IReadOnlyList<TechnologyState> technologies = null)
        {
            if (publicProjects == null || publicProjects.Count == 0 || projectDefinitions == null) return;

            float constructionTechMult = TechnologyEffectHelper.GetConstructionSpeedMultiplier(technologies, 1);

            for (int i = 0; i < publicProjects.Count; i++)
            {
                var project = publicProjects[i];
                if (project.Stage != ProjectLifecycleStage.Construction) continue;

                if (!projectDefinitions.TryGetValue(project.DefinitionId, out var def)) continue;

                // Capital pacing: project consumes pledged capital weekly
                float remainingCapital = def.TargetTotalCapital - project.ExpendedCapital;
                if (remainingCapital > 0f && project.PledgedCapital > project.ExpendedCapital)
                {
                    float weeklySpend = Math.Min(project.PledgedCapital - project.ExpendedCapital, (def.TargetTotalCapital / 12f) * constructionTechMult);
                    project.ExpendedCapital += weeklySpend;
                }

                // Labor pacing: 25 workers = 1,200 labor hours per week
                if (project.CompletedLaborHours < def.TargetLaborHoursTotal)
                {
                    project.CompletedLaborHours += 1200f * constructionTechMult;
                }

                // Engineering pacing: 2 surveyors/scribes = 96 engineering hours per week
                if (project.CompletedEngineeringHours < def.TargetEngineeringHoursTotal)
                {
                    project.CompletedEngineeringHours += 96f * constructionTechMult;
                }

                // Check completion
                if (project.ExpendedCapital >= def.TargetTotalCapital &&
                    project.CompletedLaborHours >= def.TargetLaborHoursTotal &&
                    project.CompletedEngineeringHours >= def.TargetEngineeringHoursTotal)
                {
                    project.Stage = ProjectLifecycleStage.ActiveOperation;
                    project.PhysicalIntegrity = 1.0f;

                    chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, 1, 1, project.HostTerritoryId, currentDate, 2,
                        $"Public work completed: {project.InstanceName} is now fully operational, expanding state infrastructure capacity.");
                }
            }
        }

        #endregion

        #region Monthly Cadence: Tax Assessment & Collection

        /// <summary>
        /// Monthly execution: Evaluates real economic tax bases, calculates nominal levies,
        /// applies administrative reach and cadastral efficiency, and deposits collected grain and silver into treasury.
        /// </summary>
        public void ExecuteMonthlyAssessmentAndCollection(
            IDictionary<uint, PolityState> polities,
            IReadOnlyCollection<SettlementState> settlements,
            IList<FieldParcelState> parcels,
            IReadOnlyCollection<MarketState> markets,
            IList<ResourceDeposit> resources,
            IList<GovernmentInstitution> institutions,
            IReadOnlyCollection<IndividualAgentState> agents,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            IReadOnlyList<TechnologyState> technologies = null)
        {
            if (polities == null || polities.Count == 0) return;

            foreach (var polity in polities.Values)
            {
                uint kingdomId = polity.KingdomId;
                uint capitalSettlementId = polity.CapitalSettlementId;

                // 1. Evaluate Cadastral / Tax Bureau Institution Efficiency
                float collectionEfficiency = 0.50f + TechnologyEffectHelper.GetTaxAdministrationBonus(technologies, kingdomId);
                float corruptionLeakage = Math.Max(0.01f, polity.AverageCorruption - TechnologyEffectHelper.GetCorruptionReductionBonus(technologies, kingdomId));

                for (int instIdx = 0; instIdx < institutions.Count; instIdx++)
                {
                    var inst = institutions[instIdx];
                    if (inst.KingdomId != kingdomId) continue;

                    if (inst.Category == InstitutionCategory.TaxAndCadastralAssessment ||
                        inst.Category == InstitutionCategory.ScribalChanceryAndArchives)
                    {
                        collectionEfficiency = Math.Max(collectionEfficiency, inst.OperationalEfficiency);
                        corruptionLeakage = Math.Max(0.01f, inst.CorruptionLevel);
                    }
                }

                // Compliance decays if tax rate is oppressive (> 25%) or stability is low (< 0.50)
                float complianceRate = Math.Clamp(polity.Stability * (1.0f - (polity.PublicDiscontent * 0.5f)), 0.20f, 1.0f);

                // 2. Process Active Tax Policies
                for (int polIdx = 0; polIdx < polity.TaxPolicies.Count; polIdx++)
                {
                    var taxPolicy = polity.TaxPolicies[polIdx];
                    if (!taxPolicy.IsActive) continue;

                    switch (taxPolicy.ObligationType)
                    {
                        case TaxObligationType.AgriculturalHarvestTithes:
                            AssessHarvestTithes(polity, settlements, parcels, taxPolicy, collectionEfficiency, complianceRate, corruptionLeakage, currentDate, chronicle);
                            break;

                        case TaxObligationType.MarketTransactionTariff:
                            AssessMarketTariffs(polity, settlements, markets, taxPolicy, collectionEfficiency, complianceRate, corruptionLeakage, currentDate, chronicle);
                            break;

                        case TaxObligationType.ResourceExtractionRoyalty:
                            AssessMiningRoyalties(polity, settlements, resources, taxPolicy, collectionEfficiency, complianceRate, corruptionLeakage, currentDate, chronicle);
                            break;

                        case TaxObligationType.PropertySilverTax:
                            AssessPropertyTax(polity, settlements, taxPolicy, collectionEfficiency, complianceRate, corruptionLeakage, currentDate, chronicle);
                            break;
                    }
                }
            }
        }

        private void AssessHarvestTithes(
            PolityState polity,
            IReadOnlyCollection<SettlementState> settlements,
            IList<FieldParcelState> parcels,
            TaxObligationPolicy policy,
            float collectionEfficiency,
            float complianceRate,
            float corruptionLeakage,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            if (parcels == null || parcels.Count == 0) return;

            bool isGuidedTithe = HasActivePolicyId(polity, "policy.village_tithes");
            float totalAssessableGrainTons = 0f;
            for (int p = 0; p < parcels.Count; p++)
            {
                var parcel = parcels[p];
                // Ripening/harvest-ready parcels produce assessable grain; in Guided Chronicle harvested parcels only count in Month 9
                if (parcel.GrowthStage == CropGrowthStage.Ripening ||
                    parcel.GrowthStage == CropGrowthStage.HarvestReady ||
                    (parcel.GrowthStage == CropGrowthStage.Harvested && (!isGuidedTithe || currentDate.Month == 9)))
                {
                    totalAssessableGrainTons += (parcel.BaseFertility / 210f) * 15f;
                }
            }

            if (totalAssessableGrainTons <= policy.ExemptionThreshold) return;

            float netTaxableBase = totalAssessableGrainTons - policy.ExemptionThreshold;
            float nominalAssessed = netTaxableBase * policy.RatePercentage;

            // Distance reach: average distance across agricultural settlements
            float reach = 0.95f; // Alluvial basin parcels proximate to settlement
            float collectedGrainTons = nominalAssessed * reach * complianceRate * collectionEfficiency * (1.0f - corruptionLeakage);

            if (collectedGrainTons > 0f)
            {
                polity.GranaryGrainTons += collectedGrainTons;

                var record = new TaxAssessmentRecord
                {
                    KingdomId = polity.KingdomId,
                    ObligationType = TaxObligationType.AgriculturalHarvestTithes,
                    AssessableTaxBase = totalAssessableGrainTons,
                    NominalTaxAssessed = nominalAssessed,
                    AdministrativeReachFactor = reach,
                    ComplianceRate = complianceRate,
                    CollectionEfficiency = collectionEfficiency,
                    CorruptionLeakageRatio = corruptionLeakage,
                    ActualCollectedAmount = collectedGrainTons,
                    AssessmentDate = currentDate
                };
                polity.AddTaxAssessment(record);

                chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, polity.KingdomId, 1, currentDate, 1,
                    $"Agricultural tithes assessed and collected: {Math.Round(collectedGrainTons, 1)} tons of grain deposited into royal granaries.");
            }
        }

        private void AssessMarketTariffs(
            PolityState polity,
            IReadOnlyCollection<SettlementState> settlements,
            IReadOnlyCollection<MarketState> markets,
            TaxObligationPolicy policy,
            float collectionEfficiency,
            float complianceRate,
            float corruptionLeakage,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            if (markets == null || markets.Count == 0) return;

            float totalTransactionSilver = 0f;
            float averageReach = 0.85f;

            foreach (var market in markets)
            {
                // Verify market belongs to this polity's settlements
                bool belongsToPolity = false;
                foreach (var s in settlements)
                {
                    if (s.KingdomId == polity.KingdomId && s.AssociatedMarketId == market.MarketId)
                    {
                        belongsToPolity = true;
                        float distKm = Math.Abs((int)s.SettlementId - (int)polity.CapitalSettlementId) * 100f;
                        averageReach = Math.Clamp(1.0f - (distKm / DefaultMaxReachKm), 0.30f, 1.0f);
                        break;
                    }
                }
                if (!belongsToPolity) continue;

                // Estimate monthly commercial trade value from registered commodities
                for (int c = 0; c < market.RegisteredCommodities.Count; c++)
                {
                    if (market.TryGetRecord(market.RegisteredCommodities[c], out var rec))
                    {
                        totalTransactionSilver += (rec.DailySupply * 30f * rec.LastSpotPrice * 0.15f);
                    }
                }
            }

            float nominalTariff = totalTransactionSilver * policy.RatePercentage;
            float collectedSilver = nominalTariff * averageReach * complianceRate * collectionEfficiency * (1.0f - corruptionLeakage);

            if (collectedSilver > 0f)
            {
                polity.TreasurySilverDeben += collectedSilver;

                var record = new TaxAssessmentRecord
                {
                    KingdomId = polity.KingdomId,
                    ObligationType = TaxObligationType.MarketTransactionTariff,
                    AssessableTaxBase = totalTransactionSilver,
                    NominalTaxAssessed = nominalTariff,
                    AdministrativeReachFactor = averageReach,
                    ComplianceRate = complianceRate,
                    CollectionEfficiency = collectionEfficiency,
                    CorruptionLeakageRatio = corruptionLeakage,
                    ActualCollectedAmount = collectedSilver,
                    AssessmentDate = currentDate
                };
                polity.AddTaxAssessment(record);
            }
        }

        private void AssessMiningRoyalties(
            PolityState polity,
            IReadOnlyCollection<SettlementState> settlements,
            IList<ResourceDeposit> resources,
            TaxObligationPolicy policy,
            float collectionEfficiency,
            float complianceRate,
            float corruptionLeakage,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            if (resources == null || resources.Count == 0 || settlements == null) return;

            bool scopeToOwnedTerritories = HasActivePolicyId(polity, "policy.village_tithes");
            float totalExtractedTons = 0f;
            for (int r = 0; r < resources.Count; r++)
            {
                if (!scopeToOwnedTerritories || IsTerritoryOwnedByKingdom(settlements, polity.KingdomId, resources[r].TerritoryId))
                {
                    totalExtractedTons += resources[r].TotalExtractedTons;
                }
            }

            float assessableExtractedTons = totalExtractedTons;
            if (scopeToOwnedTerritories)
            {
                float previousAssessed = _lastAssessedMiningTonsByKingdom.TryGetValue(polity.KingdomId, out float prev) ? prev : 0f;
                if (totalExtractedTons < previousAssessed) previousAssessed = 0f;
                assessableExtractedTons = totalExtractedTons - previousAssessed;
                _lastAssessedMiningTonsByKingdom[polity.KingdomId] = totalExtractedTons;
            }

            if (assessableExtractedTons <= policy.ExemptionThreshold) return;

            float assessableOre = assessableExtractedTons - policy.ExemptionThreshold;
            float nominalRoyaltySilver = assessableOre * policy.RatePercentage * 4.0f; // 4 deben / ton baseline
            float reach = 0.70f; // Mining frontiers are distant from the capital
            float collectedSilver = nominalRoyaltySilver * reach * complianceRate * collectionEfficiency * (1.0f - corruptionLeakage);

            if (collectedSilver > 0f)
            {
                polity.TreasurySilverDeben += collectedSilver;

                var record = new TaxAssessmentRecord
                {
                    KingdomId = polity.KingdomId,
                    ObligationType = TaxObligationType.ResourceExtractionRoyalty,
                    AssessableTaxBase = assessableExtractedTons,
                    NominalTaxAssessed = nominalRoyaltySilver,
                    AdministrativeReachFactor = reach,
                    ComplianceRate = complianceRate,
                    CollectionEfficiency = collectionEfficiency,
                    CorruptionLeakageRatio = corruptionLeakage,
                    ActualCollectedAmount = collectedSilver,
                    AssessmentDate = currentDate
                };
                polity.AddTaxAssessment(record);
            }
        }

        private static bool HasActivePolicyId(PolityState polity, string policyId)
        {
            if (polity?.ActivePolicies == null) return false;
            for (int i = 0; i < polity.ActivePolicies.Count; i++)
            {
                if (polity.ActivePolicies[i].Identifier == policyId) return true;
            }
            return false;
        }

        private static bool IsTerritoryOwnedByKingdom(
            IReadOnlyCollection<SettlementState> settlements,
            uint kingdomId,
            ushort territoryId)
        {
            if (settlements == null) return false;
            foreach (var settlement in settlements)
            {
                if (settlement.KingdomId == kingdomId && settlement.TerritoryId == territoryId)
                    return true;
            }
            return false;
        }

        private void AssessPropertyTax(
            PolityState polity,
            IReadOnlyCollection<SettlementState> settlements,
            TaxObligationPolicy policy,
            float collectionEfficiency,
            float complianceRate,
            float corruptionLeakage,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            float assessablePropertySilver = 200f; // Wealthy estates & workshop enterprises
            float nominalTax = assessablePropertySilver * policy.RatePercentage;
            float collectedSilver = nominalTax * 0.90f * complianceRate * collectionEfficiency * (1.0f - corruptionLeakage);

            if (collectedSilver > 0f)
            {
                polity.TreasurySilverDeben += collectedSilver;

                var record = new TaxAssessmentRecord
                {
                    KingdomId = polity.KingdomId,
                    ObligationType = TaxObligationType.PropertySilverTax,
                    AssessableTaxBase = assessablePropertySilver,
                    NominalTaxAssessed = nominalTax,
                    AdministrativeReachFactor = 0.90f,
                    ComplianceRate = complianceRate,
                    CollectionEfficiency = collectionEfficiency,
                    CorruptionLeakageRatio = corruptionLeakage,
                    ActualCollectedAmount = collectedSilver,
                    AssessmentDate = currentDate
                };
                polity.AddTaxAssessment(record);
            }
        }

        #endregion

        #region Monthly Cadence: Budget Disbursement & Opportunity Costs

        /// <summary>
        /// Monthly execution: Allocates treasury silver across competing public sectors.
        /// Enforces real opportunity costs: spending more on military leaves less for infrastructure and education.
        /// Unpaid officials suffer loyalty decay and experience corruption spikes.
        /// </summary>
        public void ExecuteMonthlyBudgetDisbursement(
            IDictionary<uint, PolityState> polities,
            IList<GovernmentInstitution> institutions,
            IList<IndividualAgentState> agents,
            IList<MilitaryFormation> formations,
            IList<ResearchProject> researchProjects,
            IList<ProjectState> publicProjects,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            IList<TechnologyState> technologies = null)
        {
            if (polities == null || polities.Count == 0) return;

            foreach (var polity in polities.Values)
            {
                uint kingdomId = polity.KingdomId;
                float availableSilver = polity.TreasurySilverDeben;
                if (availableSilver <= 0f)
                {
                    // Deficit / Insolvent state: Officials unpaid, corruption spikes
                    HandleTreasuryInsolvency(polity, institutions, agents, formations);
                    continue;
                }

                var budget = polity.Budget;
                budget.NormalizeShares();

                // 1. Civil Administration Disbursement
                float adminBudget = availableSilver * budget.AdministrationShare;
                float adminExpended = 0f;

                for (int i = 0; i < institutions.Count; i++)
                {
                    var inst = institutions[i];
                    if (inst.KingdomId != kingdomId) continue;

                    float cost = inst.MonthlyMaintenanceCostSilver;
                    if (adminExpended + cost <= adminBudget)
                    {
                        inst.AllocatedMonthlyBudgetSilver = cost;
                        adminExpended += cost;
                    }
                    else
                    {
                        float partial = Math.Max(0f, adminBudget - adminExpended);
                        inst.AllocatedMonthlyBudgetSilver = partial;
                        adminExpended += partial;
                    }
                }

                // Official salaries
                for (int a = 0; a < agents.Count; a++)
                {
                    var agent = agents[a];
                    if (agent.KingdomId != kingdomId || agent.AffiliatedInstitutionId == 0) continue;

                    float salary = Math.Max(1.0f, agent.MonthlySalarySilverDeben);
                    if (adminExpended + salary <= adminBudget)
                    {
                        agent.WealthSilverDeben += salary;
                        agent.Loyalty = Math.Min(1.0f, agent.Loyalty + 0.05f);
                        adminExpended += salary;
                    }
                    else
                    {
                        // Underpaid official: loyalty declines, corruption tendency increases
                        agent.Loyalty = Math.Max(0.10f, agent.Loyalty - 0.15f);
                        agent.CorruptionTendency = Math.Min(1.0f, agent.CorruptionTendency + 0.10f);
                    }
                }
                budget.LastAdministrationExpended = adminExpended;

                // 2. Military Defense Disbursement
                float militaryBudget = availableSilver * budget.MilitaryShare;
                float militaryExpended = 0f;
                for (int f = 0; f < formations.Count; f++)
                {
                    var form = formations[f];
                    if (form.KingdomId != kingdomId) continue;

                    float stipendCost = form.TrainedSoldiersCount * 0.05f; // 0.05 silver per soldier/mo
                    if (militaryExpended + stipendCost <= militaryBudget)
                    {
                        form.TrainingReadiness = Math.Min(1.0f, form.TrainingReadiness + 0.02f);
                        militaryExpended += stipendCost;

                        // Surplus military funds drill equipment & training, capped by formation size and skipped once ready
                        float surplusBudget = militaryBudget - militaryExpended;
                        if (surplusBudget > 0f && form.TrainingReadiness < 0.99f)
                        {
                            float headcountCap = Math.Max(2.0f, form.TotalHeadcount * form.TotalHeadcount * 0.004f);
                            float drillSpend = Math.Min(surplusBudget * 0.20f, headcountCap);
                            form.TrainingReadiness = Math.Min(1.0f, form.TrainingReadiness + (drillSpend * 0.001f));
                            militaryExpended += drillSpend;
                        }
                    }
                }
                budget.LastMilitaryExpended = militaryExpended;

                // 3. Infrastructure & Public Works Disbursement
                float infraBudget = availableSilver * budget.InfrastructureShare;
                float infraExpended = 0f;
                if (publicProjects != null)
                {
                    for (int p = 0; p < publicProjects.Count; p++)
                    {
                        var proj = publicProjects[p];
                        if (proj.Stage != ProjectLifecycleStage.Construction) continue;

                        float fundingNeeded = Math.Min(infraBudget - infraExpended, 120f);
                        if (fundingNeeded > 0f)
                        {
                            proj.PledgedCapital += fundingNeeded;
                            infraExpended += fundingNeeded;
                        }
                    }
                }
                budget.LastInfrastructureExpended = infraExpended;

                // 4. Education & Scribal Training Disbursement (requires an active Scribal Chancery institution)
                float eduBudget = availableSilver * budget.EducationShare;
                float eduExpended = 0f;
                bool hasEducationInstitution = false;
                if (institutions != null)
                {
                    for (int i = 0; i < institutions.Count; i++)
                    {
                        var inst = institutions[i];
                        if (inst.KingdomId == kingdomId &&
                            inst.Category == InstitutionCategory.ScribalChanceryAndArchives)
                        {
                            hasEducationInstitution = true;
                            break;
                        }
                    }
                }
                if (hasEducationInstitution && eduBudget > 0f)
                {
                    eduExpended = Math.Min(eduBudget, 30f);
                    // Boost education progress of apprentice scribes
                    for (int a = 0; a < agents.Count; a++)
                    {
                        var agent = agents[a];
                        if (agent.KingdomId == kingdomId && agent.Profession == ProfessionCategory.SpecialistScribeAdministrator)
                        {
                            agent.AdvanceTraining(0.10f * (eduExpended / 30f));
                        }
                    }
                }
                budget.LastEducationExpended = eduExpended;

                // 5. Research & Knowledge Disbursement
                float resBudget = availableSilver * budget.ResearchShare;
                float resExpended = 0f;
                if (researchProjects != null && researchProjects.Count > 0)
                {
                    for (int r = 0; r < researchProjects.Count; r++)
                    {
                        var proj = researchProjects[r];
                        if (proj.IsCompleted) continue;

                        if (technologies != null)
                        {
                            TechnologyState reqT = null;
                            for (int t = 0; t < technologies.Count; t++)
                            {
                                if (technologies[t].TechnologyId == proj.ProjectId && technologies[t].KingdomId == kingdomId)
                                {
                                    reqT = technologies[t];
                                    break;
                                }
                            }
                            if (reqT != null && !reqT.ArePrerequisitesMet(technologies)) continue;
                        }

                        float fund = Math.Min(resBudget - resExpended, 20f);
                        if (fund > 0f)
                        {
                            proj.AdvanceProgress(fund * 0.5f, fund * 0.5f);
                            resExpended += fund;
                        }
                    }
                }
                budget.LastResearchExpended = resExpended;

                // 6. Emergency Grain Relief Check
                float reliefExpended = 0f;
                bool isGuidedRelief = HasActivePolicyId(polity, "policy.village_tithes");
                float reliefDiscontentThreshold = isGuidedRelief ? 0.55f : 0.40f;
                float reliefGranaryFloor = isGuidedRelief ? 120f : 50f;
                if (polity.PublicDiscontent > reliefDiscontentThreshold && polity.GranaryGrainTons > reliefGranaryFloor)
                {
                    float reliefGrainTons = isGuidedRelief
                        ? Math.Min(polity.GranaryGrainTons * 0.05f, 15f)
                        : Math.Min(polity.GranaryGrainTons * 0.20f, 100f);
                    polity.GranaryGrainTons -= reliefGrainTons;
                    polity.PublicDiscontent = Math.Max(0.05f, polity.PublicDiscontent - 0.25f);
                    reliefExpended = reliefGrainTons * 0.5f; // Equivalent value
                }
                budget.LastEmergencyReliefExpended = reliefExpended;

                // Deduct total actual silver expenditure from treasury
                float totalSilverSpent = adminExpended + militaryExpended + infraExpended + eduExpended + resExpended;
                polity.TreasurySilverDeben = Math.Max(0f, polity.TreasurySilverDeben - totalSilverSpent);
            }
        }

        private void HandleTreasuryInsolvency(
            PolityState polity,
            IList<GovernmentInstitution> institutions,
            IList<IndividualAgentState> agents,
            IList<MilitaryFormation> formations)
        {
            polity.PublicDiscontent = Math.Min(1.0f, polity.PublicDiscontent + 0.15f);
            polity.Stability = Math.Max(0.10f, polity.Stability - 0.10f);

            // Penalize institutions
            for (int i = 0; i < institutions.Count; i++)
            {
                var inst = institutions[i];
                if (inst.KingdomId != polity.KingdomId) continue;
                inst.AllocatedMonthlyBudgetSilver = 0f;
                inst.CorruptionLevel = Math.Min(1.0f, inst.CorruptionLevel + 0.10f);
                inst.OperationalEfficiency = Math.Max(0.10f, inst.OperationalEfficiency * 0.5f);
            }

            // Penalize officials
            for (int a = 0; a < agents.Count; a++)
            {
                var agent = agents[a];
                if (agent.KingdomId != polity.KingdomId || agent.AffiliatedInstitutionId == 0) continue;
                agent.Loyalty = Math.Max(0.10f, agent.Loyalty - 0.20f);
                agent.CorruptionTendency = Math.Min(1.0f, agent.CorruptionTendency + 0.15f);
            }

            // Penalize military
            for (int f = 0; f < formations.Count; f++)
            {
                var form = formations[f];
                if (form.KingdomId != polity.KingdomId) continue;
                form.TrainingReadiness = Math.Max(0.20f, form.TrainingReadiness * 0.85f);
            }
        }

        #endregion

        #region Monthly Cadence: State Capacity & Stability Recalculation

        /// <summary>
        /// Monthly execution: Dynamically recomputes the multidimensional StateCapacity profile
        /// and updates Political Stability and Legitimacy based on real simulation feedback.
        /// Zero allocations.
        /// </summary>
        public void ExecuteMonthlyCapacityAndStability(
            IDictionary<uint, PolityState> polities,
            IReadOnlyCollection<SettlementState> settlements,
            IList<GovernmentInstitution> institutions,
            IReadOnlyCollection<IndividualAgentState> agents,
            IReadOnlyCollection<MilitaryFormation> formations,
            IList<ProjectState> publicProjects,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (polities == null || polities.Count == 0) return;

            foreach (var polity in polities.Values)
            {
                uint kingdomId = polity.KingdomId;
                var structure = polity.Structure;

                // 1. Gather Staffing & Institution Stats
                int totalInstitutions = 0;
                float sumEfficiency = 0f;
                float sumCorruption = 0f;
                int totalOfficials = 0;
                float sumOfficialSkill = 0f;

                for (int i = 0; i < institutions.Count; i++)
                {
                    var inst = institutions[i];
                    if (inst.KingdomId != kingdomId) continue;

                    totalInstitutions++;
                    sumEfficiency += inst.OperationalEfficiency;
                    sumCorruption += inst.CorruptionLevel;

                    // Evaluate assigned chief official
                    if (inst.ChiefOfficialAgentId > 0)
                    {
                        foreach (var ag in agents)
                        {
                            if (ag.AgentId == inst.ChiefOfficialAgentId)
                            {
                                totalOfficials++;
                                sumOfficialSkill += (byte)ag.SkillTier;
                                break;
                            }
                        }
                    }
                    totalOfficials += inst.StaffAgentIds.Count;
                }

                float avgEfficiency = totalInstitutions > 0 ? (sumEfficiency / totalInstitutions) : 0.40f;
                float avgCorruption = totalInstitutions > 0 ? (sumCorruption / totalInstitutions) : 0.10f;
                polity.AverageCorruption = avgCorruption;

                // 2. Population Count & Administrative Overload Check
                long totalCitizens = 0;
                foreach (var s in settlements)
                {
                    if (s.KingdomId == kingdomId)
                        totalCitizens += s.TotalPopulation;
                }

                float overloadPenalty = 0f;
                if (structure != null && totalOfficials > 0)
                {
                    float citizensPerOfficial = totalCitizens / (float)totalOfficials;
                    if (citizensPerOfficial > structure.AdministrativeOverloadThreshold)
                    {
                        overloadPenalty = Math.Min(0.40f, (citizensPerOfficial - structure.AdministrativeOverloadThreshold) / 2000f);
                    }
                }
                else
                {
                    overloadPenalty = 0.30f; // Lack of officials
                }

                // 3. Compute Multidimensional State Capacity
                var cap = new StateCapacity();

                // Administrative Capacity
                cap.AdministrativeCapacity = Math.Clamp(avgEfficiency * (1.0f - overloadPenalty) * (structure?.CentralizationIndex ?? 0.8f), 0.10f, 1.50f);

                // Fiscal Capacity
                float budgetSolvency = Math.Clamp(polity.TreasurySilverDeben / 1000f, 0.20f, 1.50f);
                cap.FiscalCapacity = Math.Clamp(cap.AdministrativeCapacity * 0.7f + budgetSolvency * 0.3f, 0.10f, 1.50f);

                // Military Capacity
                float militaryEquipScore = 0.5f;
                int formationCount = 0;
                foreach (var f in formations)
                {
                    if (f.KingdomId == kingdomId)
                    {
                        formationCount++;
                        militaryEquipScore += f.TrainingReadiness;
                    }
                }
                if (formationCount > 0) militaryEquipScore /= formationCount;
                cap.MilitaryCapacity = Math.Clamp(militaryEquipScore * cap.AdministrativeCapacity, 0.10f, 1.50f);

                // Infrastructure Capacity
                float infraScore = 0.5f;
                if (publicProjects != null)
                {
                    for (int p = 0; p < publicProjects.Count; p++)
                    {
                        if (publicProjects[p].Stage == ProjectLifecycleStage.ActiveOperation)
                            infraScore += 0.20f;
                    }
                }
                cap.InfrastructureCapacity = Math.Clamp(infraScore, 0.20f, 2.0f);

                // Economic Capacity (Market development)
                cap.EconomicCapacity = Math.Clamp(cap.InfrastructureCapacity * 0.6f + cap.FiscalCapacity * 0.4f, 0.20f, 1.50f);

                // Educational & Knowledge Capacity
                cap.EducationalCapacity = Math.Clamp(polity.Budget.LastEducationExpended > 0 ? 0.8f : 0.4f, 0.20f, 1.50f);
                cap.KnowledgeCapacity = Math.Clamp(polity.Budget.LastResearchExpended > 0 ? 0.8f : 0.3f, 0.20f, 1.50f);

                // Diplomatic Capacity
                cap.DiplomaticCapacity = Math.Clamp(cap.AdministrativeCapacity * 0.5f + (polity.Legitimacy * 0.5f), 0.20f, 1.50f);

                polity.Capacity = cap;

                // 4. Update Political Stability & Legitimacy
                float foodSatisfaction = Math.Clamp(polity.GranaryGrainTons / 500f, 0.20f, 1.20f);
                float taxBurdenPenalty = 0f;
                for (int t = 0; t < polity.TaxPolicies.Count; t++)
                {
                    if (polity.TaxPolicies[t].RatePercentage > 0.25f)
                    {
                        taxBurdenPenalty += (polity.TaxPolicies[t].RatePercentage - 0.25f) * 1.5f;
                    }
                }

                float targetStability = Math.Clamp(
                    (structure?.BaselineLegitimacy ?? 0.8f) * 0.30f +
                    foodSatisfaction * 0.35f +
                    cap.MilitaryCapacity * 0.20f +
                    cap.AdministrativeCapacity * 0.15f -
                    taxBurdenPenalty -
                    (avgCorruption * 0.3f),
                    0.05f, 1.0f);

                float targetLegitimacy = Math.Clamp(
                    (structure?.BaselineLegitimacy ?? 0.85f) * 0.50f +
                    (targetStability * 0.30f) +
                    (foodSatisfaction * 0.20f) -
                    (taxBurdenPenalty * 0.5f),
                    0.10f, 1.0f);

                float targetDiscontent = Math.Clamp(
                    (1.0f - targetStability) * 0.5f +
                    taxBurdenPenalty * 0.6f +
                    (avgCorruption * 0.3f),
                    0.05f, 1.0f);

                // Smooth dampening towards target
                polity.Stability = (float)Math.Round(polity.Stability * 0.80f + targetStability * 0.20f, 3);
                polity.Legitimacy = (float)Math.Round(polity.Legitimacy * 0.85f + targetLegitimacy * 0.15f, 3);
                polity.PublicDiscontent = (float)Math.Round(polity.PublicDiscontent * 0.70f + targetDiscontent * 0.30f, 3);
            }
        }

        #endregion
    }
}
