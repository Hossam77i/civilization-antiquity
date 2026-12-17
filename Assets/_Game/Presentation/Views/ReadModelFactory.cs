using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Economy.Commerce;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.World;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Pure projection factory translating internal authoritative simulation state into
    /// immutable presentation-layer read models. Zero mutation of simulation state.
    /// </summary>
    public static class ReadModelFactory
    {
        public static PresentationSeason GetSeasonForMonth(int month)
        {
            if (month >= 1 && month <= 4) return PresentationSeason.AkhetInundation;
            if (month >= 5 && month <= 8) return PresentationSeason.PeretEmergenceSowing;
            return PresentationSeason.ShemuHarvestDry;
        }

        public static PresentationInundationPhase GetInundationPhase(int month)
        {
            if (month == 1 || month == 2) return PresentationInundationPhase.RisingFlood;
            if (month == 3) return PresentationInundationPhase.PeakInundation;
            if (month == 4) return PresentationInundationPhase.RecedingWaters;
            return PresentationInundationPhase.DryBasin;
        }

        public static SpecializationVisualType ResolveSpecializationVisual(UrbanSpecializationType specialization)
        {
            return specialization switch
            {
                UrbanSpecializationType.AgriculturalGranaryHub => SpecializationVisualType.AgriculturalVillage,
                UrbanSpecializationType.MiningAndSmeltingCenter => SpecializationVisualType.MiningSmeltingCenter,
                UrbanSpecializationType.IndustrialCraftsManufactory => SpecializationVisualType.MiningSmeltingCenter,
                UrbanSpecializationType.MaritimeHarborAndShipyard => SpecializationVisualType.MaritimeTradingPort,
                UrbanSpecializationType.FortifiedMilitaryGarrison => SpecializationVisualType.MilitaryFortressGarrison,
                UrbanSpecializationType.ScholarlyAndUniversityCenter => SpecializationVisualType.TempleSanctuaryCity,
                UrbanSpecializationType.CommercialFinancialEntrepôt => SpecializationVisualType.MaritimeTradingPort,
                UrbanSpecializationType.SacredTemplePilgrimageSite => SpecializationVisualType.TempleSanctuaryCity,
                UrbanSpecializationType.MedicalAndSanatoriumCenter => SpecializationVisualType.AdministrativeCenter,
                UrbanSpecializationType.CulturalAndTourismDestination => SpecializationVisualType.TempleSanctuaryCity,
                UrbanSpecializationType.AdministrativeCapitalCitadel => SpecializationVisualType.MetropolitanCapital,
                _ => SpecializationVisualType.AgriculturalVillage
            };
        }

        public static WorldReadModel CreateWorldReadModel(SimulationWorld world)
        {
            if (world == null) return null;

            uint totalSouls = 0;
            foreach (var s in world.Settlements) totalSouls += s.TotalPopulation;
            foreach (var f in world.Formations) totalSouls += f.TotalHeadcount;
            foreach (var flow in world.History.Migration.ActiveFlows)
            {
                if (flow.IsActive) totalSouls += flow.Headcount;
            }

            float globalGrain = 0f;
            float globalSilver = 0f;
            var kingdomIds = new List<uint>(world.Polities.Count);

            foreach (var p in world.Polities)
            {
                globalGrain += p.GranaryGrainTons;
                globalSilver += p.TreasurySilverDeben;
                kingdomIds.Add(p.KingdomId);
            }

            int activeWars = 0;
            if (world.Diplomacy != null)
            {
                for (int i = 0; i < world.Diplomacy.Relationships.Count; i++)
                {
                    if (world.Diplomacy.Relationships[i].AtWar) activeWars++;
                }
            }

            int activeOutbreaks = 0;
            if (world.Health != null)
            {
                foreach (var sh in world.Health.SettlementHealth.Values)
                {
                    for (int i = 0; i < sh.Outbreaks.Count; i++)
                    {
                        if (sh.Outbreaks[i].IsActive) activeOutbreaks++;
                    }
                }
            }

            var date = world.Clock.CurrentDate;

            return new WorldReadModel
            {
                CurrentDate = date,
                Season = GetSeasonForMonth(date.Month),
                InundationPhase = GetInundationPhase(date.Month),
                TotalWorldSouls = totalSouls,
                GlobalGrainStockTons = globalGrain,
                GlobalTreasurySilverDeben = globalSilver,
                ActivePolitiesCount = world.Polities.Count,
                ActiveWarsCount = activeWars,
                ActiveTradeRoutesCount = world.Trade?.Routes.Count ?? 0,
                ActiveOutbreaksCount = activeOutbreaks,
                ActiveMonumentsCount = world.Monuments?.Projects.Count ?? 0,
                ActiveKingdomIds = kingdomIds
            };
        }

        public static PolityReadModel CreatePolityReadModel(SimulationWorld world, uint kingdomId)
        {
            if (world == null) return null;
            var polity = world.GetPolity(kingdomId);
            if (polity == null) return null;

            var capital = world.GetSettlement(polity.CapitalSettlementId);
            string capName = capital != null ? capital.Name : "None";

            var polState = world.Politics?.GetPolityPolitics(kingdomId);
            var ruler = polState?.Ruler;

            float legitimacy = ruler != null ? ruler.CalculateCompositeLegitimacy() : 0.5f;
            float loyalty = polState != null ? polState.CalculateAverageFactionLoyalty() : 0.5f;
            float stability = Math.Clamp((legitimacy * 0.5f) + (loyalty * 0.5f), 0f, 1f);
            if (polState != null && (polState.Conflict.CivilWarActive || polState.Conflict.RebellionActive))
            {
                stability *= 0.3f;
            }

            uint totalArmed = 0;
            uint equippedWeapons = 0;
            int formationCount = 0;
            for (int i = 0; i < world.Formations.Count; i++)
            {
                var f = world.Formations[i];
                if (f.KingdomId == kingdomId)
                {
                    formationCount++;
                    totalArmed += f.TotalHeadcount;
                    equippedWeapons += f.EquippedWeaponsCount;
                }
            }

            float armamentRatio = totalArmed > 0 ? (float)equippedWeapons / totalArmed : 0f;

            uint kingdomPop = 0;
            foreach (var s in world.Settlements)
            {
                if (s.KingdomId == kingdomId) kingdomPop += s.TotalPopulation;
            }

            int activeTreaties = 0;
            int activeWars = 0;
            if (world.Diplomacy != null)
            {
                for (int i = 0; i < world.Diplomacy.Relationships.Count; i++)
                {
                    var rel = world.Diplomacy.Relationships[i];
                    if (rel.ActorIdA == kingdomId || rel.ActorIdB == kingdomId)
                    {
                        if (rel.AtWar) activeWars++;
                    }
                }
                for (int i = 0; i < world.Diplomacy.Treaties.Count; i++)
                {
                    var t = world.Diplomacy.Treaties[i];
                    if (t.SignatoryA == kingdomId || t.SignatoryB == kingdomId) activeTreaties++;
                }
            }

            return new PolityReadModel
            {
                KingdomId = kingdomId,
                Name = polity.Name,
                CapitalSettlementId = polity.CapitalSettlementId,
                CapitalSettlementName = capName,
                RoyalTreasurySilverDeben = polity.TreasurySilverDeben,
                GranaryGrainTons = polity.GranaryGrainTons,
                TotalPopulation = kingdomPop,
                RulerName = ruler != null ? ruler.Name : "Dynastic Regent",
                RulerAgeYears = ruler != null ? ruler.AgeYears : 35,
                CompositeLegitimacy = legitimacy,
                ExecutionCapability = ruler != null ? ruler.CalculateExecutionCapability(0.6f, loyalty) : 0.5f,
                AdministrativeSkill = ruler != null ? ruler.AdministrativeSkill : 0.5f,
                MilitaryCompetence = ruler != null ? ruler.MilitaryCompetence : 0.5f,
                DiplomaticFinesse = ruler != null ? ruler.DiplomaticFinesse : 0.5f,
                PoliticalStability = stability,
                AverageFactionLoyalty = loyalty,
                IsInCivilWar = polState?.Conflict.CivilWarActive ?? false,
                IsInRebellion = polState?.Conflict.RebellionActive ?? false,
                FactionCount = polState?.FactionCount ?? 0,
                FormationsCount = formationCount,
                TotalArmedPersonnel = totalArmed,
                AverageArmamentRatio = armamentRatio,
                ActiveTreatiesCount = activeTreaties,
                ActiveWarsCount = activeWars
            };
        }

        public static SettlementReadModel CreateSettlementReadModel(SimulationWorld world, uint settlementId)
        {
            if (world == null) return null;
            var settlement = world.GetSettlement(settlementId);
            if (settlement == null) return null;

            var municipality = world.Municipalities?.GetMunicipality(settlementId);
            var spec = municipality != null ? municipality.CurrentSpecialization : UrbanSpecializationType.UnspecializedTown;

            uint adultLabor = 0;
            uint craftsmen = 0;
            uint farmers = 0;
            var cohorts = settlement.Cohorts;
            for (int i = 0; i < cohorts.Count; i++)
            {
                var c = cohorts[i];
                if (c.Profession == Game.International.Labor.ProfessionCategory.BasicAgriculturalLabor) farmers += c.Headcount;
                else if (c.Profession == Game.International.Labor.ProfessionCategory.CraftMason ||
                         c.Profession == Game.International.Labor.ProfessionCategory.CraftMetallurgist ||
                         c.Profession == Game.International.Labor.ProfessionCategory.CraftCarpenter) craftsmen += c.Headcount;
                adultLabor += c.Headcount;
            }

            var sHealth = world.Health?.GetOrCreateSettlementHealth(settlementId);
            int activeOutbreaks = 0;
            bool quarantined = false;
            if (sHealth != null)
            {
                quarantined = sHealth.ActivePolicy == Game.Simulation.Health.EpidemicResponsePolicy.Quarantine;
                for (int i = 0; i < sHealth.Outbreaks.Count; i++)
                {
                    if (sHealth.Outbreaks[i].IsActive) activeOutbreaks++;
                }
            }

            float sanitation = municipality?.OverallSanitationIndex ?? 0.5f;
            float publicHealth = sHealth?.OverallHealthScore ?? 0.7f;

            var market = world.GetMarket(settlementId);
            float grainStock = 0f;
            float grainSpot = 1.0f;
            if (market != null && market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
            {
                grainStock = grainRec.CurrentStock;
                grainSpot = grainRec.LastSpotPrice;
            }

            int workshopCount = 0;
            float industrialOutput = 0f;
            for (int i = 0; i < world.Workshops.Count; i++)
            {
                var w = world.Workshops[i];
                if (w.SettlementId == settlementId)
                {
                    workshopCount++;
                    industrialOutput += w.LastWeeklyOutputUnits;
                }
            }

            int projectsCount = 0;
            if (world.Monuments != null)
            {
                for (int i = 0; i < world.Monuments.Projects.Count; i++)
                {
                    if (world.Monuments.Projects[i].SettlementId == settlementId) projectsCount++;
                }
            }

            uint garrison = 0;
            for (int i = 0; i < world.Formations.Count; i++)
            {
                if (world.Formations[i].SettlementId == settlementId) garrison += world.Formations[i].TotalHeadcount;
            }

            return new SettlementReadModel
            {
                SettlementId = settlementId,
                KingdomId = settlement.KingdomId,
                TerritoryId = settlement.TerritoryId,
                Name = settlement.Name,
                Specialization = ResolveSpecializationVisual(spec),
                TotalPopulation = settlement.TotalPopulation,
                AdultLaborersCount = adultLabor,
                MasterCraftsmenCount = craftsmen,
                FarmersCount = farmers,
                GarrisonPersonnelCount = garrison,
                PublicHealthScore = publicHealth,
                SanitationRating = sanitation,
                ActiveOutbreaksCount = activeOutbreaks,
                IsQuarantined = quarantined,
                GranaryGrainStockTons = grainStock,
                GrainSpotPriceDeben = grainSpot,
                ActiveWorkshopsCount = workshopCount,
                TotalIndustrialOutputUnits = industrialOutput,
                ActiveProjectsCount = projectsCount,
                AverageGrievance = 0.20f,
                AverageSatisfaction = 0.70f
            };
        }

        public static MarketReadModel CreateMarketReadModel(SimulationWorld world, uint settlementId)
        {
            if (world == null) return null;
            var market = world.GetMarket(settlementId);
            if (market == null) return null;

            var commList = new List<CommodityReadModel>(16);
            foreach (var rec in market.AllRecords)
            {
                commList.Add(new CommodityReadModel
                {
                    Commodity = rec.Commodity,
                    CommodityName = rec.Commodity.ToString(),
                    CurrentStock = rec.CurrentStock,
                    LastSpotPrice = rec.LastSpotPrice,
                    BaselinePrice = rec.BaselinePrice,
                    DailySupply = rec.DailySupply,
                    DailyDemand = rec.DailyDemand
                });
            }

            return new MarketReadModel
            {
                SettlementId = settlementId,
                TerritoryId = market.TerritoryId,
                Name = market.Name,
                TaxRate = market.TransactionTaxRate,
                SecurityRisk = market.SecurityRisk,
                StorageCapacityTons = market.StorageCapacityUnits,
                Commodities = commList
            };
        }

        public static IReadOnlyList<FormationReadModel> CreateFormationReadModels(SimulationWorld world, uint kingdomId)
        {
            if (world == null) return Array.Empty<FormationReadModel>();

            var list = new List<FormationReadModel>(world.Formations.Count);
            for (int i = 0; i < world.Formations.Count; i++)
            {
                var f = world.Formations[i];
                if (kingdomId == 0 || f.KingdomId == kingdomId)
                {
                    list.Add(new FormationReadModel
                    {
                        FormationId = f.FormationId,
                        KingdomId = f.KingdomId,
                        SettlementId = f.SettlementId,
                        Name = f.Name,
                        TotalHeadcount = f.TotalHeadcount,
                        EquippedWeaponsCount = f.EquippedWeaponsCount,
                        Morale = f.Morale,
                        Fatigue = f.Fatigue,
                        CombatPower = f.CalculateEffectiveCombatPower(),
                        IsFortified = f.SettlementId > 0
                    });
                }
            }
            return list;
        }

        public static IReadOnlyList<TradeRouteReadModel> CreateTradeRouteReadModels(SimulationWorld world)
        {
            if (world?.Trade == null) return Array.Empty<TradeRouteReadModel>();

            var routes = world.Trade.Routes;
            var list = new List<TradeRouteReadModel>(routes.Count);
            for (int i = 0; i < routes.Count; i++)
            {
                var r = routes[i];
                list.Add(new TradeRouteReadModel
                {
                    RouteId = r.RouteId,
                    SourceNodeId = r.OriginNodeId,
                    DestNodeId = r.DestinationNodeId,
                    DistanceKm = r.DistanceKm,
                    TransportModeName = r.PreferredTransport.ToString(),
                    SpeedKmPerDay = r.BaseSpeedKmPerDay,
                    LossRiskPer100Km = r.CostPerTonKm,
                    SecurityInsecurityFactor = r.InsecurityRisk,
                    CapacityTonsPerMonth = r.DailyCapacityTons * 30f
                });
            }
            return list;
        }

        public static IReadOnlyList<MonumentProjectReadModel> CreateMonumentProjectReadModels(SimulationWorld world, uint kingdomId = 0)
        {
            if (world?.Monuments == null) return Array.Empty<MonumentProjectReadModel>();

            var projs = world.Monuments.Projects;
            var list = new List<MonumentProjectReadModel>(projs.Count);
            for (int i = 0; i < projs.Count; i++)
            {
                var p = projs[i];
                if (kingdomId == 0 || p.KingdomId == kingdomId)
                {
                    list.Add(new MonumentProjectReadModel
                    {
                        ProjectId = p.ProjectId,
                        Name = p.Name,
                        Category = p.Category,
                        SpecificType = p.SpecificType,
                        KingdomId = p.KingdomId,
                        SettlementId = p.SettlementId,
                        CurrentPhase = p.CurrentPhase,
                        PhaseProgress = p.PhaseProgress,
                        TotalProgress = p.TotalProgress,
                        StructuralCondition = p.StructuralCondition,
                        StructuralQuality = p.StructuralQuality,
                        AllocatedBudgetDeben = p.AllocatedBudgetDeben,
                        SpentBudgetDeben = p.SpentBudgetDeben,
                        IsWonder = p.IsWonder,
                        HistoricalLayersCount = p.HistoricalLayers.Count,
                        RequiredEngineering = p.EngineeringRequirements
                    });
                }
            }
            return list;
        }

        public static IReadOnlyList<ChronicleEventReadModel> CreateChronicleEventReadModels(SimulationWorld world, int maxEvents = 50)
        {
            if (world?.Chronicle == null) return Array.Empty<ChronicleEventReadModel>();

            var all = world.Chronicle.AllRecords;
            int count = Math.Min(all.Count, maxEvents);
            var list = new List<ChronicleEventReadModel>(count);

            int startIndex = Math.Max(0, all.Count - maxEvents);
            for (int i = startIndex; i < all.Count; i++)
            {
                var r = all[i];
                list.Add(new ChronicleEventReadModel
                {
                    RecordId = r.RecordId,
                    AntecedentRecordId = r.ParentRecordId,
                    EventType = r.EventType,
                    PrimaryActorId = r.InitiatorKingdomId,
                    SecondaryActorId = r.TargetKingdomId,
                    TerritoryId = r.TerritoryId,
                    OccurrenceDate = r.OccurrenceDate,
                    SeverityTier = r.SeverityTier,
                    NarrativeSummary = r.NarrativeSummary
                });
            }
            return list;
        }

        public static IReadOnlyList<MacroArcReadModel> CreateMacroArcReadModels(SimulationWorld world)
        {
            if (world?.History == null) return Array.Empty<MacroArcReadModel>();

            var arcs = world.History.Arcs;
            var list = new List<MacroArcReadModel>(arcs.Count);
            for (int i = 0; i < arcs.Count; i++)
            {
                var a = arcs[i];
                list.Add(new MacroArcReadModel
                {
                    ArcId = a.ArcId,
                    ArcType = a.ArcType,
                    PrimaryPolityId = a.PrimaryPolityId,
                    PrimarySettlementId = a.PrimarySettlementId,
                    StartDate = a.StartDate,
                    EndDate = a.EndDate,
                    HistoricalSignificance = a.HistoricalSignificance,
                    NarrativeSummary = a.NarrativeSummary,
                    IsActive = a.IsActive,
                    MilestoneEventIds = a.KeyMilestoneEventIds
                });
            }
            return list;
        }
    }
}
