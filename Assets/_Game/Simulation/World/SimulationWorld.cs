using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Economy.Projects;
using Game.International.Aid;
using Game.International.Chronicle;
using Game.International.Intelligence;
using Game.International.Labor;
using Game.International.Research;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Agronomy;
using Game.Science;
using Game.Science.Engines;
using Game.Civics;
using Game.Simulation.Health;
using Game.Simulation.Culture;
using Game.Simulation.Hazards;
using Game.Simulation.Politics;
using Game.Simulation.Diplomacy;
using Game.Simulation.Trade;
using Game.Simulation.Monuments;
using Game.Simulation.History;
using Game.Time;
using NileSeason = Game.Time.NileSeason;

namespace Game.Simulation.World
{
    /// <summary>
    /// Master simulation world container coordinating world state, entities, and scheduler cadences.
    /// Decomposed into single-responsibility subsystem engines.
    /// Strictly deterministic and decoupled from Unity presentation APIs (zero UnityEngine references).
    /// </summary>
    public sealed class SimulationWorld
    {
        public TimeClock Clock { get; }
        public RandomStreamProvider RandomProvider { get; }
        public SimulationChronicle Chronicle { get; }

        // Subsystem Engines
        public HydrologyEngine Hydrology { get; }
        public AgricultureEngine Agriculture { get; }
        public AgronomyEngine Agronomy { get; }
        public ResourceEngine ResourcesEngine { get; }
        public CraftEngine CraftsEngine { get; }
        public MarketEngine MarketsEngine { get; }
        public LogisticsEngine Logistics { get; }
        public PopulationEngine Population { get; }
        public ResearchEngine Research { get; }
        public ScienceEngine Science { get; }
        public MilitaryEngine Military { get; }
        public GovernmentEngine Government { get; }
        public MunicipalEngine Municipalities { get; }
        public HealthEngine Health { get; }
        public CultureEngine Culture { get; }
        public HazardEngine Hazards { get; }
        public PoliticsEngine Politics { get; }
        public DiplomacyEngine Diplomacy { get; }
        public TradeNetworkEngine Trade { get; }
        public MonumentSystem Monuments { get; }
        public EmergentHistorySystem History { get; }
        public Game.Simulation.Governance.PlayerGovernanceSystem Governance { get; }
        public Game.Simulation.Strategy.StrategicStatecraftSystem Strategy { get; }
        public Game.Simulation.Geopolitics.MasterGeopoliticsSystem Geopolitics { get; }
        public Game.Simulation.Economy.MasterEconomySystem Economy { get; }
        public Game.Simulation.Society.MasterSocietySystem Society { get; }
        public Game.Simulation.Institutions.MasterInstitutionSystem StateInstitutions { get; }
        public Game.Simulation.Industry.MasterIndustrySystem Industry { get; }
        public Game.Simulation.Infrastructure.MasterInfrastructureSystem Infrastructure { get; }
        public Game.Simulation.Campaign.GrandCampaignEngine Campaign { get; }
        public Game.Simulation.Military.WarLifecycleCoordinator Wars { get; } = new();
        public Game.Simulation.Progression.GuidedProgressionState Progression { get; } = new();

        // Simulation Entity Collections
        private readonly Dictionary<uint, PolityState> _polities = new(8);
        private readonly List<PolityState> _politiesList = new(8);
        private readonly Dictionary<uint, SettlementState> _settlements = new(16);
        private readonly List<SettlementState> _settlementsList = new(16);
        private readonly List<FieldParcelState> _parcels = new(64);
        private readonly Dictionary<ushort, CropDefinition> _crops = new(16);
        private readonly Dictionary<uint, MarketState> _markets = new(16);
        private readonly List<MarketState> _marketsList = new(16);
        private readonly Dictionary<ushort, CraftDefinition> _crafts = new(32);
        private readonly List<Workshop> _workshops = new(32);
        private readonly List<Enterprise> _enterprises = new(16);
        private readonly List<ResourceDeposit> _resources = new(16);
        private readonly Dictionary<uint, ResourceDeposit> _resourcesById = new(16);
        private readonly List<ResourceExtractionJob> _extractionJobs = new(16);
        private readonly List<DemographicCohort> _cohorts = new(64);
        private readonly Dictionary<uint, DemographicCohort> _cohortsById = new(64);
        private readonly List<IndividualAgentState> _individualAgents = new(32);
        private readonly List<MilitaryFormation> _formations = new(16);
        private readonly List<ResearchProject> _researchProjects = new(16);
        private readonly List<TechnologyState> _technologies = new(32);
        private readonly List<AidMission> _aidMissions = new(8);
        private readonly List<StrategicDependencyRecord> _dependencies = new(16);
        private readonly List<ExpertContract> _expertContracts = new(16);
        private readonly List<ActiveTransitShipment> _activeShipments = new(32);
        private readonly List<GovernmentInstitution> _institutions = new(32);
        private readonly Dictionary<uint, GovernmentInstitution> _institutionsById = new(32);
        private readonly List<ProjectState> _publicProjects = new(16);
        private readonly Dictionary<ushort, ProjectDefinition> _projectDefinitions = new(16);
        private readonly Dictionary<uint, AgronomicVariety> _varieties = new(32);
        private readonly Dictionary<uint, LivestockBreed> _breeds = new(16);
        private readonly List<AgriculturalExperimentProject> _experimentProjects = new(16);
        private readonly List<AgriculturalKnowledgeRecord> _agriculturalKnowledge = new(32);

        // Stage 2.1-A Science Subsystem Collections
        private readonly List<ScientificObservation> _observations = new(64);
        private readonly List<ScientificHypothesis> _hypotheses = new(32);
        private readonly Dictionary<uint, ScientificHypothesis> _hypothesesById = new(32);
        private readonly List<ScientificKnowledge> _scientificKnowledge = new(32);
        private readonly Dictionary<uint, ScientificKnowledge> _scientificKnowledgeById = new(32);
        private readonly List<ScientificTechnique> _techniques = new(32);
        private readonly Dictionary<uint, ScientificTechnique> _techniquesById = new(32);
        private readonly List<Prototype> _prototypes = new(32);
        private readonly List<ValidationRecord> _validations = new(32);
        private readonly List<ResearchInstitution> _researchInstitutions = new(16);
        private readonly Dictionary<uint, ResearchInstitution> _researchInstitutionsById = new(16);
        private readonly List<ResearchExperiment> _experiments = new(16);
        private readonly Dictionary<uint, IndividualAgentState> _individualAgentsById = new(32);

        // Stage 2.1-B Material Synthesis Collections
        private readonly List<Game.Science.Materials.MaterialBatch> _materialBatches = new(32);
        private readonly Dictionary<uint, Game.Science.Materials.MaterialBatch> _materialBatchesById = new(32);

