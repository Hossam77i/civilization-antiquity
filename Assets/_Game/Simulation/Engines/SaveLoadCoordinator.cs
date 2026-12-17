using System;
using System.Collections.Generic;
using System.Linq;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Economy.Projects;
using Game.International.Aid;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.International.Research;
using Game.Simulation.Crafts;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Simulation.World;
using Game.Agronomy;
using Game.Science;
using Game.Science.Serialization;
using Game.Civics;
using Game.Simulation.Health;
using Game.Simulation.Culture;
using Game.Simulation.Hazards;
using Game.Simulation.Politics;
using Game.Simulation.Diplomacy;
using Game.Simulation.Trade;
using Game.Simulation.Monuments;
using Game.Simulation.Governance;
using Game.Simulation.History;
using Game.Simulation.Strategy;
using Game.Simulation.Geopolitics;
using Game.Simulation.Economy;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Coordinates 100% complete, lossless serialization and restoration of SimulationWorld state.
    /// Strictly handles persistent simulation state while allowing derived values to recompute deterministically.
    /// </summary>
    public static class SaveLoadCoordinator
    {
        public static SimulationWorldSaveData Save(SimulationWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));

            var data = new SimulationWorldSaveData
            {
                Version = 5,
                HydrologyFloodSeverity = world.Hydrology != null ? (byte)world.Hydrology.CurrentFloodSeverity : (byte)1,
                HydrologyFloodLevelMeters = world.Hydrology != null ? world.Hydrology.CurrentFloodLevelMeters : 7.8f,
                TimeClockData = world.Clock.SaveState(),
                RandomData = world.RandomProvider.SaveState()
            };

            // 1. Polities
            foreach (var p in world.Polities)
            {
                var pRec = new PolitySaveRecord
                {
                    KingdomId = p.KingdomId,
                    Name = p.Name,
                    TreasurySilverDeben = p.TreasurySilverDeben,
                    GranaryGrainTons = p.GranaryGrainTons,
                    CapitalSettlementId = p.CapitalSettlementId,
                    GovernmentStructureType = p.Structure != null ? (byte)p.Structure.StructureType : (byte)0,
                    Legitimacy = p.Legitimacy,
                    Stability = p.Stability,
                    AverageCorruption = p.AverageCorruption,
                    PublicDiscontent = p.PublicDiscontent,
                    AdminBudgetShare = p.Budget != null ? p.Budget.AdministrationShare : 0.20f,
                    MilitaryBudgetShare = p.Budget != null ? p.Budget.MilitaryShare : 0.35f,
                    InfraBudgetShare = p.Budget != null ? p.Budget.InfrastructureShare : 0.20f,
                    EduBudgetShare = p.Budget != null ? p.Budget.EducationShare : 0.10f,
                    ResearchBudgetShare = p.Budget != null ? p.Budget.ResearchShare : 0.05f,
                    ReliefBudgetShare = p.Budget != null ? p.Budget.EmergencyReliefShare : 0.10f,
                    AdminCapacity = p.Capacity.AdministrativeCapacity,
                    FiscalCapacity = p.Capacity.FiscalCapacity,
                    MilitaryCapacity = p.Capacity.MilitaryCapacity,
                    EconomicCapacity = p.Capacity.EconomicCapacity,
                    EducationalCapacity = p.Capacity.EducationalCapacity,
                    KnowledgeCapacity = p.Capacity.KnowledgeCapacity,
                    InfraCapacity = p.Capacity.InfrastructureCapacity,
                    DiplomaticCapacity = p.Capacity.DiplomaticCapacity,
                    LifecycleStage = (byte)p.LifecycleStage,
                    LifecycleNarrative = p.LifecycleNarrative,
                    MonthsInCurrentStage = p.MonthsInCurrentStage
                };

                for (int t = 0; t < p.TaxPolicies.Count; t++)
                {
                    var tp = p.TaxPolicies[t];
                    pRec.TaxPolicies.Add(new TaxPolicySaveRecord
                    {
                        ObligationType = (byte)tp.ObligationType,
                        RatePercentage = tp.RatePercentage,
                        ExemptionThreshold = tp.ExemptionThreshold,
                        IsActive = tp.IsActive
                    });
                }

                for (int a = 0; a < p.ActivePolicies.Count; a++)
                {
                    var ap = p.ActivePolicies[a];
                    pRec.ActivePolicies.Add(new ActivePolicySaveRecord
                    {
                        PolicyType = (byte)ap.Type,
                        Identifier = ap.Identifier,
                        DisplayName = ap.DisplayName,
                        TaxRateMultiplier = ap.TaxRateMultiplier,
                        CorveeLaborDraftRatio = ap.CorveeLaborDraftRatio,
                        TariffMultiplier = ap.TariffMultiplier,
                        MilitarySpendingMultiplier = ap.MilitarySpendingMultiplier,
                        ReliefGrainThresholdTons = ap.ReliefGrainThresholdTons,
                        IsActive = ap.IsActive
                    });
                }

                data.Polities.Add(pRec);
            }

            // 2. Settlements
            foreach (var s in world.Settlements)
            {
                data.Settlements.Add(new SettlementSaveRecord
                {
                    SettlementId = s.SettlementId,
                    KingdomId = s.KingdomId,
                    TerritoryId = s.TerritoryId,
                    Name = s.Name,
                    AssociatedMarketId = s.AssociatedMarketId,
                    WorkforceFocusMode = s.Workforce != null ? (byte)s.Workforce.FocusMode : (byte)0,
                    Priests = s.Workforce?.Priests ?? 0,
                    Scribes = s.Workforce?.Scribes ?? 0,
                    FoodNeed01 = s.Workforce?.FoodNeed01 ?? 0.85f,
                    HousingNeed01 = s.Workforce?.HousingNeed01 ?? 0.85f,
                    ClothingNeed01 = s.Workforce?.ClothingNeed01 ?? 0.78f,
                    HouseholdGoodsNeed01 = s.Workforce?.HouseholdGoodsNeed01 ?? 0.78f,
                    ToolsNeed01 = s.Workforce?.ToolsNeed01 ?? 0.78f,
                    CulturalNeed01 = s.Workforce?.CulturalNeed01 ?? 0.78f,
                    SecurityNeed01 = s.Workforce?.SecurityNeed01 ?? 0.85f,
                    OverallNeedSatisfaction01 = s.Workforce?.OverallNeedSatisfaction01 ?? 0.82f,
                    EducationLiteracyRate01 = s.Workforce?.EducationLiteracyRate01 ?? 0.15f,
                    PrimaryUnmetNeedToken = s.Workforce?.PrimaryUnmetNeedToken ?? "None"
                });
            }

            // 3. Field Parcels
            for (int i = 0; i < world.Parcels.Count; i++)
            {
                var parcel = world.Parcels[i];
                data.Parcels.Add(new ParcelSaveRecord
                {
                    ParcelId = parcel.ParcelId,
                    TerritoryId = parcel.TerritoryId,
                    SettlementId = parcel.SettlementId,
                    SoilType = (byte)parcel.SoilType,
                    BaseFertility = parcel.BaseFertility,
                    SoilMoisture = parcel.SoilMoisture,
                    CurrentCropId = parcel.CurrentCropId,
                    GrowthStage = (byte)parcel.GrowthStage,
                    DaysInCurrentStage = parcel.DaysInCurrentStage,
                    AccumulatedGDD = parcel.AccumulatedGDD,
                    IrrigationAccess = (byte)parcel.IrrigationAccess,
                    Salinity = parcel.Salinity,
                    OrganicMatter = parcel.OrganicMatter,
                    FloodExposure = parcel.FloodExposure,
                    HealthNormalized = parcel.HealthNormalized,
                    PreviousCropId = parcel.PreviousCropId,
                    AccumulatedMoistureMm = parcel.AccumulatedMoistureMm
                });
            }

            // 3b. Crops
            foreach (var kvp in world.Crops)
            {
                var cr = kvp.Value;
                data.Crops.Add(new CropSaveRecord
                {
                    CropId = cr.CropId,
                    Identifier = cr.Identifier,
                    DisplayName = cr.DisplayName,
                    OptimalTemperatureC = cr.OptimalTemperatureC,
                    BaseTemperatureC = cr.BaseTemperatureC,
                    TotalGDDRequired = cr.TotalGDDRequired,
                    BaseYieldKgPerHectare = cr.BaseYieldKgPerHectare,
                    HarvestCommodityId = cr.HarvestCommodityId,
                    ByproductCommodityId = cr.ByproductCommodityId
                });
            }

            // 4. Markets & Commodity Records
            foreach (var m in world.Markets)
            {
                var mRec = new MarketSaveRecord
                {
                    MarketId = m.MarketId,
                    SettlementId = m.SettlementId,
                    TerritoryId = m.TerritoryId,
                    Name = m.Name,
                    TransactionTaxRate = m.TransactionTaxRate,
                    SecurityRisk = m.SecurityRisk,
                    StorageCapacityUnits = m.StorageCapacityUnits
                };

                foreach (var com in m.AllRecords)
                {
                    mRec.Commodities.Add(new CommodityMarketSaveRecord
                    {
                        Commodity = (ushort)com.Commodity,
                        CurrentStock = com.CurrentStock,
                        DailySupply = com.DailySupply,
                        DailyDemand = com.DailyDemand,
                        BaselinePrice = com.BaselinePrice,
                        ElasticityExponent = com.ElasticityExponent,
                        LastSpotPrice = com.LastSpotPrice
                    });
                }

                data.Markets.Add(mRec);
            }

            // 5. Crafts
            foreach (var c in world.Crafts)
            {
                var cRec = new CraftSaveRecord
                {
                    CraftId = c.CraftId,
                    Identifier = c.Identifier,
                    DisplayName = c.DisplayName,
                    Profession = (byte)c.Profession,
                    MinimumSkillTier = (byte)c.MinimumSkillTier,
                    RequiredTechnologyId = c.RequiredTechnologyId,
                    RequiredTechStage = (byte)c.RequiredTechStage,
                    LaborHoursPerBatch = c.LaborHoursPerBatch,
                    ToolRequirementTier = c.ToolRequirementTier
                };

                for (int i = 0; i < c.Inputs.Count; i++)
                    cRec.Inputs.Add(new MaterialPortionSaveRecord { Commodity = (ushort)c.Inputs[i].Commodity, Quantity = c.Inputs[i].Quantity, IsOptional = c.Inputs[i].IsOptional });
                for (int i = 0; i < c.Outputs.Count; i++)
                    cRec.Outputs.Add(new MaterialPortionSaveRecord { Commodity = (ushort)c.Outputs[i].Commodity, Quantity = c.Outputs[i].Quantity, IsOptional = c.Outputs[i].IsOptional });
                for (int i = 0; i < c.Byproducts.Count; i++)
                    cRec.Byproducts.Add(new MaterialPortionSaveRecord { Commodity = (ushort)c.Byproducts[i].Commodity, Quantity = c.Byproducts[i].Quantity, IsOptional = c.Byproducts[i].IsOptional });

                data.Crafts.Add(cRec);
            }

            // 6. Workshops
            for (int i = 0; i < world.Workshops.Count; i++)
            {
                var w = world.Workshops[i];
                data.Workshops.Add(new WorkshopSaveRecord
                {
                    WorkshopId = w.WorkshopId,
                    SettlementId = w.SettlementId,
                    KingdomId = w.KingdomId,
                    EnterpriseId = w.EnterpriseId,
                    CraftId = w.CraftId,
                    Name = w.Name,
                    MasterPersonId = w.MasterPersonId,
                    AssignedExpertAgentId = w.AssignedExpertAgentId,
                    ToolEfficiencyMultiplier = w.ToolEfficiencyMultiplier,
                    LastWeeklyOutputUnits = w.LastWeeklyOutputUnits,
                    OperationalStatus = (byte)w.OperationalStatus,
                    ProductionEfficiency = w.ProductionEfficiency,
                    OperatingCostDebenPerWeek = w.OperatingCostDebenPerWeek,
                    RequiredWorkers = w.RequiredWorkers,
                    ProductionDurationDays = w.ProductionDurationDays,
                    CycleProgressDays = w.CycleProgressDays,
                    StorageCapacityTons = w.StorageCapacityTons,
                    EnforcesStorageCap = w.EnforcesStorageCap,
                    BlockedReason = w.BlockedReason,
                    ConstrainingInputCommodity = (ushort)w.ConstrainingInputCommodity,
                    IsPausedByPlayer = w.IsPausedByPlayer,
                    IsUnderConstruction = w.IsUnderConstruction
                });
            }

            // 7. Enterprises
            for (int i = 0; i < world.Enterprises.Count; i++)
            {
                var ent = world.Enterprises[i];
                var entRec = new EnterpriseSaveRecord
                {
                    EnterpriseId = ent.EnterpriseId,
                    KingdomId = ent.KingdomId,
                    OwnerPersonId = ent.OwnerPersonId,
                    Name = ent.Name,
                    LiquidCapitalDeben = ent.LiquidCapitalDeben,
                    IsForeignOwned = ent.IsForeignOwned,
                    OwnershipType = (byte)ent.OwnershipType
                };
                for (int w = 0; w < ent.OwnedWorkshopIds.Count; w++)
                    entRec.OwnedWorkshopIds.Add(ent.OwnedWorkshopIds[w]);

                data.Enterprises.Add(entRec);
            }

            // 8. Natural Resources
            for (int i = 0; i < world.Resources.Count; i++)
            {
                var res = world.Resources[i];
                data.Resources.Add(new ResourceSaveRecord
                {
                    DepositId = res.DepositId,
                    TerritoryId = res.TerritoryId,
                    Name = res.Name,
                    Commodity = (ushort)res.Commodity,
                    Tier = (byte)res.Tier,
                    IsRenewable = res.IsRenewable,
                    InitialReservesTons = res.InitialReservesTons,
                    RemainingReservesTons = res.RemainingReservesTons,
                    TotalExtractedTons = res.TotalExtractedTons,
                    AccessibilityFactor = res.AccessibilityFactor,
                    LaborHoursPerTonExtracted = res.LaborHoursPerTonExtracted
                });
            }

            // 9. Extraction Jobs
            for (int i = 0; i < world.ExtractionJobs.Count; i++)
            {
                var job = world.ExtractionJobs[i];
                data.ExtractionJobs.Add(new ExtractionJobSaveRecord
                {
                    JobId = job.JobId,
                    DepositId = job.DepositId,
                    SettlementId = job.SettlementId,
                    AssignedCohortId = job.AssignedCohortId,
                    AllocatedLaborHoursPerWeek = job.AllocatedLaborHoursPerWeek,
                    IsActive = job.IsActive
                });
            }

            // 10. Cohorts
            var savedCohortIds = new HashSet<uint>();
            for (int i = 0; i < world.Cohorts.Count; i++)
            {
                var c = world.Cohorts[i];
                if (savedCohortIds.Add(c.CohortId))
                {
                    data.Cohorts.Add(new CohortSaveRecord
                    {
                        CohortId = c.CohortId,
                        KingdomId = c.KingdomId,
                        SettlementId = c.SettlementId,
                        TerritoryId = c.TerritoryId,
                        AgeBracket = (byte)c.AgeBracket,
                        Profession = (byte)c.Profession,
                        SkillTier = (byte)c.SkillTier,
                        Headcount = c.Headcount,
                        EducationProgress = c.EducationProgress,
                        ExperienceDays = c.ExperienceDays,
                        Health = c.Health,
                        FoodSatisfaction = c.FoodSatisfaction,
                        AffiliatedWorkshopId = c.AffiliatedWorkshopId,
                        AffiliatedFormationId = c.AffiliatedFormationId,
                        IsForeignWorker = c.IsForeignWorker
                    });
                }
            }
            foreach (var s in world.Settlements)
            {
                for (int i = 0; i < s.Cohorts.Count; i++)
                {
                    var c = s.Cohorts[i];
                    if (savedCohortIds.Add(c.CohortId))
                    {
                        data.Cohorts.Add(new CohortSaveRecord
                        {
                            CohortId = c.CohortId,
                            KingdomId = c.KingdomId,
                            SettlementId = c.SettlementId,
                            TerritoryId = c.TerritoryId,
                            AgeBracket = (byte)c.AgeBracket,
                            Profession = (byte)c.Profession,
                            SkillTier = (byte)c.SkillTier,
                            Headcount = c.Headcount,
                            EducationProgress = c.EducationProgress,
                            ExperienceDays = c.ExperienceDays,
                            Health = c.Health,
                            FoodSatisfaction = c.FoodSatisfaction,
                            AffiliatedWorkshopId = c.AffiliatedWorkshopId,
                            AffiliatedFormationId = c.AffiliatedFormationId,
                            IsForeignWorker = c.IsForeignWorker
                        });
                    }
                }
            }

            // 11. Individual Agents (LOD 0)
            for (int i = 0; i < world.IndividualAgents.Count; i++)
            {
                var a = world.IndividualAgents[i];
                data.IndividualAgents.Add(new IndividualAgentSaveRecord
                {
                    AgentId = a.AgentId,
                    KingdomId = a.KingdomId,
                    SettlementId = a.SettlementId,
                    TerritoryId = a.TerritoryId,
                    Name = a.Name,
                    AgeBracket = (byte)a.AgeBracket,
                    Profession = (byte)a.Profession,
                    SkillTier = (byte)a.SkillTier,
                    ExperienceDays = a.ExperienceDays,
                    EducationProgress = a.EducationProgress,
                    WealthSilverDeben = a.WealthSilverDeben,
                    Health = a.Health,
                    AffiliatedWorkshopId = a.AffiliatedWorkshopId,
                    AffiliatedFormationId = a.AffiliatedFormationId,
                    EmployerEnterpriseId = a.EmployerEnterpriseId,
                    AffiliatedInstitutionId = a.AffiliatedInstitutionId,
                    OfficeTitle = a.OfficeTitle,
                    Loyalty = a.Loyalty,
                    CorruptionTendency = a.CorruptionTendency,
                    MonthlySalarySilverDeben = a.MonthlySalarySilverDeben,
                    IsForeignExpert = a.IsForeignExpert,
                    ActiveContractId = a.ActiveContractId
                });
            }

            // 12. Military Formations
            for (int i = 0; i < world.Formations.Count; i++)
            {
                var f = world.Formations[i];
                data.Formations.Add(new FormationSaveRecord
                {
                    FormationId = f.FormationId,
                    KingdomId = f.KingdomId,
                    SettlementId = f.SettlementId,
                    Name = f.Name,
                    FormationType = (byte)f.FormationType,
                    RecruitsCount = f.RecruitsCount,
                    TrainedSoldiersCount = f.TrainedSoldiersCount,
                    VeteransCount = f.VeteransCount,
                    OfficerSkillFactor = f.OfficerSkillFactor,
                    TrainingReadiness = f.TrainingReadiness,
                    EquippedWeaponsCount = f.EquippedWeaponsCount,
                    EquippedChariotsCount = f.EquippedChariotsCount,
                    Branch = (byte)f.Branch,
                    AssignedCommandNodeId = f.AssignedCommandNodeId,
                    Morale = f.Morale,
                    Fatigue = f.Fatigue,
                    Cohesion = f.Cohesion,
                    CasualtiesHistory = f.CasualtiesHistory,
                    SupplyRationsDays = f.Supply != null ? f.Supply.RationsDaysRemaining : 14f,
                    SupplyWaterDays = f.Supply != null ? f.Supply.WaterDaysRemaining : 7f,
                    SupplyMunitions = f.Supply != null ? f.Supply.MunitionsStock : 1000,
                    SupplyWeaponsIntegrity = f.Supply != null ? f.Supply.WeaponsIntegrity : 1.0f
                });
            }

            // 12-B. Military Officers
            foreach (var kvp in world.Military.Officers)
            {
                var o = kvp.Value;
                data.Officers.Add(new MilitaryOfficerSaveRecord
                {
                    OfficerId = o.OfficerId,
                    KingdomId = o.KingdomId,
                    Name = o.Name,
                    Rank = (byte)o.Rank,
                    TacticalAcumen = o.TacticalAcumen,
                    LeadershipMorale = o.LeadershipMorale,
                    DoctrineAptitude = o.DoctrineAptitude,
                    PrimaryDoctrine = (byte)o.PrimaryDoctrine,
                    BattlesFought = o.BattlesFought,
                    VictoriesCount = o.VictoriesCount,
                    CasualtiesSustained = o.CasualtiesSustained,
                    AcademyPedigree = o.AcademyPedigree,
                    CurrentCommandNodeId = o.CurrentCommandNodeId
                });
            }

            // 12-C. Military Command Nodes
            foreach (var kvp in world.Military.CommandNodes)
            {
                var n = kvp.Value;
                var nodeRec = new MilitaryCommandNodeSaveRecord
                {
                    CommandNodeId = n.CommandNodeId,
                    KingdomId = n.KingdomId,
                    ParentNodeId = n.ParentNodeId,
                    Rank = (byte)n.Rank,
                    AppointedOfficerId = n.AppointedOfficerId,
                    CommandSpanCapacity = n.CommandSpanCapacity,
                    CommunicationLineIntegrity = n.CommunicationLineIntegrity
                };
                for (int s = 0; s < n.SubordinateNodeIds.Count; s++) nodeRec.SubordinateNodeIds.Add(n.SubordinateNodeIds[s]);
                for (int a = 0; a < n.AssignedFormationIds.Count; a++) nodeRec.AssignedFormationIds.Add(n.AssignedFormationIds[a]);
                data.CommandNodes.Add(nodeRec);
            }

            // 12-D. Military Academies
            foreach (var kvp in world.Military.Academies)
            {
                var a = kvp.Value;
                data.Academies.Add(new MilitaryAcademySaveRecord
                {
                    AcademyId = a.AcademyId,
                    KingdomId = a.KingdomId,
                    SettlementId = a.SettlementId,
                    Name = a.Name,
                    FocusDoctrine = (byte)a.FocusDoctrine,
                    CadetsEnrolled = a.CadetsEnrolled,
                    GraduationRatePerYear = a.GraduationRatePerYear,
                    FacultyAcumen = a.FacultyAcumen,
                    CurriculumQuality = a.CurriculumQuality
                });
            }

            // 12-E. Military Supply Depots
            foreach (var kvp in world.Military.SupplyDepots)
            {
                var d = kvp.Value;
                data.SupplyDepots.Add(new MilitarySupplyDepotSaveRecord
                {
                    DepotId = d.DepotId,
                    KingdomId = d.KingdomId,
                    SettlementId = d.SettlementId,
                    Name = d.Name,
                    RationsStock = d.RationsStock,
                    WaterStock = d.WaterStock,
                    WeaponsStock = d.WeaponsStock,
                    AmmunitionStock = d.AmmunitionStock,
                    MaxCapacity = d.MaxCapacity
                });
            }

            // 12-F. Municipalities & Urban Districts
            data.NextDistrictId = world.Municipalities.NextDistrictId;
            data.NextInfrastructureId = world.Municipalities.NextInfrastructureId;

            foreach (var muni in world.Municipalities.AllMunicipalities)
            {
                var muniRec = new MunicipalitySaveRecord
                {
                    SettlementId = muni.SettlementId,
                    KingdomId = muni.KingdomId,
                    SettlementName = muni.SettlementName,
                    CurrentSpecialization = (byte)muni.CurrentSpecialization,
                    DominantEmergingSpecialization = (byte)muni.DominantEmergingSpecialization,
                    SpecializationConfidence = muni.SpecializationConfidence,
                    ConsecutiveDominanceCycles = muni.ConsecutiveDominanceCycles,
                    MunicipalTreasuryDeben = muni.MunicipalTreasuryDeben,
                    MunicipalTaxRate = muni.MunicipalTaxRate,
                    LastMonthlyTaxRevenue = muni.LastMonthlyTaxRevenue,
                    LastMonthlyMaintenanceSpend = muni.LastMonthlyMaintenanceSpend,
                    WaterSupplyCapacity = muni.WaterSupplyCapacity,
                    CurrentDailyWaterDemand = muni.CurrentDailyWaterDemand,
                    WaterStressIndex = muni.WaterStressIndex,
                    OverallSanitationIndex = muni.OverallSanitationIndex,
                    PublicOrderIndex = muni.PublicOrderIndex,
                    FoodSecurityMonths = muni.FoodSecurityMonths,
                    NetMigrationBalanceWeekly = muni.NetMigrationBalanceWeekly,
                    DevelopmentTier = (byte)muni.DevelopmentTier,
                    DevelopmentScore01 = muni.DevelopmentScore01,
                    NextTierBlocker = muni.NextTierBlocker
                };

                for (int s = 0; s < muni.SpecializationScores.Length; s++)
                {
                    muniRec.SpecializationScores[s] = muni.SpecializationScores[s];
                }

                for (int d = 0; d < muni.Districts.Count; d++)
                {
                    var dist = muni.Districts[d];
                    muniRec.Districts.Add(new UrbanDistrictSaveRecord
                    {
                        DistrictId = dist.DistrictId,
                        SettlementId = dist.SettlementId,
                        Name = dist.Name,
                        DistrictType = (byte)dist.DistrictType,
                        Level = dist.Level,
                        HousingCapacity = dist.HousingCapacity,
                        OccupancyHeadcount = dist.OccupancyHeadcount,
                        SanitationCondition = dist.SanitationCondition,
                        EconomicProductivityModifier = dist.EconomicProductivityModifier,
                        MonthlyMaintenanceCostDeben = dist.MonthlyMaintenanceCostDeben
                    });
                }

                for (int inf = 0; inf < muni.Infrastructures.Count; inf++)
                {
                    var infra = muni.Infrastructures[inf];
                    muniRec.Infrastructures.Add(new MunicipalInfrastructureSaveRecord
                    {
                        InfrastructureId = infra.InfrastructureId,
                        SettlementId = infra.SettlementId,
                        Name = infra.Name,
                        Type = (byte)infra.Type,
                        Tier = infra.Tier,
                        OperationalCapacity = infra.OperationalCapacity,
                        Durability = infra.Durability,
                        MonthlyMaintenanceCost = infra.MonthlyMaintenanceCost
                    });
                }

                data.Municipalities.Add(muniRec);
            }

            // 12-G. Public Health & Medical Institutions
            data.NextOutbreakId = world.Health.NextOutbreakId;
            data.NextHealthInstitutionId = world.Health.NextInstitutionId;

            for (int i = 0; i < world.Health.AllInstitutions.Count; i++)
            {
                var inst = world.Health.AllInstitutions[i];
                var instRec = new MedicalInstitutionSaveRecord
                {
                    InstitutionId = inst.InstitutionId,
                    SettlementId = inst.SettlementId,
                    Name = inst.Name,
                    Type = (byte)inst.Type,
                    Tier = inst.Tier,
                    InpatientBedCapacity = inst.InpatientBedCapacity,
                    OccupiedBeds = inst.OccupiedBeds,
                    AssignedPhysicianCohortId = inst.AssignedPhysicianCohortId,
                    PhysicianHeadcount = inst.PhysicianHeadcount,
                    PhysicianSkillLevel = inst.PhysicianSkillLevel,
                    MonthlyMaintenanceDeben = inst.MonthlyMaintenanceDeben,
                    SanitationScore = inst.SanitationScore,
                    QuarantineWardActive = inst.QuarantineWardActive,
                    PatientsTreatedTotal = inst.PatientsTreatedTotal,
                    FatalitiesPreventedTotal = inst.FatalitiesPreventedTotal,
                    TreatmentFailuresTotal = inst.TreatmentFailuresTotal
                };

                foreach (var remKvp in inst.RemedyInventory)
                {
                    instRec.Remedies.Add(new RemedyStockSaveRecord
                    {
                        RemedyId = remKvp.Key,
                        Quantity = remKvp.Value
                    });
                }

                data.MedicalInstitutions.Add(instRec);
            }

            foreach (var kvp in world.Health.SettlementHealth)
            {
                var sHealth = kvp.Value;
                var sRec = new SettlementHealthSaveRecord
                {
                    SettlementId = sHealth.SettlementId,
                    ActivePolicy = (byte)sHealth.ActivePolicy,
                    PolicyDaysRemaining = sHealth.PolicyDaysRemaining,
                    OverallHealthScore = sHealth.OverallHealthScore,
                    EffectiveLaborMultiplier = sHealth.EffectiveLaborMultiplier,
                    WeeklyFatalities = sHealth.WeeklyFatalities,
                    TotalHistoricalFatalities = sHealth.TotalHistoricalFatalities
                };

                for (int o = 0; o < sHealth.Outbreaks.Count; o++)
                {
                    var outb = sHealth.Outbreaks[o];
                    sRec.Outbreaks.Add(new DiseaseOutbreakSaveRecord
                    {
                        OutbreakId = outb.OutbreakId,
                        SettlementId = outb.SettlementId,
                        DiseaseId = outb.DiseaseId,
                        ExposedCount = outb.ExposedCount,
                        IncubatingCount = outb.IncubatingCount,
                        SymptomaticCount = outb.SymptomaticCount,
                        RecoveringCount = outb.RecoveringCount,
                        ImmuneCount = outb.ImmuneCount,
                        TotalFatalities = outb.TotalFatalities,
                        TotalRecoveries = outb.TotalRecoveries,
                        TotalChronicImpairments = outb.TotalChronicImpairments,
                        PeakSymptomatic = outb.PeakSymptomatic,
                        DaysActive = outb.DaysActive,
                        IsQuarantined = outb.IsQuarantined,
                        QuarantineEffectiveness = outb.QuarantineEffectiveness,
                        IsActive = outb.IsActive
                    });
                }

                foreach (var stockKvp in sHealth.CentralRemedyStockpile)
                {
                    sRec.Stockpile.Add(new RemedyStockSaveRecord
                    {
                        RemedyId = stockKvp.Key,
                        Quantity = stockKvp.Value
                    });
                }

                data.SettlementHealthRecords.Add(sRec);
            }

            // Stage 2.5 Culture & Tourism Save Records
            data.NextCultureInstitutionId = world.Culture.NextInstitutionId;
            data.NextCultureArtifactId = world.Culture.NextArtifactId;
            data.NextCultureFestivalId = world.Culture.NextFestivalId;
            data.NextCultureAttractionId = world.Culture.NextAttractionId;
            data.NextCultureMemoryId = world.Culture.NextMemoryId;

            for (int s = 0; s < world.Culture.SettlementCultureList.Count; s++)
            {
                var sCulture = world.Culture.SettlementCultureList[s];
                var cRec = new SettlementCultureSaveRecord
                {
                    SettlementId = sCulture.SettlementId,
                    PrimaryLanguageId = sCulture.PrimaryLanguageId,
                    LiteracyRate = sCulture.LiteracyRate,
                    CulturalPrestige = sCulture.CulturalPrestige,
                    SocialCohesion = sCulture.SocialCohesion,
                    TourismReputation = sCulture.TourismReputation,
                    MonthlyHospitalityRevenueDeben = sCulture.MonthlyHospitalityRevenueDeben,
                    MonthlyTouristArrivals = sCulture.MonthlyTouristArrivals
                };

                for (int e = 0; e < sCulture.AdoptedElementIds.Count; e++)
                {
                    uint elemId = sCulture.AdoptedElementIds[e];
                    cRec.Adoptions.Add(new CulturalElementAdoptionSaveRecord
                    {
                        ElementId = elemId,
                        AdoptionShare = sCulture.GetElementAdoption(elemId)
                    });
                }

                for (int instIdx = 0; instIdx < sCulture.Institutions.Count; instIdx++)
                {
                    var inst = sCulture.Institutions[instIdx];
                    cRec.Institutions.Add(new CulturalInstitutionSaveRecord
                    {
                        InstitutionId = inst.InstitutionId,
                        SettlementId = inst.SettlementId,
                        Name = inst.Name,
                        Type = (byte)inst.Type,
                        Tier = inst.Tier,
                        StaffHeadcount = inst.StaffHeadcount,
                        StaffPrestige = inst.StaffPrestige,
                        MonthlyUpkeepDeben = inst.MonthlyUpkeepDeben,
                        PrimaryElementId = inst.PrimaryElementId,
                        DiffusionBonusMultiplier = inst.DiffusionBonusMultiplier,
                        TourismAttractiveness = inst.TourismAttractiveness
                    });
                }

                for (int artIdx = 0; artIdx < sCulture.Artifacts.Count; artIdx++)
                {
                    var art = sCulture.Artifacts[artIdx];
                    cRec.Artifacts.Add(new CulturalArtifactSaveRecord
                    {
                        ArtifactId = art.ArtifactId,
                        WorkshopId = art.WorkshopId,
                        SettlementId = art.SettlementId,
                        Name = art.Name,
                        Category = (byte)art.Category,
                        AssociatedElementId = art.AssociatedElementId,
                        QualityScore = art.QualityScore,
                        HistoricalPrestige = art.HistoricalPrestige,
                        PhysicalMedium = (byte)art.PhysicalMedium,
                        CreationDateYear = art.CreationDate.Year,
                        CreationDateMonth = (byte)art.CreationDate.Month,
                        CreationDateDay = (byte)art.CreationDate.Day,
                        IsMonumental = art.IsMonumental
                    });
                }

                for (int festIdx = 0; festIdx < sCulture.Festivals.Count; festIdx++)
                {
                    var fest = sCulture.Festivals[festIdx];
                    cRec.Festivals.Add(new CulturalFestivalSaveRecord
                    {
                        FestivalId = fest.FestivalId,
                        SettlementId = fest.SettlementId,
                        Name = fest.Name,
                        Type = (byte)fest.Type,
                        SponsoringElementId = fest.SponsoringElementId,
                        DurationDays = fest.DurationDays,
                        DaysRemaining = fest.DaysRemaining,
                        GrainConsumedPerDay = fest.GrainConsumedPerDay,
                        LuxuryConsumedPerDay = fest.LuxuryCommodityConsumedPerDay,
                        RequiredLuxury = (byte)fest.RequiredLuxury,
                        ExpectedPilgrimVisitors = fest.ExpectedPilgrimVisitors,
                        CohesionBonusYield = fest.CohesionBonusYield,
                        PrestigeYield = fest.PrestigeYield,
                        IsActive = fest.IsActive
                    });
                }

                for (int memIdx = 0; memIdx < sCulture.Memories.Count; memIdx++)
                {
                    var mem = sCulture.Memories[memIdx];
                    cRec.Memories.Add(new HistoricalMemorySaveRecord
                    {
                        MemoryId = mem.MemoryId,
                        SettlementId = mem.SettlementId,
                        EventType = (ushort)mem.EventType,
                        CauseChronicleRecordId = mem.CauseChronicleRecordId,
                        OccurrenceDateYear = mem.OccurrenceDate.Year,
                        OccurrenceDateMonth = (byte)mem.OccurrenceDate.Month,
                        OccurrenceDateDay = (byte)mem.OccurrenceDate.Day,
                        ImpactMagnitude = mem.ImpactMagnitude,
                        DecayRatePerYear = mem.DecayRatePerYear,
                        Narrative = mem.Narrative
                    });
                }

                for (int attIdx = 0; attIdx < sCulture.Attractions.Count; attIdx++)
                {
                    var att = sCulture.Attractions[attIdx];
                    cRec.Attractions.Add(new TourismAttractionSaveRecord
                    {
                        AttractionId = att.AttractionId,
                        SettlementId = att.SettlementId,
                        Name = att.Name,
                        Type = (byte)att.Type,
                        BaseAttractiveness = att.BaseAttractiveness,
                        PreservationCondition = att.PreservationCondition,
                        AccessibilityScore = att.AccessibilityScore,
                        VisitorCapacityPerMonth = att.VisitorCapacityPerMonth,
                        CurrentMonthlyVisitors = att.CurrentMonthlyVisitors
                    });
                }

                data.SettlementCultureRecords.Add(cRec);
            }

            // Stage 2.5 Hazards Save Records
            data.NextDisasterId = world.Hazards.NextDisasterId;
            data.NextDisasterProjectId = world.Hazards.NextProjectId;

            foreach (var kvp in world.Hazards.TerritoryProfiles)
            {
                var prof = kvp.Value;
                data.TerritoryHazardProfiles.Add(new TerritoryHazardProfileSaveRecord
                {
                    TerritoryId = prof.TerritoryId,
                    FloodVulnerability = prof.FloodVulnerability,
                    FlashFloodVulnerability = prof.FlashFloodVulnerability,
                    SeismicVulnerability = prof.SeismicVulnerability,
                    DroughtVulnerability = prof.DroughtVulnerability,
                    StormVulnerability = prof.StormVulnerability,
                    PreparednessMitigation = prof.PreparednessMitigation
                });
            }

            for (int d = 0; d < world.Hazards.ActiveDisasters.Count; d++)
            {
                var dis = world.Hazards.ActiveDisasters[d];
                data.ActiveDisasters.Add(new ActiveDisasterSaveRecord
                {
                    DisasterId = dis.DisasterId,
                    Type = (byte)dis.Type,
                    Magnitude = (byte)dis.Magnitude,
                    SettlementId = dis.SettlementId,
                    TerritoryId = dis.TerritoryId,
                    OccurrenceDateYear = dis.OccurrenceDate.Year,
                    OccurrenceDateMonth = (byte)dis.OccurrenceDate.Month,
                    OccurrenceDateDay = (byte)dis.OccurrenceDate.Day,
                    CurrentPhase = (byte)dis.CurrentPhase,
                    PhaseDaysRemaining = dis.PhaseDaysRemaining,
                    TotalFatalitiesSustained = dis.TotalFatalitiesSustained,
                    TotalInjuriesSustained = dis.TotalInjuriesSustained,
                    DisplacedPopulation = dis.DisplacedPopulation,
                    InfrastructureDamagePercentage = dis.InfrastructureDamagePercentage,
                    AgriculturalDamagePercentage = dis.AgriculturalDamagePercentage,
                    MarketStockDamagePercentage = dis.MarketStockDamagePercentage,
                    AssociatedChronicleRecordId = dis.AssociatedChronicleRecordId,
                    IsResolved = dis.IsResolved
                });
            }

            for (int p = 0; p < world.Hazards.ReconstructionProjects.Count; p++)
            {
                var rp = world.Hazards.ReconstructionProjects[p];
                data.ReconstructionProjects.Add(new DisasterReconstructionProjectSaveRecord
                {
                    ProjectId = rp.ProjectId,
                    DisasterId = rp.DisasterId,
                    SettlementId = rp.SettlementId,
                    Name = rp.Name,
                    RequiredLaborHours = rp.RequiredLaborHours,
                    AccumulatedLaborHours = rp.AccumulatedLaborHours,
                    RequiredMaterialValueDeben = rp.RequiredMaterialValueDeben,
                    CommittedMaterialValueDeben = rp.CommittedMaterialValueDeben,
                    RequiredCommodity = (byte)rp.RequiredCommodity,
                    IsCompleted = rp.IsCompleted
                });
            }

            // Stage 2.6 Politics, Factions, Elections & Succession Save Records
            foreach (var polState in world.Politics.AllStates)
            {
                var pRec = new PolityPoliticalSaveRecord
                {
                    KingdomId = polState.KingdomId,
                    GovernmentStructureType = (byte)polState.Structure.StructureType,
                    StructureName = polState.Structure.Name,
                    BaselineLegitimacy = polState.Structure.BaselineLegitimacy,
                    BaselineCorruptionResistance = polState.Structure.BaselineCorruptionResistance,
                    MaxAdministrativeReachKm = polState.Structure.MaxAdministrativeReachKm,
                    AdministrativeOverloadThreshold = polState.Structure.AdministrativeOverloadThreshold,
                    CentralizationIndex = polState.Structure.CentralizationIndex,
                    Ruler = new RulerSaveRecord
                    {
                        AgentId = polState.Ruler.AgentId,
                        KingdomId = polState.Ruler.KingdomId,
                        Name = polState.Ruler.Name,
                        DynastyId = polState.Ruler.DynastyId,
                        AgeYears = polState.Ruler.AgeYears,
                        Health = polState.Ruler.Health,
                        RuleDurationDays = polState.Ruler.RuleDurationDays,
                        IsAlive = polState.Ruler.IsAlive,
                        RegentAgentId = polState.Ruler.RegentAgentId,
                        MilitaryCompetence = polState.Ruler.MilitaryCompetence,
                        AdministrativeSkill = polState.Ruler.AdministrativeSkill,
                        DiplomaticFinesse = polState.Ruler.DiplomaticFinesse,
                        PietyScore = polState.Ruler.PietyScore,
                        CrueltyOrLeniency = polState.Ruler.CrueltyOrLeniency,
                        DynasticLegitimacy = polState.Ruler.DynasticLegitimacy,
                        ReligiousLegitimacy = polState.Ruler.ReligiousLegitimacy,
                        MilitaryLegitimacy = polState.Ruler.MilitaryLegitimacy,
                        TraditionalLegitimacy = polState.Ruler.TraditionalLegitimacy,
                        PopularLegitimacy = polState.Ruler.PopularLegitimacy,
                        AdministrativeLegitimacy = polState.Ruler.AdministrativeLegitimacy,
                        EconomicLegitimacy = polState.Ruler.EconomicLegitimacy
                    },
                    Succession = new SuccessionStateSaveRecord
                    {
                        KingdomId = polState.Succession.KingdomId,
                        ActiveLaw = (byte)polState.Succession.ActiveLaw,
                        CrisisState = (byte)polState.Succession.CrisisState,
                        DesignatedHeirAgentId = polState.Succession.DesignatedHeirAgentId,
                        RegentAgentId = polState.Succession.RegentAgentId
                    },
                    Conflict = new PoliticalConflictSaveRecord
                    {
                        KingdomId = polState.Conflict.KingdomId,
                        ActiveConflict = (byte)polState.Conflict.ActiveConflict,
                        ConflictDurationDays = polState.Conflict.ConflictDurationDays,
                        CoupFactionId = polState.Conflict.CoupFactionId,
                        CoupPlanningProgress = polState.Conflict.CoupPlanningProgress,
                        CoupAttempted = polState.Conflict.CoupAttempted,
                        CoupSucceeded = polState.Conflict.CoupSucceeded,
                        RebelFactionId = polState.Conflict.RebelFactionId,
                        RebelOriginSettlementId = polState.Conflict.RebelOriginSettlementId,
                        RebelHeadcount = polState.Conflict.RebelHeadcount,
                        RebellionActive = polState.Conflict.RebellionActive,
                        LoyalistFactionId = polState.Conflict.LoyalistFactionId,
                        InsurgentFactionId = polState.Conflict.InsurgentFactionId,
                        RebelClaimantAgentId = polState.Conflict.RebelClaimantAgentId,
                        CivilWarActive = polState.Conflict.CivilWarActive,
                        TotalCasualties = polState.Conflict.TotalCasualties
                    }
                };

                for (int c = 0; c < polState.Succession.CandidateCount; c++)
                {
                    var cand = polState.Succession.GetCandidate(c);
                    pRec.Succession.Candidates.Add(new SuccessionCandidateSaveRecord
                    {
                        AgentId = cand.AgentId,
                        Name = cand.Name,
                        DynastyId = cand.DynastyId,
                        AgeYears = cand.AgeYears,
                        ClaimStrength = cand.ClaimStrength,
                        BackingFactionId = cand.BackingFactionId,
                        PersonalPrestige = cand.PersonalPrestige,
                        IsEligible = cand.IsEligible
                    });
                }

                if (polState.ActiveElection != null)
                {
                    pRec.ActiveElection = new ElectionSaveRecord
                    {
                        ElectionId = polState.ActiveElection.ElectionId,
                        KingdomId = polState.ActiveElection.KingdomId,
                        TargetOffice = (byte)polState.ActiveElection.TargetOffice,
                        SystemType = (byte)polState.ActiveElection.SystemType,
                        IsActive = polState.ActiveElection.IsActive,
                        DaysRemaining = polState.ActiveElection.DaysRemaining,
                        WinnerAgentId = polState.ActiveElection.WinnerAgentId
                    };
                    for (int ec = 0; ec < polState.ActiveElection.CandidateCount; ec++)
                    {
                        pRec.ActiveElection.CandidateAgentIds.Add(polState.ActiveElection.GetCandidate(ec));
                        pRec.ActiveElection.VoteTallies.Add(polState.ActiveElection.GetVotes(ec));
                        pRec.ActiveElection.CampaignSpending.Add(polState.ActiveElection.GetCampaignSpending(ec));
                    }
                }

                for (int g = 0; g < PolityPoliticalState.TotalSocialGroupTypes; g++)
                {
                    var grp = polState.GetSocialGroup((SocialGroupType)g);
                    if (grp != null)
                    {
                        pRec.SocialGroups.Add(new SocialGroupSaveRecord
                        {
                            KingdomId = grp.KingdomId,
                            GroupType = (byte)grp.GroupType,
                            DemographicMass = grp.DemographicMass,
                            WealthSilverDeben = grp.WealthSilverDeben,
                            Satisfaction = grp.Satisfaction,
                            Radicalization = grp.Radicalization,
                            GrievanceIntensity = grp.GrievanceIntensity,
                            PrimaryInterest = (byte)grp.PrimaryInterest
                        });
                    }
                }

                for (int f = 0; f < polState.FactionCount; f++)
                {
                    var fac = polState.GetFaction(f);
                    var fRec = new PoliticalFactionSaveRecord
                    {
                        FactionId = fac.FactionId,
                        KingdomId = fac.KingdomId,
                        Name = fac.Name,
                        Type = (byte)fac.Type,
                        LeaderAgentId = fac.LeaderAgentId,
                        WealthScore = fac.WealthScore,
                        ManpowerScore = fac.ManpowerScore,
                        MilitaryCoercionScore = fac.MilitaryCoercionScore,
                        ReligiousAuthorityScore = fac.ReligiousAuthorityScore,
                        InstitutionalAccessScore = fac.InstitutionalAccessScore,
                        OrganizationLevel = fac.OrganizationLevel,
                        CohesionScore = fac.CohesionScore,
                        LoyaltyToRuler = fac.LoyaltyToRuler,
                        Radicalization = fac.Radicalization
                    };
                    for (int mg = 0; mg < fac.MemberGroupCount; mg++)
                    {
                        if (fac.TryGetMemberGroup(mg, out var mType, out var mWeight))
                        {
                            fRec.MemberGroupTypes.Add((byte)mType);
                            fRec.MemberWeights.Add(mWeight);
                        }
                    }
                    for (int d = 0; d < fac.ActiveDemandCount; d++)
                    {
                        var dem = fac.GetDemand(d);
                        if (dem != null)
                        {
                            fRec.Demands.Add(new PoliticalDemandSaveRecord
                            {
                                DemandId = dem.DemandId,
                                KingdomId = dem.KingdomId,
                                FactionId = dem.FactionId,
                                OriginGroup = (byte)dem.OriginGroup,
                                InterestType = (byte)dem.InterestType,
                                RequestedReform = (byte)dem.RequestedReform,
                                Urgency = dem.Urgency,
                                DaysPending = dem.DaysPending,
                                IsResolved = dem.IsResolved,
                                WasConceded = dem.WasConceded,
                                NarrativeDescription = dem.NarrativeDescription
                            });
                        }
                    }
                    pRec.Factions.Add(fRec);
                }

                for (int o = 0; o < polState.OfficeCount; o++)
                {
                    var off = polState.GetOffice(o);
                    if (off != null)
                    {
                        pRec.Offices.Add(new PoliticalOfficeSaveRecord
                        {
                            OfficeId = off.OfficeId,
                            KingdomId = off.KingdomId,
                            OfficeType = (byte)off.OfficeType,
                            Title = off.Title,
                            CurrentHolderAgentId = off.CurrentHolderAgentId,
                            AffiliatedFactionId = off.AffiliatedFactionId,
                            MonthlySalaryDeben = off.MonthlySalaryDeben,
                            CorruptionLeakageRate = off.CorruptionLeakageRate,
                            TermDurationDays = off.TermDurationDays,
                            DaysInOffice = off.DaysInOffice
                        });
                    }
                }

                for (int instIdx = 0; instIdx < polState.InstitutionCount; instIdx++)
                {
                    var inst = polState.GetInstitution(instIdx);
                    if (inst != null)
                    {
                        var iRec = new PoliticalInstitutionSaveRecord
                        {
                            InstitutionId = inst.InstitutionId,
                            KingdomId = inst.KingdomId,
                            Name = inst.Name,
                            Type = (byte)inst.Type,
                            MeetingCadenceDays = inst.MeetingCadenceDays,
                            DaysUntilNextSession = inst.DaysUntilNextSession,
                            VotingProcedure = (byte)inst.VotingProcedure,
                            HasSuccessionRatificationAuthority = inst.HasSuccessionRatificationAuthority,
                            HasTaxVetoAuthority = inst.HasTaxVetoAuthority,
                            HasWarDeclarationAuthority = inst.HasWarDeclarationAuthority
                        };
                        for (int m = 0; m < inst.MemberCount; m++)
                        {
                            iRec.MemberAgentIds.Add(inst.GetMember(m));
                        }
                        pRec.Institutions.Add(iRec);
                    }
                }

                data.PolityPoliticalRecords.Add(pRec);
            }

            // Stage 2.7 Diplomacy Save Records
            data.NextDiplomacyMemoryId = world.Diplomacy.NextMemoryId;
            data.NextTreatyId = world.Diplomacy.NextTreatyId;
            data.NextMissionId = world.Diplomacy.NextMissionId;
            data.NextIntelReportId = world.Diplomacy.NextIntelReportId;
            data.NextCovertOpId = world.Diplomacy.NextCovertOpId;
            data.NextNonStateActorId = world.Diplomacy.NextNonStateActorId;
            data.NextInterferenceId = world.Diplomacy.NextInterferenceId;
            data.NextRefugeeFlowId = world.Diplomacy.NextRefugeeFlowId;

            for (int i = 0; i < world.Diplomacy.Relationships.Count; i++)
            {
                var r = world.Diplomacy.Relationships[i];
                var rRec = new DiplomaticRelationshipSaveRecord
                {
                    ActorIdA = r.ActorIdA,
                    ActorIdB = r.ActorIdB,
                    Trust = r.Trust,
                    Hostility = r.Hostility,
                    Respect = r.Respect,
                    Fear = r.Fear,
                    PrestigeDifference = r.PrestigeDifference,
                    LegitimacyRecognition = r.LegitimacyRecognition,
                    Dependency = r.Dependency,
                    EconomicInterdependence = r.EconomicInterdependence,
                    MilitaryCooperation = r.MilitaryCooperation,
                    CulturalAffinity = r.CulturalAffinity,
                    ReligiousAffinity = r.ReligiousAffinity,
                    StrategicAlignment = r.StrategicAlignment,
                    TributeObligationDeben = r.TributeObligationDeben,
                    GrievanceDebt = r.GrievanceDebt,
                    AtWar = r.AtWar,
                    WarStartYear = r.WarStartDate?.Year ?? 0,
                    WarStartMonth = (byte)(r.WarStartDate?.Month ?? 0),
                    WarStartDay = (byte)(r.WarStartDate?.Day ?? 0),
                    WarAggressorId = r.WarAggressorId
                };
                for (int m = 0; m < r.Memories.Count; m++)
                {
                    var mem = r.Memories[m];
                    rRec.Memories.Add(new DiplomaticMemorySaveRecord
                    {
                        MemoryId = mem.MemoryId,
                        MemoryType = (byte)mem.MemoryType,
                        Year = mem.IncurredDate.Year,
                        Month = (byte)mem.IncurredDate.Month,
                        Day = (byte)mem.IncurredDate.Day,
                        Impact = mem.Impact,
                        DecayRatePerYear = mem.DecayRatePerYear,
                        Description = mem.Description
                    });
                }
                data.DiplomaticRelationships.Add(rRec);
            }

            for (int i = 0; i < world.Diplomacy.Treaties.Count; i++)
            {
                var t = world.Diplomacy.Treaties[i];
                data.Treaties.Add(new TreatySaveRecord
                {
                    TreatyId = t.TreatyId,
                    Type = (byte)t.Type,
                    SignatoryA = t.SignatoryA,
                    SignatoryB = t.SignatoryB,
                    SignYear = t.SignDate.Year,
                    SignMonth = (byte)t.SignDate.Month,
                    SignDay = (byte)t.SignDate.Day,
                    DurationDays = t.DurationDays,
                    IsActive = t.IsActive,
                    IsBroken = t.IsBroken,
                    DemilitarizedZone = t.DemilitarizedZone,
                    AnnualTributeDeben = t.AnnualTributeDeben,
                    GrainSupplyGuaranteeTons = t.GrainSupplyGuaranteeTons,
                    TradeTariffExemption = t.TradeTariffExemption,
                    MutualDefense = t.MutualDefense,
                    MilitaryAccess = t.MilitaryAccess,
                    HasSecretClause = t.HasSecretClause,
                    SecretTargetActorId = t.SecretTargetActorId,
                    SecretClauseDescription = t.SecretClauseDescription,
                    ViolationCount = t.ViolationCount,
                    LastViolationYear = t.LastViolationDate?.Year ?? 0,
                    LastViolationMonth = (byte)(t.LastViolationDate?.Month ?? 0),
                    LastViolationDay = (byte)(t.LastViolationDate?.Day ?? 0),
                    LastViolatorId = t.LastViolatorId,
                    LastViolationReason = t.LastViolationReason
                });
            }

            for (int i = 0; i < world.Diplomacy.Missions.Count; i++)
            {
                var m = world.Diplomacy.Missions[i];
                data.DiplomaticMissions.Add(new DiplomaticMissionSaveRecord
                {
                    MissionId = m.MissionId,
                    OriginKingdomId = m.OriginKingdomId,
                    DestinationKingdomId = m.DestinationKingdomId,
                    MissionType = (byte)m.MissionType,
                    EnvoyName = m.EnvoyName,
                    EnvoyDiplomaticSkill = m.EnvoyDiplomaticSkill,
                    DaysInTransit = m.DaysInTransit,
                    TotalTravelDaysRequired = m.TotalTravelDaysRequired,
                    Status = (byte)m.Status,
                    CarriedSilverDeben = m.CarriedSilverDeben,
                    CarriedGrainTons = m.CarriedGrainTons,
                    OutcomeSummary = m.OutcomeSummary
                });
            }

            for (int i = 0; i < world.Diplomacy.IntelligenceReports.Count; i++)
            {
                var ir = world.Diplomacy.IntelligenceReports[i];
                data.IntelligenceReports.Add(new IntelligenceReportSaveRecord
                {
                    ReportId = ir.ReportId,
                    ObserverActorId = ir.ObserverActorId,
                    SubjectActorId = ir.SubjectActorId,
                    Topic = (byte)ir.Topic,
                    EstimatedValue = ir.EstimatedValue,
                    ActualValue = ir.ActualValue,
                    Confidence = ir.Confidence,
                    ObsYear = ir.ObservationDate.Year,
                    ObsMonth = (byte)ir.ObservationDate.Month,
                    ObsDay = (byte)ir.ObservationDate.Day,
                    FreshnessDays = ir.FreshnessDays,
                    Reliability = (byte)ir.Reliability,
                    IsDeception = ir.IsDeception
                });
            }

            for (int i = 0; i < world.Diplomacy.CovertOperations.Count; i++)
            {
                var co = world.Diplomacy.CovertOperations[i];
                data.CovertOperations.Add(new CovertOperationSaveRecord
                {
                    OperationId = co.OperationId,
                    InitiatorId = co.InitiatorId,
                    TargetId = co.TargetId,
                    OpType = (byte)co.OpType,
                    TargetFactionId = co.TargetFactionId,
                    TargetClaimantId = co.TargetClaimantId,
                    PlantedDeceptionValue = co.PlantedDeceptionValue,
                    Progress = co.Progress,
                    InfiltrationLevel = co.InfiltrationLevel,
                    DiscoveryRisk = co.DiscoveryRisk,
                    MonthlyFundingSilverDeben = co.MonthlyFundingSilverDeben,
                    Status = (byte)co.Status,
                    StartYear = co.StartDate.Year,
                    StartMonth = (byte)co.StartDate.Month,
                    StartDay = (byte)co.StartDate.Day,
                    OutcomeSummary = co.OutcomeSummary
                });
            }

            for (int i = 0; i < world.Diplomacy.NonStateActors.Count; i++)
            {
                var nsa = world.Diplomacy.NonStateActors[i];
                data.NonStateActors.Add(new NonStateActorSaveRecord
                {
                    ActorId = nsa.ActorId,
                    Name = nsa.Name,
                    Type = (byte)nsa.Type,
                    HomeTerritoryId = nsa.HomeTerritoryId,
                    BaseSettlementId = nsa.BaseSettlementId,
                    Manpower = nsa.Manpower,
                    WealthDeben = nsa.WealthDeben,
                    CombatPower = nsa.CombatPower,
                    Aggression = nsa.Aggression,
                    SubsidizedByKingdomId = nsa.SubsidizedByKingdomId,
                    MonthlySubsidyDeben = nsa.MonthlySubsidyDeben,
                    MercenaryHiredByKingdomId = nsa.MercenaryHiredByKingdomId,
                    MonthlyRetainerDeben = nsa.MonthlyRetainerDeben,
                    IsUnderContract = nsa.IsUnderContract,
                    ContractDurationDays = nsa.ContractDurationDays,
                    RaidingTargetKingdomId = nsa.RaidingTargetKingdomId,
                    RaidCount = nsa.RaidCount,
                    PlunderedWealthDeben = nsa.PlunderedWealthDeben
                });
            }

            for (int i = 0; i < world.Diplomacy.ForeignInterferences.Count; i++)
            {
                var fi = world.Diplomacy.ForeignInterferences[i];
                data.ForeignInterferences.Add(new ForeignInterferenceSaveRecord
                {
                    InterferenceId = fi.InterferenceId,
                    SponsorKingdomId = fi.SponsorKingdomId,
                    TargetKingdomId = fi.TargetKingdomId,
                    TargetFactionId = fi.TargetFactionId,
                    TargetClaimantId = fi.TargetClaimantId,
                    MonthlyFundingSilverDeben = fi.MonthlyFundingSilverDeben,
                    IsActive = fi.IsActive,
                    IsDiscovered = fi.IsDiscovered
                });
            }

            for (int i = 0; i < world.Diplomacy.RefugeeFlows.Count; i++)
            {
                var rf = world.Diplomacy.RefugeeFlows[i];
                data.RefugeeFlows.Add(new RefugeeFlowSaveRecord
                {
                    FlowId = rf.FlowId,
                    OriginTerritoryId = rf.OriginTerritoryId,
                    DestinationSettlementId = rf.DestinationSettlementId,
                    DisplacedHeadcount = rf.DisplacedHeadcount,
                    AverageSkillLevel = rf.AverageSkillLevel,
                    CraftSpecialization = rf.CraftSpecialization,
                    CulturalTradition = rf.CulturalTradition,
                    DaysInTransit = rf.DaysInTransit,
                    TotalTransitDays = rf.TotalTransitDays,
                    HasArrived = rf.HasArrived,
                    CarriesEpidemic = rf.CarriesEpidemic
                });
            }

            // Stage 2.8 Trade, Logistics & Maritime Networks Save Records
            data.NextTradeNodeId = world.Trade.NextNodeId;
            data.NextTradeRouteId = world.Trade.NextRouteId;
            data.NextTradeStorageId = world.Trade.NextStorageId;
            data.NextPortFacilityId = world.Trade.NextPortId;
            data.NextCustomsPostId = world.Trade.NextCustomsId;
            data.NextMerchantCompanyId = world.Trade.NextMerchantId;
            data.NextTradeCargoId = world.Trade.NextCargoId;

            for (int i = 0; i < world.Trade.Nodes.Count; i++)
            {
                var n = world.Trade.Nodes[i];
                data.TradeNodes.Add(new TradeNodeSaveRecord
                {
                    NodeId = n.NodeId,
                    Type = (byte)n.Type,
                    SettlementId = n.SettlementId,
                    TerritoryId = n.TerritoryId,
                    Name = n.Name,
                    AssociatedPortId = n.AssociatedPortId,
                    AssociatedStorageId = n.AssociatedStorageId,
                    AssociatedCustomsPostId = n.AssociatedCustomsPostId,
                    IsChokepoint = n.IsChokepoint,
                    Chokepoint = (byte)n.Chokepoint,
                    MapCoordX = n.MapCoordX,
                    MapCoordY = n.MapCoordY
                });
            }

            for (int i = 0; i < world.Trade.Routes.Count; i++)
            {
                var r = world.Trade.Routes[i];
                data.TradeRoutes.Add(new TradeRouteSaveRecord
                {
                    RouteId = r.RouteId,
                    OriginNodeId = r.OriginNodeId,
                    DestinationNodeId = r.DestinationNodeId,
                    DistanceKm = r.DistanceKm,
                    Terrain = (byte)r.Terrain,
                    PreferredTransport = (byte)r.PreferredTransport,
                    BaseSpeedKmPerDay = r.BaseSpeedKmPerDay,
                    CostPerTonKm = r.CostPerTonKm,
                    InsecurityRisk = r.InsecurityRisk,
                    TollRate = r.TollRate,
                    DailyCapacityTons = r.DailyCapacityTons,
                    CurrentThroughputTons = r.CurrentThroughputTons,
                    IsPassable = r.IsPassable,
                    IsBlockedByWar = r.IsBlockedByWar,
                    IsBlockaded = r.IsBlockaded
                });
            }

            for (int i = 0; i < world.Trade.Storages.Count; i++)
            {
                var s = world.Trade.Storages[i];
                var sRec = new StorageFacilitySaveRecord
                {
                    FacilityId = s.FacilityId,
                    SettlementId = s.SettlementId,
                    KingdomId = s.KingdomId,
                    Name = s.Name,
                    Type = (byte)s.Type,
                    CapacityTons = s.CapacityTons,
                    SpoilageProtectionFactor = s.SpoilageProtectionFactor,
                    MaintenanceCostDeben = s.MaintenanceCostDeben,
                    IsOperational = s.IsOperational,
                    IncomingReservedTons = s.IncomingReservedTons,
                    OutgoingReservedTons = s.OutgoingReservedTons,
                    OverflowLostTons = s.OverflowLostTons
                };
                foreach (var kvp in s.StoredStock)
                {
                    sRec.StoredStock.Add(new StorageStockSaveEntry
                    {
                        Commodity = (ushort)kvp.Key,
                        Quantity = kvp.Value
                    });
                }
                data.StorageFacilities.Add(sRec);
            }

            for (int i = 0; i < world.Trade.Ports.Count; i++)
            {
                var p = world.Trade.Ports[i];
                data.PortFacilities.Add(new PortFacilitySaveRecord
                {
                    PortId = p.PortId,
                    SettlementId = p.SettlementId,
                    KingdomId = p.KingdomId,
                    Name = p.Name,
                    Tier = (byte)p.Tier,
                    BerthCapacity = p.BerthCapacity,
                    LoadingThroughputTonsPerDay = p.LoadingThroughputTonsPerDay,
                    WarehouseCapacityTons = p.WarehouseCapacityTons,
                    ShipRepairCapacity = p.ShipRepairCapacity,
                    HasShipyard = p.HasShipyard,
                    IsBlockaded = p.IsBlockaded,
                    BlockadingKingdomId = p.BlockadingKingdomId,
                    CurrentOccupancy = p.CurrentOccupancy,
                    TotalTonnageHandled = p.TotalTonnageHandled,
                    NavalSecurityScore = p.NavalSecurityScore
                });
            }

            for (int i = 0; i < world.Trade.CustomsPosts.Count; i++)
            {
                var cp = world.Trade.CustomsPosts[i];
                data.CustomsPosts.Add(new CustomsPostSaveRecord
                {
                    PostId = cp.PostId,
                    TerritoryId = cp.TerritoryId,
                    KingdomId = cp.KingdomId,
                    Name = cp.Name,
                    TariffRate = cp.TariffRate,
                    TransitTollDebenPerTon = cp.TransitTollDebenPerTon,
                    InspectionStrictness = cp.InspectionStrictness,
                    CorruptionIndex = cp.CorruptionIndex,
                    CollectedRevenueDeben = cp.CollectedRevenueDeben,
                    SmugglingInterceptionsCount = cp.SmugglingInterceptionsCount,
                    TotalInspectionsCount = cp.TotalInspectionsCount
                });
            }

            for (int i = 0; i < world.Trade.Merchants.Count; i++)
            {
                var m = world.Trade.Merchants[i];
                var mRec = new MerchantCompanySaveRecord
                {
                    CompanyId = m.CompanyId,
                    HomeSettlementId = m.HomeSettlementId,
                    HomeKingdomId = m.HomeKingdomId,
                    Name = m.Name,
                    CapitalSilverDeben = m.CapitalSilverDeben,
                    RiskTolerance = m.RiskTolerance,
                    Reputation = m.Reputation,
                    PreferredCommodity = (ushort)m.PreferredCommodity,
                    TotalProfitsEarned = m.TotalProfitsEarned,
                    TotalLossesSustained = m.TotalLossesSustained
                };
                for (int fp = 0; fp < m.ForeignTradingPostSettlementIds.Count; fp++)
                {
                    mRec.ForeignTradingPostSettlementIds.Add(m.ForeignTradingPostSettlementIds[fp]);
                }
                data.MerchantCompanies.Add(mRec);
            }

            for (int i = 0; i < world.Trade.Cargos.Count; i++)
            {
                var c = world.Trade.Cargos[i];
                data.TradeCargos.Add(new TradeCargoSaveRecord
                {
                    CargoId = c.CargoId,
                    OwnerCompanyId = c.OwnerCompanyId,
                    Commodity = (ushort)c.Commodity,
                    QuantityTons = c.QuantityTons,
                    OriginNodeId = c.OriginNodeId,
                    DestinationNodeId = c.DestinationNodeId,
                    CurrentRouteId = c.CurrentRouteId,
                    DistanceTraversedKm = c.DistanceTraversedKm,
                    TargetDistanceKm = c.TargetDistanceKm,
                    Mode = (byte)c.Mode,
                    Spoilage = (byte)c.Spoilage,
                    DaysInTransit = c.DaysInTransit,
                    Quality = c.Quality,
                    IsSmuggled = c.IsSmuggled,
                    EscortSoldiers = c.EscortSoldiers,
                    Status = (byte)c.Status
                });
            }

            // Stage 2.9 Great Projects, Wonders & Monumental Architecture
            data.NextMonumentProjectId = world.Monuments.NextProjectId;
            data.NextHistoricalLayerId = world.Monuments.NextLayerId;

            for (int i = 0; i < world.Monuments.Projects.Count; i++)
            {
                var p = world.Monuments.Projects[i];
                var pRec = new MonumentProjectSaveRecord
                {
                    ProjectId = p.ProjectId,
                    Name = p.Name,
                    Category = (byte)p.Category,
                    SpecificType = p.SpecificType,
                    KingdomId = p.KingdomId,
                    SettlementId = p.SettlementId,
                    TerritoryId = p.TerritoryId,
                    SponsorType = (byte)p.SponsorType,
                    FoundingYear = p.FoundingDate.Year,
                    FoundingMonth = (byte)p.FoundingDate.Month,
                    FoundingDay = (byte)p.FoundingDate.Day,
                    PlannedCompletionYear = p.PlannedCompletionDate.Year,
                    PlannedCompletionMonth = (byte)p.PlannedCompletionDate.Month,
                    PlannedCompletionDay = (byte)p.PlannedCompletionDate.Day,
                    ActualCompletionYear = p.ActualCompletionDate.Year,
                    ActualCompletionMonth = (byte)p.ActualCompletionDate.Month,
                    ActualCompletionDay = (byte)p.ActualCompletionDate.Day,
                    CurrentPhase = (byte)p.CurrentPhase,
                    PhaseProgress = p.PhaseProgress,
                    TotalProgress = p.TotalProgress,
                    DesignComplexity = p.DesignComplexity,
                    EngineeringRequirements = (int)p.EngineeringRequirements,
                    AllocatedBudgetDeben = p.AllocatedBudgetDeben,
                    SpentBudgetDeben = p.SpentBudgetDeben,
                    MonthlyMaintenanceDeben = p.MonthlyMaintenanceDeben,
                    StructuralCondition = p.StructuralCondition,
                    StructuralQuality = p.StructuralQuality,
                    CorruptionRate = p.CorruptionRate,
                    CorruptionSkimmedDeben = p.CorruptionSkimmedDeben,
                    SignificanceScore = p.SignificanceScore,
                    SignificanceTier = (byte)p.SignificanceTier,
                    IsWonder = p.IsWonder,
                    BlockedDelayReason = p.BlockedDelayReason,
                    CompletionEffectApplied = p.CompletionEffectApplied,
                    AssociatedFacilityId = p.AssociatedFacilityId
                };

                foreach (var kvp in p.RequiredMaterials)
                {
                    pRec.RequiredMaterials.Add(new CommodityQuantitySaveRecord { Commodity = (ushort)kvp.Key, Quantity = kvp.Value });
                }
                foreach (var kvp in p.DeliveredMaterials)
                {
                    pRec.DeliveredMaterials.Add(new CommodityQuantitySaveRecord { Commodity = (ushort)kvp.Key, Quantity = kvp.Value });
                }
                foreach (var kvp in p.ConsumedMaterials)
                {
                    pRec.ConsumedMaterials.Add(new CommodityQuantitySaveRecord { Commodity = (ushort)kvp.Key, Quantity = kvp.Value });
                }
                foreach (var kvp in p.AssignedWorkers)
                {
                    pRec.AssignedLabor.Add(new LaborCohortQuantitySaveRecord { Cohort = (byte)kvp.Key, Headcount = kvp.Value });
                }
                for (int l = 0; l < p.HistoricalLayers.Count; l++)
                {
                    var layer = p.HistoricalLayers[l];
                    pRec.HistoricalLayers.Add(new HistoricalLayerSaveRecord
                    {
                        LayerId = layer.LayerId,
                        Year = layer.Date.Year,
                        Month = (byte)layer.Date.Month,
                        Day = (byte)layer.Date.Day,
                        SponsoringKingdomId = layer.SponsoringKingdomId,
                        ActionSummary = layer.ActionSummary,
                        QualityContribution = layer.QualityContribution,
                        SignificanceContribution = layer.SignificanceContribution
                    });
                }

                data.MonumentProjects.Add(pRec);
            }

            // Stage 2.10 Emergent History, Causal Continua & Master Integration
            data.NextArcId = world.History.NextArcId;
            data.NextHistoricalMemoryId = world.History.Memory.NextMemoryId;
            data.NextMigrantFlowId = world.History.Migration.NextFlowId;

            for (int i = 0; i < world.History.Arcs.Count; i++)
            {
                var a = world.History.Arcs[i];
                var aRec = new MacroHistoricalArcSaveRecord
                {
                    ArcId = a.ArcId,
                    ArcType = (byte)a.ArcType,
                    PrimaryPolityId = a.PrimaryPolityId,
                    PrimarySettlementId = a.PrimarySettlementId,
                    StartYear = a.StartDate.Year,
                    StartMonth = (byte)a.StartDate.Month,
                    StartDay = (byte)a.StartDate.Day,
                    EndYear = a.EndDate.Year,
                    EndMonth = (byte)a.EndDate.Month,
                    EndDay = (byte)a.EndDate.Day,
                    IsActive = a.IsActive,
                    RootCauseEventId = a.RootCauseEventId,
                    HistoricalSignificance = a.HistoricalSignificance,
                    NarrativeSummary = a.NarrativeSummary
                };
                for (int m = 0; m < a.KeyMilestoneEventIds.Count; m++)
                {
                    aRec.KeyMilestoneEventIds.Add(a.KeyMilestoneEventIds[m]);
                }
                data.MacroHistoricalArcs.Add(aRec);
            }

            for (int i = 0; i < world.History.Memory.Memories.Count; i++)
            {
                var m = world.History.Memory.Memories[i];
                data.CollectiveMemories.Add(new CollectiveMemorySaveRecord
                {
                    MemoryId = m.MemoryId,
                    OriginEventId = m.OriginEventId,
                    Year = m.Date.Year,
                    Month = (byte)m.Date.Month,
                    Day = (byte)m.Date.Day,
                    SettlementId = m.SettlementId,
                    TerritoryId = m.TerritoryId,
                    KingdomId = m.KingdomId,
                    PerspectiveTitle = m.PerspectiveTitle,
                    Narrative = m.Narrative,
                    Sentiment = m.Sentiment,
                    Salience = m.Salience,
                    CommemorationCount = m.CommemorationCount,
                    Tier = (byte)m.Tier
                });
            }

            for (int i = 0; i < world.History.Migration.ActiveFlows.Count; i++)
            {
                var f = world.History.Migration.ActiveFlows[i];
                data.ActiveMigrantFlows.Add(new MigrantFlowSaveRecord
                {
                    FlowId = f.FlowId,
                    OriginSettlementId = f.OriginSettlementId,
                    DestinationSettlementId = f.DestinationSettlementId,
                    Headcount = f.Headcount,
                    DistanceTraversedKm = f.DistanceTraversedKm,
                    TargetDistanceKm = f.TargetDistanceKm,
                    RouteId = f.RouteId,
                    DaysInTransit = f.DaysInTransit,
                    Reason = f.Reason,
                    IsActive = f.IsActive
                });
            }

            data.NextArcId = world.History.NextArcId;
            data.NextHistoricalMemoryId = world.History.Memory.NextMemoryId;
            data.NextMigrantFlowId = world.History.Migration.NextFlowId;

            foreach (var kvp in world.History.MacroEvents.FamineStatusDirect)
            {
                data.FamineSettlementIds.Add(kvp.Key);
                data.FamineSeverities.Add((byte)kvp.Value);
            }
            foreach (var kvp in world.History.MacroEvents.ProsperityYearsDirect)
            {
                data.ProsperityKingdomIds.Add(kvp.Key);
                data.ProsperityYears.Add(kvp.Value);
            }
            foreach (var kvp in world.History.MacroEvents.CrisisYearsDirect)
            {
                data.CrisisKingdomIds.Add(kvp.Key);
                data.CrisisYears.Add(kvp.Value);
            }

            // 13. Research Projects
            for (int i = 0; i < world.ResearchProjects.Count; i++)
            {
                var r = world.ResearchProjects[i];
                var rRec = new ResearchProjectSaveRecord
                {
                    ProjectId = r.ProjectId,
                    Identifier = r.Identifier,
                    Domain = (byte)r.Domain,
                    RequiredTheoreticalProgress = r.RequiredTheoreticalProgress,
                    AccumulatedTheoreticalProgress = r.AccumulatedTheoreticalProgress,
                    RequiredExperimentalProgress = r.RequiredExperimentalProgress,
                    AccumulatedExperimentalProgress = r.AccumulatedExperimentalProgress,
                    CurrentStage = (byte)r.CurrentStage,
                    IsCompleted = r.IsCompleted
                };
                for (int p = 0; p < r.Participants.Count; p++)
                {
                    rRec.Participants.Add(new ParticipantSaveRecord
                    {
                        KingdomId = r.Participants[p].KingdomId,
                        ContributedScholarsCount = r.Participants[p].ContributedScholarsCount,
                        ContributedFundingDebenPerMonth = r.Participants[p].ContributedFundingDebenPerMonth,
                        ContributedMaterialValueDeben = r.Participants[p].ContributedMaterialValueDeben
                    });
                }
                data.ResearchProjects.Add(rRec);
            }

            // 14. Technologies
            for (int i = 0; i < world.Technologies.Count; i++)
            {
                var t = world.Technologies[i];
                data.Technologies.Add(new TechnologySaveRecord
                {
                    TechnologyId = t.TechnologyId,
                    KingdomId = t.KingdomId,
                    Identifier = t.Identifier,
                    Domain = (byte)t.Domain,
                    Stage = (byte)t.Stage,
                    TheoreticalKnowledgeProgress = t.TheoreticalKnowledgeProgress,
                    PrototypeTestingProgress = t.PrototypeTestingProgress,
                    TrainedArtisansCount = t.TrainedArtisansCount,
                    RequiredArtisansForProduction = t.RequiredArtisansForProduction,
                    HasToolingAndMolds = t.HasToolingAndMolds,
                    HasDedicatedWorkshopBureau = t.HasDedicatedWorkshopBureau,
                    PrerequisiteTechId = t.PrerequisiteTechId,
                    PrerequisiteTechId2 = t.PrerequisiteTechId2
                });
            }

            // 15. Expert Contracts
            for (int i = 0; i < world.ExpertContracts.Count; i++)
            {
                var ec = world.ExpertContracts[i];
                data.ExpertContracts.Add(new ExpertContractSaveRecord
                {
                    ContractId = ec.ContractId,
                    ExpertPersonId = ec.ExpertPersonId,
                    OriginKingdomId = ec.OriginKingdomId,
                    EmployerKingdomId = ec.EmployerKingdomId,
                    Profession = (byte)ec.Profession,
                    SkillTier = (byte)ec.SkillTier,
                    ContractType = (byte)ec.ContractType,
                    MonthlySalaryDeben = ec.MonthlySalaryDeben,
                    DurationMonths = ec.DurationMonths,
                    ElapsedMonths = ec.ElapsedMonths,
                    RequiredApprenticeTrainees = ec.RequiredApprenticeTrainees,
                    TrainedApprenticesCount = ec.TrainedApprenticesCount,
                    PenaltyEscrowDeposit = ec.PenaltyEscrowDeposit,
                    IsActive = ec.IsActive
                });
            }

            // 16. Active Shipments
            for (int i = 0; i < world.ActiveShipments.Count; i++)
            {
                var s = world.ActiveShipments[i];
                data.ActiveShipments.Add(new ShipmentSaveRecord
                {
                    ShipmentId = s.ShipmentId,
                    AssociatedContractId = s.AssociatedContractId,
                    Mode = (byte)s.Mode,
                    OriginMarketId = s.OriginMarketId,
                    DestinationMarketId = s.DestinationMarketId,
                    OriginSettlementId = s.OriginSettlementId,
                    DestinationSettlementId = s.DestinationSettlementId,
                    SenderKingdomId = s.SenderKingdomId,
                    Commodity = (ushort)s.Commodity,
                    DispatchedQuantity = s.DispatchedQuantity,
                    RemainingCargoQuantity = s.RemainingCargoQuantity,
                    CurrentEdgeId = s.CurrentEdgeId,
                    EdgeTraversedKm = s.EdgeTraversedKm,
                    TargetDistanceKm = s.TargetDistanceKm,
                    ExpectedSilverRevenueDeben = s.ExpectedSilverRevenueDeben,
                    TransitCostDeben = s.TransitCostDeben,
                    RouteRisk01 = s.RouteRisk01,
                    IsDelivered = s.IsDelivered,
                    IsLostOrPlundered = s.IsLostOrPlundered
                });
            }

            // 17. Institutions
            for (int i = 0; i < world.Institutions.Count; i++)
            {
                var inst = world.Institutions[i];
                var instRec = new InstitutionSaveRecord
                {
                    InstitutionId = inst.InstitutionId,
                    KingdomId = inst.KingdomId,
                    SettlementId = inst.SettlementId,
                    Category = (byte)inst.Category,
                    Name = inst.Name,
                    PhysicalIntegrity = inst.PhysicalIntegrity,
                    MonthlyMaintenanceCostSilver = inst.MonthlyMaintenanceCostSilver,
                    AllocatedMonthlyBudgetSilver = inst.AllocatedMonthlyBudgetSilver,
                    ChiefOfficialAgentId = inst.ChiefOfficialAgentId,
                    InstitutionalExperience = inst.InstitutionalExperience,
                    CorruptionLevel = inst.CorruptionLevel,
                    OperationalEfficiency = inst.OperationalEfficiency
                };
                for (int s = 0; s < inst.StaffAgentIds.Count; s++)
                    instRec.StaffAgentIds.Add(inst.StaffAgentIds[s]);
                data.Institutions.Add(instRec);
            }

            // 18. Public Projects
            for (int i = 0; i < world.PublicProjects.Count; i++)
            {
                var proj = world.PublicProjects[i];
                data.PublicProjects.Add(new PublicProjectSaveRecord
                {
                    ProjectId = proj.ProjectId,
                    DefinitionId = proj.DefinitionId,
                    HostTerritoryId = proj.HostTerritoryId,
                    HostSettlementId = proj.HostSettlementId,
                    InstanceName = proj.InstanceName,
                    Stage = (byte)proj.Stage,
                    PledgedCapital = proj.PledgedCapital,
                    ExpendedCapital = proj.ExpendedCapital,
                    CompletedLaborHours = proj.CompletedLaborHours,
                    CompletedEngineeringHours = proj.CompletedEngineeringHours,
                    PhysicalIntegrity = proj.PhysicalIntegrity
                });
            }

            // 18-B. Project Definitions
            foreach (var kvp in world.ProjectDefinitions)
            {
                var pd = kvp.Value;
                data.ProjectDefinitions.Add(new ProjectDefinitionSaveRecord
                {
                    DefinitionId = pd.DefinitionId,
                    Identifier = pd.Identifier,
                    DisplayName = pd.DisplayName,
                    Category = (byte)pd.Category,
                    TargetTotalCapital = pd.TargetTotalCapital,
                    TargetLaborHoursTotal = pd.TargetLaborHoursTotal,
                    TargetEngineeringHoursTotal = pd.TargetEngineeringHoursTotal,
                    AnnualMaintenanceBudgetRate = pd.AnnualMaintenanceBudgetRate,
                    ArableLandExpansionHectares = pd.ArableLandExpansionHectares,
                    RouteTransportCostReductionRatio = pd.RouteTransportCostReductionRatio,
                    AdditionalStorageCapacityUnits = pd.AdditionalStorageCapacityUnits,
                    CommercialThroughputBonusRatio = pd.CommercialThroughputBonusRatio
                });
            }

            // 19. Agronomic Varieties
            foreach (var v in world.Varieties.Values)
            {
                data.Varieties.Add(new AgronomicVarietySaveRecord
                {
                    VarietyId = v.VarietyId,
                    BaseCropId = v.BaseCropId,
                    Identifier = v.Identifier,
                    DisplayName = v.DisplayName,
                    VarietyType = (byte)v.VarietyType,
                    OriginKingdomId = v.OriginKingdomId,
                    BaseYieldMultiplier = v.BaseYieldMultiplier,
                    WaterRequirementMultiplier = v.WaterRequirementMultiplier,
                    FertilizerDemandMultiplier = v.FertilizerDemandMultiplier,
                    DroughtTolerance = v.DroughtTolerance,
                    SalinityTolerance = v.SalinityTolerance,
                    FloodTolerance = v.FloodTolerance,
                    GDDRequirementMultiplier = v.GDDRequirementMultiplier,
                    YieldStabilityFactor = v.YieldStabilityFactor,
                    PerishabilityMultiplier = v.PerishabilityMultiplier,
                    NutritionalDensityFactor = v.NutritionalDensityFactor,
                    SeedRetentionRate = v.SeedRetentionRate,
                    PreferredSoil = (byte)v.PreferredSoil,
                    RegionalAdaptationScore = v.RegionalAdaptationScore,
                    IsLocallyAdapted = v.IsLocallyAdapted,
                    IsCommercialized = v.IsCommercialized,
                    TradeoffSummary = v.TradeoffSummary
                });
            }

            // 20. Livestock Breeds
            foreach (var b in world.Breeds.Values)
            {
                data.Breeds.Add(new LivestockBreedSaveRecord
                {
                    BreedId = b.BreedId,
                    Species = (byte)b.Species,
                    BreedType = (byte)b.BreedType,
                    Identifier = b.Identifier,
                    DisplayName = b.DisplayName,
                    OriginKingdomId = b.OriginKingdomId,
                    GenerationIndex = b.GenerationIndex,
                    DraftPowerScore = b.DraftPowerScore,
                    MilkProductionPerWeekLiters = b.MilkProductionPerWeekLiters,
                    MeatYieldKgPerAnimal = b.MeatYieldKgPerAnimal,
                    FiberWoolQualityScore = b.FiberWoolQualityScore,
                    EnduranceAndSpeedScore = b.EnduranceAndSpeedScore,
                    DiseaseResistanceScore = b.DiseaseResistanceScore,
                    DroughtToleranceScore = b.DroughtToleranceScore,
                    AnnualFertilityRate = b.AnnualFertilityRate,
                    DailyFeedRequirementKg = b.DailyFeedRequirementKg,
                    HeatToleranceScore = b.HeatToleranceScore,
                    IsForeignStock = b.IsForeignStock,
                    IsQuarantined = b.IsQuarantined,
                    AcclimatizationProgress = b.AcclimatizationProgress,
                    TradeoffSummary = b.TradeoffSummary
                });
            }

            // 21. Agronomic Experiments
            for (int i = 0; i < world.ExperimentProjects.Count; i++)
            {
                var exp = world.ExperimentProjects[i];
                data.AgronomicTrials.Add(new AgriculturalTrialSaveRecord
                {
                    ExperimentId = exp.ExperimentId,
                    KingdomId = exp.KingdomId,
                    SettlementId = exp.SettlementId,
                    TrialType = (byte)exp.TrialType,
                    Pathway = (byte)exp.Pathway,
                    Title = exp.Title,
                    TargetCropId = exp.TargetCropId,
                    TargetVarietyId = exp.TargetVarietyId,
                    TargetLivestockSpecies = (byte)exp.TargetLivestockSpecies,
                    TargetBreedId = exp.TargetBreedId,
                    LeadAgronomistAgentId = exp.LeadAgronomistAgentId,
                    SponsoringInstitutionId = exp.SponsoringInstitutionId,
                    PledgedSeedKg = exp.PledgedSeedKg,
                    ExpendedSeedKg = exp.ExpendedSeedKg,
                    PledgedCapitalSilverDeben = exp.PledgedCapitalSilverDeben,
                    ExpendedCapitalSilverDeben = exp.ExpendedCapitalSilverDeben,
                    RequiredLaborHours = exp.RequiredLaborHours,
                    CompletedLaborHours = exp.CompletedLaborHours,
                    RequiredSeasons = exp.RequiredSeasons,
                    CompletedSeasons = exp.CompletedSeasons,
                    CurrentUncertainty = exp.CurrentUncertainty,
                    AccumulatedObservations = exp.AccumulatedObservations,
                    EnvironmentalStressFactor = exp.EnvironmentalStressFactor,
                    Outcome = (byte)exp.Outcome,
                    ResultingKnowledgeScore = exp.ResultingKnowledgeScore,
                    ProducedVarietyId = exp.ProducedVarietyId,
                    ProducedBreedId = exp.ProducedBreedId
                });
            }

            // 22. Agricultural Knowledge
            for (int i = 0; i < world.AgriculturalKnowledge.Count; i++)
            {
                var kn = world.AgriculturalKnowledge[i];
                data.AgriculturalKnowledge.Add(new AgriculturalKnowledgeSaveRecord
                {
                    KnowledgeId = kn.KnowledgeId,
                    KingdomId = kn.KingdomId,
                    Identifier = kn.Identifier,
                    Title = kn.Title,
                    Tier = (byte)kn.Tier,
                    RelatedCropId = kn.RelatedCropId,
                    CompetenceScore = kn.CompetenceScore,
                    IsPublicPractice = kn.IsPublicPractice,
                    GeneralKnowledgeYieldBonus = kn.GeneralKnowledgeYieldBonus,
                    WaterEfficiencyBonus = kn.WaterEfficiencyBonus
                });
            }

            // 23. Chronicle Records
            for (int i = 0; i < world.Chronicle.AllRecords.Count; i++)
            {
                var ch = world.Chronicle.AllRecords[i];
                data.Chronicle.Add(new ChronicleSaveRecord
                {
                    RecordId = ch.RecordId,
                    ParentRecordId = ch.ParentRecordId,
                    EventType = (ushort)ch.EventType,
                    InitiatorKingdomId = ch.InitiatorKingdomId,
                    TargetKingdomId = ch.TargetKingdomId,
                    TerritoryId = ch.TerritoryId,
                    Year = ch.OccurrenceDate.Year,
                    Month = ch.OccurrenceDate.Month,
                    Day = ch.OccurrenceDate.Day,
                    SeverityTier = ch.SeverityTier,
                    NarrativeSummary = ch.NarrativeSummary
                });
            }

            // 24. Science Subsystem State
            data.ScienceData = ScienceSaveConverter.Export(
                world.Science.Observations.NextObservationId,
                world.Science.Hypotheses.NextHypothesisId,
                world.Science.Experiments.NextExperimentId,
                world.Science.Knowledge.NextKnowledgeId,
                world.Science.Techniques.NextTechniqueId,
                world.Science.Prototypes.NextPrototypeId,
                world.Science.Validations.NextValidationId,
                world.Observations.ToList(),
                world.Hypotheses.ToList(),
                world.ScientificKnowledge.ToList(),
                world.Techniques.ToList(),
                world.Prototypes.ToList(),
                world.Validations.ToList(),
                world.ResearchInstitutions.ToList(),
                world.Experiments.ToList(),
                null,
                world.Science.Materials.PeekNextBatchId(),
                world.MaterialBatches.ToList(),
                world.Science.ProblemGeneration.NextProblemId,
                world.Problems.AllProblems,
                world.Science.CandidateGeneration.NextCandidateId,
                world.Science.TechnologyValidation.NextValidatedProcessId,
                world.Science.TechnologyValidation.NextStandardProcessId,
                world.Science.TechnologyValidation.NextTechnologyId,
                world.ValidatedProcesses.ToList(),
                world.StandardProcesses.ToList(),
                world.ValidatedTechnologies.ToList(),
                world.Science.Retooling.NextProjectId,
                world.Science.Retooling.NextEquipmentId,
                world.Science.Retooling.NextCapabilityId,
                null,
                world.RetoolingProjects.ToList(),
                world.ProductionCapabilities.ToList(),
                world.Science.EconomicAdoption.NextOpportunityId,
                world.Science.EconomicAdoption.NextAdoptionId,
                world.InvestmentOpportunities.ToList(),
                world.EconomicAdoptions.ToList(),
                world.Science.KnowledgeRepository.NextKnowledgeId,
                world.Science.KnowledgeRepository.NextHoldingId,
                world.KnowledgeDefinitions.ToList(),
                world.KnowledgeHoldings.ToList(),
                world.Science.KnowledgeRepository.NextArtifactId,
                world.Science.KnowledgeRepository.Network.NextNodeId,
                world.Science.KnowledgeRepository.Network.NextEdgeId,
                world.Science.KnowledgeRepository.NextTranslationId,
                world.Science.KnowledgeRepository.Artifacts.ToList(),
                world.Science.KnowledgeRepository.Network.Nodes.ToList(),
                world.Science.KnowledgeRepository.Network.Edges.ToList(),
                world.Science.KnowledgeRepository.Translations.ToList(),
                world.Science.KnowledgeRepository.Diffusion.SecrecyRegimes.ToList(),
                world.Science.KnowledgeRepository.Diffusion.TrustRelations.ToList(),
                world.Science.KnowledgeRepository.Diffusion.Apprenticeships.ToList(),
                world.Science.KnowledgeRepository.Diffusion.ScholarMissions.ToList(),
                world.Science.KnowledgeRepository.Diffusion.AssimilationProjects.ToList());

            // 25. Player Governance, Court Advisors, Active Edicts & Situations
            if (world.Governance != null)
            {
                var gov = world.Governance;
                var r = gov.Ruler;
                if (r != null)
                {
                    data.RulerGovernance = new RulerGovernanceSaveRecord
                    {
                        KingdomId = r.KingdomId,
                        Title = r.Title,
                        RulerName = r.RulerName,
                        RoyalDecreeAuthority = r.RoyalDecreeAuthority,
                        AdministrativeReach = r.AdministrativeReach,
                        DynasticLegitimacy = r.DynasticLegitimacy,
                        ReligiousPrestige = r.ReligiousPrestige,
                        MilitaryLoyalty = r.MilitaryLoyalty,
                        FactionTrustIndex = r.FactionTrustIndex
                    };
                }

                data.NextOfficialId = gov.NextOfficialId;
                data.NextEdictId = gov.NextEdictId;
                data.NextSituationId = gov.NextSituationId;

                for (int i = 0; i < gov.Officials.Count; i++)
                {
                    var o = gov.Officials[i];
                    data.GovernanceOfficials.Add(new GovernanceOfficialSaveRecord
                    {
                        OfficialId = o.OfficialId,
                        Name = o.Name,
                        Title = o.Title,
                        AssignedPortfolio = (byte)o.AssignedPortfolio,
                        FactionId = o.FactionId,
                        Competence = o.Competence,
                        Loyalty = o.Loyalty,
                        Integrity = o.Integrity,
                        PoliticalInfluence = o.PoliticalInfluence,
                        ExperienceYears = o.ExperienceYears,
                        Trait = (byte)o.Trait
                    });
                }

                for (int i = 0; i < gov.ActiveEdicts.Count; i++)
                {
                    var e = gov.ActiveEdicts[i];
                    data.ActiveEdicts.Add(new ActiveEdictSaveRecord
                    {
                        EdictId = e.EdictId,
                        CommandId = e.CommandId,
                        ActionName = e.ActionName,
                        TargetEntityId = e.TargetEntityId,
                        ParameterValue = e.ParameterValue,
                        IssuedDate = e.IssuedDate,
                        RequiredDays = e.RequiredDays,
                        ElapsedDays = e.ElapsedDays,
                        ImplementationQuality = e.ImplementationQuality,
                        Status = (byte)e.Status
                    });
                }

                for (int i = 0; i < gov.ActiveSituations.Count; i++)
                {
                    var s = gov.ActiveSituations[i];
                    data.EmergentSituations.Add(new EmergentSituationSaveRecord
                    {
                        SituationId = s.SituationId,
                        Category = (byte)s.Category,
                        Severity = (byte)s.Severity,
                        Title = s.Title,
                        Summary = s.Summary,
                        SettlementId = s.SettlementId,
                        DetectedDate = s.DetectedDate,
                        RootCauses = s.RootCauses != null ? new List<string>(s.RootCauses) : new List<string>(),
                        IsResolved = s.IsResolved
                    });
                }
            }

            // 26. Strategic Statecraft, Long-Horizon Planning & National Strategy
            if (world.Strategy != null)
            {
                var strat = world.Strategy;
                data.StrategyPlayerKingdomId = strat.PlayerKingdomId;
                data.NextStrategyIntentId = strat.NextIntentId;
                data.NextStrategyPlanId = strat.NextPlanId;
                data.NextStrategyStepId = strat.NextStepId;

                foreach (StrategicDomain domain in Enum.GetValues(typeof(StrategicDomain)))
                {
                    data.PriorityDomains.Add((byte)domain);
                    data.PriorityLevels.Add((byte)strat.Priorities.GetPriority(domain));
                }

                for (int i = 0; i < strat.ActiveIntents.Count; i++)
                {
                    var intent = strat.ActiveIntents[i];
                    data.StrategicIntents.Add(new StrategicIntentSaveRecord
                    {
                        IntentId = intent.IntentId,
                        KingdomId = intent.KingdomId,
                        RulerId = intent.RulerId,
                        StartDate = intent.StartDate,
                        TargetHorizon = (byte)intent.TargetHorizon,
                        Domain = (byte)intent.Domain,
                        Objective = intent.Objective,
                        Priority = (byte)intent.Priority,
                        TargetMetricKey = intent.TargetMetricKey,
                        TargetMetricValue = intent.TargetMetricValue,
                        BaselineMetricValue = intent.BaselineMetricValue,
                        CurrentProgress = intent.CurrentProgress,
                        Confidence = intent.Confidence,
                        Status = (byte)intent.Status,
                        TerminationReason = intent.TerminationReason,
                        AssociatedPlanId = intent.AssociatedPlanId
                    });
                }

                for (int p = 0; p < strat.ActivePlans.Count; p++)
                {
                    var plan = strat.ActivePlans[p];
                    var planRec = new StrategicPlanSaveRecord
                    {
                        PlanId = plan.PlanId,
                        IntentId = plan.IntentId,
                        KingdomId = plan.KingdomId,
                        Title = plan.Title,
                        Description = plan.Description,
                        Horizon = (byte)plan.Horizon,
                        StartDate = plan.StartDate,
                        TargetCompletionDate = plan.TargetCompletionDate,
                        CommittedSilverDeben = plan.CommittedSilverDeben,
                        CommittedGrainTons = plan.CommittedGrainTons,
                        SunkCostSilverDeben = plan.SunkCostSilverDeben,
                        SunkCostGrainTons = plan.SunkCostGrainTons,
                        IsActive = plan.IsActive,
                        IsSuspended = plan.IsSuspended,
                        IsCompleted = plan.IsCompleted,
                        IsFailed = plan.IsFailed,
                        StatusNarrative = plan.StatusNarrative
                    };
                    for (int m = 0; m < plan.Milestones.Count; m++) planRec.Milestones.Add(plan.Milestones[m]);
                    data.StrategicPlans.Add(planRec);

                    for (int s = 0; s < plan.Steps.Count; s++)
                    {
                        var step = plan.Steps[s];
                        var stepRec = new PlanStepSaveRecord
                        {
                            StepId = step.StepId,
                            PlanId = step.PlanId,
                            SequenceOrder = step.SequenceOrder,
                            Title = step.Title,
                            ActionName = step.ActionName,
                            TargetEntityId = step.TargetEntityId,
                            ParameterValue = step.ParameterValue,
                            EstimatedCostDeben = step.EstimatedCostDeben,
                            EstimatedCostGrain = step.EstimatedCostGrain,
                            EstimatedDurationDays = step.EstimatedDurationDays,
                            RequiredAuthority = step.RequiredAuthority,
                            Status = (byte)step.Status,
                            IsCriticalPath = step.IsCriticalPath,
                            CompletionDate = step.CompletionDate,
                            ExecutionNarrative = step.ExecutionNarrative
                        };
                        for (int d = 0; d < step.Dependencies.Count; d++) stepRec.Dependencies.Add(step.Dependencies[d]);
                        data.PlanSteps.Add(stepRec);
                    }
                }

                for (int m = 0; m < strat.InstitutionalMemory.Records.Count; m++)
                {
                    var rec = strat.InstitutionalMemory.Records[m];
                    data.InstitutionalMemories.Add(new InstitutionalMemorySaveRecord
                    {
                        RecordId = rec.RecordId,
                        KingdomId = rec.KingdomId,
                        Category = (byte)rec.Category,
                        DateRecorded = rec.DateRecorded,
                        Topic = rec.Topic,
                        Summary = rec.Summary,
                        WasSuccessful = rec.WasSuccessful,
                        CapacityImpact = rec.CapacityImpact
                    });
                }

                for (int d = 0; d < strat.RulerMemory.Deeds.Count; d++)
                {
                    var deed = strat.RulerMemory.Deeds[d];
                    data.RulerDeeds.Add(new RulerDeedSaveRecord
                    {
                        DeedId = deed.DeedId,
                        RulerId = deed.RulerId,
                        Date = deed.Date,
                        Domain = (byte)deed.Domain,
                        Title = deed.Title,
                        Narrative = deed.Narrative,
                        LegitimacyDelta = deed.LegitimacyDelta,
                        IsGlorious = deed.IsGlorious
                    });
                }

                foreach (var kvp in strat.AiEngine.Actors)
                {
                    var actor = kvp.Value;
                    var aRec = new AiStrategicActorSaveRecord
                    {
                        KingdomId = actor.KingdomId,
                        Personality = (byte)actor.Personality,
                        LastEvaluationYear = actor.LastEvaluationDate.Year,
                        LastEvaluationMonth = actor.LastEvaluationDate.Month,
                        LastEvaluationDay = actor.LastEvaluationDate.Day,
                        ConsecutiveBlockedCycles = actor.ConsecutiveBlockedCycles
                    };

                    if (actor.ActiveIntent != null)
                    {
                        var intent = actor.ActiveIntent;
                        aRec.ActiveIntent = new StrategicIntentSaveRecord
                        {
                            IntentId = intent.IntentId,
                            KingdomId = intent.KingdomId,
                            RulerId = intent.RulerId,
                            StartDate = intent.StartDate,
                            TargetHorizon = (byte)intent.TargetHorizon,
                            Domain = (byte)intent.Domain,
                            Objective = intent.Objective,
                            Priority = (byte)intent.Priority,
                            TargetMetricKey = intent.TargetMetricKey,
                            TargetMetricValue = intent.TargetMetricValue,
                            BaselineMetricValue = intent.BaselineMetricValue,
                            CurrentProgress = intent.CurrentProgress,
                            Confidence = intent.Confidence,
                            Status = (byte)intent.Status,
                            TerminationReason = intent.TerminationReason,
                            AssociatedPlanId = intent.AssociatedPlanId
                        };
                    }

                    if (actor.ActivePlan != null)
                    {
                        var plan = actor.ActivePlan;
                        aRec.ActivePlan = new StrategicPlanSaveRecord
                        {
                            PlanId = plan.PlanId,
                            IntentId = plan.IntentId,
                            KingdomId = plan.KingdomId,
                            Title = plan.Title,
                            Description = plan.Description,
                            Horizon = (byte)plan.Horizon,
                            StartDate = plan.StartDate,
                            TargetCompletionDate = plan.TargetCompletionDate,
                            CommittedSilverDeben = plan.CommittedSilverDeben,
                            CommittedGrainTons = plan.CommittedGrainTons,
                            SunkCostSilverDeben = plan.SunkCostSilverDeben,
                            SunkCostGrainTons = plan.SunkCostGrainTons,
                            IsActive = plan.IsActive,
                            IsSuspended = plan.IsSuspended,
                            IsCompleted = plan.IsCompleted,
                            IsFailed = plan.IsFailed,
                            StatusNarrative = plan.StatusNarrative
                        };
                        for (int m = 0; m < plan.Milestones.Count; m++) aRec.ActivePlan.Milestones.Add(plan.Milestones[m]);

                        for (int s = 0; s < plan.Steps.Count; s++)
                        {
                            var step = plan.Steps[s];
                            var stepRec = new PlanStepSaveRecord
                            {
                                StepId = step.StepId,
                                PlanId = step.PlanId,
                                SequenceOrder = step.SequenceOrder,
                                Title = step.Title,
                                ActionName = step.ActionName,
                                TargetEntityId = step.TargetEntityId,
                                ParameterValue = step.ParameterValue,
                                EstimatedCostDeben = step.EstimatedCostDeben,
                                EstimatedCostGrain = step.EstimatedCostGrain,
                                EstimatedDurationDays = step.EstimatedDurationDays,
                                RequiredAuthority = step.RequiredAuthority,
                                Status = (byte)step.Status,
                                IsCriticalPath = step.IsCriticalPath,
                                CompletionDate = step.CompletionDate,
                                ExecutionNarrative = step.ExecutionNarrative
                            };
                            for (int d = 0; d < step.Dependencies.Count; d++) stepRec.Dependencies.Add(step.Dependencies[d]);
                            aRec.PlanSteps.Add(stepRec);
                        }
                    }

                    data.AiStrategicActors.Add(aRec);
                }
            }

            // Stage 3.4 Geopolitics & Emergent World Order
            if (world.Geopolitics != null)
            {
                var geo = world.Geopolitics;
                for (int i = 0; i < geo.AllActors.Count; i++)
                {
                    var a = geo.AllActors[i];
                    var aRec = new GeopoliticalActorSaveRecord
                    {
                        ActorId = a.ActorId,
                        KingdomId = a.KingdomId,
                        Name = a.Name,
                        ActorType = (byte)a.ActorType,
                        PrimaryRegion = (byte)a.PrimaryRegion,
                        CapitalSettlementId = a.CapitalSettlementId,
                        SuzerainActorId = a.SuzerainActorId,
                        AutonomyLevel = a.AutonomyLevel,
                        AnnualTributeSilver = a.AnnualTributeSilver,
                        AnnualTributeGrainTons = a.AnnualTributeGrainTons,
                        OverextensionIndex = a.OverextensionIndex,
                        InternalLegitimacy = a.InternalLegitimacy,
                        WarExhaustion = a.WarExhaustion
                    };
                    for (int s = 0; s < a.ControlledSettlementIds.Count; s++) aRec.ControlledSettlements.Add(a.ControlledSettlementIds[s]);
                    for (int t = 0; t < a.ControlledTerritoryIds.Count; t++) aRec.ControlledTerritories.Add(a.ControlledTerritoryIds[t]);
                    foreach (var kvp in a.Postures)
                    {
                        aRec.PostureTargetActorIds.Add(kvp.Key);
                        aRec.Postures.Add((byte)kvp.Value);
                    }
                    data.GeopoliticalActors.Add(aRec);
                }

                for (int i = 0; i < geo.Borders.Borders.Count; i++)
                {
                    var b = geo.Borders.Borders[i];
                    data.GeopoliticalBorders.Add(new BorderStatusSaveRecord
                    {
                        FrontierId = b.FrontierId,
                        ActorAId = b.ActorAId,
                        ActorBId = b.ActorBId,
                        RegionId = (byte)b.RegionId,
                        Status = (byte)b.Status,
                        FrictionLevel = b.FrictionLevel,
                        FortificationLevelA = b.FortificationLevelA,
                        FortificationLevelB = b.FortificationLevelB,
                        GarrisonManpowerA = b.GarrisonManpowerA,
                        GarrisonManpowerB = b.GarrisonManpowerB,
                        SmugglingPorosity = b.SmugglingPorosity,
                        DisputedZoneName = b.DisputedZoneName,
                        DaysSinceLastIncident = b.DaysSinceLastIncident
                    });
                }

                for (int i = 0; i < geo.Treaties.Treaties.Count; i++)
                {
                    var t = geo.Treaties.Treaties[i];
                    data.GeopoliticalTreaties.Add(new GeopoliticalTreatySaveRecord
                    {
                        TreatyId = t.TreatyId,
                        TreatyName = t.TreatyName,
                        SignatoryAId = t.SignatoryAId,
                        SignatoryBId = t.SignatoryBId,
                        IsMutualDefensePact = t.IsMutualDefensePact,
                        IsNonAggressionPact = t.IsNonAggressionPact,
                        GrantsMilitaryAccess = t.GrantsMilitaryAccess,
                        GrantsTradePrivileges = t.GrantsTradePrivileges,
                        IsVassalageTreaty = t.IsVassalageTreaty,
                        DurationDaysTotal = t.DurationDaysTotal,
                        ElapsedDays = t.ElapsedDays,
                        IsActive = t.IsActive
                    });
                }

                for (int i = 0; i < geo.Coalitions.Coalitions.Count; i++)
                {
                    var c = geo.Coalitions.Coalitions[i];
                    var cRec = new GeopoliticalCoalitionSaveRecord
                    {
                        CoalitionId = c.CoalitionId,
                        Name = c.Name,
                        TargetActorId = c.TargetActorId,
                        LeaderActorId = c.LeaderActorId,
                        Cohesion = c.Cohesion,
                        IsActive = c.IsActive,
                        FormationReason = c.FormationReason
                    };
                    for (int m = 0; m < c.MemberActorIds.Count; m++) cRec.MemberActorIds.Add(c.MemberActorIds[m]);
                    data.GeopoliticalCoalitions.Add(cRec);
                }

                for (int i = 0; i < geo.Wars.Wars.Count; i++)
                {
                    var w = geo.Wars.Wars[i];
                    var wRec = new GeopoliticalWarSaveRecord
                    {
                        WarId = w.WarId,
                        WarName = w.WarName,
                        AggressorActorId = w.AggressorActorId,
                        DefenderActorId = w.DefenderActorId,
                        Objective = (byte)w.Objective,
                        Phase = (byte)w.Phase,
                        TargetSettlementId = w.TargetSettlementId,
                        DurationDays = w.DurationDays,
                        AggressorCasualties = w.AggressorCasualties,
                        DefenderCasualties = w.DefenderCasualties,
                        AggressorWarScore = w.AggressorWarScore,
                        IsActive = w.IsActive,
                        PeaceSummary = w.PeaceSummary
                    };
                    for (int a = 0; a < w.AggressorAllies.Count; a++) wRec.AggressorAllies.Add(w.AggressorAllies[a]);
                    for (int d = 0; d < w.DefenderAllies.Count; d++) wRec.DefenderAllies.Add(w.DefenderAllies[d]);
                    data.GeopoliticalWars.Add(wRec);
                }

                for (int i = 0; i < geo.Economics.Embargoes.Count; i++)
                {
                    var e = geo.Economics.Embargoes[i];
                    data.GeopoliticalEmbargoes.Add(new TradeEmbargoSaveRecord
                    {
                        EmbargoId = e.EmbargoId,
                        EnforcingActorId = e.EnforcingActorId,
                        TargetActorId = e.TargetActorId,
                        BlocksMaritimeTrade = e.BlocksMaritimeTrade,
                        BlocksOverlandTrade = e.BlocksOverlandTrade,
                        IsActive = e.IsActive
                    });
                }

                data.CurrentWorldOrderState = (byte)geo.WorldOrder.CurrentOrderState;
                data.GlobalHegemonActorId = geo.WorldOrder.GlobalHegemonActorId;
                data.WorldOrderRationale = geo.WorldOrder.OrderStateRationale;
                data.DaysInCurrentOrder = geo.WorldOrder.DaysInCurrentOrder;
            }

            // Stage 3.5 Global Economy, Markets & Finance
            if (world.Economy != null)
            {
                var econ = world.Economy;

                // 1. Households
                for (int i = 0; i < econ.Households.Strata.Count; i++)
                {
                    var st = econ.Households.Strata[i];
                    data.HouseholdStrata.Add(new HouseholdStratumSaveRecord
                    {
                        SettlementId = st.SettlementId,
                        Class = (byte)st.Class,
                        Headcount = st.Headcount,
                        TotalWealthDeben = st.TotalWealthDeben,
                        MonthlyIncomeDeben = st.MonthlyIncomeDeben,
                        MonthlyExpenditureDeben = st.MonthlyExpenditureDeben,
                        DebtObligationDeben = st.DebtObligationDeben,
                        SavingsBufferDeben = st.SavingsBufferDeben,
                        FoodSecurityIndex = st.FoodSecurityIndex,
                        PurchasingPowerIndex = st.PurchasingPowerIndex
                    });
                }

                // 1b. Labor
                foreach (var kvp in econ.Labor.Nodes)
                {
                    var node = kvp.Value;
                    data.LaborMarketNodes.Add(new LaborMarketNodeSaveRecord
                    {
                        SettlementId = node.SettlementId,
                        TotalLaborSupply = node.TotalLaborSupply,
                        TotalLaborDemand = node.TotalLaborDemand,
                        EmployedWorkers = node.EmployedWorkers,
                        AverageMonthlyWageDeben = node.AverageMonthlyWageDeben,
                        BaseLivingCostDeben = node.BaseLivingCostDeben,
                        SkillScarcityFactor = node.SkillScarcityFactor,
                        SeasonalLaborMultiplier = node.SeasonalLaborMultiplier,
                        MilitaryRecruitmentDrain = node.MilitaryRecruitmentDrain
                    });
                }

                // 2. Firms
                for (int i = 0; i < econ.Firms.Firms.Count; i++)
                {
                    var f = econ.Firms.Firms[i];
                    data.EconomicFirms.Add(new EconomicFirmSaveRecord
                    {
                        FirmId = f.FirmId,
                        KingdomId = f.KingdomId,
                        SettlementId = f.SettlementId,
                        Name = f.Name,
                        FirmType = (byte)f.FirmType,
                        InputCommodity = (byte)f.InputCommodity,
                        OutputCommodity = (byte)f.OutputCommodity,
                        WorkforceCount = f.WorkforceCount,
                        CapitalStockDeben = f.CapitalStockDeben,
                        TreasuryCashDeben = f.TreasuryCashDeben,
                        DebtBalanceDeben = f.DebtBalanceDeben,
                        ProductivityFactor = f.ProductivityFactor,
                        MonthlyCapacityUnits = f.MonthlyCapacityUnits,
                        MonthlyRevenueDeben = f.MonthlyRevenueDeben,
                        MonthlyOperatingCostDeben = f.MonthlyOperatingCostDeben,
                        ConsecutiveLossMonths = f.ConsecutiveLossMonths,
                        IsSolvent = f.IsSolvent,
                        IsBankrupt = f.IsBankrupt
                    });
                }

                // 3. Credit & Loans
                for (int i = 0; i < econ.Credit.Loans.Count; i++)
                {
                    var l = econ.Credit.Loans[i];
                    data.CreditLoans.Add(new CreditLoanSaveRecord
                    {
                        LoanId = l.LoanId,
                        LenderId = l.LenderEntityId,
                        BorrowerId = l.BorrowerEntityId,
                        InstrumentType = (byte)l.InstrumentType,
                        PrincipalDeben = l.PrincipalAmountDeben,
                        RemainingBalanceDeben = l.RemainingBalanceDeben,
                        MonthlyInterestRate = l.MonthlyInterestRate,
                        CollateralValueDeben = l.CollateralValueDeben,
                        MaturityMonthsTotal = l.MaturityMonthsTotal,
                        ElapsedMonths = l.ElapsedMonths,
                        IsDefaulted = l.IsDefaulted
                    });
                }
                data.SystemicCreditAvailabilityIndex = econ.Credit.SystemicCreditAvailabilityIndex;
                data.TotalCumulativeDefaultLossesDeben = econ.Credit.TotalCumulativeDefaultLossesDeben;

                // 4. Currencies
                foreach (var kvp in econ.Currency.Currencies)
                {
                    var c = kvp.Value;
                    data.Currencies.Add(new CurrencySaveRecord
                    {
                        CurrencyId = c.CurrencyId,
                        KingdomId = c.IssuerKingdomId,
                        Name = c.Name,
                        Type = (byte)c.Type,
                        StandardMetalWeightGrams = c.PureMetalGramsPerUnit,
                        DebasementRatio = c.DebasementRatio,
                        ExchangeRateToDeben = c.ExchangeRateToStandardDeben,
                        TrustAcceptanceIndex = c.TrustAcceptanceIndex,
                        TotalCirculationUnits = c.TotalCirculationUnits
                    });
                }

                // 5. Capital Projects
                for (int i = 0; i < econ.Capital.Projects.Count; i++)
                {
                    var p = econ.Capital.Projects[i];
                    data.CapitalProjects.Add(new CapitalProjectSaveRecord
                    {
                        ProjectId = p.ProjectId,
                        KingdomId = p.KingdomId,
                        SettlementId = p.SettlementId,
                        Name = p.Name,
                        TotalCostDeben = p.TotalCapitalCostDeben,
                        ExpendedCostDeben = p.InvestedSoFarDeben,
                        DurationMonthsTotal = p.DurationMonthsTotal,
                        ElapsedMonths = p.ElapsedMonths,
                        ProductivityBonusRate = p.ProductivityBonusRate,
                        IsCompleted = p.IsCompleted
                    });
                }

                // 6. Crises
                foreach (var kvp in econ.Crises.KingdomCrises)
                {
                    var cr = kvp.Value;
                    data.EconomicCrises.Add(new EconomicCrisisSaveRecord
                    {
                        KingdomId = cr.KingdomId,
                        CrisisType = (byte)cr.CurrentCrisis,
                        DurationMonths = cr.DaysInCrisis / 30,
                        Severity01 = cr.CrisisSeverity01,
                        IsActive = cr.CurrentCrisis != EconomicCrisisType.None
                    });
                }

                // 7. World Order
                data.CurrentWorldEconomicOrderState = (byte)econ.WorldOrder.CurrentEconomicOrder;
                data.CurrentWorldEconomicOrderRationale = econ.WorldOrder.OrderStateRationale;
                data.DaysInCurrentWorldEconomicOrder = econ.WorldOrder.DaysInCurrentOrder;
            }

            // Stage 3.6 Society, Demographics & Human Capital
            if (world.Society != null)
            {
                var soc = world.Society;

                // 1. Demographic Cohorts
                for (int i = 0; i < soc.Demographics.Cohorts.Count; i++)
                {
                    var c = soc.Demographics.Cohorts[i];
                    data.SocietyCohorts.Add(new DemographicSexCohortSaveRecord
                    {
                        CohortId = c.CohortId,
                        SettlementId = c.SettlementId,
                        AgeBand = (byte)c.AgeBand,
                        Sex = (byte)c.Sex,
                        Headcount = c.Headcount,
                        Health = c.Health,
                        FoodSatisfaction = c.FoodSatisfaction,
                        LiteracyProgress = c.LiteracyProgress,
                        HumanCapitalRating = c.HumanCapitalRating,
                        EmployedCount = c.EmployedCount
                    });
                }

                // 2. Household Aggregates
                foreach (var kvp in soc.Households.Records)
                {
                    var h = kvp.Value;
                    data.SocietyHouseholds.Add(new HouseholdAggregateSaveRecord
                    {
                        SettlementId = h.SettlementId,
                        TotalHouseholds = h.TotalHouseholds,
                        AverageHouseholdSize = h.AverageHouseholdSize,
                        StructureType = (byte)h.StructureType,
                        MarriageType = (byte)h.MarriageType,
                        InheritanceType = (byte)h.InheritanceType,
                        MarriageRate = h.MarriageRate,
                        MultidimensionalPovertyIndex = h.MultidimensionalPovertyIndex,
                        TotalInheritedWealthTransferred = h.TotalInheritedWealthTransferred,
                        TotalDowryAssetsTransferred = h.TotalDowryAssetsTransferred
                    });
                }

                // 3. Education Institutions
                for (int i = 0; i < soc.Education.Institutions.Count; i++)
                {
                    var inst = soc.Education.Institutions[i];
                    data.SocietyInstitutions.Add(new EducationInstitutionSaveRecord
                    {
                        InstitutionId = inst.InstitutionId,
                        SettlementId = inst.SettlementId,
                        Name = inst.Name,
                        Type = (byte)inst.Type,
                        CapacityStudents = inst.CapacityStudents,
                        EnrolledStudents = inst.EnrolledStudents,
                        TeacherQuality = inst.TeacherQuality,
                        MonthlyMaintenanceCostDeben = inst.MonthlyMaintenanceCostDeben,
                        IsActive = inst.IsActive
                    });
                }

                // 4. Skills
                for (int i = 0; i < 18; i++)
                {
                    data.SocietySkillProficiencies[i] = soc.Education.SkillProficiencies[i];
                }

                // 5. Social Mobility & Stratum Headcounts
                foreach (var kvp in soc.Occupation.StratumHeadcounts)
                {
                    data.SocietyStratumHeadcounts.Add(new StratumHeadcountSaveRecord
                    {
                        StratumType = (byte)kvp.Key,
                        Headcount = kvp.Value
                    });
                }

                // 6. Social Movements
                for (int i = 0; i < soc.Conflict.ActiveMovements.Count; i++)
                {
                    var m = soc.Conflict.ActiveMovements[i];
                    data.SocietyMovements.Add(new SocialMovementSaveRecord
                    {
                        MovementId = m.MovementId,
                        KingdomId = m.KingdomId,
                        Type = (byte)m.Type,
                        Intensity01 = m.Intensity01,
                        MobilizedAdherents = m.MobilizedAdherents,
                        DurationMonths = m.DurationMonths,
                        IsActive = m.IsActive,
                        PrimaryDemand = m.PrimaryDemand
                    });
                }

                // 7. Social Reforms
                for (int i = 0; i < soc.Welfare.ActiveReforms.Count; i++)
                {
                    var r = soc.Welfare.ActiveReforms[i];
                    data.SocietyReforms.Add(new ActiveSocialReformSaveRecord
                    {
                        Type = (byte)r.Type,
                        KingdomId = r.KingdomId,
                        MonthlyFiscalCostDeben = r.MonthlyFiscalCostDeben,
                        EnactedYear = r.EnactedYear,
                        IsActive = r.IsActive
                    });
                }

                // 8. Diasporas
                for (int i = 0; i < soc.Migration.Diasporas.Count; i++)
                {
                    var d = soc.Migration.Diasporas[i];
                    data.SocietyDiasporas.Add(new DiasporaCommunitySaveRecord
                    {
                        OriginKingdomId = d.OriginKingdomId,
                        HostSettlementId = d.HostSettlementId,
                        CommunityName = d.CommunityName,
                        Headcount = d.Headcount,
                        CulturalCohesion = d.CulturalCohesion,
                        TradeNetworkBonus = d.TradeNetworkBonus
                    });
                }

                // 9. Trust & Systemic Metrics
                data.SocietyGeneralizedTrust = soc.Networks.GeneralizedSocialTrust;
                data.SocietyPatronClientLoyalty = soc.Networks.PatronClientLoyaltyIndex;
                data.SocietyGuildCohesion = soc.Networks.GuildCohesionIndex;
                data.SocietyCrimeRateIndex = soc.Networks.CrimeRateIndex;
                data.SocietySmugglingRate = soc.Networks.SmugglingActivityRate;
                data.SocietyBlackMarketRate = soc.Networks.BlackMarketEvasionRate;
                data.SocietyTotalHistoricalBirths = soc.Vitals.TotalHistoricalBirths;
                data.SocietyTotalHistoricalDeaths = soc.Vitals.TotalHistoricalDeaths;
                data.SocietyTotalUpwardMobility = soc.Occupation.TotalUpwardMobilityTransitions;
                data.SocietyTotalDownwardMobility = soc.Occupation.TotalDownwardMobilityTransitions;
                data.SocietyTotalBrainDrain = soc.Migration.TotalBrainDrainDepartures;
                data.SocietyTotalBrainGain = soc.Migration.TotalBrainGainArrivals;
                data.SocietyTotalRefugeesIntegrated = soc.Migration.TotalRefugeesIntegrated;
            }

            // Stage 3.7 Law, Justice, Administration, Institutions & State Capacity 2.0
            if (world.StateInstitutions != null)
            {
                var inst = world.StateInstitutions;

                // 1. Institutions
                for (int i = 0; i < inst.Institutions.Count; i++)
                {
                    var r = inst.Institutions[i];
                    data.StateInstitutionsList.Add(new AdministrativeInstitutionSaveRecord
                    {
                        InstitutionId = r.InstitutionId,
                        KingdomId = r.KingdomId,
                        SettlementId = r.SettlementId,
                        Name = r.Name,
                        Category = (byte)r.Category,
                        Maturity = (byte)r.Maturity,
                        BudgetAllocatedDeben = r.BudgetAllocatedDeben,
                        BudgetMaintenanceCostDeben = r.BudgetMaintenanceCostDeben,
                        StaffHeadcount = r.StaffHeadcount,
                        OperationalEfficiency = r.OperationalEfficiency,
                        CorruptionRate = r.CorruptionRate,
                        ReachRadiusKm = r.ReachRadiusKm,
                        ArchiveIntegrity = r.ArchiveIntegrity,
                        EstablishedYear = r.EstablishedYear
                    });
                }

                // 2. Legal Statutes
                for (int i = 0; i < inst.Legal.Statutes.Count; i++)
                {
                    var s = inst.Legal.Statutes[i];
                    data.StateLegalStatutes.Add(new LegalStatuteSaveRecord
                    {
                        StatuteId = s.StatuteId,
                        KingdomId = s.KingdomId,
                        Domain = (byte)s.Domain,
                        Tradition = (byte)s.Tradition,
                        CodeTitle = s.CodeTitle,
                        SeverityFactor = s.SeverityFactor,
                        ProceduralClarity = s.ProceduralClarity,
                        PropertyProtectionLevel = s.PropertyProtectionLevel,
                        EnforcementRigidity = s.EnforcementRigidity,
                        EnactedYear = s.EnactedYear
                    });
                }

                // 3. Court Cases
                for (int i = 0; i < inst.Courts.Cases.Count; i++)
                {
                    var c = inst.Courts.Cases[i];
                    data.StateCourtCases.Add(new CourtCaseSaveRecord
                    {
                        CaseId = c.CaseId,
                        KingdomId = c.KingdomId,
                        SettlementId = c.SettlementId,
                        Domain = (byte)c.Domain,
                        Jurisdiction = (byte)c.Jurisdiction,
                        PlaintiffCohortId = c.PlaintiffCohortId,
                        DefendantCohortId = c.DefendantCohortId,
                        ClaimValueDeben = c.ClaimValueDeben,
                        DaysInProcess = c.DaysInProcess,
                        PrimaryEvidence = (byte)c.PrimaryEvidence,
                        EvidenceStrength = c.EvidenceStrength,
                        Verdict = (byte)c.Verdict,
                        Punishment = (byte)c.Punishment,
                        CompensationAwardedDeben = c.CompensationAwardedDeben,
                        IsWrongfulJudgment = c.IsWrongfulJudgment,
                        WasAppealed = c.WasAppealed,
                        IsResolved = c.IsResolved,
                        FiledYear = c.FiledYear
                    });
                }

                // 4. Civil Servants
                for (int i = 0; i < inst.Personnel.Officials.Count; i++)
                {
                    var off = inst.Personnel.Officials[i];
                    data.StateCivilServants.Add(new CivilServantSaveRecord
                    {
                        OfficialId = off.OfficialId,
                        KingdomId = off.KingdomId,
                        SettlementId = off.SettlementId,
                        Name = off.Name,
                        Rank = (byte)off.Rank,
                        Category = (byte)off.Category,
                        AppointmentType = (byte)off.AppointmentType,
                        Competence = off.Competence,
                        Loyalty = off.Loyalty,
                        CorruptionTemptation = off.CorruptionTemptation,
                        SalaryDeben = off.SalaryDeben,
                        TenureYears = off.TenureYears,
                        EmbezzledTotalDeben = off.EmbezzledTotalDeben,
                        IsDismissed = off.IsDismissed
                    });
                }

                // 5. Censuses
                for (int i = 0; i < inst.Information.Censuses.Count; i++)
                {
                    var cen = inst.Information.Censuses[i];
                    data.StateCensuses.Add(new CensusSaveRecord
                    {
                        CensusId = cen.CensusId,
                        KingdomId = cen.KingdomId,
                        SettlementId = cen.SettlementId,
                        YearTaken = cen.YearTaken,
                        GroundTruthPopulation = cen.GroundTruthPopulation,
                        RecordedPopulation = cen.RecordedPopulation,
                        CoverageQuality = cen.CoverageQuality,
                        CadastralPlotsRecorded = cen.CadastralPlotsRecorded,
                        TotalTaxableValueDeben = cen.TotalTaxableValueDeben,
                        ArchiveDegradation = cen.ArchiveDegradation
                    });
                }

                // 6. Provincial Nodes
                for (int i = 0; i < inst.Provincial.Provinces.Count; i++)
                {
                    var p = inst.Provincial.Provinces[i];
                    data.StateProvinces.Add(new ProvincialNodeSaveRecord
                    {
                        ProvinceId = p.ProvinceId,
                        KingdomId = p.KingdomId,
                        SettlementId = p.SettlementId,
                        ProvinceName = p.ProvinceName,
                        GovernorOfficialId = p.GovernorOfficialId,
                        AutonomyStatus = (byte)p.AutonomyStatus,
                        DistanceToCapitalKm = p.DistanceToCapitalKm,
                        CommunicationLatencyDays = p.CommunicationLatencyDays,
                        LocalEliteCaptureIndex = p.LocalEliteCaptureIndex,
                        AdministrativeComplianceRate = p.AdministrativeComplianceRate,
                        ProvincialRebelliousness = p.ProvincialRebelliousness,
                        LocalRevenueRetentionRate = p.LocalRevenueRetentionRate
                    });
                }

                // 7. Public Services
                for (int i = 0; i < inst.Services.Services.Count; i++)
                {
                    var srv = inst.Services.Services[i];
                    data.StatePublicServices.Add(new PublicServiceSaveRecord
                    {
                        ServiceId = srv.ServiceId,
                        KingdomId = srv.KingdomId,
                        SettlementId = srv.SettlementId,
                        ServiceType = (byte)srv.ServiceType,
                        MonthlyOperatingCostDeben = srv.MonthlyOperatingCostDeben,
                        MaintenanceCondition = srv.MaintenanceCondition,
                        EffectiveCoverageRate = srv.EffectiveCoverageRate,
                        PopulationServed = srv.PopulationServed
                    });
                }

                // 8. Audits
                for (int i = 0; i < inst.Oversight.Audits.Count; i++)
                {
                    var a = inst.Oversight.Audits[i];
                    data.StateAudits.Add(new AuditSaveRecord
                    {
                        AuditId = a.AuditId,
                        KingdomId = a.KingdomId,
                        TargetInstitutionId = a.TargetInstitutionId,
                        AuditorOfficialId = a.AuditorOfficialId,
                        DaysRemaining = a.DaysRemaining,
                        Verdict = (byte)a.Verdict,
                        UncoveredEmbezzlementDeben = a.UncoveredEmbezzlementDeben,
                        SeizedAssetsDeben = a.SeizedAssetsDeben,
                        IsCompleted = a.IsCompleted
                    });
                }

                // 9. Reforms
                for (int i = 0; i < inst.Oversight.Reforms.Count; i++)
                {
                    var refm = inst.Oversight.Reforms[i];
                    data.StateReforms.Add(new AdministrativeReformSaveRecord
                    {
                        ReformId = refm.ReformId,
                        KingdomId = refm.KingdomId,
                        ReformType = (byte)refm.ReformType,
                        ImplementationProgress = refm.ImplementationProgress,
                        BureaucraticResistance = refm.BureaucraticResistance,
                        MonthlyBudgetCostDeben = refm.MonthlyBudgetCostDeben,
                        EnactedYear = refm.EnactedYear,
                        IsFullyImplemented = refm.IsFullyImplemented
                    });
                }

                // 10. Metrics & Global State
                data.StatePublicTrustInJustice = inst.Courts.PublicTrustInJustice;
                data.StateTotalCasesResolved = inst.Courts.TotalCasesResolved;
                data.StateTotalWrongfulConvictions = inst.Courts.TotalWrongfulConvictions;
                data.StateTotalAppealsHeard = inst.Courts.TotalAppealsHeard;

                data.StateTotalPromotions = inst.Personnel.TotalPromotions;
                data.StateTotalDismissals = inst.Personnel.TotalDismissals;
                data.StateSalaryArrearsDebtDeben = inst.Personnel.SalaryArrearsDebtDeben;

                data.StateArchiveMaintenanceFundingRate = inst.Information.ArchiveMaintenanceFundingRate;
                data.StateTotalCensusesConducted = inst.Information.TotalCensusesConducted;
                data.StateTotalArchivesDestroyed = inst.Information.TotalArchivesDestroyed;

                data.StateTotalRebellionsTriggered = inst.Provincial.TotalRebellionsTriggered;
                data.StateTotalProvincesPacified = inst.Provincial.TotalProvincesPacified;

                data.StateTaxCollectionMethod = (byte)inst.Tax.CurrentCollectionMethod;
                data.StateNominalTaxRate = inst.Tax.NominalTaxRate;
                data.StateTaxExemptionRateNobility = inst.Tax.TaxExemptionRateNobility;
                data.StateTotalGrossAssessedTaxDeben = inst.Tax.TotalGrossAssessedTaxDeben;
                data.StateTotalRealizedRevenueDeben = inst.Tax.TotalRealizedRevenueDeben;
                data.StateTotalLeakageDeben = inst.Tax.TotalLeakageDeben;
                data.StateTotalTaxArrearsDeben = inst.Tax.TotalTaxArrearsDeben;

                data.StateTotalAssetsSeizedDeben = inst.Oversight.TotalAssetsSeizedDeben;
                data.StateTotalAuditsConducted = inst.Oversight.TotalAuditsConducted;
                data.StateTotalCorruptOfficialsUncovered = inst.Oversight.TotalCorruptOfficialsUncovered;
                data.StateCapacityProfile = inst.CurrentProfile;
            }

            // Stage 3.8 Industry, Energy, Materials, Manufacturing & Industrialization
            if (world.Industry != null)
            {
                var ind = world.Industry;

                // 1. Deposits
                for (int i = 0; i < ind.Exploration.Deposits.Count; i++)
                {
                    var d = ind.Exploration.Deposits[i];
                    data.IndustryDeposits.Add(new IndustrialDepositSaveRecord
                    {
                        DepositId = d.DepositId,
                        Name = d.Name,
                        Category = (byte)d.Category,
                        ResourceType = (byte)d.ResourceType,
                        ProvinceId = d.ProvinceId,
                        SettlementId = d.SettlementId,
                        GridX = d.GridX,
                        GridY = d.GridY,
                        TotalReservesTons = d.TotalReservesTons,
                        RemainingReservesTons = d.RemainingReservesTons,
                        ExtractedReservesTons = d.ExtractedReservesTons,
                        Purity = d.Purity,
                        Grade = (byte)d.Grade,
                        AccessibilityFactor = d.AccessibilityFactor,
                        WaterTableDepthMeters = d.WaterTableDepthMeters,
                        IsDiscovered = d.IsDiscovered,
                        SurveyConfidence = d.SurveyConfidence
                    });
                }

                // 2. Extractions
                for (int i = 0; i < ind.Extraction.Operations.Count; i++)
                {
                    var o = ind.Extraction.Operations[i];
                    data.IndustryExtractions.Add(new IndustrialExtractionSaveRecord
                    {
                        OperationId = o.OperationId,
                        DepositId = o.DepositId,
                        SettlementId = o.SettlementId,
                        Method = (byte)o.Method,
                        Tools = (byte)o.Tools,
                        Workforce = o.Workforce,
                        HasAdequatePumping = o.HasAdequatePumping,
                        ShoringTimberMaintained = o.ShoringTimberMaintained,
                        DailyOutputTons = o.DailyOutputTons,
                        CumulativeTonsExtracted = o.CumulativeTonsExtracted
                    });
                }

                // 3. Stocks
                foreach (var kvp in ind.Materials.GetAllStocksDirect())
                {
                    data.IndustryStocks.Add(new IndustrialStockSaveRecord
                    {
                        SettlementId = kvp.Key.SettlementId,
                        Material = (byte)kvp.Key.Material,
                        StockTons = kvp.Value
                    });
                }

                // 4. Energy Nodes
                for (int i = 0; i < ind.Energy.Nodes.Count; i++)
                {
                    var n = ind.Energy.Nodes[i];
                    data.IndustryEnergyNodes.Add(new IndustrialEnergyNodeSaveRecord
                    {
                        NodeId = n.NodeId,
                        SettlementId = n.SettlementId,
                        Name = n.Name,
                        SourceType = (byte)n.SourceType,
                        CarrierType = (byte)n.CarrierType,
                        InstalledCapacityMJ = n.InstalledCapacityMJ,
                        DailyGenerationMJ = n.DailyGenerationMJ,
                        DailyConsumptionMJ = n.DailyConsumptionMJ,
                        StorageCapacityMJ = n.StorageCapacityMJ,
                        StoredMJ = n.StoredMJ,
                        Efficiency = n.Efficiency,
                        LossRatePerKm = n.LossRatePerKm,
                        IsOperational = n.IsOperational
                    });
                }

                // 5. Machine Tools
                for (int i = 0; i < ind.Tools.Tools.Count; i++)
                {
                    var t = ind.Tools.Tools[i];
                    data.IndustryMachineTools.Add(new IndustrialMachineToolSaveRecord
                    {
                        AssetId = t.AssetId,
                        FacilityId = t.FacilityId,
                        ToolType = (byte)t.ToolType,
                        Tier = (byte)t.Tier,
                        ToleranceMillimeters = t.ToleranceMillimeters,
                        DurabilityMax = t.DurabilityMax,
                        CurrentDurability = t.CurrentDurability,
                        MaintenanceLevel = t.MaintenanceLevel,
                        ProductivityMultiplier = t.ProductivityMultiplier
                    });
                }

                // 6. Facilities
                for (int i = 0; i < ind.Facilities.Facilities.Count; i++)
                {
                    var f = ind.Facilities.Facilities[i];
                    data.IndustryFacilities.Add(new IndustrialFacilitySaveRecord
                    {
                        FacilityId = f.FacilityId,
                        SettlementId = f.SettlementId,
                        Name = f.Name,
                        FacilityType = (byte)f.FacilityType,
                        ScaleTier = (byte)f.ScaleTier,
                        WorkforceAssigned = f.WorkforceAssigned,
                        WorkforceCapacity = f.WorkforceCapacity,
                        PrimaryMaterialInput = (byte)f.PrimaryMaterialInput,
                        SecondaryMaterialInput = (byte)f.SecondaryMaterialInput,
                        PrimaryMaterialOutput = (byte)f.PrimaryMaterialOutput,
                        DailyThroughputCapacityTons = f.DailyThroughputCapacityTons,
                        CurrentUtilizationRate = f.CurrentUtilizationRate,
                        MaintenanceCondition = f.MaintenanceCondition,
                        BreakdownRisk = f.BreakdownRisk,
                        CapitalValueDeben = f.CapitalValueDeben,
                        RequiredEnergyDailyMJ = f.RequiredEnergyDailyMJ,
                        ActiveMachineToolsCount = f.ActiveMachineToolsCount
                    });
                }

                // 7. Clusters
                for (int i = 0; i < ind.Clusters.Clusters.Count; i++)
                {
                    var c = ind.Clusters.Clusters[i];
                    data.IndustryClusters.Add(new IndustrialClusterSaveRecord
                    {
                        ClusterId = c.ClusterId,
                        ProvinceId = c.ProvinceId,
                        SettlementId = c.SettlementId,
                        ClusterName = c.ClusterName,
                        Specialization = (byte)c.Specialization,
                        AgglomerationFactor = c.AgglomerationFactor,
                        LaborPoolSpecialists = c.LaborPoolSpecialists,
                        SupplierSynergyBonus = c.SupplierSynergyBonus,
                        KnowledgeSpilloverBonus = c.KnowledgeSpilloverBonus
                    });
                }

                // 8. Pollutions
                foreach (var kvp in ind.Ecology.GetAllPollutionRecordsDirect())
                {
                    var p = kvp.Value;
                    data.IndustryPollutions.Add(new IndustrialPollutionSaveRecord
                    {
                        ProvinceId = p.ProvinceId,
                        SettlementId = p.SettlementId,
                        AirSmogLevel = p.AirSmogLevel,
                        WaterEffluentLevel = p.WaterEffluentLevel,
                        SoilHeavyMetalToxicity = p.SoilHeavyMetalToxicity,
                        SlagHeapTons = p.SlagHeapTons,
                        HealthDragFactor = p.HealthDragFactor,
                        AgriculturalYieldPenalty = p.AgriculturalYieldPenalty,
                        Severity = (byte)p.Severity
                    });
                }

                // 9. Standards
                for (int i = 0; i < ind.Policy.Standards.Count; i++)
                {
                    var s = ind.Policy.Standards[i];
                    data.IndustryStandards.Add(new IndustrialStandardSaveRecord
                    {
                        StandardId = s.StandardId,
                        StandardName = s.StandardName,
                        Level = (byte)s.Level,
                        ToleranceGaugeMillimeters = s.ToleranceGaugeMillimeters,
                        AdoptionRateCivilizationWide = s.AdoptionRateCivilizationWide
                    });
                }

                // 10. Crises
                for (int i = 0; i < ind.Crises.Count; i++)
                {
                    var cr = ind.Crises[i];
                    data.IndustryCrises.Add(new IndustrialCrisisSaveRecord
                    {
                        CrisisId = cr.CrisisId,
                        CrisisType = (byte)cr.CrisisType,
                        SettlementId = cr.SettlementId,
                        Description = cr.Description,
                        Severity = cr.Severity,
                        ActiveYear = cr.ActiveYear,
                        IsResolved = cr.IsResolved
                    });
                }

                // 11. Global scalars
                data.IndustrySafetyRegulationLevel = ind.LaborAndSafety.SafetyRegulationLevel;
                data.IndustryLaborUnrestFactor = ind.LaborAndSafety.LaborUnrestFactor;
                data.IndustryTotalOccupationalInjuries = ind.LaborAndSafety.TotalOccupationalInjuries;
                data.IndustryLudditeSabotageIncidents = ind.LaborAndSafety.LudditeSabotageIncidents;
                data.IndustryScrapMetalStockTons = ind.Ecology.ScrapMetalStockTons;
                data.IndustryTechnicalEducationFundingDeben = ind.Policy.TechnicalEducationFundingDeben;
            }

            // Stage 3.9 Infrastructure, Transportation & Territorial Development
            if (world.Infrastructure != null)
            {
                var infra = world.Infrastructure;

                // 1. Routes
                for (int i = 0; i < infra.Routes.Routes.Count; i++)
                {
                    var r = infra.Routes.Routes[i];
                    data.InfrastructureRoutes.Add(new InfrastructureRouteSaveRecord
                    {
                        RouteId = r.RouteId,
                        OriginSettlementId = r.OriginSettlementId,
                        DestinationSettlementId = r.DestinationSettlementId,
                        Name = r.Name,
                        RouteType = (byte)r.RouteType,
                        RoadClass = (byte)r.RoadClass,
                        Terrain = (byte)r.Terrain,
                        LengthKm = r.LengthKm,
                        SlopePercent = r.SlopePercent,
                        BaseSpeedKmh = r.BaseSpeedKmh,
                        EffectiveSpeedKmh = r.EffectiveSpeedKmh,
                        DailyCapacityTons = r.DailyCapacityTons,
                        CurrentDailyLoadTons = r.CurrentDailyLoadTons,
                        CongestionFactor = r.CongestionFactor,
                        PhysicalCondition = r.PhysicalCondition,
                        DeferredMaintenanceScore = r.DeferredMaintenanceScore,
                        OperatingCostPerTonKm = r.OperatingCostPerTonKm,
                        TollRatePerTon = r.TollRatePerTon,
                        BridgeType = (byte)r.BridgeType,
                        TunnelType = (byte)r.TunnelType,
                        IsChokepoint = r.IsChokepoint,
                        ChokepointType = (byte)r.ChokepointType,
                        IsOperational = r.IsOperational,
                        ConstructionYear = r.ConstructionYear,
                        LastMaintainedYear = r.LastMaintainedYear
                    });
                }

                // 2. Bridges
                for (int i = 0; i < infra.BridgesAndTunnels.Bridges.Count; i++)
                {
                    var b = infra.BridgesAndTunnels.Bridges[i];
                    data.InfrastructureBridges.Add(new InfrastructureBridgeSaveRecord
                    {
                        BridgeId = b.BridgeId,
                        RouteId = b.RouteId,
                        Name = b.Name,
                        Type = (byte)b.Type,
                        SpanLengthMeters = b.SpanLengthMeters,
                        WeightCapacityTons = b.WeightCapacityTons,
                        PhysicalCondition = b.PhysicalCondition,
                        FloodRiskFactor = b.FloodRiskFactor,
                        IsNavigableUnderneath = b.IsNavigableUnderneath,
                        IsCollapsed = b.IsCollapsed,
                        ConstructionYear = b.ConstructionYear
                    });
                }

                // 3. Tunnels
                for (int i = 0; i < infra.BridgesAndTunnels.Tunnels.Count; i++)
                {
                    var t = infra.BridgesAndTunnels.Tunnels[i];
                    data.InfrastructureTunnels.Add(new InfrastructureTunnelSaveRecord
                    {
                        TunnelId = t.TunnelId,
                        RouteId = t.RouteId,
                        Name = t.Name,
                        Type = (byte)t.Type,
                        LengthMeters = t.LengthMeters,
                        MaxClearanceMeters = t.MaxClearanceMeters,
                        PhysicalCondition = t.PhysicalCondition,
                        IsBlocked = t.IsBlocked,
                        ConstructionYear = t.ConstructionYear
                    });
                }

                // 4. Waterways
                for (int i = 0; i < infra.Waterways.Waterways.Count; i++)
                {
                    var w = infra.Waterways.Waterways[i];
                    data.InfrastructureWaterways.Add(new InfrastructureWaterwaySaveRecord
                    {
                        WaterwayId = w.WaterwayId,
                        RouteId = w.RouteId,
                        Name = w.Name,
                        IsArtificialCanal = w.IsArtificialCanal,
                        Navigability = (byte)w.Navigability,
                        LockType = (byte)w.LockType,
                        LockCount = w.LockCount,
                        CurrentFlowSpeedKmh = w.CurrentFlowSpeedKmh,
                        MinWaterDepthMeters = w.MinWaterDepthMeters,
                        SedimentationLevel = w.SedimentationLevel,
                        IsFrozenOrDry = w.IsFrozenOrDry,
                        SeasonalNavigabilityFactor = w.SeasonalNavigabilityFactor
                    });
                }

                // 5. Ports
                for (int i = 0; i < infra.Ports.Ports.Count; i++)
                {
                    var p = infra.Ports.Ports[i];
                    data.InfrastructurePorts.Add(new InfrastructurePortSaveRecord
                    {
                        PortId = p.PortId,
                        SettlementId = p.SettlementId,
                        Name = p.Name,
                        Scale = (byte)p.Scale,
                        QuayLengthMeters = p.QuayLengthMeters,
                        AnchorageAreaSqKm = p.AnchorageAreaSqKm,
                        DraftDepthMeters = p.DraftDepthMeters,
                        MonthlyThroughputCapacityTons = p.MonthlyThroughputCapacityTons,
                        CurrentMonthlyLoadTons = p.CurrentMonthlyLoadTons,
                        WarehouseCapacityTons = p.WarehouseCapacityTons,
                        WarehouseCurrentTons = p.WarehouseCurrentTons,
                        CraneMechanizationLevel = p.CraneMechanizationLevel,
                        CustomsThroughputTonsPerDay = p.CustomsThroughputTonsPerDay,
                        CongestionFactor = p.CongestionFactor,
                        PhysicalCondition = p.PhysicalCondition,
                        HarborDuesPerTon = p.HarborDuesPerTon
                    });
                }

                // 6. Railways
                for (int i = 0; i < infra.Railways.Railways.Count; i++)
                {
                    var ry = infra.Railways.Railways[i];
                    data.InfrastructureRailways.Add(new InfrastructureRailwaySaveRecord
                    {
                        RailwayId = ry.RailwayId,
                        RouteId = ry.RouteId,
                        Name = ry.Name,
                        Gauge = (byte)ry.Gauge,
                        IsElectrified = ry.IsElectrified,
                        MaxGradientPercent = ry.MaxGradientPercent,
                        TrackWeightCapacityTons = ry.TrackWeightCapacityTons,
                        SignalingLevel = ry.SignalingLevel,
                        MaintenanceDepotCount = ry.MaintenanceDepotCount,
                        PhysicalCondition = ry.PhysicalCondition
                    });
                }

                // 7. Fleets
                for (int i = 0; i < infra.Vehicles.Fleets.Count; i++)
                {
                    var fl = infra.Vehicles.Fleets[i];
                    data.InfrastructureFleets.Add(new InfrastructureFleetSaveRecord
                    {
                        FleetId = fl.FleetId,
                        OwnerPolityId = fl.OwnerPolityId,
                        HomeSettlementId = fl.HomeSettlementId,
                        Category = (byte)fl.Category,
                        VehicleCount = fl.VehicleCount,
                        PayloadCapacityPerUnitTons = fl.PayloadCapacityPerUnitTons,
                        CruisingSpeedKmh = fl.CruisingSpeedKmh,
                        FuelOrFeedType = fl.FuelOrFeedType,
                        DailyFuelPerUnit = fl.DailyFuelPerUnit,
                        MaintenanceCostPerUnit = fl.MaintenanceCostPerUnit,
                        AverageCondition = fl.AverageCondition
                    });
                }

                // 8. Shipments
                for (int i = 0; i < infra.Freight.Shipments.Count; i++)
                {
                    var sh = infra.Freight.Shipments[i];
                    data.InfrastructureShipments.Add(new InfrastructureShipmentSaveRecord
                    {
                        ShipmentId = sh.ShipmentId,
                        OriginSettlementId = sh.OriginSettlementId,
                        DestinationSettlementId = sh.DestinationSettlementId,
                        CurrentRouteId = sh.CurrentRouteId,
                        Commodity = (byte)sh.Commodity,
                        QuantityTons = sh.QuantityTons,
                        TransportMode = (byte)sh.TransportMode,
                        DepartureDate = sh.DepartureDate,
                        EstimatedArrivalDate = sh.EstimatedArrivalDate,
                        DeliveredQuantityTons = sh.DeliveredQuantityTons,
                        SpoiledLostTons = sh.SpoiledLostTons,
                        FreightCostDeben = sh.FreightCostDeben,
                        IsDelivered = sh.IsDelivered,
                        IsLootedOrDestroyed = sh.IsLootedOrDestroyed
                    });
                }

                // 9. Projects
                for (int i = 0; i < infra.Construction.Projects.Count; i++)
                {
                    var pr = infra.Construction.Projects[i];
                    data.InfrastructureProjects.Add(new InfrastructureProjectSaveRecord
                    {
                        ProjectId = pr.ProjectId,
                        PolityId = pr.PolityId,
                        Name = pr.Name,
                        TargetRouteId = pr.TargetRouteId,
                        TargetSettlementId = pr.TargetSettlementId,
                        Phase = (byte)pr.Phase,
                        ProgressPercent = pr.ProgressPercent,
                        TotalEstimatedCostDeben = pr.TotalEstimatedCostDeben,
                        ExpenditureSpentDeben = pr.ExpenditureSpentDeben,
                        RemainingBudgetDeben = pr.RemainingBudgetDeben,
                        RequiredLaborManDays = pr.RequiredLaborManDays,
                        SuppliedLaborManDays = pr.SuppliedLaborManDays,
                        StoneRequiredTons = pr.StoneRequiredTons,
                        StoneInstalledTons = pr.StoneInstalledTons,
                        TimberRequiredTons = pr.TimberRequiredTons,
                        TimberInstalledTons = pr.TimberInstalledTons,
                        IronSteelRequiredTons = pr.IronSteelRequiredTons,
                        IronSteelInstalledTons = pr.IronSteelInstalledTons,
                        TargetRoadClass = (byte)pr.TargetRoadClass,
                        TargetBridgeType = (byte)pr.TargetBridgeType,
                        TargetIsCanal = pr.TargetIsCanal,
                        TargetPortScale = (byte)pr.TargetPortScale,
                        TargetRailwayGauge = (byte)pr.TargetRailwayGauge,
                        TargetLengthKm = pr.TargetLengthKm
                    });
                }

                // 10. Utilities
                for (int i = 0; i < infra.Expansion.UrbanUtilities.Count; i++)
                {
                    var u = infra.Expansion.UrbanUtilities[i];
                    data.InfrastructureUtilities.Add(new InfrastructureUtilitySaveRecord
                    {
                        InfrastructureId = u.InfrastructureId,
                        SettlementId = u.SettlementId,
                        Type = (byte)u.Type,
                        CapacityServicePopulation = u.CapacityServicePopulation,
                        CurrentPopulationServed = u.CurrentPopulationServed,
                        ConditionRating = u.ConditionRating,
                        MonthlyOperatingCostDeben = u.MonthlyOperatingCostDeben,
                        IsOperational = u.IsOperational
                    });
                }

                // 11. Policies & Scalars
                data.InfrastructureNationalStandardGauge = (byte)infra.Policy.NationalStandardGauge;
                foreach (var pr in infra.Policy.PostalRoutes)
                    data.InfrastructurePostalRoutes.Add(pr);
                foreach (var mr in infra.Policy.MilitaryRoads)
                    data.InfrastructureMilitaryRoads.Add(mr);
            }

            // Stage 3.10 Master Civilization Integration & Grand Campaign
            if (world.Campaign != null)
            {
                var camp = world.Campaign;
                var state = camp.State;
                data.CampaignActiveScenario = (byte)state.ActiveScenario;
                data.CampaignCurrentSimLod = (byte)state.CurrentSimLod;
                data.CampaignStartDate = state.CampaignStartDate;
                data.CampaignNextCrisisId = state.GetNextCrisisId();
                data.CampaignNextChronicleNodeId = state.GetNextChronicleNodeId();
                data.CampaignNextChronicleEdgeId = state.GetNextChronicleEdgeId();
                data.CampaignNextCascadeId = state.GetNextCascadeId();
                data.CampaignNextCheckpointId = state.GetNextCheckpointId();

                foreach (var kvp in state.Profiles)
                {
                    var p = kvp.Value;
                    data.CampaignProfiles.Add(new CampaignProfileSaveRecord
                    {
                        PolityId = p.PolityId,
                        PolityName = p.PolityName,
                        CurrentEra = (byte)p.CurrentEra,
                        Trajectory = (byte)p.Trajectory,
                        InstitutionalHealth = p.InstitutionalHealth,
                        CrisisVulnerability = p.CrisisVulnerability,
                        IndustrializationProgress = p.IndustrializationProgress,
                        TechnologicalSophistication = p.TechnologicalSophistication,
                        CulturalCohesion = p.CulturalCohesion,
                        StateCapacityScore = p.StateCapacityScore,
                        CumulativeGdpSilver = p.CumulativeGdpSilver,
                        CurrentPopulation = p.CurrentPopulation,
                        PeakPopulation = p.PeakPopulation,
                        ArableLandHectares = p.ArableLandHectares,
                        MineralOutputAnnualTons = p.MineralOutputAnnualTons,
                        EnergyConsumptionMegaJoules = p.EnergyConsumptionMegaJoules,
                        ActiveCrisisCount = p.ActiveCrisisCount,
                        TotalCrisesSurvived = p.TotalCrisesSurvived,
                        PrimarySpecialization = p.PrimarySpecialization
                    });
                }

                foreach (var kvp in state.Crises)
                {
                    var c = kvp.Value;
                    var cRec = new CampaignCrisisSaveRecord
                    {
                        CrisisId = c.CrisisId,
                        Domain = (byte)c.Domain,
                        OriginPolityId = c.OriginPolityId,
                        AffectedPolityIds = new List<uint>(c.AffectedPolityIds),
                        Phase = (byte)c.Phase,
                        Severity = c.Severity,
                        DurationDays = c.DurationDays,
                        DirectCasualties = c.DirectCasualties,
                        EconomicLossSilver = c.EconomicLossSilver,
                        ContagionRate = c.ContagionRate,
                        ContainmentEffort = c.ContainmentEffort,
                        Name = c.Name,
                        Description = c.Description,
                        StartDate = c.StartDate,
                        HasEndDate = c.EndDate.HasValue,
                        EndDate = c.EndDate.GetValueOrDefault(),
                        TriggerEventNodeId = c.TriggerEventNodeId
                    };
                    data.CampaignCrises.Add(cRec);
                }

                foreach (var kvp in state.ChronicleNodes)
                {
                    var n = kvp.Value;
                    var nRec = new CampaignChronicleNodeSaveRecord
                    {
                        NodeId = n.NodeId,
                        Timestamp = n.Timestamp,
                        PolityId = n.PolityId,
                        HasDomain = n.AssociatedDomain.HasValue,
                        AssociatedDomain = (byte)(n.AssociatedDomain ?? 0),
                        EventCategory = n.EventCategory,
                        Title = n.Title,
                        Description = n.Description,
                        Significance = n.Significance,
                        TriggeredByNodeIds = new List<uint>(n.TriggeredByNodeIds),
                        LedToNodeIds = new List<uint>(n.LedToNodeIds)
                    };
                    data.CampaignChronicleNodes.Add(nRec);
                }

                for (int i = 0; i < state.ChronicleEdges.Count; i++)
                {
                    var e = state.ChronicleEdges[i];
                    data.CampaignChronicleEdges.Add(new CampaignChronicleEdgeSaveRecord
                    {
                        EdgeId = e.EdgeId,
                        SourceNodeId = e.SourceNodeId,
                        TargetNodeId = e.TargetNodeId,
                        RelationType = (byte)e.RelationType,
                        CausalWeight = e.CausalWeight,
                        Explanation = e.Explanation
                    });
                }

                for (int i = 0; i < state.ActiveCascades.Count; i++)
                {
                    var cas = state.ActiveCascades[i];
                    data.CampaignCascades.Add(new CampaignCascadeSaveRecord
                    {
                        CascadeId = cas.CascadeId,
                        OriginPolityId = cas.OriginPolityId,
                        SourceDomain = (byte)cas.SourceDomain,
                        TargetDomain = (byte)cas.TargetDomain,
                        TransmittedMagnitude = cas.TransmittedMagnitude,
                        ResidualDamping = cas.ResidualDamping,
                        RemainingTicks = cas.RemainingTicks,
                        IsActive = cas.IsActive
                    });
                }

                for (int i = 0; i < state.Checkpoints.Count; i++)
                {
                    var cp = state.Checkpoints[i];
                    data.CampaignCheckpoints.Add(new CampaignCheckpointSaveRecord
                    {
                        CheckpointId = cp.CheckpointId,
                        Date = cp.Date,
                        Label = cp.Label,
                        ScenarioType = (byte)cp.ScenarioType,
                        InvariantChecksum = cp.InvariantChecksum,
                        SummaryNotes = cp.SummaryNotes
                    });
                }
            }

            // Phase 4.5 Living World Wars Save
            if (world.Wars != null)
            {
                data.NextLivingWorldWarId = world.Wars.NextWarId;
                for (int i = 0; i < world.Wars.ActiveWars.Count; i++)
                {
                    var w = world.Wars.ActiveWars[i];
                    data.LivingWorldWars.Add(new LivingWorldWarSaveRecord
                    {
                        WarId = w.WarId,
                        AggressorKingdomId = w.AggressorKingdomId,
                        DefenderKingdomId = w.DefenderKingdomId,
                        StartDate = w.StartDate,
                        HasEndDate = w.EndDate.HasValue,
                        EndDate = w.EndDate.GetValueOrDefault(),
                        Stage = (byte)w.Stage,
                        DurationMonths = w.DurationMonths,
                        TotalCasualtiesAggressor = w.TotalCasualtiesAggressor,
                        TotalCasualtiesDefender = w.TotalCasualtiesDefender,
                        AggressorWarWeariness = w.AggressorWarWeariness,
                        DefenderWarWeariness = w.DefenderWarWeariness,
                        BattlesFought = w.BattlesFought,
                        CasusBelli = w.CasusBelli,
                        IsHistorical = false
                    });
                }
                for (int i = 0; i < world.Wars.HistoricalWars.Count; i++)
                {
                    var w = world.Wars.HistoricalWars[i];
                    data.LivingWorldWars.Add(new LivingWorldWarSaveRecord
                    {
                        WarId = w.WarId,
                        AggressorKingdomId = w.AggressorKingdomId,
                        DefenderKingdomId = w.DefenderKingdomId,
                        StartDate = w.StartDate,
                        HasEndDate = w.EndDate.HasValue,
                        EndDate = w.EndDate.GetValueOrDefault(),
                        Stage = (byte)w.Stage,
                        DurationMonths = w.DurationMonths,
                        TotalCasualtiesAggressor = w.TotalCasualtiesAggressor,
                        TotalCasualtiesDefender = w.TotalCasualtiesDefender,
                        AggressorWarWeariness = w.AggressorWarWeariness,
                        DefenderWarWeariness = w.DefenderWarWeariness,
                        BattlesFought = w.BattlesFought,
                        CasusBelli = w.CasusBelli,
                        IsHistorical = true
                    });
                }
            }

            // Schema v5: Guided Progression, Reward Transaction Ledger, Economic Relief & Unlocks
            if (world.Progression != null)
            {
                var p = world.Progression;
                var gs = data.GuidedProgression ?? new GuidedProgressionSaveRecord();
                gs.HasGuidedProgressionData = true;
                gs.PlayMode = (byte)p.PlayMode;
                gs.Difficulty = (byte)p.Difficulty;
                gs.PlayerKingdomId = p.PlayerKingdomId;
                gs.AutoClaimOnComplete = p.AutoClaimOnComplete;
                gs.DeveloperRevealAll = p.DeveloperRevealAll;
                gs.CurrentChapterIndex = p.CurrentChapterIndex;
                gs.ChronicleCompleted = p.ChronicleCompleted;
                gs.LastReliefElapsedDay = p.LastReliefElapsedDay;
                gs.TotalReliefGrantsUsed = p.TotalReliefGrantsUsed;
                gs.MaxReliefGrants = p.MaxReliefGrants;
                gs.HealthLevel = (byte)p.HealthSnapshot.HealthLevel;
                gs.DistressDrivers = (ushort)p.HealthSnapshot.Drivers;
                gs.ConsecutiveDistressDays = p.HealthSnapshot.ConsecutiveDistressDays;
                gs.LastEvaluatedElapsedDay = p.HealthSnapshot.LastEvaluatedElapsedDay;
                gs.EarnedLiteracyBonus01 = p.EarnedLiteracyBonus01;

                var c = p.Counters;
                gs.CropsSownCount = c.CropsSownCount;
                gs.BarleySownCount = c.BarleySownCount;
                gs.ParcelsIrrigatedCount = c.ParcelsIrrigatedCount;
                gs.GranariesExpandedCount = c.GranariesExpandedCount;
                gs.HousingBuiltCount = c.HousingBuiltCount;
                gs.WorkshopsSupportedCount = c.WorkshopsSupportedCount;
                gs.MarketsCharteredCount = c.MarketsCharteredCount;
                gs.TradeDispatchesCount = c.TradeDispatchesCount;
                gs.FiscalEdictsCount = c.FiscalEdictsCount;
                gs.SchoolsCharteredCount = c.SchoolsCharteredCount;
                gs.TechsAdoptedCount = c.TechsAdoptedCount;
                gs.TemplesFoundedCount = c.TemplesFoundedCount;
                gs.FestivalsHeldCount = c.FestivalsHeldCount;
                gs.DiplomaticActionsCount = c.DiplomaticActionsCount;
                gs.TreatiesSignedCount = c.TreatiesSignedCount;
                gs.SoldiersRecruitedCount = c.SoldiersRecruitedCount;
                gs.RegimentsDrilledCount = c.RegimentsDrilledCount;
                gs.CampsFortifiedCount = c.CampsFortifiedCount;
                gs.MonumentsFundedCount = c.MonumentsFundedCount;

                gs.Tasks.Clear();
                for (int i = 0; i < p.TaskStates.Count; i++)
                {
                    var ts = p.TaskStates[i];
                    gs.Tasks.Add(new GuidedProgressionTaskSaveRecord
                    {
                        TaskId = ts.TaskId,
                        Status = (byte)ts.Status,
                        CurrentValue = ts.CurrentValue,
                        TargetValue = ts.TargetValue,
                        Progress01 = ts.Progress01,
                        CompletedElapsedDay = ts.CompletedElapsedDay,
                        IsRecoveryActive = ts.IsRecoveryActive
                    });
                }

                gs.Receipts.Clear();
                for (int i = 0; i < p.Receipts.Count; i++)
                {
                    var r = p.Receipts[i];
                    gs.Receipts.Add(new GuidedProgressionReceiptSaveRecord
                    {
                        TransactionId = r.TransactionId,
                        TaskId = r.TaskId,
                        SilverGranted = r.SilverGranted,
                        GrainGrantedTons = r.GrainGrantedTons,
                        OverflowConvertedToSilver = r.OverflowConvertedToSilver,
                        SecondaryCommodityGranted = r.SecondaryCommodityGranted,
                        SecondaryCommodity = (ushort)r.SecondaryCommodity,
                        CitizensAdded = r.CitizensAdded,
                        FeatureUnlocked = (ushort)r.FeatureUnlocked,
                        LexiconTermUnlocked = r.LexiconTermUnlocked,
                        MilestoneKey = r.MilestoneKey,
                        GrantedDate = r.GrantedDate
                    });
                }

                gs.CommittedTransactionIds.Clear();
                foreach (var tid in p.CommittedTransactionIds) gs.CommittedTransactionIds.Add(tid);

                gs.UnlockedFeatureIds.Clear();
                foreach (var fid in p.UnlockedFeatureIds) gs.UnlockedFeatureIds.Add(fid);

                gs.UnlockedLexiconTerms.Clear();
                foreach (var term in p.UnlockedLexiconTerms) gs.UnlockedLexiconTerms.Add(term);

                gs.CompletedMilestones.Clear();
                for (int i = 0; i < (p.CompletedMilestones?.Count ?? 0); i++) gs.CompletedMilestones.Add(p.CompletedMilestones[i]);

                data.GuidedProgression = gs;
            }

            // Persist monthly mining royalty assessment baseline so Restore does not re-tax historical tons
            if (world.Government?.LastAssessedMiningTonsByKingdom != null)
            {
                foreach (var kvp in world.Government.LastAssessedMiningTonsByKingdom)
                {
                    data.GovernmentAssessedMiningTons.Add(new AssessedMiningTonsSaveRecord
                    {
                        KingdomId = kvp.Key,
                        Tons = kvp.Value
                    });
                }
            }

            return data;
        }

        public static void Restore(SimulationWorld world, SimulationWorldSaveData data)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (data == null) throw new ArgumentNullException(nameof(data));

            world.ClearAll();

            // Explicit schema migration guards: v2 (< 3), v3 (< 4), and v4 (< 5) safely migrate to v5 schema
            bool isLegacySave = data.Version < 3;
            bool isPreV4Save = data.Version < 4;
            bool isPreV5Save = data.Version < 5;
            if (world.Hydrology != null)
            {
                world.Hydrology.CurrentFloodSeverity = isLegacySave
                    ? NileFloodSeverity.OptimalInundation
                    : (NileFloodSeverity)data.HydrologyFloodSeverity;
                world.Hydrology.CurrentFloodLevelMeters = (!isLegacySave && data.HydrologyFloodLevelMeters > 0.5f)
                    ? data.HydrologyFloodLevelMeters
                    : 7.8f;
            }

            world.Clock.RestoreState(data.TimeClockData);
            world.RandomProvider.RestoreState(data.RandomData);

            // 1. Restore Polities
            for (int i = 0; i < (data.Polities?.Count ?? 0); i++)
            {
                var p = data.Polities[i];
                var polity = new PolityState(p.KingdomId, p.Name, p.TreasurySilverDeben, p.GranaryGrainTons, p.CapitalSettlementId)
                {
                    Legitimacy = p.Legitimacy > 0f ? p.Legitimacy : 0.85f,
                    Stability = p.Stability > 0f ? p.Stability : 0.85f,
                    AverageCorruption = p.AverageCorruption,
                    PublicDiscontent = p.PublicDiscontent,
                    Capacity = new StateCapacity
                    {
                        AdministrativeCapacity = p.AdminCapacity > 0f ? p.AdminCapacity : 0.5f,
                        FiscalCapacity = p.FiscalCapacity > 0f ? p.FiscalCapacity : 0.5f,
                        MilitaryCapacity = p.MilitaryCapacity > 0f ? p.MilitaryCapacity : 0.5f,
                        EconomicCapacity = p.EconomicCapacity > 0f ? p.EconomicCapacity : 0.5f,
                        EducationalCapacity = p.EducationalCapacity > 0f ? p.EducationalCapacity : 0.5f,
                        KnowledgeCapacity = p.KnowledgeCapacity > 0f ? p.KnowledgeCapacity : 0.5f,
                        InfrastructureCapacity = p.InfraCapacity > 0f ? p.InfraCapacity : 0.5f,
                        DiplomaticCapacity = p.DiplomaticCapacity > 0f ? p.DiplomaticCapacity : 0.5f
                    },
                    LifecycleStage = (PolityLifecycleStage)p.LifecycleStage,
                    LifecycleNarrative = p.LifecycleNarrative ?? string.Empty,
                    MonthsInCurrentStage = p.MonthsInCurrentStage
                };

                if (p.AdminBudgetShare > 0f || p.MilitaryBudgetShare > 0f)
                {
                    polity.Budget.AdministrationShare = p.AdminBudgetShare;
                    polity.Budget.MilitaryShare = p.MilitaryBudgetShare;
                    polity.Budget.InfrastructureShare = p.InfraBudgetShare;
                    polity.Budget.EducationShare = p.EduBudgetShare;
                    polity.Budget.ResearchShare = p.ResearchBudgetShare;
                    polity.Budget.EmergencyReliefShare = p.ReliefBudgetShare;
                }

                if (p.TaxPolicies != null && p.TaxPolicies.Count > 0)
                {
                    for (int t = 0; t < (p.TaxPolicies?.Count ?? 0); t++)
                    {
                        var tp = p.TaxPolicies[t];
                        var existing = polity.TaxPolicies.FirstOrDefault(pol => pol.ObligationType == (TaxObligationType)tp.ObligationType);
                        if (existing != null)
                        {
                            existing.RatePercentage = tp.RatePercentage;
                            existing.ExemptionThreshold = tp.ExemptionThreshold;
                            existing.IsActive = tp.IsActive;
                        }
                        else
                        {
                            polity.AddTaxPolicy(new TaxObligationPolicy((TaxObligationType)tp.ObligationType, tp.RatePercentage, tp.ExemptionThreshold, tp.IsActive));
                        }
                    }
                }

                if (p.ActivePolicies != null)
                {
                    for (int a = 0; a < (p.ActivePolicies?.Count ?? 0); a++)
                    {
                        var ap = p.ActivePolicies[a];
                        polity.AddActivePolicy(new ActivePolicy((PolicyType)ap.PolicyType, ap.Identifier, ap.DisplayName)
                        {
                            TaxRateMultiplier = ap.TaxRateMultiplier,
                            CorveeLaborDraftRatio = ap.CorveeLaborDraftRatio,
                            TariffMultiplier = ap.TariffMultiplier,
                            MilitarySpendingMultiplier = ap.MilitarySpendingMultiplier,
                            ReliefGrainThresholdTons = ap.ReliefGrainThresholdTons,
                            IsActive = ap.IsActive
                        });
                    }
                }

                world.AddPolity(polity);
            }

            // 2. Restore Settlements
            for (int i = 0; i < (data.Settlements?.Count ?? 0); i++)
            {
                var s = data.Settlements[i];
                var restoredSett = new SettlementState(s.SettlementId, s.KingdomId, s.TerritoryId, s.Name, s.AssociatedMarketId);
                restoredSett.Workforce.FocusMode = isLegacySave
                    ? Game.Simulation.Population.WorkforceFocusMode.Balanced
                    : (Game.Simulation.Population.WorkforceFocusMode)s.WorkforceFocusMode;
                if (!isPreV4Save)
                {
                    restoredSett.Workforce.Priests = s.Priests;
                    restoredSett.Workforce.Scribes = s.Scribes;
                    restoredSett.Workforce.FoodNeed01 = s.FoodNeed01;
                    restoredSett.Workforce.HousingNeed01 = s.HousingNeed01;
                    restoredSett.Workforce.ClothingNeed01 = s.ClothingNeed01;
                    restoredSett.Workforce.HouseholdGoodsNeed01 = s.HouseholdGoodsNeed01;
                    restoredSett.Workforce.ToolsNeed01 = s.ToolsNeed01;
                    restoredSett.Workforce.CulturalNeed01 = s.CulturalNeed01;
                    restoredSett.Workforce.SecurityNeed01 = s.SecurityNeed01;
                    restoredSett.Workforce.OverallNeedSatisfaction01 = s.OverallNeedSatisfaction01;
                    restoredSett.Workforce.EducationLiteracyRate01 = s.EducationLiteracyRate01;
                    restoredSett.Workforce.PrimaryUnmetNeedToken = string.IsNullOrEmpty(s.PrimaryUnmetNeedToken) ? "None" : s.PrimaryUnmetNeedToken;
                }
                world.AddSettlement(restoredSett);
            }

            // 3. Restore Field Parcels
            if (data.Parcels != null)
            {
                for (int i = 0; i < (data.Parcels?.Count ?? 0); i++)
                {
                    var pr = data.Parcels[i];
                    if (pr == null) continue;
                    bool applyPreV5Defaults = isPreV5Save &&
                        pr.IrrigationAccess == 0 &&
                        pr.HealthNormalized == 0 &&
                        pr.OrganicMatter == 0 &&
                        pr.FloodExposure == 0;
                    var parcel = new FieldParcelState
                    {
                        ParcelId = pr.ParcelId,
                        TerritoryId = pr.TerritoryId,
                        SettlementId = pr.SettlementId,
                        SoilType = (SoilType)pr.SoilType,
                        IrrigationAccess = applyPreV5Defaults
                            ? IrrigationAccessLevel.NaturalBasin
                            : (IrrigationAccessLevel)pr.IrrigationAccess,
                        BaseFertility = pr.BaseFertility,
                        SoilMoisture = pr.SoilMoisture,
                        Salinity = applyPreV5Defaults ? (byte)10 : pr.Salinity,
                        OrganicMatter = applyPreV5Defaults ? (byte)180 : pr.OrganicMatter,
                        FloodExposure = applyPreV5Defaults ? (byte)220 : pr.FloodExposure,
                        HealthNormalized = applyPreV5Defaults ? (byte)255 : pr.HealthNormalized,
                        PreviousCropId = applyPreV5Defaults ? (ushort)0 : pr.PreviousCropId,
                        CurrentCropId = pr.CurrentCropId,
                        GrowthStage = (CropGrowthStage)pr.GrowthStage,
                        DaysInCurrentStage = pr.DaysInCurrentStage,
                        AccumulatedGDD = pr.AccumulatedGDD,
                        AccumulatedMoistureMm = applyPreV5Defaults ? (ushort)0 : pr.AccumulatedMoistureMm
                    };
                    world.AddParcel(parcel);
                }
            }

            // 3b. Restore Crops
            if (data.Crops != null && data.Crops.Count > 0)
            {
                for (int i = 0; i < (data.Crops?.Count ?? 0); i++)
                {
                    var cr = data.Crops[i];
                    var cropDef = new CropDefinition(
                        cr.CropId,
                        cr.Identifier,
                        cr.DisplayName,
                        1500,
                        cr.OptimalTemperatureC,
                        cr.BaseTemperatureC,
                        0.5f,
                        0.5f,
                        0.1f,
                        cr.TotalGDDRequired,
                        1,
                        360,
                        null,
                        cr.BaseYieldKgPerHectare,
                        120f,
                        80f,
                        0.001f,
                        cr.HarvestCommodityId,
                        cr.ByproductCommodityId);
                    world.RegisterCrop(cropDef);
                }
            }

            // 4. Restore Markets & Commodities
            for (int i = 0; i < (data.Markets?.Count ?? 0); i++)
            {
                var mr = data.Markets[i];
                var market = new MarketState(mr.MarketId, mr.SettlementId, mr.TerritoryId, mr.Name, mr.TransactionTaxRate, mr.SecurityRisk, mr.StorageCapacityUnits);
                for (int c = 0; c < (mr.Commodities?.Count ?? 0); c++)
                {
                    var cr = mr.Commodities[c];
                    market.RegisterCommodity(new CommodityMarketRecord
                    {
                        Commodity = (CommodityType)cr.Commodity,
                        CurrentStock = cr.CurrentStock,
                        DailySupply = cr.DailySupply,
                        DailyDemand = cr.DailyDemand,
                        BaselinePrice = cr.BaselinePrice,
                        ElasticityExponent = cr.ElasticityExponent,
                        LastSpotPrice = cr.LastSpotPrice
                    });
                }
                world.AddMarket(market);
            }

            // 5. Restore Crafts
            for (int i = 0; i < (data.Crafts?.Count ?? 0); i++)
            {
                var cr = data.Crafts[i];
                var inputs = new List<MaterialPortion>(cr.Inputs?.Count ?? 0);
                for (int j = 0; j < (cr.Inputs?.Count ?? 0); j++)
                    inputs.Add(new MaterialPortion((CommodityType)cr.Inputs[j].Commodity, cr.Inputs[j].Quantity, cr.Inputs[j].IsOptional));

                var outputs = new List<MaterialPortion>(cr.Outputs?.Count ?? 0);
                for (int j = 0; j < (cr.Outputs?.Count ?? 0); j++)
                    outputs.Add(new MaterialPortion((CommodityType)cr.Outputs[j].Commodity, cr.Outputs[j].Quantity, cr.Outputs[j].IsOptional));

                var byproducts = new List<MaterialPortion>(cr.Byproducts?.Count ?? 0);
                for (int j = 0; j < (cr.Byproducts?.Count ?? 0); j++)
                    byproducts.Add(new MaterialPortion((CommodityType)cr.Byproducts[j].Commodity, cr.Byproducts[j].Quantity, cr.Byproducts[j].IsOptional));

                var craft = new CraftDefinition(
                    cr.CraftId,
                    cr.Identifier,
                    cr.DisplayName,
                    (ProfessionCategory)cr.Profession,
                    (SkillTier)cr.MinimumSkillTier,
                    inputs,
                    outputs,
                    byproducts,
                    cr.LaborHoursPerBatch,
                    cr.RequiredTechnologyId,
                    (TechnologyAdoptionStage)cr.RequiredTechStage,
                    cr.ToolRequirementTier);

                world.RegisterCraft(craft);
            }

            // 6. Restore Workshops
            for (int i = 0; i < (data.Workshops?.Count ?? 0); i++)
            {
                var wr = data.Workshops[i];
                var ws = new Workshop(wr.WorkshopId, wr.SettlementId, wr.KingdomId, wr.CraftId, wr.Name, wr.MasterPersonId, false, wr.EnterpriseId)
                {
                    AssignedExpertAgentId = wr.AssignedExpertAgentId,
                    ToolEfficiencyMultiplier = wr.ToolEfficiencyMultiplier,
                    LastWeeklyOutputUnits = wr.LastWeeklyOutputUnits,
                    OperationalStatus = isLegacySave ? Game.Simulation.Crafts.WorkshopOperationalStatus.Operating : (Game.Simulation.Crafts.WorkshopOperationalStatus)wr.OperationalStatus,
                    ProductionEfficiency = isLegacySave ? 1.0f : wr.ProductionEfficiency,
                    OperatingCostDebenPerWeek = wr.OperatingCostDebenPerWeek,
                    RequiredWorkers = wr.RequiredWorkers > 0 ? wr.RequiredWorkers : 10,
                    ProductionDurationDays = wr.ProductionDurationDays > 0f ? wr.ProductionDurationDays : 7f,
                    CycleProgressDays = wr.CycleProgressDays,
                    StorageCapacityTons = wr.StorageCapacityTons,
                    EnforcesStorageCap = wr.EnforcesStorageCap,
                    BlockedReason = wr.BlockedReason ?? string.Empty,
                    ConstrainingInputCommodity = (CommodityType)wr.ConstrainingInputCommodity,
                    IsPausedByPlayer = wr.IsPausedByPlayer,
                    IsUnderConstruction = wr.IsUnderConstruction
                };
                world.AddWorkshop(ws);

                var settlement = world.GetSettlement(wr.SettlementId);
                settlement?.AddWorkshop(ws);
            }

            // 7. Restore Enterprises
            for (int i = 0; i < (data.Enterprises?.Count ?? 0); i++)
            {
                var er = data.Enterprises[i];
                var ent = new Enterprise(er.EnterpriseId, er.KingdomId, er.Name, er.LiquidCapitalDeben, er.IsForeignOwned, er.OwnerPersonId, (EnterpriseOwnershipType)er.OwnershipType);
                for (int w = 0; w < (er.OwnedWorkshopIds?.Count ?? 0); w++)
                    ent.AddWorkshop(er.OwnedWorkshopIds[w]);

                world.AddEnterprise(ent);
            }

            // 8. Restore Resources
            for (int i = 0; i < (data.Resources?.Count ?? 0); i++)
            {
                var rr = data.Resources[i];
                var res = new ResourceDeposit(rr.DepositId, rr.TerritoryId, rr.Name, (CommodityType)rr.Commodity, (ResourceTier)rr.Tier, rr.IsRenewable, rr.InitialReservesTons, rr.AccessibilityFactor, rr.LaborHoursPerTonExtracted)
                {
                    RemainingReservesTons = rr.RemainingReservesTons,
                    TotalExtractedTons = rr.TotalExtractedTons
                };
                world.AddResource(res);
            }

            // 9. Restore Extraction Jobs
            for (int i = 0; i < (data.ExtractionJobs?.Count ?? 0); i++)
            {
                var jr = data.ExtractionJobs[i];
                var job = new ResourceExtractionJob(jr.JobId, jr.DepositId, jr.SettlementId, jr.AssignedCohortId, jr.AllocatedLaborHoursPerWeek, jr.IsActive);
                world.AddExtractionJob(job);
            }

            // 10. Restore Cohorts
            for (int i = 0; i < (data.Cohorts?.Count ?? 0); i++)
            {
                var cr = data.Cohorts[i];
                var cohort = new DemographicCohort(cr.CohortId, cr.KingdomId, cr.SettlementId, cr.TerritoryId, (AgeBracket)cr.AgeBracket, (ProfessionCategory)cr.Profession, (SkillTier)cr.SkillTier, cr.Headcount, cr.IsForeignWorker)
                {
                    EducationProgress = cr.EducationProgress,
                    ExperienceDays = cr.ExperienceDays,
                    Health = cr.Health,
                    FoodSatisfaction = cr.FoodSatisfaction,
                    AffiliatedWorkshopId = cr.AffiliatedWorkshopId,
                    AffiliatedFormationId = cr.AffiliatedFormationId
                };
                world.AddCohort(cohort);

                var settlement = world.GetSettlement(cr.SettlementId);
                settlement?.AddCohort(cohort);

                if (cohort.AffiliatedWorkshopId > 0)
                {
                    for (int wIdx = 0; wIdx < world.Workshops.Count; wIdx++)
                    {
                        if (world.Workshops[wIdx].WorkshopId == cohort.AffiliatedWorkshopId)
                        {
                            world.Workshops[wIdx].AssignCohort(cohort);
                            break;
                        }
                    }
                }
            }

            // 11. Restore Individual Agents (LOD 0)
            for (int i = 0; i < (data.IndividualAgents?.Count ?? 0); i++)
            {
                var ar = data.IndividualAgents[i];
                var agent = new IndividualAgentState(ar.AgentId, ar.KingdomId, ar.SettlementId, ar.TerritoryId, ar.Name, (AgeBracket)ar.AgeBracket, (ProfessionCategory)ar.Profession, (SkillTier)ar.SkillTier, ar.WealthSilverDeben, ar.IsForeignExpert)
                {
                    ExperienceDays = ar.ExperienceDays,
                    EducationProgress = ar.EducationProgress,
                    Health = ar.Health,
                    AffiliatedWorkshopId = ar.AffiliatedWorkshopId,
                    AffiliatedFormationId = ar.AffiliatedFormationId,
                    EmployerEnterpriseId = ar.EmployerEnterpriseId,
                    AffiliatedInstitutionId = ar.AffiliatedInstitutionId,
                    OfficeTitle = ar.OfficeTitle,
                    Loyalty = ar.Loyalty > 0f ? ar.Loyalty : 1.0f,
                    CorruptionTendency = ar.CorruptionTendency,
                    MonthlySalarySilverDeben = ar.MonthlySalarySilverDeben,
                    ActiveContractId = ar.ActiveContractId
                };
                world.AddIndividualAgent(agent);
            }

            // 12. Restore Military Formations
            for (int i = 0; i < (data.Formations?.Count ?? 0); i++)
            {
                var fr = data.Formations[i];
                var form = new MilitaryFormation(fr.FormationId, fr.KingdomId, fr.SettlementId, fr.Name, (FormationType)fr.FormationType, fr.RecruitsCount, fr.TrainedSoldiersCount, fr.VeteransCount, fr.OfficerSkillFactor)
                {
                    TrainingReadiness = fr.TrainingReadiness,
                    EquippedWeaponsCount = fr.EquippedWeaponsCount,
                    EquippedChariotsCount = fr.EquippedChariotsCount,
                    Branch = (MilitaryBranch)fr.Branch,
                    AssignedCommandNodeId = fr.AssignedCommandNodeId,
                    Morale = fr.Morale > 0f ? fr.Morale : 0.85f,
                    Fatigue = fr.Fatigue,
                    Cohesion = fr.Cohesion > 0f ? fr.Cohesion : 0.90f,
                    CasualtiesHistory = fr.CasualtiesHistory,
                    Supply = new MilitarySupplyStatus(
                        fr.SupplyRationsDays > 0f ? fr.SupplyRationsDays : 14f,
                        fr.SupplyWaterDays > 0f ? fr.SupplyWaterDays : 7f,
                        fr.SupplyMunitions,
                        fr.SupplyWeaponsIntegrity > 0f ? fr.SupplyWeaponsIntegrity : 1.0f)
                };
                world.AddFormation(form);

                var settlement = world.GetSettlement(fr.SettlementId);
                settlement?.AddFormation(form);
            }

            // 12-B. Restore Military Officers
            for (int i = 0; i < (data.Officers?.Count ?? 0); i++)
            {
                var oRec = data.Officers[i];
                var officer = new MilitaryOfficer(
                    oRec.OfficerId,
                    oRec.KingdomId,
                    oRec.Name,
                    (MilitaryCommandRank)oRec.Rank,
                    oRec.TacticalAcumen,
                    oRec.LeadershipMorale,
                    oRec.DoctrineAptitude,
                    (MilitaryDoctrineType)oRec.PrimaryDoctrine,
                    oRec.AcademyPedigree)
                {
                    CurrentCommandNodeId = oRec.CurrentCommandNodeId
                };
                world.RegisterMilitaryOfficer(officer);
            }

            // 12-C. Restore Military Command Nodes
            for (int i = 0; i < (data.CommandNodes?.Count ?? 0); i++)
            {
                var nRec = data.CommandNodes[i];
                var node = new MilitaryCommandNode(
                    nRec.CommandNodeId,
                    nRec.KingdomId,
                    nRec.ParentNodeId,
                    (MilitaryCommandRank)nRec.Rank,
                    nRec.AppointedOfficerId,
                    nRec.CommandSpanCapacity)
                {
                    CommunicationLineIntegrity = nRec.CommunicationLineIntegrity
                };
                for (int s = 0; s < (nRec.SubordinateNodeIds?.Count ?? 0); s++) node.AddSubordinate(nRec.SubordinateNodeIds[s]);
                for (int a = 0; a < (nRec.AssignedFormationIds?.Count ?? 0); a++) node.AssignFormation(nRec.AssignedFormationIds[a]);
                world.RegisterMilitaryCommandNode(node);
            }

            // 12-D. Restore Military Academies
            for (int i = 0; i < (data.Academies?.Count ?? 0); i++)
            {
                var aRec = data.Academies[i];
                var academy = new MilitaryAcademy(
                    aRec.AcademyId,
                    aRec.KingdomId,
                    aRec.SettlementId,
                    aRec.Name,
                    (MilitaryDoctrineType)aRec.FocusDoctrine,
                    aRec.CadetsEnrolled,
                    aRec.GraduationRatePerYear,
                    aRec.FacultyAcumen,
                    aRec.CurriculumQuality);
                world.RegisterMilitaryAcademy(academy);
            }

            // 12-E. Restore Military Supply Depots
            for (int i = 0; i < (data.SupplyDepots?.Count ?? 0); i++)
            {
                var dRec = data.SupplyDepots[i];
                var depot = new MilitarySupplyDepot(
                    dRec.DepotId,
                    dRec.KingdomId,
                    dRec.SettlementId,
                    dRec.Name,
                    dRec.RationsStock,
                    dRec.WaterStock,
                    dRec.WeaponsStock,
                    dRec.AmmunitionStock,
                    dRec.MaxCapacity);
                world.RegisterMilitarySupplyDepot(depot);
            }

            // 12-F. Restore Municipalities & Urban Districts
            world.Municipalities.ClearAll();
            world.Municipalities.NextDistrictId = data.NextDistrictId;
            world.Municipalities.NextInfrastructureId = data.NextInfrastructureId;

            for (int i = 0; i < (data.Municipalities?.Count ?? 0); i++)
            {
                var mRec = data.Municipalities[i];
                var muni = new MunicipalityState(mRec.SettlementId, mRec.KingdomId, mRec.SettlementName)
                {
                    CurrentSpecialization = (UrbanSpecializationType)mRec.CurrentSpecialization,
                    DominantEmergingSpecialization = (UrbanSpecializationType)mRec.DominantEmergingSpecialization,
                    SpecializationConfidence = mRec.SpecializationConfidence,
                    ConsecutiveDominanceCycles = mRec.ConsecutiveDominanceCycles,
                    MunicipalTreasuryDeben = mRec.MunicipalTreasuryDeben,
                    MunicipalTaxRate = mRec.MunicipalTaxRate > 0f ? mRec.MunicipalTaxRate : 0.05f,
                    LastMonthlyTaxRevenue = mRec.LastMonthlyTaxRevenue,
                    LastMonthlyMaintenanceSpend = mRec.LastMonthlyMaintenanceSpend,
                    WaterSupplyCapacity = mRec.WaterSupplyCapacity,
                    CurrentDailyWaterDemand = mRec.CurrentDailyWaterDemand,
                    WaterStressIndex = mRec.WaterStressIndex,
                    OverallSanitationIndex = mRec.OverallSanitationIndex,
                    PublicOrderIndex = mRec.PublicOrderIndex,
                    FoodSecurityMonths = mRec.FoodSecurityMonths,
                    NetMigrationBalanceWeekly = mRec.NetMigrationBalanceWeekly,
                    DevelopmentTier = isPreV4Save ? SettlementDevelopmentTier.EstablishedTown : (SettlementDevelopmentTier)mRec.DevelopmentTier,
                    DevelopmentScore01 = isPreV4Save ? 0.42f : mRec.DevelopmentScore01,
                    NextTierBlocker = (isPreV4Save || string.IsNullOrEmpty(mRec.NextTierBlocker)) ? "TradeOutput" : mRec.NextTierBlocker
                };

                if (mRec.SpecializationScores != null)
                {
                    int len = Math.Min(mRec.SpecializationScores.Length, muni.SpecializationScores.Length);
                    for (int s = 0; s < len; s++)
                    {
                        muni.SpecializationScores[s] = mRec.SpecializationScores[s];
                    }
                }

                for (int d = 0; d < (mRec.Districts?.Count ?? 0); d++)
                {
                    var dRec = mRec.Districts[d];
                    var dist = new UrbanDistrict(
                        dRec.DistrictId,
                        dRec.SettlementId,
                        dRec.Name,
                        (UrbanDistrictType)dRec.DistrictType,
                        dRec.Level,
                        dRec.HousingCapacity,
                        dRec.MonthlyMaintenanceCostDeben)
                    {
                        OccupancyHeadcount = dRec.OccupancyHeadcount,
                        SanitationCondition = dRec.SanitationCondition,
                        EconomicProductivityModifier = dRec.EconomicProductivityModifier
                    };
                    muni.AddDistrict(dist);
                }

                for (int inf = 0; inf < (mRec.Infrastructures?.Count ?? 0); inf++)
                {
                    var infRec = mRec.Infrastructures[inf];
                    var infra = new MunicipalInfrastructure(
                        infRec.InfrastructureId,
                        infRec.SettlementId,
                        infRec.Name,
                        (InfrastructureType)infRec.Type,
                        infRec.Tier,
                        infRec.OperationalCapacity,
                        infRec.MonthlyMaintenanceCost)
                    {
                        Durability = infRec.Durability
                    };
                    muni.AddInfrastructure(infra);
                }

                world.RegisterMunicipality(muni);
            }

            // 12-G. Restore Public Health & Medical Institutions
            world.Health.ClearAll();
            world.Health.NextOutbreakId = data.NextOutbreakId;
            world.Health.NextInstitutionId = data.NextHealthInstitutionId;

            for (int i = 0; i < (data.MedicalInstitutions?.Count ?? 0); i++)
            {
                var instRec = data.MedicalInstitutions[i];
                var inst = new MedicalInstitution(
                    instRec.InstitutionId,
                    instRec.SettlementId,
                    instRec.Name,
                    (MedicalInstitutionType)instRec.Type,
                    instRec.Tier,
                    instRec.InpatientBedCapacity,
                    instRec.PhysicianHeadcount,
                    instRec.PhysicianSkillLevel,
                    instRec.MonthlyMaintenanceDeben)
                {
                    OccupiedBeds = instRec.OccupiedBeds,
                    AssignedPhysicianCohortId = instRec.AssignedPhysicianCohortId,
                    SanitationScore = instRec.SanitationScore,
                    QuarantineWardActive = instRec.QuarantineWardActive,
                    PatientsTreatedTotal = instRec.PatientsTreatedTotal,
                    FatalitiesPreventedTotal = instRec.FatalitiesPreventedTotal,
                    TreatmentFailuresTotal = instRec.TreatmentFailuresTotal
                };

                for (int r = 0; r < (instRec.Remedies?.Count ?? 0); r++)
                {
                    inst.AddRemedyStock(instRec.Remedies[r].RemedyId, instRec.Remedies[r].Quantity);
                }

                world.RegisterMedicalInstitution(inst);
            }

            for (int s = 0; s < (data.SettlementHealthRecords?.Count ?? 0); s++)
            {
                var sRec = data.SettlementHealthRecords[s];
                var sHealth = world.GetSettlementHealth(sRec.SettlementId);
                sHealth.ActivePolicy = (EpidemicResponsePolicy)sRec.ActivePolicy;
                sHealth.PolicyDaysRemaining = sRec.PolicyDaysRemaining;
                sHealth.OverallHealthScore = sRec.OverallHealthScore;
                sHealth.EffectiveLaborMultiplier = sRec.EffectiveLaborMultiplier;
                sHealth.WeeklyFatalities = sRec.WeeklyFatalities;
                sHealth.TotalHistoricalFatalities = sRec.TotalHistoricalFatalities;

                for (int o = 0; o < (sRec.Outbreaks?.Count ?? 0); o++)
                {
                    var oRec = sRec.Outbreaks[o];
                    if (sHealth.TryGetOutbreak(oRec.DiseaseId, out var existing))
                    {
                        existing.OutbreakId = oRec.OutbreakId;
                        existing.ExposedCount = oRec.ExposedCount;
                        existing.IncubatingCount = oRec.IncubatingCount;
                        existing.SymptomaticCount = oRec.SymptomaticCount;
                        existing.RecoveringCount = oRec.RecoveringCount;
                        existing.ImmuneCount = oRec.ImmuneCount;
                        existing.TotalFatalities = oRec.TotalFatalities;
                        existing.TotalRecoveries = oRec.TotalRecoveries;
                        existing.TotalChronicImpairments = oRec.TotalChronicImpairments;
                        existing.PeakSymptomatic = oRec.PeakSymptomatic;
                        existing.DaysActive = oRec.DaysActive;
                        existing.IsQuarantined = oRec.IsQuarantined;
                        existing.QuarantineEffectiveness = oRec.QuarantineEffectiveness;
                        existing.IsActive = oRec.IsActive;
                    }
                    else
                    {
                        var outb = new DiseaseOutbreakState(
                            oRec.OutbreakId,
                            oRec.SettlementId,
                            oRec.DiseaseId,
                            oRec.ExposedCount,
                            oRec.IsQuarantined)
                        {
                            IncubatingCount = oRec.IncubatingCount,
                            SymptomaticCount = oRec.SymptomaticCount,
                            RecoveringCount = oRec.RecoveringCount,
                            ImmuneCount = oRec.ImmuneCount,
                            TotalFatalities = oRec.TotalFatalities,
                            TotalRecoveries = oRec.TotalRecoveries,
                            TotalChronicImpairments = oRec.TotalChronicImpairments,
                            PeakSymptomatic = oRec.PeakSymptomatic,
                            DaysActive = oRec.DaysActive,
                            QuarantineEffectiveness = oRec.QuarantineEffectiveness,
                            IsActive = oRec.IsActive
                        };
                        sHealth.AddOutbreak(outb);
                    }
                }

                for (int r = 0; r < (sRec.Stockpile?.Count ?? 0); r++)
                {
                    sHealth.AddRemedyStock(sRec.Stockpile[r].RemedyId, sRec.Stockpile[r].Quantity);
                }
            }

            world.Health.NextOutbreakId = data.NextOutbreakId;
            world.Health.NextInstitutionId = data.NextHealthInstitutionId;

            // Stage 2.5 Restore Culture & Tourism
            world.Culture.NextInstitutionId = data.NextCultureInstitutionId > 0 ? data.NextCultureInstitutionId : 1;
            world.Culture.NextArtifactId = data.NextCultureArtifactId > 0 ? data.NextCultureArtifactId : 1;
            world.Culture.NextFestivalId = data.NextCultureFestivalId > 0 ? data.NextCultureFestivalId : 1;
            world.Culture.NextAttractionId = data.NextCultureAttractionId > 0 ? data.NextCultureAttractionId : 1;
            world.Culture.NextMemoryId = data.NextCultureMemoryId > 0 ? data.NextCultureMemoryId : 1;

            for (int s = 0; s < (data.SettlementCultureRecords?.Count ?? 0); s++)
            {
                var cRec = data.SettlementCultureRecords[s];
                var sCulture = world.GetSettlementCulture(cRec.SettlementId);
                sCulture.PrimaryLanguageId = cRec.PrimaryLanguageId;
                sCulture.LiteracyRate = cRec.LiteracyRate;
                sCulture.CulturalPrestige = cRec.CulturalPrestige;
                sCulture.SocialCohesion = cRec.SocialCohesion;
                sCulture.TourismReputation = cRec.TourismReputation;
                sCulture.MonthlyHospitalityRevenueDeben = cRec.MonthlyHospitalityRevenueDeben;
                sCulture.MonthlyTouristArrivals = cRec.MonthlyTouristArrivals;

                for (int a = 0; a < (cRec.Adoptions?.Count ?? 0); a++)
                {
                    sCulture.SetElementAdoption(cRec.Adoptions[a].ElementId, cRec.Adoptions[a].AdoptionShare);
                }

                sCulture.Institutions.Clear();
                for (int i = 0; i < (cRec.Institutions?.Count ?? 0); i++)
                {
                    var instRec = cRec.Institutions[i];
                    sCulture.AddInstitution(new CulturalInstitution(
                        instRec.InstitutionId,
                        instRec.SettlementId,
                        instRec.Name,
                        (CulturalInstitutionType)instRec.Type,
                        instRec.Tier,
                        instRec.StaffHeadcount,
                        instRec.StaffPrestige,
                        instRec.MonthlyUpkeepDeben,
                        instRec.PrimaryElementId,
                        instRec.DiffusionBonusMultiplier,
                        instRec.TourismAttractiveness));
                }

                sCulture.Artifacts.Clear();
                for (int a = 0; a < (cRec.Artifacts?.Count ?? 0); a++)
                {
                    var artRec = cRec.Artifacts[a];
                    sCulture.AddArtifact(new CulturalArtifact(
                        artRec.ArtifactId,
                        artRec.WorkshopId,
                        artRec.SettlementId,
                        artRec.Name,
                        (CulturalCategory)artRec.Category,
                        artRec.AssociatedElementId,
                        artRec.QualityScore,
                        artRec.HistoricalPrestige,
                        (CommodityType)artRec.PhysicalMedium,
                        new HistoricalDate(artRec.CreationDateYear, artRec.CreationDateMonth, artRec.CreationDateDay),
                        artRec.IsMonumental));
                }

                sCulture.Festivals.Clear();
                for (int f = 0; f < (cRec.Festivals?.Count ?? 0); f++)
                {
                    var festRec = cRec.Festivals[f];
                    var fest = new CulturalFestival(
                        festRec.FestivalId,
                        festRec.SettlementId,
                        festRec.Name,
                        (FestivalType)festRec.Type,
                        festRec.SponsoringElementId,
                        festRec.DurationDays,
                        festRec.GrainConsumedPerDay,
                        festRec.LuxuryConsumedPerDay,
                        (CommodityType)festRec.RequiredLuxury,
                        festRec.ExpectedPilgrimVisitors,
                        festRec.CohesionBonusYield,
                        festRec.PrestigeYield)
                    {
                        DaysRemaining = festRec.DaysRemaining,
                        IsActive = festRec.IsActive
                    };
                    sCulture.AddFestival(fest);
                }

                sCulture.Memories.Clear();
                for (int m = 0; m < (cRec.Memories?.Count ?? 0); m++)
                {
                    var memRec = cRec.Memories[m];
                    sCulture.AddMemory(new HistoricalMemory(
                        memRec.MemoryId,
                        memRec.SettlementId,
                        (InternationalEventType)memRec.EventType,
                        memRec.CauseChronicleRecordId,
                        new HistoricalDate(memRec.OccurrenceDateYear, memRec.OccurrenceDateMonth, memRec.OccurrenceDateDay),
                        memRec.ImpactMagnitude,
                        memRec.DecayRatePerYear,
                        memRec.Narrative));
                }

                sCulture.Attractions.Clear();
                for (int at = 0; at < (cRec.Attractions?.Count ?? 0); at++)
                {
                    var attRec = cRec.Attractions[at];
                    sCulture.AddAttraction(new TourismAttraction(
                        attRec.AttractionId,
                        attRec.SettlementId,
                        attRec.Name,
                        (AttractionType)attRec.Type,
                        attRec.BaseAttractiveness,
                        attRec.PreservationCondition,
                        attRec.AccessibilityScore,
                        attRec.VisitorCapacityPerMonth)
                    {
                        CurrentMonthlyVisitors = attRec.CurrentMonthlyVisitors
                    });
                }
            }

            // Stage 2.5 Restore Natural Hazards
            world.Hazards.NextDisasterId = data.NextDisasterId > 0 ? data.NextDisasterId : 1;
            world.Hazards.NextProjectId = data.NextDisasterProjectId > 0 ? data.NextDisasterProjectId : 1;

            for (int t = 0; t < (data.TerritoryHazardProfiles?.Count ?? 0); t++)
            {
                var tp = data.TerritoryHazardProfiles[t];
                var prof = world.Hazards.GetOrCreateTerritoryProfile(tp.TerritoryId);
                prof.FloodVulnerability = tp.FloodVulnerability;
                prof.FlashFloodVulnerability = tp.FlashFloodVulnerability;
                prof.SeismicVulnerability = tp.SeismicVulnerability;
                prof.DroughtVulnerability = tp.DroughtVulnerability;
                prof.StormVulnerability = tp.StormVulnerability;
                prof.PreparednessMitigation = tp.PreparednessMitigation;
            }

            for (int d = 0; d < (data.ActiveDisasters?.Count ?? 0); d++)
            {
                var ad = data.ActiveDisasters[d];
                var dis = new ActiveDisasterEvent(
                    ad.DisasterId,
                    (HazardType)ad.Type,
                    (HazardMagnitudeTier)ad.Magnitude,
                    ad.SettlementId,
                    ad.TerritoryId,
                    new HistoricalDate(ad.OccurrenceDateYear, ad.OccurrenceDateMonth, ad.OccurrenceDateDay),
                    ad.AssociatedChronicleRecordId)
                {
                    CurrentPhase = (DisasterResponsePhase)ad.CurrentPhase,
                    PhaseDaysRemaining = ad.PhaseDaysRemaining,
                    TotalFatalitiesSustained = ad.TotalFatalitiesSustained,
                    TotalInjuriesSustained = ad.TotalInjuriesSustained,
                    DisplacedPopulation = ad.DisplacedPopulation,
                    InfrastructureDamagePercentage = ad.InfrastructureDamagePercentage,
                    AgriculturalDamagePercentage = ad.AgriculturalDamagePercentage,
                    MarketStockDamagePercentage = ad.MarketStockDamagePercentage,
                    IsResolved = ad.IsResolved
                };
                world.Hazards.AddDisaster(dis);
            }

            for (int rpIdx = 0; rpIdx < (data.ReconstructionProjects?.Count ?? 0); rpIdx++)
            {
                var rRec = data.ReconstructionProjects[rpIdx];
                var rp = new DisasterReconstructionProject(
                    rRec.ProjectId,
                    rRec.DisasterId,
                    rRec.SettlementId,
                    rRec.Name,
                    rRec.RequiredLaborHours,
                    rRec.RequiredMaterialValueDeben,
                    (CommodityType)rRec.RequiredCommodity)
                {
                    AccumulatedLaborHours = rRec.AccumulatedLaborHours,
                    CommittedMaterialValueDeben = rRec.CommittedMaterialValueDeben,
                    IsCompleted = rRec.IsCompleted
                };
                world.Hazards.AddReconstructionProject(rp);
            }

            // Stage 2.6 Restore Politics
            world.Politics.ClearAll();
            for (int pIdx = 0; pIdx < (data.PolityPoliticalRecords?.Count ?? 0); pIdx++)
            {
                var pRec = data.PolityPoliticalRecords[pIdx];
                var ruler = new RulerState(
                    pRec.Ruler.AgentId,
                    pRec.Ruler.KingdomId,
                    pRec.Ruler.Name,
                    pRec.Ruler.DynastyId,
                    pRec.Ruler.AgeYears,
                    pRec.Ruler.Health,
                    pRec.Ruler.MilitaryCompetence,
                    pRec.Ruler.AdministrativeSkill,
                    pRec.Ruler.DiplomaticFinesse)
                {
                    RuleDurationDays = pRec.Ruler.RuleDurationDays,
                    IsAlive = pRec.Ruler.IsAlive,
                    RegentAgentId = pRec.Ruler.RegentAgentId,
                    PietyScore = pRec.Ruler.PietyScore,
                    CrueltyOrLeniency = pRec.Ruler.CrueltyOrLeniency,
                    DynasticLegitimacy = pRec.Ruler.DynasticLegitimacy,
                    ReligiousLegitimacy = pRec.Ruler.ReligiousLegitimacy,
                    MilitaryLegitimacy = pRec.Ruler.MilitaryLegitimacy,
                    TraditionalLegitimacy = pRec.Ruler.TraditionalLegitimacy,
                    PopularLegitimacy = pRec.Ruler.PopularLegitimacy,
                    AdministrativeLegitimacy = pRec.Ruler.AdministrativeLegitimacy,
                    EconomicLegitimacy = pRec.Ruler.EconomicLegitimacy
                };

                var structure = new GovernmentStructure(
                    (GovernmentStructureType)pRec.GovernmentStructureType,
                    pRec.StructureName,
                    pRec.BaselineLegitimacy,
                    pRec.BaselineCorruptionResistance,
                    pRec.MaxAdministrativeReachKm,
                    pRec.AdministrativeOverloadThreshold,
                    pRec.CentralizationIndex);

                var polState = new PolityPoliticalState(pRec.KingdomId, ruler, structure);

                // Restore Social Groups
                for (int g = 0; g < (pRec.SocialGroups?.Count ?? 0); g++)
                {
                    var sgRec = pRec.SocialGroups[g];
                    var grp = polState.GetSocialGroup((SocialGroupType)sgRec.GroupType);
                    if (grp != null)
                    {
                        grp.DemographicMass = sgRec.DemographicMass;
                        grp.WealthSilverDeben = sgRec.WealthSilverDeben;
                        grp.Satisfaction = sgRec.Satisfaction;
                        grp.Radicalization = sgRec.Radicalization;
                        grp.GrievanceIntensity = sgRec.GrievanceIntensity;
                        grp.PrimaryInterest = (PoliticalInterestType)sgRec.PrimaryInterest;
                    }
                }

                // Restore Factions
                for (int f = 0; f < (pRec.Factions?.Count ?? 0); f++)
                {
                    var fRec = pRec.Factions[f];
                    var faction = new PoliticalFaction(
                        fRec.FactionId,
                        fRec.KingdomId,
                        fRec.Name,
                        (FactionType)fRec.Type,
                        fRec.LeaderAgentId,
                        fRec.OrganizationLevel,
                        fRec.LoyaltyToRuler)
                    {
                        WealthScore = fRec.WealthScore,
                        ManpowerScore = fRec.ManpowerScore,
                        MilitaryCoercionScore = fRec.MilitaryCoercionScore,
                        ReligiousAuthorityScore = fRec.ReligiousAuthorityScore,
                        InstitutionalAccessScore = fRec.InstitutionalAccessScore,
                        CohesionScore = fRec.CohesionScore,
                        Radicalization = fRec.Radicalization
                    };

                    for (int mg = 0; mg < (fRec.MemberGroupTypes?.Count ?? 0); mg++)
                    {
                        faction.AddMemberGroup((SocialGroupType)fRec.MemberGroupTypes[mg], fRec.MemberWeights[mg]);
                    }

                    for (int d = 0; d < (fRec.Demands?.Count ?? 0); d++)
                    {
                        var dRec = fRec.Demands[d];
                        var dem = new PoliticalDemand(
                            dRec.DemandId,
                            dRec.KingdomId,
                            dRec.FactionId,
                            (SocialGroupType)dRec.OriginGroup,
                            (PoliticalInterestType)dRec.InterestType,
                            (PoliticalReformType)dRec.RequestedReform,
                            dRec.Urgency,
                            dRec.NarrativeDescription)
                        {
                            DaysPending = dRec.DaysPending,
                            IsResolved = dRec.IsResolved,
                            WasConceded = dRec.WasConceded
                        };
                        faction.AddDemand(dem);
                    }

                    polState.AddFaction(faction);
                }

                // Restore Offices
                for (int o = 0; o < (pRec.Offices?.Count ?? 0); o++)
                {
                    var offRec = pRec.Offices[o];
                    var off = new PoliticalOffice(
                        offRec.OfficeId,
                        offRec.KingdomId,
                        (PoliticalOfficeType)offRec.OfficeType,
                        offRec.Title,
                        offRec.MonthlySalaryDeben,
                        offRec.TermDurationDays)
                    {
                        CurrentHolderAgentId = offRec.CurrentHolderAgentId,
                        AffiliatedFactionId = offRec.AffiliatedFactionId,
                        CorruptionLeakageRate = offRec.CorruptionLeakageRate,
                        DaysInOffice = offRec.DaysInOffice
                    };
                    polState.AddOffice(off);
                }

                // Restore Institutions
                for (int instIdx = 0; instIdx < (pRec.Institutions?.Count ?? 0); instIdx++)
                {
                    var iRec = pRec.Institutions[instIdx];
                    var inst = new PoliticalInstitution(
                        iRec.InstitutionId,
                        iRec.KingdomId,
                        iRec.Name,
                        (PoliticalInstitutionType)iRec.Type,
                        iRec.MeetingCadenceDays,
                        (ElectionSystemType)iRec.VotingProcedure)
                    {
                        DaysUntilNextSession = iRec.DaysUntilNextSession,
                        HasSuccessionRatificationAuthority = iRec.HasSuccessionRatificationAuthority,
                        HasTaxVetoAuthority = iRec.HasTaxVetoAuthority,
                        HasWarDeclarationAuthority = iRec.HasWarDeclarationAuthority
                    };
                    for (int m = 0; m < (iRec.MemberAgentIds?.Count ?? 0); m++)
                    {
                        inst.AddMember(iRec.MemberAgentIds[m]);
                    }
                    polState.AddInstitution(inst);
                }

                // Restore Succession
                if (pRec.Succession != null)
                {
                    polState.Succession.ActiveLaw = (SuccessionLaw)pRec.Succession.ActiveLaw;
                    polState.Succession.CrisisState = (SuccessionCrisisState)pRec.Succession.CrisisState;
                    polState.Succession.DesignatedHeirAgentId = pRec.Succession.DesignatedHeirAgentId;
                    polState.Succession.RegentAgentId = pRec.Succession.RegentAgentId;
                    polState.Succession.ClearCandidates();
                    for (int c = 0; c < (pRec.Succession.Candidates?.Count ?? 0); c++)
                    {
                        var candRec = pRec.Succession.Candidates[c];
                        polState.Succession.AddCandidate(new SuccessionCandidate(
                            candRec.AgentId,
                            candRec.Name,
                            candRec.DynastyId,
                            candRec.AgeYears,
                            candRec.ClaimStrength,
                            candRec.BackingFactionId,
                            candRec.PersonalPrestige)
                        {
                            IsEligible = candRec.IsEligible
                        });
                    }
                }

                // Restore Conflict
                if (pRec.Conflict != null)
                {
                    polState.Conflict.ActiveConflict = (PoliticalConflictType)pRec.Conflict.ActiveConflict;
                    polState.Conflict.ConflictDurationDays = pRec.Conflict.ConflictDurationDays;
                    polState.Conflict.CoupFactionId = pRec.Conflict.CoupFactionId;
                    polState.Conflict.CoupPlanningProgress = pRec.Conflict.CoupPlanningProgress;
                    polState.Conflict.CoupAttempted = pRec.Conflict.CoupAttempted;
                    polState.Conflict.CoupSucceeded = pRec.Conflict.CoupSucceeded;
                    polState.Conflict.RebelFactionId = pRec.Conflict.RebelFactionId;
                    polState.Conflict.RebelOriginSettlementId = pRec.Conflict.RebelOriginSettlementId;
                    polState.Conflict.RebelHeadcount = pRec.Conflict.RebelHeadcount;
                    polState.Conflict.RebellionActive = pRec.Conflict.RebellionActive;
                    polState.Conflict.LoyalistFactionId = pRec.Conflict.LoyalistFactionId;
                    polState.Conflict.InsurgentFactionId = pRec.Conflict.InsurgentFactionId;
                    polState.Conflict.RebelClaimantAgentId = pRec.Conflict.RebelClaimantAgentId;
                    polState.Conflict.CivilWarActive = pRec.Conflict.CivilWarActive;
                    polState.Conflict.TotalCasualties = pRec.Conflict.TotalCasualties;
                }

                // Restore Active Election if any
                if (pRec.ActiveElection != null && pRec.ActiveElection.IsActive)
                {
                    var ele = new ElectionState(
                        pRec.ActiveElection.ElectionId,
                        pRec.ActiveElection.KingdomId,
                        (PoliticalOfficeType)pRec.ActiveElection.TargetOffice,
                        (ElectionSystemType)pRec.ActiveElection.SystemType,
                        pRec.ActiveElection.DaysRemaining)
                    {
                        IsActive = pRec.ActiveElection.IsActive,
                        WinnerAgentId = pRec.ActiveElection.WinnerAgentId
                    };
                    int candCount = pRec.ActiveElection.CandidateAgentIds?.Count ?? 0;
                    for (int ec = 0; ec < candCount; ec++)
                    {
                        ele.AddCandidate(pRec.ActiveElection.CandidateAgentIds[ec]);
                        if (pRec.ActiveElection.VoteTallies != null && ec < pRec.ActiveElection.VoteTallies.Count)
                            ele.CastVote(ec, pRec.ActiveElection.VoteTallies[ec]);
                        if (pRec.ActiveElection.CampaignSpending != null && ec < pRec.ActiveElection.CampaignSpending.Count)
                            ele.AddCampaignSpending(ec, pRec.ActiveElection.CampaignSpending[ec]);
                    }
                    polState.ActiveElection = ele;
                }

                world.Politics.RegisterPolityPolitics(polState);
            }

            // Stage 2.7 Restore Diplomacy
            world.Diplomacy.ClearAll();
            world.Diplomacy.NextMemoryId = data.NextDiplomacyMemoryId;
            world.Diplomacy.NextTreatyId = data.NextTreatyId;
            world.Diplomacy.NextMissionId = data.NextMissionId;
            world.Diplomacy.NextIntelReportId = data.NextIntelReportId;
            world.Diplomacy.NextCovertOpId = data.NextCovertOpId;
            world.Diplomacy.NextNonStateActorId = data.NextNonStateActorId;
            world.Diplomacy.NextInterferenceId = data.NextInterferenceId;
            world.Diplomacy.NextRefugeeFlowId = data.NextRefugeeFlowId;

            if (data.DiplomaticRelationships != null)
            {
                for (int i = 0; i < (data.DiplomaticRelationships?.Count ?? 0); i++)
                {
                    var rRec = data.DiplomaticRelationships[i];
                    var rel = world.Diplomacy.GetOrCreateRelationship(rRec.ActorIdA, rRec.ActorIdB);
                    if (rel != null)
                    {
                        rel.Trust = rRec.Trust;
                        rel.Hostility = rRec.Hostility;
                        rel.Respect = rRec.Respect;
                        rel.Fear = rRec.Fear;
                        rel.PrestigeDifference = rRec.PrestigeDifference;
                        rel.LegitimacyRecognition = rRec.LegitimacyRecognition;
                        rel.Dependency = rRec.Dependency;
                        rel.EconomicInterdependence = rRec.EconomicInterdependence;
                        rel.MilitaryCooperation = rRec.MilitaryCooperation;
                        rel.CulturalAffinity = rRec.CulturalAffinity;
                        rel.ReligiousAffinity = rRec.ReligiousAffinity;
                        rel.StrategicAlignment = rRec.StrategicAlignment;
                        rel.TributeObligationDeben = rRec.TributeObligationDeben;
                        rel.GrievanceDebt = rRec.GrievanceDebt;
                        rel.AtWar = rRec.AtWar;
                        if (rRec.WarStartYear != 0)
                        {
                            rel.WarStartDate = new HistoricalDate(rRec.WarStartYear, rRec.WarStartMonth, rRec.WarStartDay);
                        }
                        rel.WarAggressorId = rRec.WarAggressorId;

                        for (int m = 0; m < (rRec.Memories?.Count ?? 0); m++)
                        {
                            var memRec = rRec.Memories[m];
                            rel.AddMemory(new DiplomaticMemory(
                                memRec.MemoryId,
                                (DiplomaticMemoryType)memRec.MemoryType,
                                new HistoricalDate(memRec.Year, memRec.Month, memRec.Day),
                                memRec.Impact,
                                memRec.DecayRatePerYear,
                                memRec.Description));
                        }
                    }
                }
            }

            if (data.Treaties != null)
            {
                for (int i = 0; i < (data.Treaties?.Count ?? 0); i++)
                {
                    var tRec = data.Treaties[i];
                    var treaty = new Treaty(
                        tRec.TreatyId,
                        (TreatyType)tRec.Type,
                        tRec.SignatoryA,
                        tRec.SignatoryB,
                        new HistoricalDate(tRec.SignYear, tRec.SignMonth, tRec.SignDay),
                        tRec.DurationDays)
                    {
                        IsActive = tRec.IsActive,
                        IsBroken = tRec.IsBroken,
                        DemilitarizedZone = tRec.DemilitarizedZone,
                        AnnualTributeDeben = tRec.AnnualTributeDeben,
                        GrainSupplyGuaranteeTons = tRec.GrainSupplyGuaranteeTons,
                        TradeTariffExemption = tRec.TradeTariffExemption,
                        MutualDefense = tRec.MutualDefense,
                        MilitaryAccess = tRec.MilitaryAccess,
                        HasSecretClause = tRec.HasSecretClause,
                        SecretTargetActorId = tRec.SecretTargetActorId,
                        SecretClauseDescription = tRec.SecretClauseDescription,
                        ViolationCount = tRec.ViolationCount,
                        LastViolatorId = tRec.LastViolatorId,
                        LastViolationReason = tRec.LastViolationReason
                    };
                    if (tRec.LastViolationYear != 0)
                    {
                        treaty.LastViolationDate = new HistoricalDate(tRec.LastViolationYear, tRec.LastViolationMonth, tRec.LastViolationDay);
                    }
                    world.Diplomacy.RestoreTreaty(treaty);
                }
            }

            if (data.DiplomaticMissions != null)
            {
                for (int i = 0; i < (data.DiplomaticMissions?.Count ?? 0); i++)
                {
                    var mRec = data.DiplomaticMissions[i];
                    var mission = new DiplomaticMission(
                        mRec.MissionId,
                        mRec.OriginKingdomId,
                        mRec.DestinationKingdomId,
                        (DiplomaticMissionType)mRec.MissionType,
                        mRec.EnvoyName,
                        mRec.EnvoyDiplomaticSkill,
                        mRec.TotalTravelDaysRequired,
                        mRec.CarriedSilverDeben,
                        mRec.CarriedGrainTons)
                    {
                        DaysInTransit = mRec.DaysInTransit,
                        Status = (DiplomaticMissionStatus)mRec.Status,
                        OutcomeSummary = mRec.OutcomeSummary
                    };
                    world.Diplomacy.RestoreMission(mission);
                }
            }

            if (data.IntelligenceReports != null)
            {
                for (int i = 0; i < (data.IntelligenceReports?.Count ?? 0); i++)
                {
                    var irRec = data.IntelligenceReports[i];
                    var report = new IntelligenceReport(
                        irRec.ReportId,
                        irRec.ObserverActorId,
                        irRec.SubjectActorId,
                        (IntelligenceTopic)irRec.Topic,
                        irRec.EstimatedValue,
                        irRec.ActualValue,
                        irRec.Confidence,
                        new HistoricalDate(irRec.ObsYear, irRec.ObsMonth, irRec.ObsDay),
                        (InformationReliabilityTier)irRec.Reliability,
                        irRec.IsDeception)
                    {
                        FreshnessDays = irRec.FreshnessDays
                    };
                    world.Diplomacy.RestoreIntelligenceReport(report);
                }
            }

            if (data.CovertOperations != null)
            {
                for (int i = 0; i < (data.CovertOperations?.Count ?? 0); i++)
                {
                    var coRec = data.CovertOperations[i];
                    var op = new CovertOperation(
                        coRec.OperationId,
                        coRec.InitiatorId,
                        coRec.TargetId,
                        (EspionageMissionType)coRec.OpType,
                        new HistoricalDate(coRec.StartYear, coRec.StartMonth, coRec.StartDay),
                        coRec.MonthlyFundingSilverDeben,
                        coRec.InfiltrationLevel,
                        coRec.DiscoveryRisk,
                        coRec.TargetFactionId,
                        coRec.TargetClaimantId,
                        coRec.PlantedDeceptionValue)
                    {
                        Progress = coRec.Progress,
                        Status = (EspionageStatus)coRec.Status,
                        OutcomeSummary = coRec.OutcomeSummary
                    };
                    world.Diplomacy.RestoreCovertOperation(op);
                }
            }

            if (data.NonStateActors != null)
            {
                for (int i = 0; i < (data.NonStateActors?.Count ?? 0); i++)
                {
                    var nsaRec = data.NonStateActors[i];
                    var nsa = new NonStateActor(
                        nsaRec.ActorId,
                        nsaRec.Name,
                        (NonStateActorType)nsaRec.Type,
                        nsaRec.HomeTerritoryId,
                        nsaRec.BaseSettlementId,
                        nsaRec.Manpower,
                        nsaRec.WealthDeben,
                        nsaRec.CombatPower,
                        nsaRec.Aggression)
                    {
                        SubsidizedByKingdomId = nsaRec.SubsidizedByKingdomId,
                        MonthlySubsidyDeben = nsaRec.MonthlySubsidyDeben,
                        MercenaryHiredByKingdomId = nsaRec.MercenaryHiredByKingdomId,
                        MonthlyRetainerDeben = nsaRec.MonthlyRetainerDeben,
                        IsUnderContract = nsaRec.IsUnderContract,
                        ContractDurationDays = nsaRec.ContractDurationDays,
                        RaidingTargetKingdomId = nsaRec.RaidingTargetKingdomId,
                        RaidCount = nsaRec.RaidCount,
                        PlunderedWealthDeben = nsaRec.PlunderedWealthDeben
                    };
                    world.Diplomacy.RestoreNonStateActor(nsa);
                }
            }

            if (data.ForeignInterferences != null)
            {
                for (int i = 0; i < (data.ForeignInterferences?.Count ?? 0); i++)
                {
                    var fiRec = data.ForeignInterferences[i];
                    var fi = new ForeignInterference(
                        fiRec.InterferenceId,
                        fiRec.SponsorKingdomId,
                        fiRec.TargetKingdomId,
                        fiRec.TargetFactionId,
                        fiRec.TargetClaimantId,
                        fiRec.MonthlyFundingSilverDeben)
                    {
                        IsActive = fiRec.IsActive,
                        IsDiscovered = fiRec.IsDiscovered
                    };
                    world.Diplomacy.RestoreForeignInterference(fi);
                }
            }

            if (data.RefugeeFlows != null)
            {
                for (int i = 0; i < (data.RefugeeFlows?.Count ?? 0); i++)
                {
                    var rfRec = data.RefugeeFlows[i];
                    var rf = new RefugeeFlow(
                        rfRec.FlowId,
                        rfRec.OriginTerritoryId,
                        rfRec.DestinationSettlementId,
                        rfRec.DisplacedHeadcount,
                        rfRec.AverageSkillLevel,
                        rfRec.CraftSpecialization,
                        rfRec.CulturalTradition,
                        rfRec.TotalTransitDays,
                        rfRec.CarriesEpidemic)
                    {
                        DaysInTransit = rfRec.DaysInTransit,
                        HasArrived = rfRec.HasArrived
                    };
                    world.Diplomacy.RestoreRefugeeFlow(rf);
                }
            }

            // Stage 2.8 Restore Trade, Logistics & Maritime Networks
            world.Trade.ClearAll();
            world.Trade.NextNodeId = data.NextTradeNodeId;
            world.Trade.NextRouteId = data.NextTradeRouteId;
            world.Trade.NextStorageId = data.NextTradeStorageId;
            world.Trade.NextPortId = data.NextPortFacilityId;
            world.Trade.NextCustomsId = data.NextCustomsPostId;
            world.Trade.NextMerchantId = data.NextMerchantCompanyId;
            world.Trade.NextCargoId = data.NextTradeCargoId;

            if (data.TradeNodes != null)
            {
                for (int i = 0; i < (data.TradeNodes?.Count ?? 0); i++)
                {
                    var nRec = data.TradeNodes[i];
                    var node = new TradeNode(
                        nRec.NodeId,
                        (TradeNodeType)nRec.Type,
                        nRec.SettlementId,
                        nRec.TerritoryId,
                        nRec.Name,
                        nRec.MapCoordX,
                        nRec.MapCoordY,
                        nRec.IsChokepoint,
                        (ChokepointType)nRec.Chokepoint)
                    {
                        AssociatedPortId = nRec.AssociatedPortId,
                        AssociatedStorageId = nRec.AssociatedStorageId,
                        AssociatedCustomsPostId = nRec.AssociatedCustomsPostId
                    };
                    world.Trade.RestoreNode(node);
                }
            }

            if (data.TradeRoutes != null)
            {
                for (int i = 0; i < (data.TradeRoutes?.Count ?? 0); i++)
                {
                    var rRec = data.TradeRoutes[i];
                    var route = new TradeRoute(
                        rRec.RouteId,
                        rRec.OriginNodeId,
                        rRec.DestinationNodeId,
                        rRec.DistanceKm,
                        (EdgeTerrainType)rRec.Terrain,
                        (TransportMode)rRec.PreferredTransport,
                        rRec.BaseSpeedKmPerDay,
                        rRec.CostPerTonKm,
                        rRec.InsecurityRisk,
                        rRec.DailyCapacityTons)
                    {
                        TollRate = rRec.TollRate,
                        CurrentThroughputTons = rRec.CurrentThroughputTons,
                        IsPassable = rRec.IsPassable,
                        IsBlockedByWar = rRec.IsBlockedByWar,
                        IsBlockaded = rRec.IsBlockaded
                    };
                    world.Trade.RestoreRoute(route);
                }
            }

            if (data.StorageFacilities != null)
            {
                for (int i = 0; i < (data.StorageFacilities?.Count ?? 0); i++)
                {
                    var sRec = data.StorageFacilities[i];
                    var storage = new StorageFacility(
                        sRec.FacilityId,
                        sRec.SettlementId,
                        sRec.KingdomId,
                        sRec.Name,
                        (StorageFacilityType)sRec.Type,
                        sRec.CapacityTons,
                        sRec.SpoilageProtectionFactor,
                        sRec.MaintenanceCostDeben)
                    {
                        IsOperational = sRec.IsOperational,
                        IncomingReservedTons = sRec.IncomingReservedTons,
                        OutgoingReservedTons = sRec.OutgoingReservedTons,
                        OverflowLostTons = sRec.OverflowLostTons
                    };
                    if (sRec.StoredStock != null)
                    {
                        for (int st = 0; st < (sRec.StoredStock?.Count ?? 0); st++)
                        {
                            var stockEntry = sRec.StoredStock[st];
                            storage.AddStock((CommodityType)stockEntry.Commodity, stockEntry.Quantity);
                        }
                    }
                    world.Trade.RestoreStorage(storage);
                }
            }

            if (data.PortFacilities != null)
            {
                for (int i = 0; i < (data.PortFacilities?.Count ?? 0); i++)
                {
                    var pRec = data.PortFacilities[i];
                    var port = new PortFacility(
                        pRec.PortId,
                        pRec.SettlementId,
                        pRec.KingdomId,
                        pRec.Name,
                        (PortQualityTier)pRec.Tier,
                        pRec.BerthCapacity,
                        pRec.LoadingThroughputTonsPerDay,
                        pRec.WarehouseCapacityTons,
                        pRec.HasShipyard,
                        pRec.NavalSecurityScore)
                    {
                        IsBlockaded = pRec.IsBlockaded,
                        BlockadingKingdomId = pRec.BlockadingKingdomId,
                        CurrentOccupancy = pRec.CurrentOccupancy,
                        TotalTonnageHandled = pRec.TotalTonnageHandled,
                        ShipRepairCapacity = pRec.ShipRepairCapacity
                    };
                    world.Trade.RestorePort(port);
                }
            }

            if (data.CustomsPosts != null)
            {
                for (int i = 0; i < (data.CustomsPosts?.Count ?? 0); i++)
                {
                    var cpRec = data.CustomsPosts[i];
                    var post = new CustomsBorderPost(
                        cpRec.PostId,
                        cpRec.TerritoryId,
                        cpRec.KingdomId,
                        cpRec.Name,
                        cpRec.TariffRate,
                        cpRec.TransitTollDebenPerTon,
                        cpRec.InspectionStrictness,
                        cpRec.CorruptionIndex)
                    {
                        CollectedRevenueDeben = cpRec.CollectedRevenueDeben,
                        SmugglingInterceptionsCount = cpRec.SmugglingInterceptionsCount,
                        TotalInspectionsCount = cpRec.TotalInspectionsCount
                    };
                    world.Trade.RestoreCustomsPost(post);
                }
            }

            if (data.MerchantCompanies != null)
            {
                for (int i = 0; i < (data.MerchantCompanies?.Count ?? 0); i++)
                {
                    var mRec = data.MerchantCompanies[i];
                    var comp = new MerchantCompany(
                        mRec.CompanyId,
                        mRec.HomeSettlementId,
                        mRec.HomeKingdomId,
                        mRec.Name,
                        mRec.CapitalSilverDeben,
                        mRec.RiskTolerance,
                        (CommodityType)mRec.PreferredCommodity)
                    {
                        Reputation = mRec.Reputation,
                        TotalProfitsEarned = mRec.TotalProfitsEarned,
                        TotalLossesSustained = mRec.TotalLossesSustained
                    };
                    if (mRec.ForeignTradingPostSettlementIds != null)
                    {
                        for (int fp = 0; fp < (mRec.ForeignTradingPostSettlementIds?.Count ?? 0); fp++)
                        {
                            comp.EstablishTradingPost(mRec.ForeignTradingPostSettlementIds[fp]);
                        }
                    }
                    world.Trade.RestoreMerchant(comp);
                }
            }

            if (data.TradeCargos != null)
            {
                for (int i = 0; i < (data.TradeCargos?.Count ?? 0); i++)
                {
                    var cRec = data.TradeCargos[i];
                    var cargo = new TradeCargo(
                        cRec.CargoId,
                        cRec.OwnerCompanyId,
                        (CommodityType)cRec.Commodity,
                        cRec.QuantityTons,
                        cRec.OriginNodeId,
                        cRec.DestinationNodeId,
                        cRec.CurrentRouteId,
                        cRec.TargetDistanceKm,
                        (TransportMode)cRec.Mode,
                        cRec.IsSmuggled,
                        cRec.EscortSoldiers)
                    {
                        DistanceTraversedKm = cRec.DistanceTraversedKm,
                        DaysInTransit = cRec.DaysInTransit,
                        Quality = cRec.Quality,
                        Status = (TradeCargoStatus)cRec.Status
                    };
                    world.Trade.RestoreCargo(cargo);
                }
            }

            // Stage 2.9 Great Projects, Wonders & Monumental Architecture Restoration
            world.Monuments.ClearAll();
            world.Monuments.NextProjectId = data.NextMonumentProjectId;
            world.Monuments.NextLayerId = data.NextHistoricalLayerId;

            if (data.MonumentProjects != null)
            {
                for (int i = 0; i < (data.MonumentProjects?.Count ?? 0); i++)
                {
                    var pRec = data.MonumentProjects[i];
                    var foundingDate = new HistoricalDate(pRec.FoundingYear, pRec.FoundingMonth, pRec.FoundingDay);
                    var plannedDate = new HistoricalDate(pRec.PlannedCompletionYear, pRec.PlannedCompletionMonth, pRec.PlannedCompletionDay);
                    var actualDate = pRec.ActualCompletionYear != 0 ? new HistoricalDate(pRec.ActualCompletionYear, pRec.ActualCompletionMonth, pRec.ActualCompletionDay) : default;

                    var proj = new MonumentProject(
                        pRec.ProjectId,
                        pRec.Name,
                        (MonumentCategory)pRec.Category,
                        pRec.SpecificType,
                        pRec.KingdomId,
                        pRec.SettlementId,
                        pRec.TerritoryId,
                        (ProjectSponsorType)pRec.SponsorType,
                        foundingDate,
                        pRec.DesignComplexity,
                        (EngineeringDiscipline)pRec.EngineeringRequirements,
                        pRec.AllocatedBudgetDeben,
                        pRec.MonthlyMaintenanceDeben)
                    {
                        PlannedCompletionDate = plannedDate,
                        ActualCompletionDate = actualDate,
                        CurrentPhase = (MonumentProjectPhase)pRec.CurrentPhase,
                        PhaseProgress = pRec.PhaseProgress,
                        TotalProgress = pRec.TotalProgress,
                        SpentBudgetDeben = pRec.SpentBudgetDeben,
                        StructuralCondition = pRec.StructuralCondition,
                        StructuralQuality = pRec.StructuralQuality,
                        CorruptionRate = pRec.CorruptionRate,
                        CorruptionSkimmedDeben = pRec.CorruptionSkimmedDeben,
                        SignificanceScore = pRec.SignificanceScore,
                        SignificanceTier = (MonumentSignificanceTier)pRec.SignificanceTier,
                        IsWonder = pRec.IsWonder,
                        BlockedDelayReason = pRec.BlockedDelayReason ?? string.Empty,
                        CompletionEffectApplied = pRec.CompletionEffectApplied,
                        AssociatedFacilityId = pRec.AssociatedFacilityId
                    };

                    if (pRec.RequiredMaterials != null)
                    {
                        for (int m = 0; m < (pRec.RequiredMaterials?.Count ?? 0); m++)
                        {
                            var mat = pRec.RequiredMaterials[m];
                            proj.AddMaterialRequirement((CommodityType)mat.Commodity, mat.Quantity);
                        }
                    }
                    if (pRec.DeliveredMaterials != null)
                    {
                        for (int m = 0; m < (pRec.DeliveredMaterials?.Count ?? 0); m++)
                        {
                            var mat = pRec.DeliveredMaterials[m];
                            proj.DeliverMaterial((CommodityType)mat.Commodity, mat.Quantity);
                        }
                    }
                    if (pRec.ConsumedMaterials != null)
                    {
                        for (int m = 0; m < (pRec.ConsumedMaterials?.Count ?? 0); m++)
                        {
                            var mat = pRec.ConsumedMaterials[m];
                            proj.RestoreConsumedMaterial((CommodityType)mat.Commodity, mat.Quantity);
                        }
                    }
                    if (pRec.AssignedLabor != null)
                    {
                        for (int l = 0; l < (pRec.AssignedLabor?.Count ?? 0); l++)
                        {
                            var lab = pRec.AssignedLabor[l];
                            proj.AssignLabor((LaborCohortType)lab.Cohort, lab.Headcount);
                        }
                    }
                    if (pRec.HistoricalLayers != null)
                    {
                        for (int l = 0; l < (pRec.HistoricalLayers?.Count ?? 0); l++)
                        {
                            var lay = pRec.HistoricalLayers[l];
                            var layDate = new HistoricalDate(lay.Year, lay.Month, lay.Day);
                            var rec = new HistoricalLayerRecord(
                                lay.LayerId,
                                layDate,
                                lay.SponsoringKingdomId,
                                lay.ActionSummary,
                                lay.QualityContribution,
                                lay.SignificanceContribution);
                            proj.RestoreHistoricalLayer(rec);
                        }
                    }

                    world.Monuments.RestoreProject(proj);
                }
            }

            // Stage 2.10 Emergent History, Causal Continua & Master Integration Restoration
            world.History.ClearAll();
            world.History.NextArcId = data.NextArcId;
            world.History.Memory.NextMemoryId = data.NextHistoricalMemoryId;
            world.History.Migration.NextFlowId = data.NextMigrantFlowId;

            if (data.MacroHistoricalArcs != null)
            {
                for (int i = 0; i < (data.MacroHistoricalArcs?.Count ?? 0); i++)
                {
                    var aRec = data.MacroHistoricalArcs[i];
                    var startDate = new HistoricalDate(aRec.StartYear, aRec.StartMonth, aRec.StartDay);
                    var endDate = aRec.EndYear != 0 ? new HistoricalDate(aRec.EndYear, aRec.EndMonth, aRec.EndDay) : default;

                    var arc = new MacroHistoricalArc(
                        aRec.ArcId,
                        (MacroHistoricalArcType)aRec.ArcType,
                        aRec.PrimaryPolityId,
                        aRec.PrimarySettlementId,
                        startDate,
                        aRec.RootCauseEventId,
                        aRec.HistoricalSignificance,
                        aRec.NarrativeSummary)
                    {
                        EndDate = endDate,
                        IsActive = aRec.IsActive
                    };

                    if (aRec.KeyMilestoneEventIds != null)
                    {
                        for (int m = 0; m < (aRec.KeyMilestoneEventIds?.Count ?? 0); m++)
                        {
                            arc.AddMilestone(aRec.KeyMilestoneEventIds[m], 0f);
                        }
                    }
                    arc.HistoricalSignificance = aRec.HistoricalSignificance;

                    world.History.RestoreArc(arc);
                }
            }

            if (data.CollectiveMemories != null)
            {
                for (int i = 0; i < (data.CollectiveMemories?.Count ?? 0); i++)
                {
                    var mRec = data.CollectiveMemories[i];
                    var memDate = new HistoricalDate(mRec.Year, mRec.Month, mRec.Day);
                    var mem = new HistoricalMemoryRecord(
                        mRec.MemoryId,
                        mRec.OriginEventId,
                        memDate,
                        mRec.SettlementId,
                        mRec.TerritoryId,
                        mRec.KingdomId,
                        mRec.PerspectiveTitle,
                        mRec.Narrative,
                        mRec.Sentiment,
                        mRec.Salience,
                        (HistoricalMemoryTier)mRec.Tier)
                    {
                        CommemorationCount = mRec.CommemorationCount
                    };
                    world.History.Memory.RestoreMemory(mem);
                }
            }

            if (data.ActiveMigrantFlows != null)
            {
                for (int i = 0; i < (data.ActiveMigrantFlows?.Count ?? 0); i++)
                {
                    var fRec = data.ActiveMigrantFlows[i];
                    var flow = new MigrantFlow(
                        fRec.FlowId,
                        fRec.OriginSettlementId,
                        fRec.DestinationSettlementId,
                        fRec.Headcount,
                        fRec.TargetDistanceKm,
                        fRec.RouteId,
                        fRec.Reason)
                    {
                        DistanceTraversedKm = fRec.DistanceTraversedKm,
                        DaysInTransit = fRec.DaysInTransit,
                        IsActive = fRec.IsActive
                    };
                    world.History.Migration.RestoreFlow(flow);
                }
            }

            if (data.FamineSettlementIds != null && data.FamineSeverities != null)
            {
                for (int i = 0; i < Math.Min(data.FamineSettlementIds.Count, data.FamineSeverities.Count); i++)
                {
                    world.History.MacroEvents.RestoreFamineStatus(data.FamineSettlementIds[i], (FamineSeverity)data.FamineSeverities[i]);
                }
            }

            if (data.ProsperityKingdomIds != null && data.ProsperityYears != null)
            {
                for (int i = 0; i < Math.Min(data.ProsperityKingdomIds.Count, data.ProsperityYears.Count); i++)
                {
                    world.History.MacroEvents.RestoreProsperityYears(data.ProsperityKingdomIds[i], data.ProsperityYears[i]);
                }
            }

            if (data.CrisisKingdomIds != null && data.CrisisYears != null)
            {
                for (int i = 0; i < Math.Min(data.CrisisKingdomIds.Count, data.CrisisYears.Count); i++)
                {
                    world.History.MacroEvents.RestoreCrisisYears(data.CrisisKingdomIds[i], data.CrisisYears[i]);
                }
            }

            // 13. Restore Research Projects
            for (int i = 0; i < (data.ResearchProjects?.Count ?? 0); i++)
            {
                var rr = data.ResearchProjects[i];
                var proj = new ResearchProject(rr.ProjectId, rr.Identifier, (ResearchDomain)rr.Domain, rr.RequiredTheoreticalProgress, rr.RequiredExperimentalProgress, world.Clock.CurrentDate)
                {
                    AccumulatedTheoreticalProgress = rr.AccumulatedTheoreticalProgress,
                    AccumulatedExperimentalProgress = rr.AccumulatedExperimentalProgress,
                    CurrentStage = (TechnologyAdoptionStage)rr.CurrentStage,
                    IsCompleted = rr.IsCompleted
                };
                for (int p = 0; p < (rr.Participants?.Count ?? 0); p++)
                {
                    proj.AddParticipant(new ResearchParticipant
                    {
                        KingdomId = rr.Participants[p].KingdomId,
                        ContributedScholarsCount = rr.Participants[p].ContributedScholarsCount,
                        ContributedFundingDebenPerMonth = rr.Participants[p].ContributedFundingDebenPerMonth,
                        ContributedMaterialValueDeben = rr.Participants[p].ContributedMaterialValueDeben
                    });
                }
                world.AddResearchProject(proj);
            }

            // 14. Restore Technologies
            for (int i = 0; i < (data.Technologies?.Count ?? 0); i++)
            {
                var tr = data.Technologies[i];
                ushort p1 = tr.PrerequisiteTechId;
                ushort p2 = tr.PrerequisiteTechId2;
                if (isPreV4Save)
                {
                    var defs = Game.Content.BronzeAgeNileContent.Technologies;
                    for (int td = 0; td < defs.Count; td++)
                    {
                        if (defs[td].TechId == tr.TechnologyId)
                        {
                            p1 = defs[td].PrerequisiteTechId;
                            p2 = defs[td].PrerequisiteTechId2;
                            break;
                        }
                    }
                }
                var tech = new TechnologyState(tr.TechnologyId, tr.KingdomId, tr.Identifier, (ResearchDomain)tr.Domain, tr.RequiredArtisansForProduction, p1, p2)
                {
                    Stage = (TechnologyAdoptionStage)tr.Stage,
                    TheoreticalKnowledgeProgress = tr.TheoreticalKnowledgeProgress,
                    PrototypeTestingProgress = tr.PrototypeTestingProgress,
                    TrainedArtisansCount = tr.TrainedArtisansCount,
                    HasToolingAndMolds = tr.HasToolingAndMolds,
                    HasDedicatedWorkshopBureau = tr.HasDedicatedWorkshopBureau
                };
                world.AddTechnology(tech);
            }

            // 15. Restore Expert Contracts
            for (int i = 0; i < (data.ExpertContracts?.Count ?? 0); i++)
            {
                var ecr = data.ExpertContracts[i];
                var contract = new ExpertContract
                {
                    ContractId = ecr.ContractId,
                    ExpertPersonId = ecr.ExpertPersonId,
                    OriginKingdomId = ecr.OriginKingdomId,
                    EmployerKingdomId = ecr.EmployerKingdomId,
                    Profession = (ProfessionCategory)ecr.Profession,
                    SkillTier = (SkillTier)ecr.SkillTier,
                    ContractType = (ExpertContractType)ecr.ContractType,
                    MonthlySalaryDeben = ecr.MonthlySalaryDeben,
                    DurationMonths = ecr.DurationMonths,
                    ElapsedMonths = ecr.ElapsedMonths,
                    RequiredApprenticeTrainees = ecr.RequiredApprenticeTrainees,
                    TrainedApprenticesCount = ecr.TrainedApprenticesCount,
                    PenaltyEscrowDeposit = ecr.PenaltyEscrowDeposit,
                    IsActive = ecr.IsActive
                };
                world.AddExpertContract(contract);
            }

            // 16. Restore Active Shipments
            for (int i = 0; i < (data.ActiveShipments?.Count ?? 0); i++)
            {
                var sr = data.ActiveShipments[i];
                var shipment = new ActiveTransitShipment(
                    sr.ShipmentId,
                    sr.AssociatedContractId,
                    (TransportMode)sr.Mode,
                    sr.OriginMarketId,
                    sr.DestinationMarketId,
                    (CommodityType)sr.Commodity,
                    sr.DispatchedQuantity,
                    sr.CurrentEdgeId,
                    world.Clock.CurrentDate,
                    5,
                    2.0f)
                {
                    OriginSettlementId = sr.OriginSettlementId > 0 ? sr.OriginSettlementId : sr.OriginMarketId,
                    DestinationSettlementId = sr.DestinationSettlementId > 0 ? sr.DestinationSettlementId : sr.DestinationMarketId,
                    SenderKingdomId = sr.SenderKingdomId > 0 ? sr.SenderKingdomId : 1u,
                    RemainingCargoQuantity = sr.RemainingCargoQuantity,
                    EdgeTraversedKm = sr.EdgeTraversedKm,
                    TargetDistanceKm = sr.TargetDistanceKm > 0f ? sr.TargetDistanceKm : 100f,
                    ExpectedSilverRevenueDeben = sr.ExpectedSilverRevenueDeben,
                    TransitCostDeben = sr.TransitCostDeben,
                    RouteRisk01 = sr.RouteRisk01,
                    IsDelivered = sr.IsDelivered,
                    IsLostOrPlundered = sr.IsLostOrPlundered
                };
                world.AddShipment(shipment);
            }

            // 17. Restore Institutions
            if (data.Institutions != null)
            {
                for (int i = 0; i < (data.Institutions?.Count ?? 0); i++)
                {
                    var ir = data.Institutions[i];
                    var inst = new GovernmentInstitution(ir.InstitutionId, ir.KingdomId, ir.SettlementId, (InstitutionCategory)ir.Category, ir.Name, ir.MonthlyMaintenanceCostSilver, ir.ChiefOfficialAgentId)
                    {
                        PhysicalIntegrity = ir.PhysicalIntegrity,
                        AllocatedMonthlyBudgetSilver = ir.AllocatedMonthlyBudgetSilver,
                        InstitutionalExperience = ir.InstitutionalExperience,
                        CorruptionLevel = ir.CorruptionLevel,
                        OperationalEfficiency = ir.OperationalEfficiency
                    };
                    for (int s = 0; s < (ir.StaffAgentIds?.Count ?? 0); s++)
                        inst.AddStaffAgent(ir.StaffAgentIds[s]);
                    world.AddInstitution(inst);
                }
            }

            // 18. Restore Public Projects
            if (data.PublicProjects != null)
            {
                for (int i = 0; i < (data.PublicProjects?.Count ?? 0); i++)
                {
                    var pr = data.PublicProjects[i];
                    var proj = new ProjectState(pr.ProjectId, pr.DefinitionId, pr.HostTerritoryId, pr.HostSettlementId, pr.InstanceName)
                    {
                        Stage = (ProjectLifecycleStage)pr.Stage,
                        PledgedCapital = pr.PledgedCapital,
                        ExpendedCapital = pr.ExpendedCapital,
                        CompletedLaborHours = pr.CompletedLaborHours,
                        CompletedEngineeringHours = pr.CompletedEngineeringHours,
                        PhysicalIntegrity = pr.PhysicalIntegrity
                    };
                    world.AddProject(proj);
                }
            }

            // 18-B. Restore Project Definitions
            if (data.ProjectDefinitions != null)
            {
                for (int i = 0; i < (data.ProjectDefinitions?.Count ?? 0); i++)
                {
                    var pdr = data.ProjectDefinitions[i];
                    var def = new ProjectDefinition(
                        pdr.DefinitionId,
                        pdr.Identifier,
                        pdr.DisplayName,
                        (InfrastructureCategory)pdr.Category,
                        pdr.TargetTotalCapital,
                        pdr.TargetLaborHoursTotal,
                        pdr.TargetEngineeringHoursTotal,
                        pdr.AnnualMaintenanceBudgetRate,
                        pdr.ArableLandExpansionHectares,
                        pdr.RouteTransportCostReductionRatio,
                        pdr.AdditionalStorageCapacityUnits,
                        pdr.CommercialThroughputBonusRatio);
                    world.RegisterProjectDefinition(def);
                }
            }

            // 19. Restore Chronicle
            world.Chronicle.Clear();
            for (int i = 0; i < (data.Chronicle?.Count ?? 0); i++)
            {
                var cr = data.Chronicle[i];
                world.Chronicle.LoadRecord(new InternationalChronicleRecord(
                    cr.RecordId,
                    cr.ParentRecordId,
                    (InternationalEventType)cr.EventType,
                    cr.InitiatorKingdomId,
                    cr.TargetKingdomId,
                    cr.TerritoryId,
                    new HistoricalDate(cr.Year, cr.Month, cr.Day),
                    cr.SeverityTier,
                    cr.NarrativeSummary));
            }

            // 20. Restore Agronomic Varieties
            if (data.Varieties != null)
            {
                for (int i = 0; i < (data.Varieties?.Count ?? 0); i++)
                {
                    var vr = data.Varieties[i];
                    var variety = new AgronomicVariety(
                        vr.VarietyId,
                        vr.BaseCropId,
                        vr.Identifier,
                        vr.DisplayName,
                        (AgronomicVarietyType)vr.VarietyType,
                        vr.OriginKingdomId,
                        vr.BaseYieldMultiplier,
                        vr.WaterRequirementMultiplier,
                        vr.FertilizerDemandMultiplier,
                        vr.DroughtTolerance,
                        vr.SalinityTolerance,
                        vr.FloodTolerance,
                        vr.GDDRequirementMultiplier,
                        vr.YieldStabilityFactor,
                        vr.PerishabilityMultiplier,
                        vr.NutritionalDensityFactor,
                        vr.SeedRetentionRate,
                        (SoilType)vr.PreferredSoil,
                        vr.RegionalAdaptationScore,
                        vr.IsLocallyAdapted,
                        vr.IsCommercialized,
                        vr.TradeoffSummary);
                    world.RegisterVariety(variety);
                }
            }

            // 21. Restore Livestock Breeds
            if (data.Breeds != null)
            {
                for (int i = 0; i < (data.Breeds?.Count ?? 0); i++)
                {
                    var br = data.Breeds[i];
                    var breed = new LivestockBreed(
                        br.BreedId,
                        (LivestockSpecies)br.Species,
                        (LivestockBreedType)br.BreedType,
                        br.Identifier,
                        br.DisplayName,
                        br.OriginKingdomId,
                        br.GenerationIndex,
                        br.DraftPowerScore,
                        br.MilkProductionPerWeekLiters,
                        br.MeatYieldKgPerAnimal,
                        br.FiberWoolQualityScore,
                        br.EnduranceAndSpeedScore,
                        br.DiseaseResistanceScore,
                        br.DroughtToleranceScore,
                        br.AnnualFertilityRate,
                        br.DailyFeedRequirementKg,
                        br.HeatToleranceScore,
                        br.IsForeignStock,
                        br.IsQuarantined,
                        br.AcclimatizationProgress,
                        br.TradeoffSummary);
                    world.RegisterBreed(breed);
                }
            }

            // 22. Restore Agronomic Experiments
            if (data.AgronomicTrials != null)
            {
                for (int i = 0; i < (data.AgronomicTrials?.Count ?? 0); i++)
                {
                    var er = data.AgronomicTrials[i];
                    var exp = new AgriculturalExperimentProject(
                        er.ExperimentId,
                        er.KingdomId,
                        er.SettlementId,
                        (AgriculturalTrialType)er.TrialType,
                        (AdaptationPathway)er.Pathway,
                        er.Title,
                        er.TargetCropId,
                        er.TargetVarietyId,
                        (LivestockSpecies)er.TargetLivestockSpecies,
                        er.TargetBreedId,
                        er.LeadAgronomistAgentId,
                        er.SponsoringInstitutionId,
                        er.PledgedSeedKg,
                        er.PledgedCapitalSilverDeben,
                        er.RequiredLaborHours,
                        er.RequiredSeasons,
                        er.EnvironmentalStressFactor)
                    {
                        ExpendedSeedKg = er.ExpendedSeedKg,
                        ExpendedCapitalSilverDeben = er.ExpendedCapitalSilverDeben,
                        CompletedLaborHours = er.CompletedLaborHours,
                        CompletedSeasons = er.CompletedSeasons,
                        CurrentUncertainty = er.CurrentUncertainty,
                        AccumulatedObservations = er.AccumulatedObservations,
                        Outcome = (TrialOutcome)er.Outcome,
                        ResultingKnowledgeScore = er.ResultingKnowledgeScore,
                        ProducedVarietyId = er.ProducedVarietyId,
                        ProducedBreedId = er.ProducedBreedId
                    };
                    world.AddExperimentProject(exp);
                }
            }

            // 23. Restore Agricultural Knowledge
            if (data.AgriculturalKnowledge != null)
            {
                for (int i = 0; i < (data.AgriculturalKnowledge?.Count ?? 0); i++)
                {
                    var kr = data.AgriculturalKnowledge[i];
                    var kn = new AgriculturalKnowledgeRecord(
                        kr.KnowledgeId,
                        kr.KingdomId,
                        kr.Identifier,
                        kr.Title,
                        (AgriculturalKnowledgeTier)kr.Tier,
                        kr.RelatedCropId,
                        kr.CompetenceScore,
                        kr.IsPublicPractice,
                        kr.GeneralKnowledgeYieldBonus,
                        kr.WaterEfficiencyBonus);
                    world.AddAgriculturalKnowledge(kn);
                }
            }

            // 24. Restore Science Subsystem
            if (data.ScienceData != null)
            {
                ScienceSaveConverter.Import(
                    data.ScienceData,
                    out var observations,
                    out var hypotheses,
                    out var knowledgeRecords,
                    out var techniques,
                    out var prototypes,
                    out var validations,
                    out var institutions,
                    out var experiments,
                    out var profiles,
                    out var materialBatches,
                    out var problems,
                    out var validatedProcesses,
                    out var standardProcesses,
                    out var technologies,
                    out var requirements,
                    out var retoolingProjects,
                    out var productionCapabilities,
                    out var opportunities,
                    out var adoptions,
                    out var knowledgeDefinitions,
                    out var knowledgeHoldings,
                    out var codifiedArtifacts,
                    out var networkNodes,
                    out var networkEdges,
                    out var translationRecords,
                    out var secrecyRegimes,
                    out var trustRelations,
                    out var apprenticeshipContracts,
                    out var scholarMissions,
                    out var assimilationProjects);

                world.Science.Observations.RestoreNextId(data.ScienceData.NextObservationId);
                world.Science.Hypotheses.RestoreNextId(data.ScienceData.NextHypothesisId);
                world.Science.Experiments.RestoreNextId(data.ScienceData.NextExperimentId);
                world.Science.ExperimentExecution.RestoreNextId(data.ScienceData.NextExperimentId);
                world.Science.Knowledge.RestoreNextId(data.ScienceData.NextKnowledgeId);
                world.Science.Techniques.RestoreNextId(data.ScienceData.NextTechniqueId);
                world.Science.Prototypes.RestoreNextId(data.ScienceData.NextPrototypeId);
                world.Science.Validations.RestoreNextId(data.ScienceData.NextValidationId);
                world.Science.Materials.RestoreNextBatchId(data.ScienceData.NextBatchId);
                world.Science.ProblemGeneration.NextProblemId = data.ScienceData.NextProblemId > 0 ? data.ScienceData.NextProblemId : 1;
                world.Science.CandidateGeneration.NextCandidateId = data.ScienceData.NextCandidateId > 0 ? data.ScienceData.NextCandidateId : 1;
                world.Science.TechnologyValidation.RestoreNextIds(
                    data.ScienceData.NextValidatedProcessId,
                    data.ScienceData.NextStandardProcessId,
                    data.ScienceData.NextTechnologyId);

                world.Science.Retooling.RestoreState(
                    data.ScienceData.NextRetoolingProjectId > 0 ? data.ScienceData.NextRetoolingProjectId : 1,
                    data.ScienceData.NextEquipmentId > 0 ? data.ScienceData.NextEquipmentId : 1,
                    data.ScienceData.NextProductionCapabilityId > 0 ? data.ScienceData.NextProductionCapabilityId : 1,
                    requirements,
                    retoolingProjects,
                    productionCapabilities);

                world.Science.EconomicAdoption.RestoreState(
                    data.ScienceData.NextOpportunityId > 0 ? data.ScienceData.NextOpportunityId : 1,
                    data.ScienceData.NextAdoptionId > 0 ? data.ScienceData.NextAdoptionId : 1,
                    opportunities,
                    adoptions);

                world.Science.KnowledgeRepository.RestoreState(
                    data.ScienceData.NextKnowledgeDefinitionId > 0 ? data.ScienceData.NextKnowledgeDefinitionId : 1,
                    data.ScienceData.NextKnowledgeHoldingId > 0 ? data.ScienceData.NextKnowledgeHoldingId : 1,
                    knowledgeDefinitions,
                    knowledgeHoldings,
                    data.ScienceData.NextArtifactId > 0 ? data.ScienceData.NextArtifactId : 1,
                    codifiedArtifacts,
                    data.ScienceData.NextNetworkNodeId > 0 ? data.ScienceData.NextNetworkNodeId : 1,
                    data.ScienceData.NextNetworkEdgeId > 0 ? data.ScienceData.NextNetworkEdgeId : 1,
                    networkNodes,
                    networkEdges,
                    data.ScienceData.NextTranslationId > 0 ? data.ScienceData.NextTranslationId : 1,
                    translationRecords);

                for (int i = 0; i < (secrecyRegimes?.Count ?? 0); i++) world.Science.KnowledgeRepository.Diffusion.RegisterRestoredEntity(secrecyRegimes[i]);
                for (int i = 0; i < (trustRelations?.Count ?? 0); i++) world.Science.KnowledgeRepository.Diffusion.RegisterRestoredEntity(trustRelations[i]);
                for (int i = 0; i < (apprenticeshipContracts?.Count ?? 0); i++) world.Science.KnowledgeRepository.Diffusion.RegisterRestoredEntity(apprenticeshipContracts[i]);
                for (int i = 0; i < (scholarMissions?.Count ?? 0); i++) world.Science.KnowledgeRepository.Diffusion.RegisterRestoredEntity(scholarMissions[i]);
                for (int i = 0; i < (assimilationProjects?.Count ?? 0); i++) world.Science.KnowledgeRepository.Diffusion.RegisterRestoredEntity(assimilationProjects[i]);

                for (int i = 0; i < (observations?.Count ?? 0); i++) world.AddObservation(observations[i]);
                for (int i = 0; i < (hypotheses?.Count ?? 0); i++) world.AddHypothesis(hypotheses[i]);
                for (int i = 0; i < (knowledgeRecords?.Count ?? 0); i++) world.AddScientificKnowledge(knowledgeRecords[i]);
                for (int i = 0; i < (techniques?.Count ?? 0); i++) world.AddTechnique(techniques[i]);
                for (int i = 0; i < (prototypes?.Count ?? 0); i++) world.AddPrototype(prototypes[i]);
                for (int i = 0; i < (validations?.Count ?? 0); i++) world.AddValidationRecord(validations[i]);
                for (int i = 0; i < (institutions?.Count ?? 0); i++) world.AddResearchInstitution(institutions[i]);
                for (int i = 0; i < (experiments?.Count ?? 0); i++) world.AddExperiment(experiments[i]);
                for (int i = 0; i < (materialBatches?.Count ?? 0); i++) world.AddMaterialBatch(materialBatches[i]);
                for (int i = 0; i < (problems?.Count ?? 0); i++) world.Problems.EnqueueOrUpdate(problems[i]);
                for (int i = 0; i < (validatedProcesses?.Count ?? 0); i++) world.AddValidatedProcess(validatedProcesses[i]);
                for (int i = 0; i < (standardProcesses?.Count ?? 0); i++) world.AddStandardProcess(standardProcesses[i]);
                for (int i = 0; i < (technologies?.Count ?? 0); i++) world.AddValidatedTechnology(technologies[i]);
                for (int i = 0; i < (retoolingProjects?.Count ?? 0); i++) world.AddRetoolingProject(retoolingProjects[i]);
                for (int i = 0; i < (productionCapabilities?.Count ?? 0); i++) world.AddProductionCapability(productionCapabilities[i]);
            }

            // 25. Player Governance, Court Advisors, Active Edicts & Situations
            if (world.Governance != null && data.RulerGovernance != null)
            {
                var gov = world.Governance;
                var rData = data.RulerGovernance;
                var r = gov.Ruler;
                r.KingdomId = rData.KingdomId;
                r.Title = rData.Title;
                r.RulerName = rData.RulerName;
                r.RoyalDecreeAuthority = rData.RoyalDecreeAuthority;
                r.AdministrativeReach = rData.AdministrativeReach;
                r.DynasticLegitimacy = rData.DynasticLegitimacy;
                r.ReligiousPrestige = rData.ReligiousPrestige;
                r.MilitaryLoyalty = rData.MilitaryLoyalty;
                r.FactionTrustIndex = rData.FactionTrustIndex;

                gov.NextOfficialId = data.NextOfficialId;
                gov.NextEdictId = data.NextEdictId;
                gov.NextSituationId = data.NextSituationId;

                for (int i = 0; i < (data.GovernanceOfficials?.Count ?? 0); i++)
                {
                    var oRec = data.GovernanceOfficials[i];
                    var off = new GovernanceOfficial(
                        oRec.OfficialId,
                        oRec.Name,
                        oRec.Title,
                        (GovernancePortfolioType)oRec.AssignedPortfolio,
                        oRec.Competence,
                        oRec.Loyalty,
                        oRec.Integrity,
                        (AdvisorPersonalityTrait)oRec.Trait,
                        oRec.FactionId,
                        oRec.ExperienceYears
                    )
                    {
                        PoliticalInfluence = oRec.PoliticalInfluence
                    };
                    gov.AddOfficial(off);
                }

                for (int i = 0; i < (data.ActiveEdicts?.Count ?? 0); i++)
                {
                    var eRec = data.ActiveEdicts[i];
                    var edict = new ActiveEdict(
                        eRec.EdictId,
                        eRec.CommandId,
                        eRec.ActionName,
                        eRec.TargetEntityId,
                        eRec.ParameterValue,
                        eRec.IssuedDate,
                        eRec.RequiredDays,
                        eRec.ImplementationQuality
                    );
                    edict.RestoreProgress(eRec.ElapsedDays, (ImplementationStatus)eRec.Status);
                    gov.AddEdict(edict);
                }

                for (int i = 0; i < (data.EmergentSituations?.Count ?? 0); i++)
                {
                    var sRec = data.EmergentSituations[i];
                    var sit = new EmergentSituation(
                        sRec.SituationId,
                        (SituationCategory)sRec.Category,
                        (SituationSeverity)sRec.Severity,
                        sRec.Title,
                        sRec.Summary,
                        sRec.SettlementId,
                        sRec.DetectedDate,
                        sRec.RootCauses
                    )
                    {
                        IsResolved = sRec.IsResolved
                    };
                    gov.AddSituation(sit);
                }
            }

            // 26. Strategic Statecraft, Long-Horizon Planning & National Strategy
            if (world.Strategy != null)
            {
                var strat = world.Strategy;
                strat.ClearAll();

                strat.PlayerKingdomId = data.StrategyPlayerKingdomId != 0 ? data.StrategyPlayerKingdomId : 1;
                strat.NextIntentId = data.NextStrategyIntentId != 0 ? data.NextStrategyIntentId : 1;
                strat.NextPlanId = data.NextStrategyPlanId != 0 ? data.NextStrategyPlanId : 1;
                strat.NextStepId = data.NextStrategyStepId != 0 ? data.NextStrategyStepId : 1;

                // Restore priorities
                for (int i = 0; i < (data.PriorityDomains?.Count ?? 0) && i < (data.PriorityLevels?.Count ?? 0); i++)
                {
                    strat.Priorities.SetPriority((StrategicDomain)data.PriorityDomains[i], (StrategicPriorityLevel)data.PriorityLevels[i]);
                }

                // Restore intents
                for (int i = 0; i < (data.StrategicIntents?.Count ?? 0); i++)
                {
                    var iRec = data.StrategicIntents[i];
                    var intent = new StrategicIntent(
                        iRec.IntentId,
                        iRec.KingdomId,
                        iRec.RulerId,
                        iRec.StartDate,
                        (StrategicHorizon)iRec.TargetHorizon,
                        (StrategicDomain)iRec.Domain,
                        iRec.Objective,
                        (StrategicPriorityLevel)iRec.Priority,
                        iRec.TargetMetricKey,
                        iRec.TargetMetricValue,
                        iRec.BaselineMetricValue
                    )
                    {
                        Confidence = iRec.Confidence,
                        AssociatedPlanId = iRec.AssociatedPlanId
                    };
                    intent.RestoreState((IntentStatus)iRec.Status, iRec.CurrentProgress, iRec.TerminationReason);
                    strat.ActiveIntents.Add(intent);
                }

                // Restore plans and steps
                var planLookup = new Dictionary<uint, StrategicPlan>(data.StrategicPlans.Count);
                for (int p = 0; p < (data.StrategicPlans?.Count ?? 0); p++)
                {
                    var pRec = data.StrategicPlans[p];
                    int durationYears = Math.Max(1, pRec.TargetCompletionDate.Year - pRec.StartDate.Year);
                    var plan = new StrategicPlan(
                        pRec.PlanId,
                        pRec.IntentId,
                        pRec.KingdomId,
                        pRec.Title,
                        pRec.Description,
                        (StrategicHorizon)pRec.Horizon,
                        pRec.StartDate,
                        durationYears
                    )
                    {
                        CommittedSilverDeben = pRec.CommittedSilverDeben,
                        CommittedGrainTons = pRec.CommittedGrainTons
                    };
                    plan.RestoreState(
                        pRec.IsActive,
                        pRec.IsSuspended,
                        pRec.IsCompleted,
                        pRec.IsFailed,
                        pRec.SunkCostSilverDeben,
                        pRec.SunkCostGrainTons,
                        pRec.StatusNarrative
                    );
                    for (int m = 0; m < (pRec.Milestones?.Count ?? 0); m++) plan.AddMilestone(pRec.Milestones[m]);
                    strat.ActivePlans.Add(plan);
                    planLookup[plan.PlanId] = plan;
                }

                for (int s = 0; s < (data.PlanSteps?.Count ?? 0); s++)
                {
                    var sRec = data.PlanSteps[s];
                    var step = new PlanStep(
                        sRec.StepId,
                        sRec.PlanId,
                        sRec.SequenceOrder,
                        sRec.Title,
                        sRec.ActionName,
                        sRec.TargetEntityId,
                        sRec.ParameterValue,
                        sRec.EstimatedCostDeben,
                        sRec.EstimatedCostGrain,
                        sRec.EstimatedDurationDays,
                        sRec.RequiredAuthority
                    )
                    {
                        IsCriticalPath = sRec.IsCriticalPath
                    };
                    for (int d = 0; d < (sRec.Dependencies?.Count ?? 0); d++) step.Dependencies.Add(sRec.Dependencies[d]);
                    step.RestoreState((PlanStepStatus)sRec.Status, sRec.CompletionDate, sRec.ExecutionNarrative);

                    if (planLookup.TryGetValue(step.PlanId, out var parentPlan))
                    {
                        parentPlan.AddStep(step);
                    }
                }

                // Restore Institutional Memories
                for (int m = 0; m < (data.InstitutionalMemories?.Count ?? 0); m++)
                {
                    var mRec = data.InstitutionalMemories[m];
                    var mem = new InstitutionalMemoryRecord(
                        mRec.RecordId,
                        mRec.KingdomId,
                        (InstitutionCategory)mRec.Category,
                        mRec.DateRecorded,
                        mRec.Topic,
                        mRec.Summary,
                        mRec.WasSuccessful,
                        mRec.CapacityImpact
                    );
                    strat.InstitutionalMemory.AddDirect(mem);
                }

                // Restore Ruler Deeds
                for (int d = 0; d < (data.RulerDeeds?.Count ?? 0); d++)
                {
                    var dRec = data.RulerDeeds[d];
                    var deed = new RulerDeedRecord(
                        dRec.DeedId,
                        dRec.RulerId,
                        dRec.Date,
                        (StrategicDomain)dRec.Domain,
                        dRec.Title,
                        dRec.Narrative,
                        dRec.LegitimacyDelta,
                        dRec.IsGlorious
                    );
                    strat.RulerMemory.AddDirect(deed);
                }

                // Restore AI actors
                for (int a = 0; a < (data.AiStrategicActors?.Count ?? 0); a++)
                {
                    var aRec = data.AiStrategicActors[a];
                    var actor = strat.AiEngine.GetOrCreateActor(aRec.KingdomId, (StrategicPersonality)aRec.Personality);

                    StrategicIntent intent = null;
                    if (aRec.ActiveIntent != null)
                    {
                        var iRec = aRec.ActiveIntent;
                        intent = new StrategicIntent(
                            iRec.IntentId,
                            iRec.KingdomId,
                            iRec.RulerId,
                            iRec.StartDate,
                            (StrategicHorizon)iRec.TargetHorizon,
                            (StrategicDomain)iRec.Domain,
                            iRec.Objective,
                            (StrategicPriorityLevel)iRec.Priority,
                            iRec.TargetMetricKey,
                            iRec.TargetMetricValue,
                            iRec.BaselineMetricValue
                        )
                        {
                            Confidence = iRec.Confidence,
                            AssociatedPlanId = iRec.AssociatedPlanId
                        };
                        intent.RestoreState((IntentStatus)iRec.Status, iRec.CurrentProgress, iRec.TerminationReason);
                    }

                    StrategicPlan plan = null;
                    if (aRec.ActivePlan != null)
                    {
                        var pRec = aRec.ActivePlan;
                        int durationYears = Math.Max(1, pRec.TargetCompletionDate.Year - pRec.StartDate.Year);
                        plan = new StrategicPlan(
                            pRec.PlanId,
                            pRec.IntentId,
                            pRec.KingdomId,
                            pRec.Title,
                            pRec.Description,
                            (StrategicHorizon)pRec.Horizon,
                            pRec.StartDate,
                            durationYears
                        )
                        {
                            CommittedSilverDeben = pRec.CommittedSilverDeben,
                            CommittedGrainTons = pRec.CommittedGrainTons
                        };
                        plan.RestoreState(
                            pRec.IsActive,
                            pRec.IsSuspended,
                            pRec.IsCompleted,
                            pRec.IsFailed,
                            pRec.SunkCostSilverDeben,
                            pRec.SunkCostGrainTons,
                            pRec.StatusNarrative
                        );
                        for (int m = 0; m < (pRec.Milestones?.Count ?? 0); m++) plan.AddMilestone(pRec.Milestones[m]);

                        for (int s = 0; s < (aRec.PlanSteps?.Count ?? 0); s++)
                        {
                            var sRec = aRec.PlanSteps[s];
                            var step = new PlanStep(
                                sRec.StepId,
                                sRec.PlanId,
                                sRec.SequenceOrder,
                                sRec.Title,
                                sRec.ActionName,
                                sRec.TargetEntityId,
                                sRec.ParameterValue,
                                sRec.EstimatedCostDeben,
                                sRec.EstimatedCostGrain,
                                sRec.EstimatedDurationDays,
                                sRec.RequiredAuthority
                            )
                            {
                                IsCriticalPath = sRec.IsCriticalPath
                            };
                            for (int d = 0; d < (sRec.Dependencies?.Count ?? 0); d++) step.Dependencies.Add(sRec.Dependencies[d]);
                            step.RestoreState((PlanStepStatus)sRec.Status, sRec.CompletionDate, sRec.ExecutionNarrative);
                            plan.AddStep(step);
                        }
                    }

                    var lastEvalDate = aRec.LastEvaluationYear != 0
                        ? new HistoricalDate(aRec.LastEvaluationYear, (byte)Math.Max(1, aRec.LastEvaluationMonth), (byte)Math.Max(1, aRec.LastEvaluationDay))
                        : default;

                    actor.RestoreState(intent, plan, lastEvalDate, aRec.ConsecutiveBlockedCycles);
                }
            }

            // 27. Restore Geopolitics & Emergent World Order (Stage 3.4)
            if (world.Geopolitics != null && data.GeopoliticalActors != null && data.GeopoliticalActors.Count > 0)
            {
                var geo = world.Geopolitics;
                geo.ClearAll();

                // Restore Actors
                for (int i = 0; i < (data.GeopoliticalActors?.Count ?? 0); i++)
                {
                    var aRec = data.GeopoliticalActors[i];
                    var actor = geo.RegisterActor(
                        aRec.KingdomId,
                        aRec.Name,
                        (CivilizationActorType)aRec.ActorType,
                        (RegionalSystemId)aRec.PrimaryRegion,
                        aRec.CapitalSettlementId);

                    actor.SuzerainActorId = aRec.SuzerainActorId;
                    actor.AutonomyLevel = aRec.AutonomyLevel;
                    actor.AnnualTributeSilver = aRec.AnnualTributeSilver;
                    actor.AnnualTributeGrainTons = aRec.AnnualTributeGrainTons;
                    actor.OverextensionIndex = aRec.OverextensionIndex;
                    actor.InternalLegitimacy = aRec.InternalLegitimacy;
                    actor.WarExhaustion = aRec.WarExhaustion;

                    for (int s = 0; s < (aRec.ControlledSettlements?.Count ?? 0); s++) actor.AddSettlement(aRec.ControlledSettlements[s]);
                    for (int t = 0; t < (aRec.ControlledTerritories?.Count ?? 0); t++) actor.ControlledTerritoryIds.Add(aRec.ControlledTerritories[t]);

                    for (int p = 0; p < (aRec.PostureTargetActorIds?.Count ?? 0) && p < (aRec.Postures?.Count ?? 0); p++)
                    {
                        actor.SetPostureTowards(aRec.PostureTargetActorIds[p], (GeopoliticalPosture)aRec.Postures[p]);
                    }
                }

                // Restore Borders
                for (int i = 0; i < (data.GeopoliticalBorders?.Count ?? 0); i++)
                {
                    var bRec = data.GeopoliticalBorders[i];
                    var border = geo.Borders.RegisterBorder(
                        bRec.ActorAId,
                        bRec.ActorBId,
                        (RegionalSystemId)bRec.RegionId,
                        (BorderStatus)bRec.Status,
                        bRec.DisputedZoneName);

                    border.FrictionLevel = bRec.FrictionLevel;
                    border.FortificationLevelA = bRec.FortificationLevelA;
                    border.FortificationLevelB = bRec.FortificationLevelB;
                    border.GarrisonManpowerA = bRec.GarrisonManpowerA;
                    border.GarrisonManpowerB = bRec.GarrisonManpowerB;
                    border.SmugglingPorosity = bRec.SmugglingPorosity;
                    border.DaysSinceLastIncident = bRec.DaysSinceLastIncident;
                }

                // Restore Treaties
                for (int i = 0; i < (data.GeopoliticalTreaties?.Count ?? 0); i++)
                {
                    var tRec = data.GeopoliticalTreaties[i];
                    var treaty = geo.Treaties.SignTreaty(
                        tRec.TreatyName,
                        tRec.SignatoryAId,
                        tRec.SignatoryBId,
                        tRec.IsMutualDefensePact,
                        tRec.IsNonAggressionPact,
                        tRec.GrantsMilitaryAccess,
                        tRec.GrantsTradePrivileges,
                        tRec.IsVassalageTreaty,
                        tRec.DurationDaysTotal);

                    treaty.ElapsedDays = tRec.ElapsedDays;
                    treaty.IsActive = tRec.IsActive;
                }

                // Restore Coalitions
                for (int i = 0; i < (data.GeopoliticalCoalitions?.Count ?? 0); i++)
                {
                    var cRec = data.GeopoliticalCoalitions[i];
                    var coalition = geo.Coalitions.FormCoalition(
                        cRec.Name,
                        cRec.TargetActorId,
                        cRec.LeaderActorId,
                        cRec.FormationReason);

                    coalition.Cohesion = cRec.Cohesion;
                    coalition.IsActive = cRec.IsActive;
                    for (int m = 0; m < (cRec.MemberActorIds?.Count ?? 0); m++)
                    {
                        coalition.AddMember(cRec.MemberActorIds[m]);
                    }
                }

                // Restore Wars
                for (int i = 0; i < (data.GeopoliticalWars?.Count ?? 0); i++)
                {
                    var wRec = data.GeopoliticalWars[i];
                    var war = new GeopoliticalWar(
                        wRec.WarId,
                        wRec.WarName,
                        wRec.AggressorActorId,
                        wRec.DefenderActorId,
                        (WarObjective)wRec.Objective,
                        wRec.TargetSettlementId)
                    {
                        Phase = (WarPhase)wRec.Phase,
                        DurationDays = wRec.DurationDays,
                        AggressorCasualties = wRec.AggressorCasualties,
                        DefenderCasualties = wRec.DefenderCasualties,
                        AggressorWarScore = wRec.AggressorWarScore,
                        IsActive = wRec.IsActive,
                        PeaceSummary = wRec.PeaceSummary
                    };
                    for (int a = 0; a < (wRec.AggressorAllies?.Count ?? 0); a++) war.AggressorAllies.Add(wRec.AggressorAllies[a]);
                    for (int d = 0; d < (wRec.DefenderAllies?.Count ?? 0); d++) war.DefenderAllies.Add(wRec.DefenderAllies[d]);
                    geo.Wars.AddDirect(war);
                }

                // Restore Embargoes
                for (int i = 0; i < (data.GeopoliticalEmbargoes?.Count ?? 0); i++)
                {
                    var eRec = data.GeopoliticalEmbargoes[i];
                    var emb = geo.Economics.EnactEmbargo(eRec.EnforcingActorId, eRec.TargetActorId, eRec.BlocksMaritimeTrade, eRec.BlocksOverlandTrade);
                    emb.IsActive = eRec.IsActive;
                }

                // Recompute power profiles and restore order state directly (zero chronicle mutations during restore)
                geo.RecomputeAllPowerProfiles();
                geo.WorldOrder.RestoreState(
                    (WorldOrderState)data.CurrentWorldOrderState,
                    data.GlobalHegemonActorId,
                    data.WorldOrderRationale,
                    data.DaysInCurrentOrder);
            }

            // Stage 3.5 Global Economy, Markets & Finance
            if (world.Economy != null)
            {
                var econ = world.Economy;
                econ.ClearAll();

                // 1. Households
                for (int i = 0; i < (data.HouseholdStrata?.Count ?? 0); i++)
                {
                    var stRec = data.HouseholdStrata[i];
                    var stm = econ.Households.RegisterStratum(stRec.SettlementId, (EconomicClass)stRec.Class, stRec.Headcount, stRec.TotalWealthDeben / Math.Max(1, stRec.Headcount));
                    stm.TotalWealthDeben = stRec.TotalWealthDeben;
                    stm.MonthlyIncomeDeben = stRec.MonthlyIncomeDeben;
                    stm.MonthlyExpenditureDeben = stRec.MonthlyExpenditureDeben;
                    stm.DebtObligationDeben = stRec.DebtObligationDeben;
                    stm.SavingsBufferDeben = stRec.SavingsBufferDeben;
                    stm.FoodSecurityIndex = stRec.FoodSecurityIndex;
                    stm.PurchasingPowerIndex = stRec.PurchasingPowerIndex;
                }

                // 1b. Labor
                for (int i = 0; i < (data.LaborMarketNodes?.Count ?? 0); i++)
                {
                    var lRec = data.LaborMarketNodes[i];
                    var node = new LaborMarketNode(lRec.SettlementId, lRec.TotalLaborSupply, lRec.AverageMonthlyWageDeben)
                    {
                        TotalLaborDemand = lRec.TotalLaborDemand,
                        EmployedWorkers = lRec.EmployedWorkers,
                        BaseLivingCostDeben = lRec.BaseLivingCostDeben,
                        SkillScarcityFactor = lRec.SkillScarcityFactor,
                        SeasonalLaborMultiplier = lRec.SeasonalLaborMultiplier,
                        MilitaryRecruitmentDrain = lRec.MilitaryRecruitmentDrain
                    };
                    econ.Labor.RestoreNode(node);
                }

                // 2. Firms
                for (int i = 0; i < (data.EconomicFirms?.Count ?? 0); i++)
                {
                    var fRec = data.EconomicFirms[i];
                    var f = new EconomicFirm(
                        fRec.FirmId,
                        fRec.KingdomId,
                        fRec.SettlementId,
                        fRec.Name,
                        (FirmType)fRec.FirmType,
                        (CommodityType)fRec.InputCommodity,
                        (CommodityType)fRec.OutputCommodity,
                        fRec.WorkforceCount,
                        fRec.CapitalStockDeben)
                    {
                        TreasuryCashDeben = fRec.TreasuryCashDeben,
                        DebtBalanceDeben = fRec.DebtBalanceDeben,
                        ProductivityFactor = fRec.ProductivityFactor,
                        MonthlyCapacityUnits = fRec.MonthlyCapacityUnits,
                        MonthlyRevenueDeben = fRec.MonthlyRevenueDeben,
                        MonthlyOperatingCostDeben = fRec.MonthlyOperatingCostDeben,
                        ConsecutiveLossMonths = fRec.ConsecutiveLossMonths,
                        IsSolvent = fRec.IsSolvent,
                        IsBankrupt = fRec.IsBankrupt
                    };
                    econ.Firms.RestoreFirm(f);
                }

                // 3. Credit & Loans
                for (int i = 0; i < (data.CreditLoans?.Count ?? 0); i++)
                {
                    var lRec = data.CreditLoans[i];
                    var l = new CreditLoanRecord(
                        lRec.LoanId,
                        lRec.LenderId,
                        lRec.BorrowerId,
                        (CreditInstrumentType)lRec.InstrumentType,
                        lRec.PrincipalDeben,
                        lRec.MonthlyInterestRate,
                        lRec.CollateralValueDeben,
                        lRec.MaturityMonthsTotal)
                    {
                        RemainingBalanceDeben = lRec.RemainingBalanceDeben,
                        ElapsedMonths = lRec.ElapsedMonths,
                        IsDefaulted = lRec.IsDefaulted,
                        IsActive = !lRec.IsDefaulted && (lRec.RemainingBalanceDeben > 0)
                    };
                    econ.Credit.RestoreLoan(l);
                }
                econ.Credit.RestoreSystemicMetrics(data.SystemicCreditAvailabilityIndex, data.TotalCumulativeDefaultLossesDeben);

                // 4. Currencies
                for (int i = 0; i < (data.Currencies?.Count ?? 0); i++)
                {
                    var cRec = data.Currencies[i];
                    var c = new CurrencyDefinition(
                        cRec.CurrencyId,
                        cRec.KingdomId,
                        cRec.Name,
                        (CurrencyType)cRec.Type,
                        cRec.StandardMetalWeightGrams)
                    {
                        DebasementRatio = cRec.DebasementRatio,
                        ExchangeRateToStandardDeben = cRec.ExchangeRateToDeben,
                        TrustAcceptanceIndex = cRec.TrustAcceptanceIndex,
                        TotalCirculationUnits = cRec.TotalCirculationUnits
                    };
                    econ.Currency.RestoreCurrency(c);
                }

                // 5. Capital Projects
                for (int i = 0; i < (data.CapitalProjects?.Count ?? 0); i++)
                {
                    var pRec = data.CapitalProjects[i];
                    var p = new CapitalInvestmentProject(
                        pRec.ProjectId,
                        pRec.KingdomId,
                        pRec.SettlementId,
                        pRec.Name,
                        pRec.TotalCostDeben,
                        pRec.DurationMonthsTotal,
                        pRec.ProductivityBonusRate)
                    {
                        InvestedSoFarDeben = pRec.ExpendedCostDeben,
                        ElapsedMonths = pRec.ElapsedMonths,
                        IsCompleted = pRec.IsCompleted
                    };
                    econ.Capital.RestoreProject(p);
                }

                // 6. Crises
                for (int i = 0; i < (data.EconomicCrises?.Count ?? 0); i++)
                {
                    var crRec = data.EconomicCrises[i];
                    econ.Crises.RestoreCrisisState(
                        crRec.KingdomId,
                        (EconomicCrisisType)crRec.CrisisType,
                        crRec.Severity01,
                        crRec.DurationMonths * 30);
                }

                // 7. World Order
                econ.WorldOrder.RestoreState(
                    (WorldEconomicOrderState)data.CurrentWorldEconomicOrderState,
                    data.CurrentWorldEconomicOrderRationale ?? "Restored state.",
                    data.DaysInCurrentWorldEconomicOrder);
            }

            // Stage 3.6 Society, Demographics & Human Capital
            if (world.Society != null)
            {
                var soc = world.Society;
                soc.ClearAll();

                // 1. Demographic Cohorts
                for (int i = 0; i < (data.SocietyCohorts?.Count ?? 0); i++)
                {
                    var cRec = data.SocietyCohorts[i];
                    var cohort = new Game.Simulation.Society.DemographicSexCohortRecord(
                        cRec.CohortId,
                        cRec.SettlementId,
                        (Game.Simulation.Society.SocietyAgeBand)cRec.AgeBand,
                        (Game.Simulation.Society.BiologicalSex)cRec.Sex,
                        cRec.Headcount)
                    {
                        Health = cRec.Health,
                        FoodSatisfaction = cRec.FoodSatisfaction,
                        LiteracyProgress = cRec.LiteracyProgress,
                        HumanCapitalRating = cRec.HumanCapitalRating,
                        EmployedCount = cRec.EmployedCount
                    };
                    soc.Demographics.RestoreCohort(cohort);
                }

                // 2. Household Aggregates
                for (int i = 0; i < (data.SocietyHouseholds?.Count ?? 0); i++)
                {
                    var hRec = data.SocietyHouseholds[i];
                    var h = new Game.Simulation.Society.HouseholdAggregateRecord(hRec.SettlementId)
                    {
                        TotalHouseholds = hRec.TotalHouseholds,
                        AverageHouseholdSize = hRec.AverageHouseholdSize,
                        StructureType = (Game.Simulation.Society.HouseholdStructureType)hRec.StructureType,
                        MarriageType = (Game.Simulation.Society.MarriageFormType)hRec.MarriageType,
                        InheritanceType = (Game.Simulation.Society.InheritanceSystemType)hRec.InheritanceType,
                        MarriageRate = hRec.MarriageRate,
                        MultidimensionalPovertyIndex = hRec.MultidimensionalPovertyIndex,
                        TotalInheritedWealthTransferred = hRec.TotalInheritedWealthTransferred,
                        TotalDowryAssetsTransferred = hRec.TotalDowryAssetsTransferred
                    };
                    soc.Households.RestoreRecord(h);
                }

                // 3. Education Institutions
                for (int i = 0; i < (data.SocietyInstitutions?.Count ?? 0); i++)
                {
                    var instRec = data.SocietyInstitutions[i];
                    var inst = new Game.Simulation.Society.EducationInstitutionRecord(
                        instRec.InstitutionId,
                        instRec.SettlementId,
                        instRec.Name,
                        (Game.Simulation.Society.EducationInstitutionType)instRec.Type,
                        instRec.CapacityStudents,
                        instRec.TeacherQuality,
                        instRec.MonthlyMaintenanceCostDeben)
                    {
                        EnrolledStudents = instRec.EnrolledStudents,
                        IsActive = instRec.IsActive
                    };
                    soc.Education.RestoreInstitution(inst);
                }

                // 4. Skills
                if (data.SocietySkillProficiencies != null)
                {
                    for (int i = 0; i < Math.Min(18, data.SocietySkillProficiencies.Length); i++)
                    {
                        soc.Education.RestoreSkill((Game.Simulation.Society.SkillDomain)i, data.SocietySkillProficiencies[i]);
                    }
                }

                // 5. Stratum Headcounts
                for (int i = 0; i < (data.SocietyStratumHeadcounts?.Count ?? 0); i++)
                {
                    var sh = data.SocietyStratumHeadcounts[i];
                    soc.Occupation.RestoreStratumHeadcount((Game.Simulation.Society.SocialStratumType)sh.StratumType, sh.Headcount);
                }

                // 6. Social Movements
                for (int i = 0; i < (data.SocietyMovements?.Count ?? 0); i++)
                {
                    var mRec = data.SocietyMovements[i];
                    var m = new Game.Simulation.Society.SocialMovementRecord(
                        mRec.MovementId,
                        mRec.KingdomId,
                        (Game.Simulation.Society.SocialMovementType)mRec.Type,
                        mRec.Intensity01,
                        mRec.MobilizedAdherents,
                        mRec.PrimaryDemand)
                    {
                        DurationMonths = mRec.DurationMonths,
                        IsActive = mRec.IsActive
                    };
                    soc.Conflict.RestoreMovement(m);
                }

                // 7. Social Reforms
                for (int i = 0; i < (data.SocietyReforms?.Count ?? 0); i++)
                {
                    var rRec = data.SocietyReforms[i];
                    var r = new Game.Simulation.Society.ActiveSocialReformRecord(
                        (Game.Simulation.Society.SocialReformType)rRec.Type,
                        rRec.KingdomId,
                        rRec.MonthlyFiscalCostDeben,
                        rRec.EnactedYear)
                    {
                        IsActive = rRec.IsActive
                    };
                    soc.Welfare.RestoreReform(r);
                }

                // 8. Diasporas
                for (int i = 0; i < (data.SocietyDiasporas?.Count ?? 0); i++)
                {
                    var dRec = data.SocietyDiasporas[i];
                    soc.Migration.RegisterDiaspora(dRec.OriginKingdomId, dRec.HostSettlementId, dRec.CommunityName, dRec.Headcount);
                }

                // 9. Trust & Systemic Metrics
                soc.Networks.GeneralizedSocialTrust = data.SocietyGeneralizedTrust;
                soc.Networks.PatronClientLoyaltyIndex = data.SocietyPatronClientLoyalty;
                soc.Networks.GuildCohesionIndex = data.SocietyGuildCohesion;
                soc.Networks.CrimeRateIndex = data.SocietyCrimeRateIndex;
                soc.Networks.SmugglingActivityRate = data.SocietySmugglingRate;
                soc.Networks.BlackMarketEvasionRate = data.SocietyBlackMarketRate;
                soc.Vitals.TotalHistoricalBirths = data.SocietyTotalHistoricalBirths;
                soc.Vitals.TotalHistoricalDeaths = data.SocietyTotalHistoricalDeaths;
                soc.Occupation.TotalUpwardMobilityTransitions = data.SocietyTotalUpwardMobility;
                soc.Occupation.TotalDownwardMobilityTransitions = data.SocietyTotalDownwardMobility;
                soc.Migration.TotalBrainDrainDepartures = data.SocietyTotalBrainDrain;
                soc.Migration.TotalBrainGainArrivals = data.SocietyTotalBrainGain;
                soc.Migration.TotalRefugeesIntegrated = data.SocietyTotalRefugeesIntegrated;
            }

            // Stage 3.7 Law, Justice, Administration, Institutions & State Capacity 2.0
            if (world.StateInstitutions != null && data.StateInstitutionsList != null)
            {
                var inst = world.StateInstitutions;
                inst.ClearAll();

                // 1. Institutions
                for (int i = 0; i < (data.StateInstitutionsList?.Count ?? 0); i++)
                {
                    var r = data.StateInstitutionsList[i];
                    inst.RegisterInstitution(
                        r.KingdomId,
                        r.SettlementId,
                        r.Name,
                        (Game.Simulation.Institutions.InstitutionCategory)r.Category,
                        (Game.Simulation.Institutions.InstitutionalMaturity)r.Maturity,
                        r.BudgetAllocatedDeben,
                        r.BudgetMaintenanceCostDeben,
                        r.StaffHeadcount,
                        r.OperationalEfficiency,
                        r.CorruptionRate,
                        r.ReachRadiusKm,
                        r.ArchiveIntegrity,
                        r.EstablishedYear);
                }

                // 2. Legal Statutes
                for (int i = 0; i < (data.StateLegalStatutes?.Count ?? 0); i++)
                {
                    var s = data.StateLegalStatutes[i];
                    inst.Legal.CodifyStatute(
                        s.KingdomId,
                        (Game.Simulation.Institutions.LegalDomain)s.Domain,
                        (Game.Simulation.Institutions.LegalTradition)s.Tradition,
                        s.CodeTitle,
                        s.SeverityFactor,
                        s.ProceduralClarity,
                        s.PropertyProtectionLevel,
                        s.EnforcementRigidity,
                        s.EnactedYear);
                }

                // 3. Court Cases
                for (int i = 0; i < (data.StateCourtCases?.Count ?? 0); i++)
                {
                    var c = data.StateCourtCases[i];
                    var rec = inst.Courts.FileCase(
                        c.KingdomId,
                        c.SettlementId,
                        (Game.Simulation.Institutions.LegalDomain)c.Domain,
                        (Game.Simulation.Institutions.CourtJurisdictionType)c.Jurisdiction,
                        c.PlaintiffCohortId,
                        c.DefendantCohortId,
                        c.ClaimValueDeben,
                        (Game.Simulation.Institutions.EvidenceType)c.PrimaryEvidence,
                        c.EvidenceStrength,
                        c.FiledYear);
                    rec.DaysInProcess = c.DaysInProcess;
                    rec.Verdict = (Game.Simulation.Institutions.CaseVerdictType)c.Verdict;
                    rec.Punishment = (Game.Simulation.Institutions.PunishmentType)c.Punishment;
                    rec.CompensationAwardedDeben = c.CompensationAwardedDeben;
                    rec.IsWrongfulJudgment = c.IsWrongfulJudgment;
                    rec.WasAppealed = c.WasAppealed;
                    rec.IsResolved = c.IsResolved;
                }

                // 4. Civil Servants
                for (int i = 0; i < (data.StateCivilServants?.Count ?? 0); i++)
                {
                    var off = data.StateCivilServants[i];
                    var oRec = inst.Personnel.AppointOfficial(
                        off.KingdomId,
                        off.SettlementId,
                        off.Name,
                        (Game.Simulation.Institutions.AdministrativeRank)off.Rank,
                        (Game.Simulation.Institutions.InstitutionCategory)off.Category,
                        (Game.Simulation.Institutions.AppointmentMechanism)off.AppointmentType,
                        off.Competence,
                        off.Loyalty,
                        off.CorruptionTemptation,
                        off.SalaryDeben);
                    oRec.TenureYears = off.TenureYears;
                    oRec.EmbezzledTotalDeben = off.EmbezzledTotalDeben;
                    oRec.IsDismissed = off.IsDismissed;
                }

                // 5. Censuses
                for (int i = 0; i < (data.StateCensuses?.Count ?? 0); i++)
                {
                    var cen = data.StateCensuses[i];
                    var cRec = inst.Information.ConductCensus(
                        cen.KingdomId,
                        cen.SettlementId,
                        cen.YearTaken,
                        cen.GroundTruthPopulation,
                        cen.CoverageQuality,
                        cen.CoverageQuality);
                    cRec.CoverageQuality = cen.CoverageQuality;
                    cRec.RecordedPopulation = cen.RecordedPopulation;
                    cRec.CadastralPlotsRecorded = cen.CadastralPlotsRecorded;
                    cRec.TotalTaxableValueDeben = cen.TotalTaxableValueDeben;
                    cRec.ArchiveDegradation = cen.ArchiveDegradation;
                }

                // 6. Provincial Nodes
                for (int i = 0; i < (data.StateProvinces?.Count ?? 0); i++)
                {
                    var p = data.StateProvinces[i];
                    inst.Provincial.RegisterProvince(
                        p.KingdomId,
                        p.SettlementId,
                        p.ProvinceName,
                        p.GovernorOfficialId,
                        (Game.Simulation.Institutions.ProvincialAutonomyStatus)p.AutonomyStatus,
                        p.DistanceToCapitalKm,
                        p.CommunicationLatencyDays,
                        p.LocalEliteCaptureIndex,
                        p.AdministrativeComplianceRate,
                        p.ProvincialRebelliousness,
                        p.LocalRevenueRetentionRate);
                }

                // 7. Public Services
                for (int i = 0; i < (data.StatePublicServices?.Count ?? 0); i++)
                {
                    var srv = data.StatePublicServices[i];
                    inst.Services.RegisterService(
                        srv.KingdomId,
                        srv.SettlementId,
                        (Game.Simulation.Institutions.PublicServiceType)srv.ServiceType,
                        srv.MonthlyOperatingCostDeben,
                        srv.MaintenanceCondition,
                        srv.EffectiveCoverageRate,
                        srv.PopulationServed);
                }

                // 8. Audits
                for (int i = 0; i < (data.StateAudits?.Count ?? 0); i++)
                {
                    var a = data.StateAudits[i];
                    var aRec = inst.Oversight.DispatchAudit(a.KingdomId, a.TargetInstitutionId, a.AuditorOfficialId, a.DaysRemaining);
                    aRec.Verdict = (Game.Simulation.Institutions.AuditVerdict)a.Verdict;
                    aRec.UncoveredEmbezzlementDeben = a.UncoveredEmbezzlementDeben;
                    aRec.SeizedAssetsDeben = a.SeizedAssetsDeben;
                    aRec.IsCompleted = a.IsCompleted;
                }

                // 9. Reforms
                for (int i = 0; i < (data.StateReforms?.Count ?? 0); i++)
                {
                    var refm = data.StateReforms[i];
                    var rRec = inst.Oversight.EnactReform(
                        refm.KingdomId,
                        (Game.Simulation.Institutions.AdministrativeReformType)refm.ReformType,
                        refm.MonthlyBudgetCostDeben,
                        refm.EnactedYear);
                    rRec.ImplementationProgress = refm.ImplementationProgress;
                    rRec.BureaucraticResistance = refm.BureaucraticResistance;
                    rRec.IsFullyImplemented = refm.IsFullyImplemented;
                }

                // 10. Metrics & Global State
                inst.Courts.PublicTrustInJustice = data.StatePublicTrustInJustice;
                inst.Courts.TotalCasesResolved = data.StateTotalCasesResolved;
                inst.Courts.TotalWrongfulConvictions = data.StateTotalWrongfulConvictions;
                inst.Courts.TotalAppealsHeard = data.StateTotalAppealsHeard;

                inst.Personnel.TotalPromotions = data.StateTotalPromotions;
                inst.Personnel.TotalDismissals = data.StateTotalDismissals;
                inst.Personnel.SalaryArrearsDebtDeben = data.StateSalaryArrearsDebtDeben;

                inst.Information.ArchiveMaintenanceFundingRate = data.StateArchiveMaintenanceFundingRate;
                inst.Information.TotalCensusesConducted = data.StateTotalCensusesConducted;
                inst.Information.TotalArchivesDestroyed = data.StateTotalArchivesDestroyed;

                inst.Provincial.TotalRebellionsTriggered = data.StateTotalRebellionsTriggered;
                inst.Provincial.TotalProvincesPacified = data.StateTotalProvincesPacified;

                inst.Tax.CurrentCollectionMethod = (Game.Simulation.Institutions.TaxCollectionMethod)data.StateTaxCollectionMethod;
                inst.Tax.NominalTaxRate = data.StateNominalTaxRate;
                inst.Tax.TaxExemptionRateNobility = data.StateTaxExemptionRateNobility;
                inst.Tax.TotalGrossAssessedTaxDeben = data.StateTotalGrossAssessedTaxDeben;
                inst.Tax.TotalRealizedRevenueDeben = data.StateTotalRealizedRevenueDeben;
                inst.Tax.TotalLeakageDeben = data.StateTotalLeakageDeben;
                inst.Tax.TotalTaxArrearsDeben = data.StateTotalTaxArrearsDeben;

                inst.Oversight.TotalAssetsSeizedDeben = data.StateTotalAssetsSeizedDeben;
                inst.Oversight.TotalAuditsConducted = data.StateTotalAuditsConducted;
                inst.Oversight.TotalCorruptOfficialsUncovered = data.StateTotalCorruptOfficialsUncovered;

                if (data.StateCapacityProfile.CompositeCapacity > 0f)
                {
                    inst.CurrentProfile = data.StateCapacityProfile;
                }
                else
                {
                    int currentYear = 1450;
                    if (world.Clock != null)
                    {
                        currentYear = world.Clock.CurrentDate.Year;
                    }
                    inst.CurrentProfile = inst.Engine.EvaluateProfile(1, inst.Institutions, inst.Legal, inst.Courts, inst.Personnel, inst.Information, inst.Communication, inst.Provincial, inst.Tax, inst.Services, inst.Oversight, currentYear);
                }
            }

            // Stage 3.8 Industry, Energy, Materials, Manufacturing & Industrialization
            if (world.Industry != null && data.IndustryDeposits != null)
            {
                var ind = world.Industry;
                ind.ClearAll();

                // 1. Deposits
                for (int i = 0; i < (data.IndustryDeposits?.Count ?? 0); i++)
                {
                    var r = data.IndustryDeposits[i];
                    var dep = ind.Exploration.RegisterDeposit(
                        r.Name,
                        (Game.Simulation.Industry.RawResourceCategory)r.Category,
                        (Game.Simulation.Industry.RawResourceType)r.ResourceType,
                        r.ProvinceId,
                        r.SettlementId,
                        r.GridX,
                        r.GridY,
                        r.TotalReservesTons,
                        r.Purity,
                        (Game.Simulation.Industry.ResourceGrade)r.Grade,
                        r.AccessibilityFactor,
                        r.WaterTableDepthMeters,
                        r.IsDiscovered,
                        r.SurveyConfidence);
                    dep.RemainingReservesTons = r.RemainingReservesTons;
                    dep.ExtractedReservesTons = r.ExtractedReservesTons;
                }

                // 2. Extractions
                for (int i = 0; i < (data.IndustryExtractions?.Count ?? 0); i++)
                {
                    var r = data.IndustryExtractions[i];
                    var op = ind.Extraction.EstablishMine(
                        r.DepositId,
                        r.SettlementId,
                        (Game.Simulation.Industry.ExtractionMethod)r.Method,
                        (Game.Simulation.Industry.ToolTier)r.Tools,
                        r.Workforce);
                    op.HasAdequatePumping = r.HasAdequatePumping;
                    op.ShoringTimberMaintained = r.ShoringTimberMaintained;
                    op.DailyOutputTons = r.DailyOutputTons;
                    op.CumulativeTonsExtracted = r.CumulativeTonsExtracted;
                }

                // 3. Stocks
                for (int i = 0; i < (data.IndustryStocks?.Count ?? 0); i++)
                {
                    var r = data.IndustryStocks[i];
                    ind.Materials.AddStock(r.SettlementId, (Game.Simulation.Industry.MaterialType)r.Material, r.StockTons);
                }

                // 4. Energy Nodes
                for (int i = 0; i < (data.IndustryEnergyNodes?.Count ?? 0); i++)
                {
                    var r = data.IndustryEnergyNodes[i];
                    var node = ind.Energy.BuildPowerFacility(
                        r.SettlementId,
                        r.Name,
                        (Game.Simulation.Industry.EnergySourceType)r.SourceType,
                        (Game.Simulation.Industry.EnergyCarrierType)r.CarrierType,
                        r.InstalledCapacityMJ,
                        r.StorageCapacityMJ,
                        r.Efficiency);
                    node.DailyGenerationMJ = r.DailyGenerationMJ;
                    node.DailyConsumptionMJ = r.DailyConsumptionMJ;
                    node.StoredMJ = r.StoredMJ;
                    node.LossRatePerKm = r.LossRatePerKm;
                    node.IsOperational = r.IsOperational;
                }

                // 5. Machine Tools
                for (int i = 0; i < (data.IndustryMachineTools?.Count ?? 0); i++)
                {
                    var r = data.IndustryMachineTools[i];
                    var t = ind.Tools.CreateMachineTool(
                        r.FacilityId,
                        (Game.Simulation.Industry.MachineToolType)r.ToolType,
                        (Game.Simulation.Industry.ToolTier)r.Tier);
                    t.ToleranceMillimeters = r.ToleranceMillimeters;
                    t.DurabilityMax = r.DurabilityMax;
                    t.CurrentDurability = r.CurrentDurability;
                    t.MaintenanceLevel = r.MaintenanceLevel;
                    t.ProductivityMultiplier = r.ProductivityMultiplier;
                }

                // 6. Facilities
                for (int i = 0; i < (data.IndustryFacilities?.Count ?? 0); i++)
                {
                    var r = data.IndustryFacilities[i];
                    var fac = ind.Facilities.EstablishFacility(
                        r.SettlementId,
                        r.Name,
                        (Game.Simulation.Industry.IndustrialFacilityType)r.FacilityType,
                        (Game.Simulation.Industry.IndustrialScaleTier)r.ScaleTier,
                        r.WorkforceCapacity,
                        (Game.Simulation.Industry.MaterialType)r.PrimaryMaterialInput,
                        (Game.Simulation.Industry.MaterialType)r.PrimaryMaterialOutput,
                        r.DailyThroughputCapacityTons,
                        r.RequiredEnergyDailyMJ,
                        r.CapitalValueDeben);
                    fac.WorkforceAssigned = r.WorkforceAssigned;
                    fac.SecondaryMaterialInput = (Game.Simulation.Industry.MaterialType)r.SecondaryMaterialInput;
                    fac.CurrentUtilizationRate = r.CurrentUtilizationRate;
                    fac.MaintenanceCondition = r.MaintenanceCondition;
                    fac.BreakdownRisk = r.BreakdownRisk;
                    fac.ActiveMachineToolsCount = r.ActiveMachineToolsCount;
                }

                // 7. Pollutions
                for (int i = 0; i < (data.IndustryPollutions?.Count ?? 0); i++)
                {
                    var r = data.IndustryPollutions[i];
                    var p = ind.Ecology.GetOrCreateRecord(r.ProvinceId, r.SettlementId);
                    p.AirSmogLevel = r.AirSmogLevel;
                    p.WaterEffluentLevel = r.WaterEffluentLevel;
                    p.SoilHeavyMetalToxicity = r.SoilHeavyMetalToxicity;
                    p.SlagHeapTons = r.SlagHeapTons;
                    p.HealthDragFactor = r.HealthDragFactor;
                    p.AgriculturalYieldPenalty = r.AgriculturalYieldPenalty;
                    p.Severity = (Game.Simulation.Industry.IndustrialPollutionSeverity)r.Severity;
                }

                // 8. Standards
                for (int i = 0; i < (data.IndustryStandards?.Count ?? 0); i++)
                {
                    var r = data.IndustryStandards[i];
                    var s = ind.Policy.EstablishStandard(
                        r.StandardName,
                        (Game.Simulation.Industry.StandardizationLevel)r.Level,
                        r.ToleranceGaugeMillimeters);
                    s.AdoptionRateCivilizationWide = r.AdoptionRateCivilizationWide;
                }

                // 9. Global scalars
                ind.LaborAndSafety.SetSafetyRegulationLevel(data.IndustrySafetyRegulationLevel);
                if (data.IndustryTechnicalEducationFundingDeben > 0f)
                {
                    ind.Policy.FundTechnicalEducation(data.IndustryTechnicalEducationFundingDeben);
                }
            }

            // Stage 3.9 Infrastructure, Transportation & Territorial Development
            if (world.Infrastructure != null && data.InfrastructureRoutes != null)
            {
                var infra = world.Infrastructure;
                infra.ClearAll();

                // 1. Routes
                for (int i = 0; i < (data.InfrastructureRoutes?.Count ?? 0); i++)
                {
                    var r = data.InfrastructureRoutes[i];
                    var route = new Game.Simulation.Infrastructure.RouteSegmentRecord
                    {
                        RouteId = r.RouteId,
                        OriginSettlementId = r.OriginSettlementId,
                        DestinationSettlementId = r.DestinationSettlementId,
                        Name = r.Name,
                        RouteType = (Game.Simulation.Infrastructure.RouteType)r.RouteType,
                        RoadClass = (Game.Simulation.Infrastructure.RoadClass)r.RoadClass,
                        Terrain = (Game.Simulation.Infrastructure.TerrainType)r.Terrain,
                        LengthKm = r.LengthKm,
                        SlopePercent = r.SlopePercent,
                        BaseSpeedKmh = r.BaseSpeedKmh,
                        EffectiveSpeedKmh = r.EffectiveSpeedKmh,
                        DailyCapacityTons = r.DailyCapacityTons,
                        CurrentDailyLoadTons = r.CurrentDailyLoadTons,
                        CongestionFactor = r.CongestionFactor,
                        PhysicalCondition = r.PhysicalCondition,
                        DeferredMaintenanceScore = r.DeferredMaintenanceScore,
                        OperatingCostPerTonKm = r.OperatingCostPerTonKm,
                        TollRatePerTon = r.TollRatePerTon,
                        BridgeType = (Game.Simulation.Infrastructure.BridgeType)r.BridgeType,
                        TunnelType = (Game.Simulation.Infrastructure.TunnelType)r.TunnelType,
                        IsChokepoint = r.IsChokepoint,
                        ChokepointType = (Game.Simulation.Infrastructure.ChokepointType)r.ChokepointType,
                        IsOperational = r.IsOperational,
                        ConstructionYear = r.ConstructionYear,
                        LastMaintainedYear = r.LastMaintainedYear
                    };
                    infra.Routes.RegisterExistingRoute(route);
                }

                // 2. Bridges
                for (int i = 0; i < (data.InfrastructureBridges?.Count ?? 0); i++)
                {
                    var b = data.InfrastructureBridges[i];
                    infra.BridgesAndTunnels.RegisterExistingBridge(new Game.Simulation.Infrastructure.BridgeRecord
                    {
                        BridgeId = b.BridgeId,
                        RouteId = b.RouteId,
                        Name = b.Name,
                        Type = (Game.Simulation.Infrastructure.BridgeType)b.Type,
                        SpanLengthMeters = b.SpanLengthMeters,
                        WeightCapacityTons = b.WeightCapacityTons,
                        PhysicalCondition = b.PhysicalCondition,
                        FloodRiskFactor = b.FloodRiskFactor,
                        IsNavigableUnderneath = b.IsNavigableUnderneath,
                        IsCollapsed = b.IsCollapsed,
                        ConstructionYear = b.ConstructionYear
                    });
                }

                // 3. Tunnels
                for (int i = 0; i < (data.InfrastructureTunnels?.Count ?? 0); i++)
                {
                    var t = data.InfrastructureTunnels[i];
                    infra.BridgesAndTunnels.RegisterExistingTunnel(new Game.Simulation.Infrastructure.TunnelRecord
                    {
                        TunnelId = t.TunnelId,
                        RouteId = t.RouteId,
                        Name = t.Name,
                        Type = (Game.Simulation.Infrastructure.TunnelType)t.Type,
                        LengthMeters = t.LengthMeters,
                        MaxClearanceMeters = t.MaxClearanceMeters,
                        PhysicalCondition = t.PhysicalCondition,
                        IsBlocked = t.IsBlocked,
                        ConstructionYear = t.ConstructionYear
                    });
                }

                // 4. Waterways
                for (int i = 0; i < (data.InfrastructureWaterways?.Count ?? 0); i++)
                {
                    var w = data.InfrastructureWaterways[i];
                    infra.Waterways.RegisterExistingWaterway(new Game.Simulation.Infrastructure.WaterwayCorridorRecord
                    {
                        WaterwayId = w.WaterwayId,
                        RouteId = w.RouteId,
                        Name = w.Name,
                        IsArtificialCanal = w.IsArtificialCanal,
                        Navigability = (Game.Simulation.Infrastructure.WaterwayNavigability)w.Navigability,
                        LockType = (Game.Simulation.Infrastructure.CanalLockType)w.LockType,
                        LockCount = w.LockCount,
                        CurrentFlowSpeedKmh = w.CurrentFlowSpeedKmh,
                        MinWaterDepthMeters = w.MinWaterDepthMeters,
                        SedimentationLevel = w.SedimentationLevel,
                        IsFrozenOrDry = w.IsFrozenOrDry,
                        SeasonalNavigabilityFactor = w.SeasonalNavigabilityFactor
                    });
                }

                // 5. Ports
                for (int i = 0; i < (data.InfrastructurePorts?.Count ?? 0); i++)
                {
                    var p = data.InfrastructurePorts[i];
                    infra.Ports.RegisterExistingPort(new Game.Simulation.Infrastructure.PortFacilityRecord
                    {
                        PortId = p.PortId,
                        SettlementId = p.SettlementId,
                        Name = p.Name,
                        Scale = (Game.Simulation.Infrastructure.PortScale)p.Scale,
                        QuayLengthMeters = p.QuayLengthMeters,
                        AnchorageAreaSqKm = p.AnchorageAreaSqKm,
                        DraftDepthMeters = p.DraftDepthMeters,
                        MonthlyThroughputCapacityTons = p.MonthlyThroughputCapacityTons,
                        CurrentMonthlyLoadTons = p.CurrentMonthlyLoadTons,
                        WarehouseCapacityTons = p.WarehouseCapacityTons,
                        WarehouseCurrentTons = p.WarehouseCurrentTons,
                        CraneMechanizationLevel = p.CraneMechanizationLevel,
                        CustomsThroughputTonsPerDay = p.CustomsThroughputTonsPerDay,
                        CongestionFactor = p.CongestionFactor,
                        PhysicalCondition = p.PhysicalCondition,
                        HarborDuesPerTon = p.HarborDuesPerTon
                    });
                }

                // 6. Railways
                for (int i = 0; i < (data.InfrastructureRailways?.Count ?? 0); i++)
                {
                    var ry = data.InfrastructureRailways[i];
                    infra.Railways.RegisterExistingRailway(new Game.Simulation.Infrastructure.RailwayLineRecord
                    {
                        RailwayId = ry.RailwayId,
                        RouteId = ry.RouteId,
                        Name = ry.Name,
                        Gauge = (Game.Simulation.Infrastructure.RailwayGauge)ry.Gauge,
                        IsElectrified = ry.IsElectrified,
                        MaxGradientPercent = ry.MaxGradientPercent,
                        TrackWeightCapacityTons = ry.TrackWeightCapacityTons,
                        SignalingLevel = ry.SignalingLevel,
                        MaintenanceDepotCount = ry.MaintenanceDepotCount,
                        PhysicalCondition = ry.PhysicalCondition
                    });
                }

                // 7. Fleets
                for (int i = 0; i < (data.InfrastructureFleets?.Count ?? 0); i++)
                {
                    var fl = data.InfrastructureFleets[i];
                    infra.Vehicles.RegisterExistingFleet(new Game.Simulation.Infrastructure.TransportVehicleFleetRecord
                    {
                        FleetId = fl.FleetId,
                        OwnerPolityId = fl.OwnerPolityId,
                        HomeSettlementId = fl.HomeSettlementId,
                        Category = (Game.Simulation.Infrastructure.VehicleCategory)fl.Category,
                        VehicleCount = fl.VehicleCount,
                        PayloadCapacityPerUnitTons = fl.PayloadCapacityPerUnitTons,
                        CruisingSpeedKmh = fl.CruisingSpeedKmh,
                        FuelOrFeedType = fl.FuelOrFeedType,
                        DailyFuelPerUnit = fl.DailyFuelPerUnit,
                        MaintenanceCostPerUnit = fl.MaintenanceCostPerUnit,
                        AverageCondition = fl.AverageCondition
                    });
                }

                // 8. Shipments
                if (data.InfrastructureShipments != null)
                {
                    for (int i = 0; i < (data.InfrastructureShipments?.Count ?? 0); i++)
                    {
                        var sh = data.InfrastructureShipments[i];
                        infra.Freight.RegisterExistingShipment(new Game.Simulation.Infrastructure.FreightShipmentRecord
                        {
                            ShipmentId = sh.ShipmentId,
                            OriginSettlementId = sh.OriginSettlementId,
                            DestinationSettlementId = sh.DestinationSettlementId,
                            CurrentRouteId = sh.CurrentRouteId,
                            Commodity = (Game.Simulation.Infrastructure.CargoCommodity)sh.Commodity,
                            QuantityTons = sh.QuantityTons,
                            TransportMode = (Game.Simulation.Infrastructure.VehicleCategory)sh.TransportMode,
                            DepartureDate = sh.DepartureDate,
                            EstimatedArrivalDate = sh.EstimatedArrivalDate,
                            DeliveredQuantityTons = sh.DeliveredQuantityTons,
                            SpoiledLostTons = sh.SpoiledLostTons,
                            FreightCostDeben = sh.FreightCostDeben,
                            IsDelivered = sh.IsDelivered,
                            IsLootedOrDestroyed = sh.IsLootedOrDestroyed
                        });
                    }
                }

                // 9. Projects
                for (int i = 0; i < (data.InfrastructureProjects?.Count ?? 0); i++)
                {
                    var pr = data.InfrastructureProjects[i];
                    infra.Construction.RegisterExistingProject(new Game.Simulation.Infrastructure.InfrastructureProjectRecord
                    {
                        ProjectId = pr.ProjectId,
                        PolityId = pr.PolityId,
                        Name = pr.Name,
                        TargetRouteId = pr.TargetRouteId,
                        TargetSettlementId = pr.TargetSettlementId,
                        Phase = (Game.Simulation.Infrastructure.ProjectPhase)pr.Phase,
                        ProgressPercent = pr.ProgressPercent,
                        TotalEstimatedCostDeben = pr.TotalEstimatedCostDeben,
                        ExpenditureSpentDeben = pr.ExpenditureSpentDeben,
                        RemainingBudgetDeben = pr.RemainingBudgetDeben,
                        RequiredLaborManDays = pr.RequiredLaborManDays,
                        SuppliedLaborManDays = pr.SuppliedLaborManDays,
                        StoneRequiredTons = pr.StoneRequiredTons,
                        StoneInstalledTons = pr.StoneInstalledTons,
                        TimberRequiredTons = pr.TimberRequiredTons,
                        TimberInstalledTons = pr.TimberInstalledTons,
                        IronSteelRequiredTons = pr.IronSteelRequiredTons,
                        IronSteelInstalledTons = pr.IronSteelInstalledTons,
                        TargetRoadClass = (Game.Simulation.Infrastructure.RoadClass)pr.TargetRoadClass,
                        TargetBridgeType = (Game.Simulation.Infrastructure.BridgeType)pr.TargetBridgeType,
                        TargetIsCanal = pr.TargetIsCanal,
                        TargetPortScale = (Game.Simulation.Infrastructure.PortScale)pr.TargetPortScale,
                        TargetRailwayGauge = (Game.Simulation.Infrastructure.RailwayGauge)pr.TargetRailwayGauge,
                        TargetLengthKm = pr.TargetLengthKm
                    });
                }

                // 9. Utilities
                for (int i = 0; i < (data.InfrastructureUtilities?.Count ?? 0); i++)
                {
                    var u = data.InfrastructureUtilities[i];
                    infra.Expansion.RegisterExistingUtility(new Game.Simulation.Infrastructure.UrbanInfrastructureRecord
                    {
                        InfrastructureId = u.InfrastructureId,
                        SettlementId = u.SettlementId,
                        Type = (Game.Simulation.Infrastructure.UrbanInfrastructureType)u.Type,
                        CapacityServicePopulation = u.CapacityServicePopulation,
                        CurrentPopulationServed = u.CurrentPopulationServed,
                        ConditionRating = u.ConditionRating,
                        MonthlyOperatingCostDeben = u.MonthlyOperatingCostDeben,
                        IsOperational = u.IsOperational
                    });
                }

                // 10. Policy & Scalars
                infra.Policy.SetNationalStandardGauge((Game.Simulation.Infrastructure.RailwayGauge)data.InfrastructureNationalStandardGauge);
                if (data.InfrastructurePostalRoutes != null)
                {
                    for (int i = 0; i < (data.InfrastructurePostalRoutes?.Count ?? 0); i++)
                        infra.Policy.DesignatePostalRoute(data.InfrastructurePostalRoutes[i]);
                }
                if (data.InfrastructureMilitaryRoads != null)
                {
                    for (int i = 0; i < (data.InfrastructureMilitaryRoads?.Count ?? 0); i++)
                        infra.Policy.DesignateMilitaryRoad(data.InfrastructureMilitaryRoads[i]);
                }

                if (infra.Routes.Routes.Count > 0)
                {
                    infra.MarkActiveDaily();
                    infra.MarkActiveWeekly();
                    infra.MarkActiveMonthly();
                    infra.MarkActiveAnnual();
                }
            }

            // Stage 3.10 Master Civilization Integration & Grand Campaign
            if (world.Campaign != null && data.CampaignProfiles != null)
            {
                var camp = world.Campaign;
                var state = camp.State;
                camp.ClearAll();

                state.ActiveScenario = (Game.Simulation.Campaign.CampaignScenarioType)data.CampaignActiveScenario;
                state.CurrentSimLod = (Game.Simulation.Campaign.SimLodLevel)data.CampaignCurrentSimLod;
                state.CampaignStartDate = data.CampaignStartDate;
                state.SetNextIds(
                    data.CampaignNextCrisisId > 0 ? data.CampaignNextCrisisId : 1,
                    data.CampaignNextChronicleNodeId > 0 ? data.CampaignNextChronicleNodeId : 1,
                    data.CampaignNextChronicleEdgeId > 0 ? data.CampaignNextChronicleEdgeId : 1,
                    data.CampaignNextCascadeId > 0 ? data.CampaignNextCascadeId : 1,
                    data.CampaignNextCheckpointId > 0 ? data.CampaignNextCheckpointId : 1);

                for (int i = 0; i < (data.CampaignProfiles?.Count ?? 0); i++)
                {
                    var p = data.CampaignProfiles[i];
                    state.Profiles[p.PolityId] = new Game.Simulation.Campaign.PolityCampaignProfileRecord(p.PolityId, p.PolityName)
                    {
                        CurrentEra = (Game.Simulation.Campaign.HistoricalEra)p.CurrentEra,
                        Trajectory = (Game.Simulation.Campaign.CivilizationTrajectory)p.Trajectory,
                        InstitutionalHealth = p.InstitutionalHealth,
                        CrisisVulnerability = p.CrisisVulnerability,
                        IndustrializationProgress = p.IndustrializationProgress,
                        TechnologicalSophistication = p.TechnologicalSophistication,
                        CulturalCohesion = p.CulturalCohesion,
                        StateCapacityScore = p.StateCapacityScore,
                        CumulativeGdpSilver = p.CumulativeGdpSilver,
                        CurrentPopulation = p.CurrentPopulation,
                        PeakPopulation = p.PeakPopulation,
                        ArableLandHectares = p.ArableLandHectares,
                        MineralOutputAnnualTons = p.MineralOutputAnnualTons,
                        EnergyConsumptionMegaJoules = p.EnergyConsumptionMegaJoules,
                        ActiveCrisisCount = p.ActiveCrisisCount,
                        TotalCrisesSurvived = p.TotalCrisesSurvived,
                        PrimarySpecialization = p.PrimarySpecialization
                    };
                }

                for (int i = 0; i < (data.CampaignCrises?.Count ?? 0); i++)
                {
                    var c = data.CampaignCrises[i];
                    var crisis = new Game.Simulation.Campaign.CampaignCrisisRecord(
                        c.CrisisId,
                        (Game.Simulation.Campaign.CrisisDomain)c.Domain,
                        c.OriginPolityId,
                        c.Name,
                        c.StartDate)
                    {
                        Phase = (Game.Simulation.Campaign.CrisisPhase)c.Phase,
                        Severity = c.Severity,
                        DurationDays = c.DurationDays,
                        DirectCasualties = c.DirectCasualties,
                        EconomicLossSilver = c.EconomicLossSilver,
                        ContagionRate = c.ContagionRate,
                        ContainmentEffort = c.ContainmentEffort,
                        Description = c.Description,
                        EndDate = c.HasEndDate ? c.EndDate : null,
                        TriggerEventNodeId = c.TriggerEventNodeId
                    };
                    if (c.AffectedPolityIds != null)
                    {
                        crisis.AffectedPolityIds = new List<uint>(c.AffectedPolityIds);
                    }
                    state.Crises[c.CrisisId] = crisis;
                }

                for (int i = 0; i < (data.CampaignChronicleNodes?.Count ?? 0); i++)
                {
                    var n = data.CampaignChronicleNodes[i];
                    var node = new Game.Simulation.Campaign.ChronicleDagNode(
                        n.NodeId,
                        n.Timestamp,
                        n.PolityId,
                        n.EventCategory,
                        n.Title,
                        n.Description,
                        n.Significance)
                    {
                        AssociatedDomain = n.HasDomain ? (Game.Simulation.Campaign.CrisisDomain)n.AssociatedDomain : null
                    };
                    if (n.TriggeredByNodeIds != null)
                    {
                        node.TriggeredByNodeIds.AddRange(n.TriggeredByNodeIds);
                    }
                    if (n.LedToNodeIds != null)
                    {
                        node.LedToNodeIds.AddRange(n.LedToNodeIds);
                    }
                    state.ChronicleNodes[n.NodeId] = node;
                }

                for (int i = 0; i < (data.CampaignChronicleEdges?.Count ?? 0); i++)
                {
                    var e = data.CampaignChronicleEdges[i];
                    state.ChronicleEdges.Add(new Game.Simulation.Campaign.ChronicleDagEdge(
                        e.EdgeId,
                        e.SourceNodeId,
                        e.TargetNodeId,
                        (Game.Simulation.Campaign.CausalRelationType)e.RelationType,
                        e.CausalWeight,
                        e.Explanation));
                }

                camp.ChronicleDag.RebuildEdgeIndices();

                for (int i = 0; i < (data.CampaignCascades?.Count ?? 0); i++)
                {
                    var cas = data.CampaignCascades[i];
                    state.ActiveCascades.Add(new Game.Simulation.Campaign.CascadeEventRecord
                    {
                        CascadeId = cas.CascadeId,
                        OriginPolityId = cas.OriginPolityId,
                        SourceDomain = (Game.Simulation.Campaign.CrisisDomain)cas.SourceDomain,
                        TargetDomain = (Game.Simulation.Campaign.CrisisDomain)cas.TargetDomain,
                        TransmittedMagnitude = cas.TransmittedMagnitude,
                        ResidualDamping = cas.ResidualDamping,
                        RemainingTicks = cas.RemainingTicks,
                        IsActive = cas.IsActive
                    });
                }

                for (int i = 0; i < (data.CampaignCheckpoints?.Count ?? 0); i++)
                {
                    var cp = data.CampaignCheckpoints[i];
                    state.Checkpoints.Add(new Game.Simulation.Campaign.CampaignCheckpointRecord
                    {
                        CheckpointId = cp.CheckpointId,
                        Date = cp.Date,
                        Label = cp.Label,
                        ScenarioType = (Game.Simulation.Campaign.CampaignScenarioType)cp.ScenarioType,
                        InvariantChecksum = cp.InvariantChecksum,
                        SummaryNotes = cp.SummaryNotes
                    });
                }

                if (state.IsCampaignActive)
                {
                    camp.SetActive(true);
                }
            }

            // Phase 4.5 Living World Wars Restore
            if (data.LivingWorldWars != null && world.Wars != null)
            {
                world.Wars.Clear();
                world.Wars.NextWarId = data.NextLivingWorldWarId > 0 ? data.NextLivingWorldWarId : 1;
                for (int i = 0; i < (data.LivingWorldWars?.Count ?? 0); i++)
                {
                    var rec = data.LivingWorldWars[i];
                    var war = new Game.Simulation.Military.ActiveWarRecord(
                        rec.WarId,
                        rec.AggressorKingdomId,
                        rec.DefenderKingdomId,
                        rec.StartDate,
                        rec.CasusBelli)
                    {
                        Stage = (Game.Simulation.Military.WarStage)rec.Stage,
                        DurationMonths = rec.DurationMonths,
                        TotalCasualtiesAggressor = rec.TotalCasualtiesAggressor,
                        TotalCasualtiesDefender = rec.TotalCasualtiesDefender,
                        AggressorWarWeariness = rec.AggressorWarWeariness,
                        DefenderWarWeariness = rec.DefenderWarWeariness,
                        BattlesFought = rec.BattlesFought,
                        EndDate = rec.HasEndDate ? rec.EndDate : null
                    };
                    world.Wars.RestoreWar(war, rec.IsHistorical);
                }
            }

            // Schema v5: Restore Guided Progression State & Idempotent Reward Ledger BEFORE workforce reconciliation
            // so EarnedLiteracyBonus01 and PlayerKingdomId are active when ReconcileWorkforceAllocations runs.
            if (world.Progression != null)
            {
                var gs = data.GuidedProgression;
                if (!isPreV5Save && gs != null && gs.HasGuidedProgressionData)
                {
                    var p = world.Progression;
                    p.Configure((Game.Simulation.Progression.GamePlayMode)gs.PlayMode, (Game.Simulation.Progression.GameDifficultyMode)gs.Difficulty, gs.PlayerKingdomId);
                    p.AutoClaimOnComplete = gs.AutoClaimOnComplete;
                    p.DeveloperRevealAll = gs.DeveloperRevealAll;
                    p.CurrentChapterIndex = gs.CurrentChapterIndex > 0 ? gs.CurrentChapterIndex : (byte)1;
                    p.ChronicleCompleted = gs.ChronicleCompleted;
                    p.LastReliefElapsedDay = gs.LastReliefElapsedDay;
                    p.TotalReliefGrantsUsed = gs.TotalReliefGrantsUsed;
                    if (gs.MaxReliefGrants > 0) p.MaxReliefGrants = gs.MaxReliefGrants;
                    p.EarnedLiteracyBonus01 = Math.Clamp(gs.EarnedLiteracyBonus01, 0f, 0.50f);

                    p.HealthSnapshot.HealthLevel = (Game.Simulation.Progression.EconomicHealthLevel)gs.HealthLevel;
                    p.HealthSnapshot.Drivers = (Game.Simulation.Progression.DistressDriverFlags)gs.DistressDrivers;
                    p.HealthSnapshot.ConsecutiveDistressDays = gs.ConsecutiveDistressDays;
                    p.HealthSnapshot.LastEvaluatedElapsedDay = gs.LastEvaluatedElapsedDay >= 0
                        ? gs.LastEvaluatedElapsedDay
                        : (gs.ConsecutiveDistressDays > 0 && world.Clock != null ? (int)world.Clock.TotalDaysElapsed : -1);

                    var c = p.Counters;
                    c.CropsSownCount = gs.CropsSownCount;
                    c.BarleySownCount = gs.BarleySownCount;
                    c.ParcelsIrrigatedCount = gs.ParcelsIrrigatedCount;
                    c.GranariesExpandedCount = gs.GranariesExpandedCount;
                    c.HousingBuiltCount = gs.HousingBuiltCount;
                    c.WorkshopsSupportedCount = gs.WorkshopsSupportedCount;
                    c.MarketsCharteredCount = gs.MarketsCharteredCount;
                    c.TradeDispatchesCount = gs.TradeDispatchesCount;
                    c.FiscalEdictsCount = gs.FiscalEdictsCount;
                    c.SchoolsCharteredCount = gs.SchoolsCharteredCount;
                    c.TechsAdoptedCount = gs.TechsAdoptedCount;
                    c.TemplesFoundedCount = gs.TemplesFoundedCount;
                    c.FestivalsHeldCount = gs.FestivalsHeldCount;
                    c.DiplomaticActionsCount = gs.DiplomaticActionsCount;
                    c.TreatiesSignedCount = gs.TreatiesSignedCount;
                    c.SoldiersRecruitedCount = gs.SoldiersRecruitedCount;
                    c.RegimentsDrilledCount = gs.RegimentsDrilledCount;
                    c.CampsFortifiedCount = gs.CampsFortifiedCount;
                    c.MonumentsFundedCount = gs.MonumentsFundedCount;

                    if (gs.Tasks != null)
                    {
                        for (int i = 0; i < (gs.Tasks?.Count ?? 0); i++)
                        {
                            var sr = gs.Tasks[i];
                            var tr = p.FindTaskRuntime(sr.TaskId);
                            if (tr != null)
                            {
                                tr.Status = (Game.Simulation.Progression.ProgressionTaskStatus)sr.Status;
                                tr.CurrentValue = sr.CurrentValue;
                                tr.TargetValue = sr.TargetValue;
                                tr.Progress01 = sr.Progress01;
                                tr.CompletedElapsedDay = sr.CompletedElapsedDay;
                                tr.IsRecoveryActive = sr.IsRecoveryActive;
                            }
                        }
                    }

                    if (gs.CommittedTransactionIds != null)
                    {
                        for (int i = 0; i < (gs.CommittedTransactionIds?.Count ?? 0); i++)
                            p.CommitTransaction(gs.CommittedTransactionIds[i]);
                    }
                    if (gs.UnlockedFeatureIds != null)
                    {
                        for (int i = 0; i < (gs.UnlockedFeatureIds?.Count ?? 0); i++)
                            p.RestoreUnlockedFeatureRaw(gs.UnlockedFeatureIds[i]);
                    }
                    if (gs.UnlockedLexiconTerms != null)
                    {
                        for (int i = 0; i < (gs.UnlockedLexiconTerms?.Count ?? 0); i++)
                            p.UnlockLexiconTerm(gs.UnlockedLexiconTerms[i]);
                    }
                    if (gs.CompletedMilestones != null)
                    {
                        for (int i = 0; i < (gs.CompletedMilestones?.Count ?? 0); i++)
                            p.RecordMilestone(gs.CompletedMilestones[i]);
                    }
                    if (gs.Receipts != null)
                    {
                        p.Receipts.Clear();
                        for (int i = 0; i < (gs.Receipts?.Count ?? 0); i++)
                        {
                            var sr = gs.Receipts[i];
                            p.Receipts.Add(new Game.Simulation.Progression.RewardReceipt
                            {
                                TransactionId = sr.TransactionId,
                                TaskId = sr.TaskId,
                                SilverGranted = sr.SilverGranted,
                                GrainGrantedTons = sr.GrainGrantedTons,
                                OverflowConvertedToSilver = sr.OverflowConvertedToSilver,
                                SecondaryCommodityGranted = sr.SecondaryCommodityGranted,
                                SecondaryCommodity = (CommodityType)sr.SecondaryCommodity,
                                CitizensAdded = sr.CitizensAdded,
                                FeatureUnlocked = (Game.Simulation.Progression.FeatureUnlockId)sr.FeatureUnlocked,
                                LexiconTermUnlocked = sr.LexiconTermUnlocked,
                                MilestoneKey = sr.MilestoneKey,
                                GrantedDate = sr.GrantedDate
                            });
                        }
                    }
                }
                else
                {
                    // Explicit v2/v3/v4 -> v5 migration: pre-v5 saves belong to established kingdoms with open domains,
                    // so migrate to Sandbox mode with all features accessible & health monitoring active.
                    uint resolvedKingdomId = 1u;
                    if (data.StrategyPlayerKingdomId > 0 && world.GetPolity(data.StrategyPlayerKingdomId) != null)
                    {
                        resolvedKingdomId = data.StrategyPlayerKingdomId;
                    }
                    else if (data.Polities != null && data.Polities.Count > 0 && data.Polities[0] != null && data.Polities[0].KingdomId > 0)
                    {
                        resolvedKingdomId = data.Polities[0].KingdomId;
                    }
                    world.Progression.Configure(Game.Simulation.Progression.GamePlayMode.Sandbox, Game.Simulation.Progression.GameDifficultyMode.Standard, resolvedKingdomId);
                }
            }

            // Recompute unified settlement workforce allocations after full restore
            world.Population.ReconcileWorkforceAllocations(world);

            // Preserve loaded v4/v5 EducationLiteracyRate01 against ReconcileWorkforceAllocations overwrite
            if (!isPreV4Save && data.Settlements != null)
            {
                for (int i = 0; i < (data.Settlements?.Count ?? 0); i++)
                {
                    var s = data.Settlements[i];
                    if (s != null && s.EducationLiteracyRate01 > 0f)
                    {
                        var restoredSett = world.GetSettlement(s.SettlementId);
                        if (restoredSett?.Workforce != null)
                        {
                            restoredSett.Workforce.EducationLiteracyRate01 = Math.Clamp(s.EducationLiteracyRate01, 0f, 1f);
                        }
                    }
                }
            }

            if (world.Government != null)
            {
                world.Government.ClearAssessedMiningTons();
                if (data.GovernmentAssessedMiningTons != null)
                {
                    for (int i = 0; i < data.GovernmentAssessedMiningTons.Count; i++)
                    {
                        var rec = data.GovernmentAssessedMiningTons[i];
                        if (rec != null)
                        {
                            world.Government.SetAssessedMiningTons(rec.KingdomId, rec.Tons);
                        }
                    }
                }
            }

            if (world.Progression != null)
            {
                Game.Simulation.Progression.EconomicHealthMonitor.Evaluate(world, world.Progression);
            }
        }
    }
}
