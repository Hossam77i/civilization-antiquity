#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Master scenario initializer implementing Scenarios A through T.
    /// Sets up historical preconditions, initial polities, and crisis vectors.
    /// </summary>
    public sealed class CampaignScenarioSystem
    {
        private readonly SimulationWorld _world;
        private readonly CampaignState _state;
        private readonly HistoricalChronicleDag _dag;
        private readonly CrisisPropagationEngine _crises;

        public CampaignScenarioSystem(
            SimulationWorld world,
            CampaignState state,
            HistoricalChronicleDag dag,
            CrisisPropagationEngine crises)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _dag = dag ?? throw new ArgumentNullException(nameof(dag));
            _crises = crises ?? throw new ArgumentNullException(nameof(crises));
        }

        public void InitializeScenario(CampaignScenarioType scenario)
        {
            _state.Clear();
            _state.ActiveScenario = scenario;
            _state.CampaignStartDate = _world.Clock.CurrentDate;

            switch (scenario)
            {
                case CampaignScenarioType.ScenarioA_BronzeAgeCollapse:
                    SetupScenarioA();
                    break;
                case CampaignScenarioType.ScenarioB_MesopotamianSalinization:
                    SetupScenarioB();
                    break;
                case CampaignScenarioType.ScenarioC_ClassicalMediterraneanTrade:
                    SetupScenarioC();
                    break;
                case CampaignScenarioType.ScenarioD_SilkRoadEurasianTrade:
                    SetupScenarioD();
                    break;
                case CampaignScenarioType.ScenarioE_MedievalFeudalDecentralization:
                    SetupScenarioE();
                    break;
                case CampaignScenarioType.ScenarioF_BlackDeathDemographicShock:
                    SetupScenarioF();
                    break;
                case CampaignScenarioType.ScenarioG_EarlyModernFiscalMilitaryState:
                    SetupScenarioG();
                    break;
                case CampaignScenarioType.ScenarioH_AtlanticTradeEmergence:
                    SetupScenarioH();
                    break;
                case CampaignScenarioType.ScenarioI_IndustrialRevolutionCoalEnergy:
                    SetupScenarioI();
                    break;
                case CampaignScenarioType.ScenarioJ_LateIndustrialImperialCompetition:
                    SetupScenarioJ();
                    break;
                case CampaignScenarioType.ScenarioK_ResourceRichStagnation:
                    SetupScenarioK();
                    break;
                case CampaignScenarioType.ScenarioL_ResourcePoorManufacturingHub:
                    SetupScenarioL();
                    break;
                case CampaignScenarioType.ScenarioM_ClosedAgrarianAutarky:
                    SetupScenarioM();
                    break;
                case CampaignScenarioType.ScenarioN_MaritimeThalassocracy:
                    SetupScenarioN();
                    break;
                case CampaignScenarioType.ScenarioO_ContinentalHegemon:
                    SetupScenarioO();
                    break;
                case CampaignScenarioType.ScenarioP_RapidIndustrialCatchup:
                    SetupScenarioP();
                    break;
                case CampaignScenarioType.ScenarioQ_DemographicStagnationAging:
                    SetupScenarioQ();
                    break;
                case CampaignScenarioType.ScenarioR_InstitutionalDegradationKleptocracy:
                    SetupScenarioR();
                    break;
                case CampaignScenarioType.ScenarioS_CivilWarStateFracture:
                    SetupScenarioS();
                    break;
                case CampaignScenarioType.ScenarioT_TheLongCivilization1000Year:
                    SetupScenarioT();
                    break;
                default:
                    // Generic baseline
                    AddPolity(1, "Sovereign Realm", HistoricalEra.Classical, 50000, 10000.0, 0.7f, 0.6f);
                    break;
            }
        }

        private PolityCampaignProfileRecord AddPolity(
            uint id,
            string name,
            HistoricalEra era,
            uint pop,
            double gdp,
            float capacity,
            float health,
            float industrialization = 0f,
            float tech = 0.1f)
        {
            var p = new PolityCampaignProfileRecord(id, name)
            {
                CurrentEra = era,
                CurrentPopulation = pop,
                PeakPopulation = pop,
                CumulativeGdpSilver = gdp,
                StateCapacityScore = capacity,
                InstitutionalHealth = health,
                IndustrializationProgress = industrialization,
                TechnologicalSophistication = tech,
                Trajectory = CivilizationTrajectory.Stable
            };
            _state.Profiles[id] = p;
            return p;
        }

        private void SetupScenarioA()
        {
            // Scenario A: Bronze Age Collapse (Mycenae, Hatti, Egypt, Ugarit)
            AddPolity(1, "Mycenaean Hegemony", HistoricalEra.BronzeAge, 45000, 15000, 0.65f, 0.40f);
            AddPolity(2, "Hittite Empire", HistoricalEra.BronzeAge, 80000, 25000, 0.70f, 0.35f);
            AddPolity(3, "New Kingdom Egypt", HistoricalEra.BronzeAge, 150000, 60000, 0.85f, 0.70f);
            AddPolity(4, "Ugarit Empyrium", HistoricalEra.BronzeAge, 20000, 12000, 0.50f, 0.50f);

            var rootDrought = _dag.AddNode(_world.Clock.CurrentDate, 1, "ClimaticShock", "Centennial Drought Phase", "Severe prolonged drought collapses harvest yields.", 0.9f, CrisisDomain.Famine);
            var raidEvent = _dag.AddNode(_world.Clock.CurrentDate, 2, "MaritimeInvasion", "Sea Peoples Incursion", "Armed confederation of displaced marauders raids coastal cities.", 0.85f, CrisisDomain.MilitaryDefeat);
            var tradeCollapse = _dag.AddNode(_world.Clock.CurrentDate, 4, "TradeNetwork", "Eastern Mediterranean Tin Route Severed", "Disruption of maritime routes prevents bronze smelting.", 0.95f, CrisisDomain.SupplyChain);

            _dag.AddEdge(rootDrought.NodeId, raidEvent.NodeId, CausalRelationType.DirectCause, 0.8f, "Resource scarcity drives regional population displacement");
            _dag.AddEdge(raidEvent.NodeId, tradeCollapse.NodeId, CausalRelationType.DirectCause, 0.9f, "Destruction of coastal emporia shuts down maritime tin flows");

            _crises.CreateCrisis(CrisisDomain.Famine, 1, "Aegean Crop Failure", 0.75f);
        }

        private void SetupScenarioB()
        {
            // Scenario B: Mesopotamian Salinization
            AddPolity(1, "Ur III Confederation", HistoricalEra.BronzeAge, 120000, 45000, 0.80f, 0.75f);
            var node = _dag.AddNode(_world.Clock.CurrentDate, 1, "EcologicalDegradation", "Perennial Irrigation Salinization", "Over-irrigation in alluvium raises groundwater and salt crusts.", 0.85f, CrisisDomain.Ecological);
            _crises.CreateCrisis(CrisisDomain.Ecological, 1, "Alluvial Basin Salinization", 0.60f);
        }

        private void SetupScenarioC()
        {
            // Scenario C: Classical Mediterranean Trade
            AddPolity(1, "Roman Res Publica", HistoricalEra.Classical, 500000, 250000, 0.85f, 0.80f);
            AddPolity(2, "Carthaginian Republic", HistoricalEra.Classical, 300000, 200000, 0.75f, 0.75f);
            AddPolity(3, "Ptolemaic Kingdom", HistoricalEra.Classical, 400000, 220000, 0.70f, 0.70f);
            _dag.AddNode(_world.Clock.CurrentDate, 1, "TradeNetwork", "Mare Nostrum Commercial Integration", "Grain fleets connect Alexandria, Carthage, and Ostia.", 0.8f);
        }

        private void SetupScenarioD()
        {
            // Scenario D: Silk Road Eurasian Trade
            AddPolity(1, "Han Empire", HistoricalEra.Classical, 800000, 500000, 0.90f, 0.85f);
            AddPolity(2, "Parthian Realm", HistoricalEra.Classical, 350000, 180000, 0.70f, 0.70f);
            AddPolity(3, "Kushan Empire", HistoricalEra.Classical, 250000, 140000, 0.65f, 0.65f);
            AddPolity(4, "Roman Empire", HistoricalEra.Classical, 700000, 450000, 0.88f, 0.80f);
            _dag.AddNode(_world.Clock.CurrentDate, 1, "TranscontinentalTrade", "Silk Road Overland Arteries", "Silk, spices, and glass exchanged across Central Asia.", 0.85f);
        }

        private void SetupScenarioE()
        {
            // Scenario E: Medieval Feudal Decentralization
            AddPolity(1, "Kingdom of the West Franks", HistoricalEra.Medieval, 200000, 80000, 0.45f, 0.50f);
            AddPolity(2, "Duchy of Normandy", HistoricalEra.Medieval, 50000, 30000, 0.60f, 0.70f);
            AddPolity(3, "County of Flanders", HistoricalEra.Medieval, 40000, 35000, 0.55f, 0.75f);
            _dag.AddNode(_world.Clock.CurrentDate, 1, "InstitutionalReform", "Capitulary of Quierzy Feudal Heredity", "Fiefs become hereditary, weakening central crown authority.", 0.75f);
        }

        private void SetupScenarioF()
        {
            // Scenario F: Black Death Demographic Shock
            AddPolity(1, "Kingdom of England", HistoricalEra.Medieval, 120000, 60000, 0.65f, 0.70f);
            AddPolity(2, "Kingdom of France", HistoricalEra.Medieval, 300000, 150000, 0.60f, 0.65f);
            AddPolity(3, "Florentine Republic", HistoricalEra.Medieval, 80000, 90000, 0.75f, 0.80f);
            _crises.CreateCrisis(CrisisDomain.Epidemic, 1, "Yersinia Pestis Pandemic", 0.90f);
        }

        private void SetupScenarioG()
        {
            // Scenario G: Early Modern Fiscal-Military State
            AddPolity(1, "Spanish Habsburg Crown", HistoricalEra.EarlyModern, 400000, 350000, 0.70f, 0.55f);
            AddPolity(2, "Kingdom of France", HistoricalEra.EarlyModern, 600000, 400000, 0.80f, 0.75f);
            AddPolity(3, "Dutch Republic", HistoricalEra.EarlyModern, 150000, 200000, 0.85f, 0.90f);
            _dag.AddNode(_world.Clock.CurrentDate, 1, "MilitaryRevolution", "Trace Italienne & Standing Armies", "Gunpowder warfare forces bureaucratic tax expansion.", 0.85f);
        }

        private void SetupScenarioH()
        {
            // Scenario H: Atlantic Trade Emergence
            AddPolity(1, "Kingdom of Great Britain", HistoricalEra.EarlyModern, 300000, 320000, 0.85f, 0.85f, industrialization: 0.15f);
            AddPolity(2, "Kingdom of Portugal", HistoricalEra.EarlyModern, 120000, 110000, 0.65f, 0.60f);
            AddPolity(3, "Dutch Republic", HistoricalEra.EarlyModern, 180000, 240000, 0.88f, 0.88f);
            _dag.AddNode(_world.Clock.CurrentDate, 1, "CommercialExpansion", "Atlantic Triangular Exchange", "Global shipping networks concentrate capital in maritime hubs.", 0.85f);
        }

        private void SetupScenarioI()
        {
            // Scenario I: Industrial Revolution Coal Energy
            AddPolity(1, "British Midlands", HistoricalEra.Industrial, 450000, 600000, 0.88f, 0.85f, industrialization: 0.45f, tech: 0.6f);
            AddPolity(2, "Kingdom of Prussia", HistoricalEra.EarlyModern, 350000, 280000, 0.80f, 0.80f, industrialization: 0.15f, tech: 0.4f);
            AddPolity(3, "Kingdom of France", HistoricalEra.EarlyModern, 550000, 420000, 0.78f, 0.75f, industrialization: 0.20f, tech: 0.45f);
            _dag.AddNode(_world.Clock.CurrentDate, 1, "EnergyTransition", "Newcomen & Watt Steam Inversion", "Subterranean coal energy decouples production from surface biomass.", 0.95f);
        }

        private void SetupScenarioJ()
        {
            // Scenario J: Late Industrial Imperial Competition
            AddPolity(1, "British Empire", HistoricalEra.Industrial, 900000, 1200000, 0.90f, 0.85f, industrialization: 0.80f);
            AddPolity(2, "German Empire", HistoricalEra.Industrial, 800000, 1100000, 0.92f, 0.88f, industrialization: 0.85f);
            AddPolity(3, "United States", HistoricalEra.Industrial, 1000000, 1400000, 0.88f, 0.88f, industrialization: 0.90f);
            _dag.AddNode(_world.Clock.CurrentDate, 1, "GeopoliticalTension", "Second Industrial Revolution Rivalry", "Competition for oil, rubber, and steel markets.", 0.90f);
        }

        private void SetupScenarioK()
        {
            // Scenario K: Resource-Rich Stagnation
            var p = AddPolity(1, "Mineral Richest Sovereignty", HistoricalEra.EarlyModern, 200000, 300000, 0.50f, 0.40f);
            p.MineralOutputAnnualTons = 5000f;
            p.PrimarySpecialization = "ResourceExtractor";
            _dag.AddNode(_world.Clock.CurrentDate, 1, "EconomicDistortion", "Resource Curse & Currency Appreciation", "Commodity rents crowd out domestic manufacturing.", 0.8f);
        }

        private void SetupScenarioL()
        {
            // Scenario L: Resource-Poor Manufacturing Hub
            var p = AddPolity(1, "Island Emporium", HistoricalEra.Industrial, 150000, 400000, 0.85f, 0.90f, industrialization: 0.75f);
            p.PrimarySpecialization = "ManufacturingHub";
            _dag.AddNode(_world.Clock.CurrentDate, 1, "IndustrialStrategy", "Value-Added Processing Hub", "Raw materials imported, finished industrial goods exported.", 0.85f);
        }

        private void SetupScenarioM()
        {
            // Scenario M: Closed Agrarian Autarky
            var p = AddPolity(1, "Isolated Valley Realm", HistoricalEra.Medieval, 80000, 35000, 0.60f, 0.60f);
            p.PrimarySpecialization = "SubsistenceAgriculture";
            _dag.AddNode(_world.Clock.CurrentDate, 1, "TradeIsolation", "Self-Imposed Autarky Edict", "Zero foreign merchants permitted, static domestic technology.", 0.7f);
        }

        private void SetupScenarioN()
        {
            // Scenario N: Maritime Thalassocracy
            var p = AddPolity(1, "Island Thalassocracy", HistoricalEra.Classical, 90000, 180000, 0.80f, 0.80f);
            p.PrimarySpecialization = "MaritimeCommerce";
            _dag.AddNode(_world.Clock.CurrentDate, 1, "NavalSupremacy", "Thalassocratic Hegemony", "Dominates sea lanes while maintaining negligible agrarian base.", 0.8f);
        }

        private void SetupScenarioO()
        {
            // Scenario O: Continental Hegemon
            var p = AddPolity(1, "Great Continental Empire", HistoricalEra.Classical, 800000, 600000, 0.85f, 0.70f);
            p.PrimarySpecialization = "LandArmyHegemony";
            _dag.AddNode(_world.Clock.CurrentDate, 1, "ImperialLogistics", "Strategic Road Arteries", "Extensive land logistics to support vast interior borders.", 0.8f);
        }

        private void SetupScenarioP()
        {
            // Scenario P: Rapid Industrial Catchup
            var p = AddPolity(1, "Catchup State", HistoricalEra.EarlyModern, 250000, 200000, 0.85f, 0.85f, industrialization: 0.10f);
            p.PrimarySpecialization = "StateDirectedCatchup";
            _dag.AddNode(_world.Clock.CurrentDate, 1, "StateLedIndustrialization", "Forced Capital Formation", "Centralized directives funnel resources into metallurgy and machine tools.", 0.85f);
        }

        private void SetupScenarioQ()
        {
            // Scenario Q: Demographic Stagnation & Aging
            var p = AddPolity(1, "Mature Nation", HistoricalEra.Modern, 300000, 800000, 0.75f, 0.70f, industrialization: 0.90f);
            _crises.CreateCrisis(CrisisDomain.Demographic, 1, "Sub-Replacement Fertility Inversion", 0.50f);
        }

        private void SetupScenarioR()
        {
            // Scenario R: Institutional Degradation & Kleptocracy
            var p = AddPolity(1, "Corrupted Crown", HistoricalEra.EarlyModern, 180000, 90000, 0.30f, 0.15f);
            p.Trajectory = CivilizationTrajectory.Stagnating;
            _crises.CreateCrisis(CrisisDomain.InstitutionalDecay, 1, "Bureaucratic Rent Extortion", 0.70f);
        }

        private void SetupScenarioS()
        {
            // Scenario S: Civil War & State Fracture
            var p1 = AddPolity(1, "Loyalist Crown", HistoricalEra.EarlyModern, 120000, 70000, 0.50f, 0.40f);
            var p2 = AddPolity(2, "Parliamentary Faction", HistoricalEra.EarlyModern, 100000, 80000, 0.60f, 0.60f);
            _crises.CreateCrisis(CrisisDomain.SocialUnrest, 1, "War of Sovereign Succession", 0.85f);
        }

        private void SetupScenarioT()
        {
            // Scenario T: The Long Civilization 1,000-Year Grand Campaign
            // Initializes 20+ distinct polities across geography to prove sustained multi-millennium integration
            for (uint i = 1; i <= 24; i++)
            {
                string name = i switch
                {
                    1 => "Kingdom of Lower Nile",
                    2 => "Upper Nile Principality",
                    3 => "Euphrates Basin League",
                    4 => "Tigris River Confederation",
                    5 => "Levant Maritime City-States",
                    6 => "Anatolian Highland Realm",
                    7 => "Aegean Archipelago",
                    8 => "Peloponnesian League",
                    9 => "Attic Commonwealth",
                    10 => "Ionian Coast Cities",
                    11 => "Danubian Basin Tribes",
                    12 => "Rhine Valley Chiefdoms",
                    13 => "Iberian Silver Coast",
                    14 => "Tyrrhenian League",
                    15 => "Sicily Granary Republic",
                    16 => "Carthaginian Emporia",
                    17 => "Cyrenaican Pentapolis",
                    18 => "Zagros Mountain Clans",
                    19 => "Persian Gulf Haven",
                    20 => "Indus River Basin",
                    21 => "Bactrian Oasis King",
                    22 => "Sogdian Merchant Guild",
                    23 => "Tarim Basin Oasis",
                    _ => "Yellow River Plain"
                };

                uint pop = 15000 + i * 2500;
                double gdp = pop * 0.4;
                float capacity = 0.4f + (i % 5) * 0.1f;
                float health = 0.5f + (i % 4) * 0.1f;

                AddPolity(i, name, HistoricalEra.Archaic, pop, gdp, capacity, health);
            }

            _dag.AddNode(_world.Clock.CurrentDate, 1, "DawnOfHistory", "Dawn of Civilization", "First recorded unified dynasties establish urban settlements and canal networks.", 1.0f);
        }
    }
}