        // Public read-only accessors
        public IReadOnlyList<PolityState> Polities => _politiesList;
        public IReadOnlyList<SettlementState> Settlements => _settlementsList;
        public Dictionary<uint, SettlementState> SettlementsMap => _settlements;
        public Dictionary<uint, MarketState> MarketsMap => _markets;
        public Dictionary<uint, PolityState> PolitiesMap => _polities;
        public IList<FieldParcelState> Parcels => _parcels;
        public IReadOnlyDictionary<ushort, CropDefinition> Crops => _crops;
        public IDictionary<uint, AgronomicVariety> Varieties => _varieties;
        public IDictionary<uint, LivestockBreed> Breeds => _breeds;
        public IList<AgriculturalExperimentProject> ExperimentProjects => _experimentProjects;
        public IList<AgriculturalKnowledgeRecord> AgriculturalKnowledge => _agriculturalKnowledge;
        public IList<ScientificObservation> Observations => _observations;
        public IList<ScientificHypothesis> Hypotheses => _hypotheses;
        public IList<ScientificKnowledge> ScientificKnowledge => _scientificKnowledge;
        public IList<ScientificTechnique> Techniques => _techniques;
        public IList<Prototype> Prototypes => _prototypes;
        public IList<ValidationRecord> Validations => _validations;
        public IList<ResearchInstitution> ResearchInstitutions => _researchInstitutions;
        public IList<ResearchExperiment> Experiments => _experiments;
        public IList<Game.Science.Materials.MaterialBatch> MaterialBatches => _materialBatches;
        public Game.Science.Problems.ProblemQueue Problems => Science.ProblemQueue;
        public IReadOnlyCollection<MarketState> Markets => _markets.Values;
        public IList<MarketState> MarketsList => _marketsList;
        public IReadOnlyCollection<CraftDefinition> Crafts => _crafts.Values;
        public IList<Workshop> Workshops => _workshops;
        public IList<Enterprise> Enterprises => _enterprises;
        public IList<ResourceDeposit> Resources => _resources;
        public IList<ResourceExtractionJob> ExtractionJobs => _extractionJobs;
        public IList<DemographicCohort> Cohorts => _cohorts;
        public IList<IndividualAgentState> IndividualAgents => _individualAgents;
        public IList<MilitaryFormation> Formations => _formations;
        public IList<ResearchProject> ResearchProjects => _researchProjects;
        public IList<TechnologyState> Technologies => _technologies;
        public IReadOnlyList<Game.Science.Validation.ValidatedProcess> ValidatedProcesses => Science.TechnologyValidation.ValidatedProcesses;
        public IReadOnlyList<Game.Science.Technology.StandardProcess> StandardProcesses => Science.TechnologyValidation.StandardProcesses;
        public IReadOnlyList<Game.Science.Technology.Technology> ValidatedTechnologies => Science.TechnologyValidation.Technologies;
        public IReadOnlyList<Game.Science.Retooling.WorkshopRetoolingProject> RetoolingProjects => Science.Retooling.Projects;
        public IReadOnlyList<Game.Science.Retooling.ProductionCapability> ProductionCapabilities => Science.Retooling.Capabilities;
        public IReadOnlyList<Game.Science.Economics.EconomicAdoption> EconomicAdoptions => Science.EconomicAdoption.Adoptions;
        public IReadOnlyList<Game.Science.Economics.InvestmentOpportunity> InvestmentOpportunities => Science.EconomicAdoption.Opportunities;
        public Game.Science.Knowledge.KnowledgeRepository KnowledgeRepository => Science.KnowledgeRepository;
        public IReadOnlyList<Game.Science.Knowledge.KnowledgeDefinition> KnowledgeDefinitions => Science.KnowledgeRepository.Definitions;
        public IReadOnlyList<Game.Science.Knowledge.KnowledgeHolding> KnowledgeHoldings => Science.KnowledgeRepository.Holdings;
        public IReadOnlyList<Game.Science.Knowledge.CodifiedKnowledgeArtifact> CodifiedArtifacts => Science.KnowledgeRepository.Artifacts;
        public Game.Science.Knowledge.KnowledgeNetworkGraph KnowledgeNetwork => Science.KnowledgeRepository.Network;
        public Game.Science.Knowledge.TranslationEngine TranslationEngine => Science.KnowledgeRepository.Translation;
        public Game.Science.Knowledge.KnowledgeDiffusionEngine KnowledgeDiffusion => Science.KnowledgeRepository.Diffusion;
        public Game.Science.Knowledge.KnowledgeLifecycleEngine KnowledgeLifecycle => Science.KnowledgeRepository.Lifecycle;
        public IList<AidMission> AidMissions => _aidMissions;
        public IList<StrategicDependencyRecord> StrategicDependencies => _dependencies;
        public IList<ExpertContract> ExpertContracts => _expertContracts;
        public IList<ActiveTransitShipment> ActiveShipments => _activeShipments;
        public IList<GovernmentInstitution> Institutions => _institutions;
        public IList<ProjectState> PublicProjects => _publicProjects;
        public IReadOnlyDictionary<ushort, ProjectDefinition> ProjectDefinitions => _projectDefinitions;

        public SimulationWorld(ulong rootSeed, HistoricalDate initialDate, HydrologyPolicy hydrologyPolicy = null)
        {
            Clock = new TimeClock(initialDate, SimulationSpeed.Paused);
            RandomProvider = new RandomStreamProvider(rootSeed);
            Chronicle = new SimulationChronicle(1);

            Hydrology = new HydrologyEngine(hydrologyPolicy);
            Agriculture = new AgricultureEngine();
            Agronomy = new AgronomyEngine();
            ResourcesEngine = new ResourceEngine();
            CraftsEngine = new CraftEngine();
            MarketsEngine = new MarketEngine();
            Logistics = new LogisticsEngine();
            Population = new PopulationEngine();
            Research = new ResearchEngine();
            Science = new ScienceEngine();
            Science.Observations.AttachSink(_observations);
            Military = new MilitaryEngine();
            Government = new GovernmentEngine();
            Municipalities = new MunicipalEngine();
            Health = new HealthEngine();
            Culture = new CultureEngine();
            Hazards = new HazardEngine();
            Politics = new PoliticsEngine();
            Diplomacy = new DiplomacyEngine();
            Trade = new TradeNetworkEngine();
            Monuments = new MonumentSystem();
            History = new EmergentHistorySystem();
            Governance = new Game.Simulation.Governance.PlayerGovernanceSystem(1);
            Strategy = new Game.Simulation.Strategy.StrategicStatecraftSystem(this);
            Geopolitics = new Game.Simulation.Geopolitics.MasterGeopoliticsSystem(this);
            Economy = new Game.Simulation.Economy.MasterEconomySystem(this);
            Society = new Game.Simulation.Society.MasterSocietySystem(this);
            StateInstitutions = new Game.Simulation.Institutions.MasterInstitutionSystem(this);
            Industry = new Game.Simulation.Industry.MasterIndustrySystem(this);
            Infrastructure = new Game.Simulation.Infrastructure.MasterInfrastructureSystem(this);
            Campaign = new Game.Simulation.Campaign.GrandCampaignEngine(this);
        }

        #region Registration & State Management

        public void AddPolity(PolityState polity)
        {
            if (polity == null) return;
            if (!_polities.ContainsKey(polity.KingdomId))
            {
                _politiesList.Add(polity);
            }
            _polities[polity.KingdomId] = polity;

            if (Politics.GetPolityPolitics(polity.KingdomId) == null)
            {
                var ruler = new RulerState(
                    agentId: polity.KingdomId * 100 + 1,
                    kingdomId: polity.KingdomId,
                    name: $"Sovereign of {polity.Name}",
                    dynastyId: polity.KingdomId,
                    initialAge: 32,
                    initialHealth: 1.0f);

                var polState = new PolityPoliticalState(polity.KingdomId, ruler, polity.Structure);

                // Add standard historical factions
                var courtFaction = new PoliticalFaction(1, polity.KingdomId, "Court Aristocracy", FactionType.CourtAristocracy, ruler.AgentId, 0.70f, 0.85f);
                courtFaction.AddMemberGroup(SocialGroupType.AristocraticLandowners, 0.80f);
                courtFaction.AddMemberGroup(SocialGroupType.AdministrativeScribes, 0.20f);
                polState.AddFaction(courtFaction);

                var templeFaction = new PoliticalFaction(2, polity.KingdomId, "Temple Priesthood", FactionType.TemplePriesthood, 201, 0.80f, 0.75f);
                templeFaction.AddMemberGroup(SocialGroupType.PriesthoodClergy, 0.90f);
                polState.AddFaction(templeFaction);

                var militaryFaction = new PoliticalFaction(3, polity.KingdomId, "Chariot & Military Command", FactionType.MilitaryJunta, 301, 0.75f, 0.70f);
                militaryFaction.AddMemberGroup(SocialGroupType.MilitaryWarriors, 0.85f);
                polState.AddFaction(militaryFaction);

                var merchantFaction = new PoliticalFaction(4, polity.KingdomId, "Merchant Guild Syndicate", FactionType.MerchantGuild, 401, 0.60f, 0.65f);
                merchantFaction.AddMemberGroup(SocialGroupType.MercantileTraders, 0.70f);
                merchantFaction.AddMemberGroup(SocialGroupType.UrbanArtisans, 0.30f);
                polState.AddFaction(merchantFaction);

                // Add standard offices
                polState.AddOffice(new PoliticalOffice(1, polity.KingdomId, PoliticalOfficeType.SovereignRuler, "Sovereign Ruler", 50f));
                polState.AddOffice(new PoliticalOffice(2, polity.KingdomId, PoliticalOfficeType.ChiefVizier, "Chief Vizier", 20f));
                polState.AddOffice(new PoliticalOffice(3, polity.KingdomId, PoliticalOfficeType.HighPriest, "High Priest", 20f));
                polState.AddOffice(new PoliticalOffice(4, polity.KingdomId, PoliticalOfficeType.GeneralissimoCommander, "Generalissimo", 25f));
                polState.AddOffice(new PoliticalOffice(5, polity.KingdomId, PoliticalOfficeType.RoyalTreasurer, "Royal Treasurer", 15f));

                polState.FindOffice(PoliticalOfficeType.SovereignRuler)?.Appoint(ruler.AgentId, courtFaction.FactionId);
                polState.FindOffice(PoliticalOfficeType.ChiefVizier)?.Appoint(202, courtFaction.FactionId);
                polState.FindOffice(PoliticalOfficeType.HighPriest)?.Appoint(201, templeFaction.FactionId);
                polState.FindOffice(PoliticalOfficeType.GeneralissimoCommander)?.Appoint(301, militaryFaction.FactionId);

                // Add institutions
                var courtInst = new PoliticalInstitution(1, polity.KingdomId, "Royal Court", PoliticalInstitutionType.RoyalCourt, 7);
                courtInst.AddMember(ruler.AgentId);
                courtInst.AddMember(202);
                courtInst.AddMember(301);
                polState.AddInstitution(courtInst);

                var councilInst = new PoliticalInstitution(2, polity.KingdomId, "Council of Elders", PoliticalInstitutionType.CouncilOfElders, 30);
                councilInst.AddMember(ruler.AgentId);
                councilInst.AddMember(201);
                councilInst.AddMember(202);
                polState.AddInstitution(councilInst);

                // Add heir to succession
                var heir = new SuccessionCandidate(
                    agentId: polity.KingdomId * 100 + 2,
                    name: $"Crown Prince of {polity.Name}",
                    dynastyId: polity.KingdomId,
                    ageYears: 14,
                    claimStrength: 0.95f,
                    backingFactionId: courtFaction.FactionId,
                    prestige: 0.75f);
                polState.Succession.AddCandidate(heir);
                polState.Succession.DesignatedHeirAgentId = heir.AgentId;

                Politics.RegisterPolityPolitics(polState);
            }
        }

        public void AddSettlement(SettlementState settlement)
        {
            if (settlement == null) return;
            if (!_settlements.ContainsKey(settlement.SettlementId))
            {
                _settlementsList.Add(settlement);
            }
            _settlements[settlement.SettlementId] = settlement;

            bool isGuidedCapital = Progression != null && Progression.IsGuidedChronicle && settlement.SettlementId == 1;

            if (!Municipalities.TryGetMunicipality(settlement.SettlementId, out _))
            {
                var muni = new MunicipalityState(settlement.SettlementId, settlement.KingdomId, settlement.Name);
                Municipalities.RegisterMunicipality(muni);

                uint pop = settlement.TotalPopulation;
                uint residentialCapacity = Math.Max(pop, 500u);
                float waterCapacity = Math.Max((residentialCapacity * 0.03f) + 100f, 500f);

                if (!isGuidedCapital)
                {
                    Municipalities.CreateDistrict(settlement.SettlementId, $"{settlement.Name} Residential", UrbanDistrictType.Residential, 1, residentialCapacity);
                    Municipalities.CreateDistrict(settlement.SettlementId, $"{settlement.Name} Market Quarter", UrbanDistrictType.MarketSquare, 1);
                }
                Municipalities.ErectInfrastructure(settlement.SettlementId, $"{settlement.Name} Wells & Cisterns", InfrastructureType.AqueductCisternSystem, 1, waterCapacity);
                Municipalities.ErectInfrastructure(settlement.SettlementId, $"{settlement.Name} Granary Silos", InfrastructureType.GranarySiloComplex, 1);
                Municipalities.ErectInfrastructure(settlement.SettlementId, $"{settlement.Name} Drainage Conduits", InfrastructureType.DrainageCanalLatrines, 1);
                muni.MunicipalTreasuryDeben = 100f;
                muni.RecalculateCapacities(pop, settlement.Workshops.Count);
            }

            if (!Health.SettlementHealth.TryGetValue(settlement.SettlementId, out _))
            {
                var sHealth = Health.GetOrCreateSettlementHealth(settlement.SettlementId);
                var sanctuary = new MedicalInstitution(
                    Health.NextInstitutionId++,
                    settlement.SettlementId,
                    $"{settlement.Name} Healing Sanctuary",
                    MedicalInstitutionType.TempleHealingSanctuary,
                    tier: 1,
                    bedCapacity: Math.Max(20u, settlement.TotalPopulation / 50u),
                    physicianHeadcount: Math.Max(2u, settlement.TotalPopulation / 500u),
                    physicianSkill: 1.2f,
                    maintenanceDeben: isGuidedCapital ? 0.5f : 2.0f);
                Health.RegisterInstitution(sanctuary);
                Health.DistributeRemedy(settlement.SettlementId, RemedyDefinition.WillowBarkInfusionId, 25.0f);
                Health.DistributeRemedy(settlement.SettlementId, RemedyDefinition.AntisepticHoneyMyrrhWashId, 15.0f);
            }

            if (!Culture.SettlementCulture.TryGetValue(settlement.SettlementId, out _))
            {
                var sCulture = Culture.GetOrCreateSettlementCulture(settlement.SettlementId);
                if (settlement.SettlementId == 1)
                {
                    if (isGuidedCapital)
                    {
                        // Young Waset starts as a modest village without Sandbox Karnak sanctuary/pylons so Ch 8 temple founding is earned
                        sCulture.SetElementAdoption(CulturalElement.AmunRaSolarRitualsId, 0.60f);
                        sCulture.SetElementAdoption(CulturalElement.NiloticBreadAndBeerCuisineId, 0.80f);
                    }
                    else
                    {
                        sCulture.SetElementAdoption(CulturalElement.AmunRaSolarRitualsId, 0.80f);
                        sCulture.SetElementAdoption(CulturalElement.ThebanMonumentalAshlarId, 0.70f);
                        sCulture.SetElementAdoption(CulturalElement.NiloticBreadAndBeerCuisineId, 0.90f);
                        sCulture.AddInstitution(new CulturalInstitution(
                            Culture.NextInstitutionId++,
                            settlement.SettlementId,
                            $"{settlement.Name} Great Amun Sanctuary",
                            CulturalInstitutionType.SacredTempleComplex,
                            tier: 2,
                            primaryElementId: CulturalElement.AmunRaSolarRitualsId));
                        sCulture.AddAttraction(new TourismAttraction(
                            Culture.NextAttractionId++,
                            settlement.SettlementId,
                            $"{settlement.Name} Karnak Temple Pylons",
                            AttractionType.MonumentalArchitecture,
                            baseAttractiveness: 80f));
                    }
                }
                else if (settlement.SettlementId == 3)
                {
                    sCulture.PrimaryLanguageId = LanguageDefinition.ByblianPhoenicianId;
                    sCulture.SetElementAdoption(CulturalElement.PhoenicianCedarShipwrightryId, 0.85f);
                    sCulture.SetElementAdoption(CulturalElement.CanaanitePurpleDyeingId, 0.75f);
                    sCulture.AddInstitution(new CulturalInstitution(
                        Culture.NextInstitutionId++,
                        settlement.SettlementId,
                        $"{settlement.Name} Baalat Gebal Sanctuary",
                        CulturalInstitutionType.SacredTempleComplex,
                        tier: 1,
                        primaryElementId: CulturalElement.PhoenicianCedarShipwrightryId));
                    sCulture.AddAttraction(new TourismAttraction(
                        Culture.NextAttractionId++,
                        settlement.SettlementId,
                        $"{settlement.Name} Phoenician Harbor Mole",
                        AttractionType.HistoricBazaarQuarter,
                        baseAttractiveness: 65f));
                }
                else
                {
                    sCulture.SetElementAdoption(CulturalElement.NiloticBreadAndBeerCuisineId, 0.60f);
                }
            }

            if (!Hazards.TerritoryProfiles.TryGetValue(settlement.TerritoryId, out _))
            {
                var profile = Hazards.GetOrCreateTerritoryProfile(settlement.TerritoryId);
                if (settlement.SettlementId == 1 || settlement.SettlementId == 2)
                {
                    profile.FloodVulnerability = 0.40f;
                    profile.DroughtVulnerability = 0.30f;
                    profile.PreparednessMitigation = 0.25f;
                }
                else if (settlement.SettlementId == 3)
                {
                    profile.SeismicVulnerability = 0.45f;
                    profile.StormVulnerability = 0.50f;
                }
                else if (settlement.SettlementId == 4)
                {
                    profile.FlashFloodVulnerability = 0.55f;
                    profile.DroughtVulnerability = 0.60f;
                }
            }
        }

        public void AddParcel(FieldParcelState parcel) => _parcels.Add(parcel);
        public void RegisterCrop(CropDefinition crop) => _crops[crop.CropId] = crop;

        public void AddMarket(MarketState market)
        {
            _markets[market.MarketId] = market;
            if (!_marketsList.Contains(market))
                _marketsList.Add(market);
        }

        public void RegisterCraft(CraftDefinition craft) => _crafts[craft.CraftId] = craft;
        public void AddWorkshop(Workshop workshop) => _workshops.Add(workshop);
        public void AddEnterprise(Enterprise enterprise) => _enterprises.Add(enterprise);

        public void AddResource(ResourceDeposit resource)
        {
            _resources.Add(resource);
            _resourcesById[resource.DepositId] = resource;
        }

        public void AddExtractionJob(ResourceExtractionJob job) => _extractionJobs.Add(job);

        public void AddCohort(DemographicCohort cohort)
        {
            _cohorts.Add(cohort);
            _cohortsById[cohort.CohortId] = cohort;
        }

        public void AddIndividualAgent(IndividualAgentState agent)
        {
            if (agent == null) return;
            _individualAgents.Add(agent);
            _individualAgentsById[agent.AgentId] = agent;
        }

        public IndividualAgentState GetIndividualAgent(uint agentId)
        {
            if (_individualAgentsById.TryGetValue(agentId, out var agent))
                return agent;

            for (int i = 0; i < _individualAgents.Count; i++)
            {
                if (_individualAgents[i].AgentId == agentId) return _individualAgents[i];
            }
            return null;
        }
        public void AddFormation(MilitaryFormation formation) => _formations.Add(formation);

        // Stage 2.2 Military Registration & Query Methods
        public void RegisterMilitaryOfficer(MilitaryOfficer officer) => Military.RegisterOfficer(officer);
        public MilitaryOfficer GetMilitaryOfficer(uint officerId) => Military.GetOfficer(officerId);
        public void RegisterMilitaryCommandNode(MilitaryCommandNode node) => Military.RegisterCommandNode(node);
        public MilitaryCommandNode GetMilitaryCommandNode(uint nodeId) => Military.GetCommandNode(nodeId);
        public void RegisterMilitaryAcademy(MilitaryAcademy academy) => Military.RegisterAcademy(academy);
        public MilitaryAcademy GetMilitaryAcademy(uint academyId) => Military.GetAcademy(academyId);
        public void RegisterMilitarySupplyDepot(MilitarySupplyDepot depot) => Military.RegisterSupplyDepot(depot);
        public MilitarySupplyDepot GetMilitarySupplyDepot(uint depotId) => Military.GetSupplyDepot(depotId);
        public void InitiateBattle(TacticalBattle battle) => Military.InitiateBattle(battle);

        // Stage 2.3 Municipal Registration & Query Methods
        public void RegisterMunicipality(MunicipalityState municipality) => Municipalities.RegisterMunicipality(municipality);
        public MunicipalityState GetMunicipality(uint settlementId) => Municipalities.GetMunicipality(settlementId);
        public UrbanDistrict CreateUrbanDistrict(uint settlementId, string name, UrbanDistrictType type, byte level = 1, uint housingCapacity = 0, float maintenanceDeben = 1.0f)
            => Municipalities.CreateDistrict(settlementId, name, type, level, housingCapacity, maintenanceDeben);
        public MunicipalInfrastructure ErectMunicipalInfrastructure(uint settlementId, string name, InfrastructureType type, byte tier = 1, float capacity = 0f, float maintenance = 0f)
            => Municipalities.ErectInfrastructure(settlementId, name, type, tier, capacity, maintenance);

        // Stage 2.4 Public Health Registration & Query Methods
        public void RegisterMedicalInstitution(MedicalInstitution institution) => Health.RegisterInstitution(institution);
        public DiseaseOutbreakState DeclareEpidemicOutbreak(uint settlementId, uint diseaseId, uint initialExposed) => Health.DeclareOutbreak(settlementId, diseaseId, initialExposed);
        public void EnactEpidemicResponse(uint settlementId, EpidemicResponsePolicy policy, ushort durationDays) => Health.EnactPolicy(settlementId, policy, durationDays);
        public void DistributePharmaceuticalRemedy(uint settlementId, uint remedyId, float doses) => Health.DistributeRemedy(settlementId, remedyId, doses);
        public SettlementHealthState GetSettlementHealth(uint settlementId) => Health.GetOrCreateSettlementHealth(settlementId);

        public void AddResearchProject(ResearchProject project) => _researchProjects.Add(project);
        public void AddTechnology(TechnologyState tech) => _technologies.Add(tech);
        public void AddAidMission(AidMission mission) => _aidMissions.Add(mission);
        public void AddStrategicDependency(StrategicDependencyRecord dep) => _dependencies.Add(dep);
        public void AddExpertContract(ExpertContract contract) => _expertContracts.Add(contract);
        public void AddShipment(ActiveTransitShipment shipment) => _activeShipments.Add(shipment);

        public void RegisterVariety(AgronomicVariety variety) => _varieties[variety.VarietyId] = variety;
        public void RegisterBreed(LivestockBreed breed) => _breeds[breed.BreedId] = breed;
        public void AddExperimentProject(AgriculturalExperimentProject project) => _experimentProjects.Add(project);
        public void AddAgriculturalKnowledge(AgriculturalKnowledgeRecord record) => _agriculturalKnowledge.Add(record);

        // Stage 2.1-A Registration Methods
        public void AddObservation(ScientificObservation obs)
        {
            if (obs == null) return;
            for (int i = 0; i < _observations.Count; i++)
            {
                if (_observations[i].ObservationId == obs.ObservationId) return;
            }
            _observations.Add(obs);
        }

        public void AddHypothesis(ScientificHypothesis hyp)
        {
            if (hyp == null) return;
            _hypotheses.Add(hyp);
            _hypothesesById[hyp.HypothesisId] = hyp;
        }

        public void AddScientificKnowledge(ScientificKnowledge k)
        {
            if (k == null) return;
            _scientificKnowledge.Add(k);
            _scientificKnowledgeById[k.KnowledgeId] = k;
        }

        public void AddTechnique(ScientificTechnique t)
        {
            if (t == null) return;
            _techniques.Add(t);
            _techniquesById[t.TechniqueId] = t;
        }

        public void AddPrototype(Prototype p)
        {
            if (p != null) _prototypes.Add(p);
        }

        public void AddValidationRecord(ValidationRecord v)
        {
            if (v != null) _validations.Add(v);
        }

        public void AddResearchInstitution(ResearchInstitution inst)
        {
            if (inst == null) return;
            _researchInstitutions.Add(inst);
            _researchInstitutionsById[inst.InstitutionId] = inst;
        }

        public void AddExperiment(ResearchExperiment exp)
        {
            if (exp != null) _experiments.Add(exp);
        }

        public void AddValidatedProcess(Game.Science.Validation.ValidatedProcess process)
        {
            Science.TechnologyValidation.RegisterRestoredEntity(process);
        }

        public void AddStandardProcess(Game.Science.Technology.StandardProcess standard)
        {
            Science.TechnologyValidation.RegisterRestoredEntity(standard);
        }

        public void AddValidatedTechnology(Game.Science.Technology.Technology tech)
        {
            Science.TechnologyValidation.RegisterRestoredEntity(tech);
        }

        public void AddRetoolingProject(Game.Science.Retooling.WorkshopRetoolingProject project)
        {
            if (project == null) return;
            for (int w = 0; w < _workshops.Count; w++)
            {
                if (_workshops[w].WorkshopId == project.WorkshopId)
                {
                    _workshops[w].ActiveRetoolingProjectId = project.RetoolingProjectId;
                    break;
                }
            }
        }

        public void AddProductionCapability(Game.Science.Retooling.ProductionCapability capability)
        {
            if (capability == null) return;
            Science.Retooling.RegisterProductionCapability(capability);
            for (int w = 0; w < _workshops.Count; w++)
            {
                if (_workshops[w].WorkshopId == capability.WorkshopId)
                {
                    _workshops[w].AddProductionCapability(capability);
                    break;
                }
            }
        }

        public void AddEconomicAdoption(Game.Science.Economics.EconomicAdoption adoption)
        {
            if (adoption == null) return;
            Science.EconomicAdoption.RegisterAdoption(adoption);
        }

        public void AddInvestmentOpportunity(Game.Science.Economics.InvestmentOpportunity opportunity)
        {
            if (opportunity == null) return;
            Science.EconomicAdoption.RegisterOpportunity(opportunity);
        }

        public void AddKnowledgeDefinition(Game.Science.Knowledge.KnowledgeDefinition def)
        {
            if (def == null) return;
            Science.KnowledgeRepository.RegisterDefinition(def);
        }

        public void AddKnowledgeHolding(Game.Science.Knowledge.KnowledgeHolding holding)
        {
            if (holding == null) return;
            Science.KnowledgeRepository.RegisterHolding(holding);
        }

        public void AddCodifiedArtifact(Game.Science.Knowledge.CodifiedKnowledgeArtifact artifact)
        {
            if (artifact == null) return;
            Science.KnowledgeRepository.RegisterArtifact(artifact);
        }

        public void AddMaterialBatch(Game.Science.Materials.MaterialBatch batch)
        {
            if (batch == null) return;
            _materialBatches.Add(batch);
            _materialBatchesById[batch.BatchId] = batch;
        }

        public Game.Science.Materials.MaterialBatch GetMaterialBatch(uint batchId) => _materialBatchesById.TryGetValue(batchId, out var b) ? b : null;

        public void AddInstitution(GovernmentInstitution institution)
        {
            if (institution == null) return;
            _institutions.Add(institution);
            _institutionsById[institution.InstitutionId] = institution;
            if (_polities.TryGetValue(institution.KingdomId, out var polity))
            {
                polity.AddInstitution(institution.InstitutionId);
            }
        }

        public void AddProject(ProjectState project) => _publicProjects.Add(project);
        public void RegisterProjectDefinition(ProjectDefinition def) => _projectDefinitions[def.DefinitionId] = def;

        public PolityState GetPolity(uint kingdomId) => _polities.TryGetValue(kingdomId, out var p) ? p : null;
        public SettlementState GetSettlement(uint settlementId) => _settlements.TryGetValue(settlementId, out var s) ? s : null;
        public MarketState GetMarket(uint marketId) => _markets.TryGetValue(marketId, out var m) ? m : null;
        public GovernmentInstitution GetInstitution(uint institutionId) => _institutionsById.TryGetValue(institutionId, out var inst) ? inst : null;
        public SettlementCultureState GetSettlementCulture(uint settlementId) => Culture.GetOrCreateSettlementCulture(settlementId);
        public PolityPoliticalState GetPolityPolitics(uint kingdomId) => Politics.GetPolityPolitics(kingdomId);
        public ActiveDisasterEvent TriggerNaturalDisaster(HazardType type, HazardMagnitudeTier magnitude, uint settlementId) =>
            Hazards.TriggerDisaster(type, magnitude, GetSettlement(settlementId), Municipalities.GetMunicipality(settlementId), GetMarket(settlementId), _parcels, Health, Culture, Science, Clock.CurrentDate, Chronicle);

        public void Clear() => ClearAll();

        public void ClearAll()
        {
            _polities.Clear();
            _politiesList.Clear();
            _settlements.Clear();
            _settlementsList.Clear();
            _parcels.Clear();
            _crops.Clear();
            _markets.Clear();
            _marketsList.Clear();
            _crafts.Clear();
            _workshops.Clear();
            _enterprises.Clear();
            _resources.Clear();
            _resourcesById.Clear();
            _extractionJobs.Clear();
            _cohorts.Clear();
            _cohortsById.Clear();
            _individualAgents.Clear();
            _formations.Clear();
            _researchProjects.Clear();
            _technologies.Clear();
            _aidMissions.Clear();
            _dependencies.Clear();
            _expertContracts.Clear();
            _activeShipments.Clear();
            _institutions.Clear();
            _institutionsById.Clear();
            _publicProjects.Clear();
            _projectDefinitions.Clear();
            _varieties.Clear();
            _breeds.Clear();
            _experimentProjects.Clear();
            _agriculturalKnowledge.Clear();
            _observations.Clear();
            _hypotheses.Clear();
            _hypothesesById.Clear();
            _scientificKnowledge.Clear();
            _scientificKnowledgeById.Clear();
            _techniques.Clear();
            _techniquesById.Clear();
            _prototypes.Clear();
            _validations.Clear();
            _researchInstitutions.Clear();
            _researchInstitutionsById.Clear();
            _experiments.Clear();
            _individualAgentsById.Clear();
            _materialBatches.Clear();
            _materialBatchesById.Clear();
            Science.ProblemQueue.Clear();
            Science.KnowledgeRepository.ClearAll();
            Military.ClearAll();
            Municipalities.ClearAll();
            Health.ClearAll();
            Culture.ClearAll();
            Hazards.ClearAll();
            Politics.ClearAll();
            Diplomacy.ClearAll();
            Trade.ClearAll();
            Governance.ClearAll();
            Strategy.ClearAll();
            Geopolitics.ClearAll();
            Economy.ClearAll();
            Society.ClearAll();
            StateInstitutions.ClearAll();
            Industry.ClearAll();
            Infrastructure.ClearAll();
            Campaign.ClearAll();
            Wars.Clear();
            Chronicle.Clear();
            Progression.ResetStateForNewRun();
        }

        #endregion

        #region Discrete Multi-Cadence Scheduler

        /// <summary>
        /// Advances the simulation by exactly one discrete day.
        /// Executes Daily, Weekly, Monthly, Seasonal, and Annual scheduled jobs deterministically.
        /// Execution order is strictly derived from physical data dependencies:
        /// Time -> Weather/Hydrology -> Daily GDD/Logistics -> Weekly Industry/Markets -> Monthly Demographics/Procurement -> Seasonal Reaping.
        /// </summary>
        public void StepDay()
        {
            HistoricalDate previousDate = Clock.CurrentDate;
            Clock.StepDays(1);
            HistoricalDate currentDate = Clock.CurrentDate;
            ulong dayIndex = Clock.TotalDaysElapsed;

            // 1. Daily Agricultural GDD Growth Step & Agronomy Modifiers
            float ambientTemp = currentDate.CurrentNileSeason == NileSeason.Shemu ? 34f : 26f;
            Agriculture.ExecuteDailyGrowth(_parcels, _crops, currentDate, ambientTemp);
            Agronomy.ExecuteDailyAgronomy(_parcels, _crops, _varieties, currentDate, ambientTemp);
            CraftsEngine.StepDailyProgress(_workshops);
            Population.ReconcileWorkforceAllocations(this);

            // 2. Daily Active Shipments Movement, Municipal Carrying Capacity, Public Health, Culture & Hazards
            Logistics.ExecuteDailyTransit(_activeShipments, _markets, currentDate, Chronicle, LogisticsEngine.DefaultDailySpeedKm, _polities, Trade?.Storages, _technologies, Diplomacy, _settlements);
            Municipalities.StepDaily(currentDate, _settlements);
            Health.StepDaily(currentDate, _settlements, Municipalities.AllMunicipalitiesMap);
            Culture.StepDaily(currentDate, _settlements, _markets, Chronicle);
            Hazards.StepDaily(currentDate, _settlements, _markets, Chronicle);
            Politics.StepDaily(currentDate, Chronicle, RandomProvider.Politics);
            Diplomacy.StepDaily(currentDate, _settlements, _polities, Chronicle, RandomProvider.Diplomacy);
            Trade.StepDaily(currentDate, _markets, _settlements, _polities, Health, Chronicle, RandomProvider.Trade);
            Monuments.StepDaily(currentDate, Chronicle);
            History.StepDaily(currentDate, _settlements, Culture, Health, Chronicle);
            Governance?.StepDaily(this, currentDate);
            Strategy?.StepDay();
            Geopolitics?.StepDay();
            Economy?.StepDay();
            Society?.StepDay();
            StateInstitutions?.StepDay();
            Industry?.StepDay();
            Infrastructure?.StepDay();
            Campaign?.StepDay();

            // 3. Weekly Step (Every 7 Days)
            if (dayIndex % 7 == 0)
            {
                ExecuteWeeklyStep(currentDate);
            }

            // 4. Monthly Step (Month Boundary Rollover)
            if (currentDate.Month != previousDate.Month)
            {
                ExecuteMonthlyStep(currentDate);
            }

            // 5. Seasonal Hydrology Transitions (Month 1, Month 5, Month 9 boundaries)
            if (currentDate.Day == 1 && (currentDate.Month == 1 || currentDate.Month == 5 || currentDate.Month == 9))
            {
                ExecuteSeasonalHydrologyStep(currentDate);
            }

            // 6. Annual Step (Year Boundary Rollover)
            if (currentDate.Year != previousDate.Year)
            {
                ExecuteAnnualStep(currentDate);
            }

            // 7. Guided Progression & Economic Health Evaluation (runs AFTER weekly/monthly/seasonal/annual steps so relief & tasks observe current-day outcomes)
            Game.Simulation.Progression.GuidedProgressionEngine.StepDaily(this);
        }

        public void StepDays(int days)
        {
            for (int i = 0; i < days; i++)
            {
                StepDay();
            }
        }

        private void ExecuteWeeklyStep(HistoricalDate currentDate)
        {
            // A. Resource Extraction: Miners extract ore/timber -> market inventory increases
            ResourcesEngine.ExecuteWeeklyExtraction(_extractionJobs, _resourcesById, _cohortsById, _settlements, _markets, currentDate, Chronicle);

            // B. Workshop Production: Consumes materials & labor -> outputs finished goods & byproducts
            CraftsEngine.ExecuteWeeklyProduction(_workshops, _crafts, _settlements, _markets, _technologies, currentDate, Science.Materials, Science.Substitutions, _polities, Trade?.Storages);

            // C. Market Equilibrium Spot Price Updates
            MarketsEngine.ExecuteWeeklyPriceDiscovery(_marketsList);

            // D. Autonomous Merchant Trade Arbitrage: Evaluates price gradients -> launches shipments
            MarketsEngine.ExecuteAutonomousTradeArbitrage(_marketsList, _activeShipments, currentDate, Chronicle);

            // E. Military Formation Drills, Weekly Logistics & Active Battles
            Military.ExecuteWeeklyDrills(_formations, _technologies);
            Military.ExecuteWeeklyLogistics(_formations, _settlements, _markets, _polities, currentDate, Chronicle);
            if (Military.ActiveBattles.Count > 0)
            {
                Military.ExecuteActiveBattles(RandomProvider.Warfare, Chronicle, currentDate, Science?.ProblemGeneration, Science?.ProblemQueue, _settlements);
            }

            // F. Scholarly Research Progress: Advances research -> unlocks tech capability stages
            Research.ExecuteWeeklyResearch(_researchProjects, _technologies, currentDate, Chronicle, ComputeKingdomResearchMultiplier(1));

            // G. Government Weekly Public Infrastructure Works Progress
            Government.ExecuteWeeklyStep(_publicProjects, _projectDefinitions, _polities, currentDate, Chronicle, _technologies);

            // H. Agronomy Weekly Pacing & Expert Knowledge Transfer
            Agronomy.ExecuteWeeklyAgronomy(_experimentProjects, _breeds, _cohorts, _individualAgents, _institutions, _expertContracts, _markets, currentDate, Chronicle);

            // I. Scientific Research Weekly Step & Controlled Experiments
            if (_experiments.Count > 0)
            {
                Science.ExecuteWeeklyStep(
                    _experiments,
                    _researchInstitutionsById,
                    _individualAgentsById,
                    _hypothesesById,
                    _scientificKnowledgeById,
                    currentDate,
                    RandomProvider.Science,
                    Chronicle,
                    _observations);
            }

            // J. Workshop Retooling Weekly Step
            if (Science.Retooling.Projects.Count > 0)
            {
                for (int p = 0; p < Science.Retooling.Projects.Count; p++)
                {
                    var proj = Science.Retooling.Projects[p];
                    if (proj.IsCompleted || proj.IsBlocked || proj.IsFailed) continue;

                    Workshop ws = null;
                    for (int w = 0; w < _workshops.Count; w++)
                    {
                        if (_workshops[w].WorkshopId == proj.WorkshopId)
                        {
                            ws = _workshops[w];
                            break;
                        }
                    }

                    if (ws != null)
                    {
                        _markets.TryGetValue(ws.SettlementId, out var market);
                        Science.Retooling.StepWeeklyRetooling(
                            proj,
                            ws,
                            market,
                            Science.Materials,
                            currentDate,
                            RandomProvider.ScienceRetooling,
                            Chronicle);
                    }
                }
            }

            // K. Economic Adoption Weekly Step
            if (Science.EconomicAdoption.Adoptions.Count > 0)
            {
                for (int a = 0; a < Science.EconomicAdoption.Adoptions.Count; a++)
                {
                    var adoption = Science.EconomicAdoption.Adoptions[a];
                    if (!adoption.IsActive) continue;

                    Workshop ws = null;
                    for (int w = 0; w < _workshops.Count; w++)
                    {
                        if (_workshops[w].WorkshopId == adoption.WorkshopId)
                        {
                            ws = _workshops[w];
                            break;
                        }
                    }

                    if (ws != null)
                    {
                        _markets.TryGetValue(ws.SettlementId, out var market);
                        CraftDefinition craft = null;
                        if (!_crafts.TryGetValue(ws.CraftId, out craft))
                        {
                            foreach (var c in _crafts.Values)
                            {
                                if (c.RequiredTechnologyId == adoption.TechnologyId)
                                {
                                    craft = c;
                                    break;
                                }
                            }
                        }

                        Science.EconomicAdoption.TryGetActor(adoption.ActorId, out var actor);

                        Science.EconomicAdoption.StepWeeklyEconomicAdoption(
                            adoption,
                            ws,
                            craft,
                            market,
                            actor,
                            currentDate,
                            RandomProvider.ScienceEconomicAdoption,
                            Chronicle);
                    }
                }
            }

            // L. Knowledge Diffusion Weekly Step (Apprenticeships, Scholar Missions, Local Assimilation)
            Science.KnowledgeRepository.StepWeeklyDiffusion(currentDate, Chronicle);

            // M. Municipal Governance Weekly Dynamics (Sanitation, Demographics, Migration)
            Municipalities.StepWeekly(currentDate, _settlements, _markets, RandomProvider.Municipalities, Chronicle);

            // N. Public Health & Epidemiological Dynamics
            Health.StepWeekly(currentDate, _settlements, Municipalities.AllMunicipalitiesMap, _markets, _activeShipments, _formations, RandomProvider.Health, Chronicle);

            // O. Culture & Tourism Dynamics (Cultural Diffusion, Hybridization & Tourist Flows)
            Culture.StepWeekly(currentDate, _settlements, _markets, _activeShipments, RandomProvider.Culture, Chronicle);

            // P. Natural Hazards & Disaster Reconstruction
            Hazards.StepWeekly(currentDate, _settlements, Municipalities.AllMunicipalitiesMap, _markets, Culture, RandomProvider.NaturalHazards, Chronicle);

            // Q. Factions, Politics & Social Group Dynamics
            Politics.StepWeekly(currentDate, _settlements, _marketsList, _formations, _polities, Chronicle, RandomProvider.Politics);

            // R. Diplomacy, Intelligence & Non-State Actors
            Diplomacy.StepWeekly(currentDate, _polities, _settlements, Politics, Chronicle, RandomProvider.Diplomacy);

            // S. Trade, Logistics & Maritime Networks
            Trade.StepWeekly(currentDate, _marketsList, _markets, _settlements, _polities, Diplomacy, Politics, Chronicle, RandomProvider.Trade);

            // T. Great Projects, Wonders & Monumental Architecture
            Monuments.StepWeekly(currentDate, _settlements, _markets, _polities, Health, Politics, Culture, Chronicle, Trade);

            // U. Emergent History, Causal World Dynamics & Macro Events
            History.StepWeekly(currentDate, _settlements, _markets, Politics, Chronicle);

            // V. Geopolitical Competition, Borders, Coalitions & Strategic Wars
            Geopolitics?.StepWeekly();

            // W. Global Markets, Inter-Regional Price Dispersion & Arbitrage
            Economy?.StepWeekly();

            // X. Demographic Vitals & Societal Dynamics
            Society?.StepWeekly();

            // Y. Law, Justice, Administration & State Capacity 2.0
            StateInstitutions?.StepWeekly();

            // Z. Industrial Machine Tool Wear & Maintenance
            Industry?.StepWeekly();

            // AA. Infrastructure Traffic Congestion, Bridges & Waterway Flows
            Infrastructure?.StepWeekly();

            // BB. Grand Campaign Progression & Crisis Contagion
            Campaign?.StepWeekly();
        }

        private void ExecuteMonthlyStep(HistoricalDate currentDate)
        {
            // A. Demographic Caloric Consumption from Royal Granaries & Real Needs/Food/Housing Consequences
            Population.ExecuteMonthlyConsumption(_polities, _settlements.Values);
            Population.ExecuteDemographicConsequences(this);
            Population.EvaluatePopulationNeedsAndSatisfaction(this);

            // B. Human Capital Apprenticeship Mentoring
            for (int i = 0; i < _settlementsList_Count(); i++)
            {
                var settlement = _settlementsList_Get(i);
                bool hasMaster = false;
                bool hasForeignMaster = false;
                for (int w = 0; w < settlement.Workshops.Count; w++)
                {
                    if (settlement.Workshops[w].HasMasterArtisan) hasMaster = true;
                    if (settlement.Workshops[w].HasForeignMasterExpert) hasForeignMaster = true;
                }
                HumanCapitalEngine.EvaluateApprenticeshipMentoring(settlement.Cohorts, hasMaster, hasForeignMaster);
            }

            // C. Government Fiscal Assessment & Collection: Real economic outputs assessed -> taxes collected
            Government.ExecuteMonthlyAssessmentAndCollection(_polities, _settlements.Values, _parcels, _markets.Values, _resources, _institutions, _individualAgents, currentDate, Chronicle, _technologies);

            // D. Government Budget Disbursement: Treasury allocated to administration, military, education, infrastructure
            Government.ExecuteMonthlyBudgetDisbursement(_polities, _institutions, _individualAgents, _formations, _researchProjects, _publicProjects, currentDate, Chronicle, _technologies);

            // E. Military Armament Procurement & Academy Commissions
            Military.ExecuteMonthlyArmamentProcurement(_formations, _settlements, _markets, _polities, currentDate, Chronicle);
            Military.ExecuteMonthlyAcademyTraining(currentDate, Chronicle);

            // F. Expert Contract Lifecycle: Cleans up foreign master bonuses upon expiration
            HumanCapitalEngine.ExecuteMonthlyContractLifecycle(_expertContracts, _workshops, currentDate, Chronicle);

            // G. Strategic Dependency Composite Updates
            if (_dependencies.Count > 0)
            {
                StrategicDependencyCalculator.CalculateCompositeDependency(_dependencies);
            }

            // H. Government State Capacity & Political Stability Recalculation
            Government.ExecuteMonthlyCapacityAndStability(_polities, _settlements.Values, _institutions, _individualAgents, _formations, _publicProjects, currentDate, Chronicle);

            // I. Agronomy Monthly Adaptation Trials & Knowledge Progression
            Agronomy.ExecuteMonthlyAgronomy(_experimentProjects, _varieties, _crops, _agriculturalKnowledge, _breeds, _polities, RandomProvider.Agronomy, currentDate, Chronicle);

            // J. Scientific Monthly Apprentice Learning & Institutional Maintenance
            if (_researchInstitutions.Count > 0)
            {
                Science.ExecuteMonthlyStep(
                    _researchInstitutions,
                    _individualAgentsById,
                    _scientificKnowledgeById,
                    _techniquesById,
                    currentDate,
                    Chronicle);
            }

            // K. Stage 2.1-C Autonomous Problem Generation Monthly Evaluation
            for (int m = 0; m < _marketsList.Count; m++)
            {
                Science.ProblemGeneration.EvaluateMarketConditions(_marketsList[m], Science.ProblemQueue, currentDate, Chronicle);
            }

            // L. Municipal Local Fiscal Maintenance, Settlement Evolution & Emergent Specialization
            Municipalities.StepMonthly(currentDate, _settlements, _markets, _polities, _parcels, Chronicle, Culture, Trade);

            // M. Public Health Monthly Institutional Maintenance & Research Problem Generation
            Health.StepMonthly(currentDate, _settlements, Municipalities.AllMunicipalitiesMap, Science, Chronicle);

            // N. Culture Monthly Upkeep, Literacy, Reputation & Historical Memories
            Culture.StepMonthly(currentDate, _settlements, Municipalities.AllMunicipalitiesMap, _markets, Science, Chronicle);

            // O. Politics Institutional Sessions, Succession & Transformations
            Politics.StepMonthly(currentDate, _settlements, _polities, Science, Municipalities, Culture, Chronicle, RandomProvider.Politics);

            // P. Diplomacy Monthly Obligations, Treaties, Balance of Power & Memories
            Diplomacy.StepMonthly(currentDate, _polities, Chronicle);

            // Q. Trade Monthly Storage Maintenance, Port Development & Trade Hubs
            Trade.StepMonthly(currentDate, _polities, Chronicle);

            // R. Great Projects Monthly Maintenance, Degradation & Emergent Significance
            Monuments.StepMonthly(currentDate, _polities, Chronicle);

            // S. Historical Memory Salience Decay
            History.StepMonthly(currentDate, Chronicle);

            // Phase 4.5 Living World: Civilization Lifecycle Transitions
            foreach (var polity in _polities.Values)
            {
                PolityLifecycleSystem.EvaluateLifecycle(this, polity, currentDate);
            }

            // Phase 4.5 Living World: War Lifecycle & War Economy
            Wars.StepMonthly(this, currentDate);

            // Phase 4.5 Living World: Trade Competition, Customs & Embargoes
            Game.Simulation.Trade.TradeCompetitionSystem.StepMonthly(this, currentDate);

            // Phase 4.5 Living World: Crisis Migration, Refugees & Specialist Mobility
            Game.Simulation.Society.CrisisMigrationSystem.StepMonthly(this, currentDate);

            // Phase 4.5 Living World: Dynasties, Succession & Court Factions
            Game.Simulation.Politics.DynastyAndFactionSystem.StepMonthly(this, currentDate);

            // Phase 4.5 Living World: Systemic Crisis Cascades
            Game.Simulation.Hazards.CrisisCascadeEngine.StepMonthly(this, currentDate);

            // T. Player Governance Situations Scan
            Governance?.StepMonthly(this, currentDate);

            // U. Strategic Statecraft & AI Strategy Cycles
            Strategy?.ExecuteMonthlyStep();

            // V. Geopolitical Power Balance, Economic Embargoes & Regional Polarity
            Geopolitics?.StepMonthly();

            // W. Household Consumption, Labor Markets, Firm Production, Credit & Currency
            Economy?.StepMonthly();

            // X. Demographics, Human Capital, Social Mobility, Networks & Welfare
            Society?.StepMonthly();

            // Y. Judicial Courts, Provincial Autonomy, Public Services, Audits & State Capacity
            StateInstitutions?.StepMonthly();

            // Z. Industrial Supply Chains, Safety, Ecology & Crises
            Industry?.StepMonthly();

            // AA. Infrastructure Maintenance, Port Throughput & Urban Expansion
            Infrastructure?.StepMonthly();

            // BB. Grand Campaign Progression & Regional Era Emergence
            Campaign?.StepMonthly();
        }

        public void ExecuteSeasonalHydrologyStep(HistoricalDate currentDate)
        {
            NileSeason season = currentDate.CurrentNileSeason;

            if (season == NileSeason.Akhet)
            {
                // Inundation: Nile flood renews soil fertility with deterministic Nilometer variation
                Hydrology.ExecuteSeasonalHydrology(_parcels, currentDate, Chronicle, 1, 1, RandomProvider?.Agronomy, _technologies);
            }
            else if (season == NileSeason.Peret)
            {
                // Sowing: Farmers plow and sow registered crop
                ushort cropId = 1;
                string cropName = "emmer wheat";
                foreach (var crop in _crops.Values)
                {
                    cropId = crop.CropId;
                    cropName = crop.DisplayName;
                    break;
                }
                Agriculture.ExecuteSowing(_parcels, cropId, currentDate, Chronicle, 1, 1, cropName, "Peret");
            }
            else if (season == NileSeason.Shemu)
            {
                // Harvest: Crops reach maturity, yields harvested into granaries and markets
                Agriculture.ExecuteHarvest(_parcels, _crops, _polities, _settlements, _markets, currentDate, Chronicle, "Shemu", _varieties, Trade?.Storages, _technologies, Hydrology.CurrentFloodSeverity);
            }

            Geopolitics?.StepSeasonal();
            Economy?.StepSeasonal();
        }

        private void ExecuteAnnualStep(HistoricalDate currentDate)
        {
            Chronicle.RecordEvent(0, InternationalEventType.AnnualAstronomicalMilestone, 1, 1, 1, currentDate, 1,
                $"Year concludes. Historical chronicle closed for astronomical year {currentDate.ToEraString()}.");

            // B. Annual Scientific Knowledge Decay
            if (_scientificKnowledge.Count > 0)
            {
                Science.ExecuteAnnualStep(_scientificKnowledge, currentDate, Chronicle);
            }

            // C. Annual Knowledge Holding Lifecycle & Physical Artifact Decay
            Science.KnowledgeRepository.StepAnnualLifecycle(currentDate, Chronicle);

            // D. Annual Emergent History Evaluation (Golden Ages, Dark Ages, Imperial Transitions)
            History.StepAnnual(currentDate, _polities, Politics, Culture, Diplomacy, Chronicle);

            // E. Annual Society Lifecycle Transitions, Demographic Growth & Cohort Aging
            Population.ExecuteAnnualDemographicGrowth(this);
            Society?.StepAnnual();

            // F. Annual Administrative Personnel Tenures, Archive Aging & State Capacity Profiling
            StateInstitutions?.StepAnnual();

            // G. Annual Geological Exploration, Industrial Clusters & Standardization
            Industry?.StepAnnual();

            // H. Annual Infrastructure Debt Service & Regional Development
            Infrastructure?.StepAnnual();

            // I. Annual Grand Campaign Historical Milestones & Checkpoints
            Campaign?.StepAnnual();
        }

        #endregion

        #region Reusable Zero-Allocation Settlement Helper

        private int _settlementsList_Count() => _settlementsList.Count;

        private SettlementState _settlementsList_Get(int index) => (index >= 0 && index < _settlementsList.Count) ? _settlementsList[index] : null;

        private float ComputeKingdomResearchMultiplier(uint kingdomId)
        {
            float literacySum = 0f;
            int count = 0;
            for (int i = 0; i < _settlementsList.Count; i++)
            {
                var s = _settlementsList[i];
                if (s == null || s.KingdomId != kingdomId || s.Workforce == null) continue;
                literacySum += s.Workforce.EducationLiteracyRate01;
                count++;
            }
            if (count == 0) return 1.0f;
            float avgLit = literacySum / count;
            return 1.0f + (avgLit * 0.45f);
        }

        #endregion

        #region Save / Load Serialization

        public SimulationWorldSaveData SaveState()
        {
            return SaveLoadCoordinator.Save(this);
        }

        public void RestoreState(SimulationWorldSaveData data)
        {
            SaveLoadCoordinator.Restore(this, data);
        }

        #endregion
    }
}
