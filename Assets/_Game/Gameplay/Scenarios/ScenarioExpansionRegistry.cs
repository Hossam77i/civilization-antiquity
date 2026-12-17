using System;
using Game.Gameplay.Campaign;
using Game.Gameplay.Objectives;
using Game.Time;

namespace Game.Gameplay.Scenarios
{
    /// <summary>
    /// Expanded catalog of 8 multi-era historical scenarios proving the generality
    /// and scalability of the simulation engine across world history.
    /// </summary>
    public static class ScenarioExpansionRegistry
    {
        public static void RegisterExpandedScenarios(ScenarioRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));

            // ==================== 1. BRONZE AGE NILE (1250 BCE) ====================
            // (Registered as default BronzeAgeNile in ScenarioRegistry)

            // ==================== 2. BRONZE AGE COLLAPSE (1177 BCE) ====================
            var collapse = new ScenarioDefinition
            {
                ScenarioId = "BronzeAgeCollapse_1177BCE",
                Title = "Year of Chaos: The Late Bronze Age Collapse",
                HistoricalEra = "Late Bronze Age Collapse",
                StartingDate = new HistoricalDate(-1177, 1, 1),
                PlayerKingdomId = 1,
                PlayerPolityName = "Kingdom of Egypt (Reign of Ramesses III)",
                CapitalSettlementName = "Pi-Ramesses",
                GeographicRegion = "Eastern Mediterranean & Nile Delta",
                RecommendedDurationYears = 15,
                HistoricalContext = "Year 1177 BCE: The international Bronze Age trading system is crumbling. Mycenae and Hattusa have fallen. " +
                                    "Sea Peoples raiders assault the Mediterranean coasts. Consecutive low Nile floods threaten catastrophic famine."
            };
            collapse.StartingPressures.Add("Maritime Invasions: Shardana, Peleset, and Tjekker naval coalitions assaulting the Delta.");
            collapse.StartingPressures.Add("Tin Supply Shock: Complete severance of Aegean and Anatolian bronze alloy trade routes.");
            collapse.StartingPressures.Add("Agricultural Stress: Multi-year drought across the Mediterranean basin.");
            collapse.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_COLLAPSE_SURVIVAL",
                Title = "Preserve the Divine Realm",
                Description = "Survive 10 consecutive years without suffering state collapse or municipal disintegration.",
                Category = ObjectiveCategory.Survival,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.StateCapacityScore,
                TargetValue = 0.60f,
                RequiredMonthsDuration = 120
            });
            collapse.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_DELTA_DEFENSE",
                Title = "Repel Sea Peoples Maritime Incursion",
                Description = "Maintain 800 drilled archers and spearmen stationed at mouth of the Nile Delta.",
                Category = ObjectiveCategory.Military,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.DrilledSoldiersCount,
                TargetValue = 800f,
                RequiredMonthsDuration = 6
            });
            collapse.AllowedVictories.Add(VictoryType.HistoricalVictory);
            collapse.AllowedVictories.Add(VictoryType.Sandbox);
            collapse.MonitoredDefeats.Add(DefeatType.StateCollapse);
            collapse.MonitoredDefeats.Add(DefeatType.ProlongedFamine);
            collapse.MonitoredDefeats.Add(DefeatType.CapitalFallen);
            registry.Register(collapse);

            // ==================== 3. EARLY IRON AGE TRANSITION (950 BCE) ====================
            var ironAge = new ScenarioDefinition
            {
                ScenarioId = "EarlyIronAge_950BCE",
                Title = "Dawn of Iron: Third Intermediate Period",
                HistoricalEra = "Early Iron Age",
                StartingDate = new HistoricalDate(-950, 1, 1),
                PlayerKingdomId = 1,
                PlayerPolityName = "Libyan 22nd Dynasty of Shoshenq I",
                CapitalSettlementName = "Bubastis (Tanis)",
                GeographicRegion = "Lower Egypt & Canaan",
                RecommendedDurationYears = 20,
                HistoricalContext = "Year 950 BCE: Shoshenq I reunites Upper and Lower Egypt through marriage alliances with the Theban priesthood. " +
                                    "Early iron bloomery smelting begins to supplement bronze weaponry across the Levant."
            };
            ironAge.StartingPressures.Add("Theban Dual Monarchy: High Priests of Amun maintain autonomous provincial power in Upper Egypt.");
            ironAge.StartingPressures.Add("Iron Smelting Adoption: Transitioning smiths from charcoal crucible bronze to bloomery furnaces.");
            ironAge.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_REUNIFICATION",
                Title = "Reunite the Two Lands",
                Description = "Achieve treasury balance of 2,000 silver deben and maintain administrative capacity above 0.75.",
                Category = ObjectiveCategory.Political,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.StateCapacityScore,
                TargetValue = 0.75f,
                RequiredMonthsDuration = 12
            });
            ironAge.AllowedVictories.Add(VictoryType.HistoricalVictory);
            ironAge.AllowedVictories.Add(VictoryType.DevelopmentVictory);
            registry.Register(ironAge);

            // ==================== 4. CLASSICAL MEDITERRANEAN (450 BCE) ====================
            var classical = new ScenarioDefinition
            {
                ScenarioId = "ClassicalMediterranean_450BCE",
                Title = "Hegemony of the Aegean: The Delian League",
                HistoricalEra = "Classical Antiquity",
                StartingDate = new HistoricalDate(-450, 1, 1),
                PlayerKingdomId = 1,
                PlayerPolityName = "Athenian Maritime Democracy",
                CapitalSettlementName = "Athens",
                GeographicRegion = "Aegean Basin & Attica",
                RecommendedDurationYears = 25,
                HistoricalContext = "Year 450 BCE: Following the Persian Wars, Athens leads the maritime Delian League from the Acropolis. " +
                                    "Silver mines of Laurion fund the trireme navy, while grain imports from the Black Sea feed the urban populace."
            };
            classical.StartingPressures.Add("Grain Import Dependence: Athens cannot feed itself without Pontic wheat fleets.");
            classical.StartingPressures.Add("Peloponnesian Rivalry: Growing geopolitical friction with the Spartan land league.");
            classical.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_ATHENIAN_NAVY",
                Title = "Maritime Thalassocracy",
                Description = "Maintain dominant naval combat readiness and maritime treasury reserves above 3,000 silver talents.",
                Category = ObjectiveCategory.Military,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.TreasuryDebenBalance,
                TargetValue = 3000f,
                RequiredMonthsDuration = 6
            });
            classical.AllowedVictories.Add(VictoryType.EconomicDominance);
            classical.AllowedVictories.Add(VictoryType.HistoricalVictory);
            registry.Register(classical);

            // ==================== 5. MEDIEVAL MIDDLE EAST (750 CE) ====================
            var medievalIslam = new ScenarioDefinition
            {
                ScenarioId = "MedievalMiddleEast_750CE",
                Title = "House of Wisdom: The Abbasid Dawn",
                HistoricalEra = "Islamic Golden Age",
                StartingDate = new HistoricalDate(750, 1, 1),
                PlayerKingdomId = 1,
                PlayerPolityName = "Abbasid Caliphate",
                CapitalSettlementName = "Baghdad (Round City)",
                GeographicRegion = "Mesopotamia, Levant & Persia",
                RecommendedDurationYears = 30,
                HistoricalContext = "Year 750 CE: The Abbasid revolution establishes a new capital at Baghdad. " +
                                    "Canal irrigation from the Tigris and Euphrates creates an agricultural boom, funding scholars and paper mills."
            };
            medievalIslam.StartingPressures.Add("Vast Imperial Reach: Maintaining postal courier communications and tax flows across three continents.");
            medievalIslam.StartingPressures.Add("Canal Siltation: Maintaining ancient Babylonian canal infrastructure against salt buildup.");
            medievalIslam.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_HOUSE_OF_WISDOM",
                Title = "Establish the Bayt al-Hikma",
                Description = "Achieve unrivaled scientific and cultural prestige through scholarly endowments.",
                Category = ObjectiveCategory.Civilizational,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.StateCapacityScore,
                TargetValue = 0.85f,
                RequiredMonthsDuration = 24
            });
            medievalIslam.AllowedVictories.Add(VictoryType.HistoricalVictory);
            registry.Register(medievalIslam);

            // ==================== 6. MEDIEVAL EUROPE (1066 CE) ====================
            var medievalEurope = new ScenarioDefinition
            {
                ScenarioId = "MedievalEurope_1066CE",
                Title = "The Iron Feudal Order: Norman Crossings",
                HistoricalEra = "High Middle Ages",
                StartingDate = new HistoricalDate(1066, 1, 1),
                PlayerKingdomId = 1,
                PlayerPolityName = "Norman Kingdom of England",
                CapitalSettlementName = "London",
                GeographicRegion = "British Isles & Normandy",
                RecommendedDurationYears = 30,
                HistoricalContext = "Year 1066 CE: Following the crossing of William the Conqueror, Anglo-Norman feudalism takes root. " +
                                    "Motte-and-bailey castles are erected to secure unruly shires, recorded in the Domesday cadastral survey."
            };
            medievalEurope.StartingPressures.Add("Saxon Rebellions: Suppressing insurgent resistance in the northern shires.");
            medievalEurope.StartingPressures.Add("Baronial Feudalism: Balancing autonomy of Anglo-Norman earls against royal chancellery.");
            medievalEurope.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_DOMESDAY_SURVEY",
                Title = "The Great Cadastral Survey",
                Description = "Assess all agrarian manors and maintain fiscal solvency above 1,500 silver pounds.",
                Category = ObjectiveCategory.Economic,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.TreasuryDebenBalance,
                TargetValue = 1500f,
                RequiredMonthsDuration = 12
            });
            medievalEurope.AllowedVictories.Add(VictoryType.HistoricalVictory);
            registry.Register(medievalEurope);

            // ==================== 7. EARLY MODERN GLOBAL (1500 CE) ====================
            var earlyModern = new ScenarioDefinition
            {
                ScenarioId = "EarlyModernGlobal_1500CE",
                Title = "Age of Caravels: The Global Spice Routes",
                HistoricalEra = "Early Modern Era",
                StartingDate = new HistoricalDate(1500, 1, 1),
                PlayerKingdomId = 1,
                PlayerPolityName = "Portuguese Maritime Empire (Casa da Índia)",
                CapitalSettlementName = "Lisbon",
                GeographicRegion = "Atlantic & Indian Ocean Corridors",
                RecommendedDurationYears = 35,
                HistoricalContext = "Year 1500 CE: Vasco da Gama has opened the maritime route to Calicut. " +
                                    "Armed caravels and feitorias (fortified trading posts) compete against Ottoman and Venetian spice monopolies."
            };
            earlyModern.StartingPressures.Add("Oceanic Supply Lines: Immense travel time and crew scurvy mortality on the Cape Route.");
            earlyModern.StartingPressures.Add("Artillery & Metallurgy: Scaling cannon bronze foundry casting and gunpowder logistics.");
            earlyModern.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_SPICE_MONOPOLY",
                Title = "Mastery of the Indian Ocean",
                Description = "Secure lucrative spice import flows, building royal mercantile reserves above 5,000 gold cruzados.",
                Category = ObjectiveCategory.Economic,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.TreasuryDebenBalance,
                TargetValue = 5000f,
                RequiredMonthsDuration = 12
            });
            earlyModern.AllowedVictories.Add(VictoryType.EconomicDominance);
            registry.Register(earlyModern);

            // ==================== 8. INDUSTRIAL REVOLUTION (1820 CE) ====================
            var industrial = new ScenarioDefinition
            {
                ScenarioId = "IndustrialRevolution_1820CE",
                Title = "Steam & Iron: The Great Transformation",
                HistoricalEra = "Industrial Revolution",
                StartingDate = new HistoricalDate(1820, 1, 1),
                PlayerKingdomId = 1,
                PlayerPolityName = "British Industrial Empire",
                CapitalSettlementName = "Manchester & London",
                GeographicRegion = "Western Europe & Global Empire",
                RecommendedDurationYears = 40,
                HistoricalContext = "Year 1820 CE: James Watt's rotary steam engines and puddling furnace ironworks revolutionize manufacturing. " +
                                    "Urban migration fuels sprawling textile cities while coal extraction demands deep shaft pumps and iron rails."
            };
            industrial.StartingPressures.Add("Urban Cholera & Sanitation: Rapidly multiplying urban populations overwhelm municipal infrastructure.");
            industrial.StartingPressures.Add("Coal Extraction Bottlenecks: Flooded pitheads require continuous coal-powered pumping.");
            industrial.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_WORKSHOP_OF_THE_WORLD",
                Title = "Workshop of the World",
                Description = "Reach an urban demographic population of at least 50,000 citizens supported by mechanized manufacturing.",
                Category = ObjectiveCategory.Civilizational,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.TotalPopulationThreshold,
                TargetValue = 50000f,
                RequiredMonthsDuration = 12
            });
            industrial.AllowedVictories.Add(VictoryType.DevelopmentVictory);
            industrial.AllowedVictories.Add(VictoryType.HistoricalVictory);
            registry.Register(industrial);

            // ==================== 9. FERTILE CRESCENT MESOPOTAMIA (1750 BCE) ====================
            var mesopotamia = new ScenarioDefinition
            {
                ScenarioId = "FertileCrescent_Mesopotamia",
                Title = "Cradle of Law: Hammurabi's Mesopotamia",
                HistoricalEra = "Middle Bronze Age",
                StartingDate = new HistoricalDate(-1750, 1, 1),
                PlayerKingdomId = 20,
                PlayerPolityName = "Kingdom of Babylonia",
                CapitalSettlementName = "Babylon (Gate of the Gods)",
                GeographicRegion = "Tigris & Euphrates Alluvial Plain",
                RecommendedDurationYears = 25,
                HistoricalContext = "Year 1750 BCE: Hammurabi reigns from Babylon. Alluvial canal networks divert the violent spring snowmelt floods of the Euphrates. Cuneiform laws govern property, water rights, and trade across Sumer and Akkad."
            };
            mesopotamia.StartingPressures.Add("Spring Flood Siltation: Destructive spring snowmelt floods require continuous levee maintenance.");
            mesopotamia.StartingPressures.Add("Soil Salinization: Intensive irrigation gradually salinizes clay soils, forcing shifts to hardy six-row barley.");
            mesopotamia.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_CODE_OF_HAMMURABI",
                Title = "The Rule of Divine Justice",
                Description = "Maintain royal treasury reserves above 2,500 silver deben and administrative stability above 0.80.",
                Category = ObjectiveCategory.Political,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.TreasuryDebenBalance,
                TargetValue = 2500f,
                RequiredMonthsDuration = 12
            });
            mesopotamia.AllowedVictories.Add(VictoryType.HistoricalVictory);
            mesopotamia.AllowedVictories.Add(VictoryType.EconomicDominance);
            registry.Register(mesopotamia);

            // ==================== 10. OLD KINGDOM GENESIS (2500 BCE) ====================
            var oldKingdom = new ScenarioDefinition
            {
                ScenarioId = "OldKingdom_Genesis",
                Title = "The Pyramid Age: Dynasty of the Sun",
                HistoricalEra = "Early Dynastic & Old Kingdom",
                StartingDate = new HistoricalDate(-2500, 1, 1),
                PlayerKingdomId = 30,
                PlayerPolityName = "Old Kingdom of Egypt",
                CapitalSettlementName = "Memphis (Inebu-hedj)",
                GeographicRegion = "Lower Nile & Giza Plateau",
                RecommendedDurationYears = 30,
                HistoricalContext = "Year 2500 BCE: The 4th Dynasty commands unified Egypt from the White Walls of Memphis. Royal scribes levy corvée labor and grain tithes to quarry Tura limestone and raise the monumental pyramids of Giza."
            };
            oldKingdom.StartingPressures.Add("Monumental Quarry Logistics: Moving tens of thousands of ashlar blocks requires vast logistics and grain surpluses.");
            oldKingdom.StartingPressures.Add("Cataract Frontiers: Guarding the southern gold and ivory corridor at Elephantine against nomadic raiders.");
            oldKingdom.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_PYRAMID_COMPLETION",
                Title = "Horizon of Khufu",
                Description = "Sustain at least 2,000 tons of grain in royal storehouses and complete the Great Pyramid complex.",
                Category = ObjectiveCategory.Civilizational,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.FoodSecurityMonths,
                TargetValue = 2000f,
                RequiredMonthsDuration = 6
            });
            oldKingdom.AllowedVictories.Add(VictoryType.HistoricalVictory);
            oldKingdom.AllowedVictories.Add(VictoryType.CulturalInstitution);
            registry.Register(oldKingdom);

            // ==================== 11. AEGEAN BRONZE THALASSOCRACY (1300 BCE) ====================
            var aegean = new ScenarioDefinition
            {
                ScenarioId = "AegeanBronze",
                Title = "Golden Mycenae & the Minotaur's Realm",
                HistoricalEra = "Late Bronze Age (Aegean)",
                StartingDate = new HistoricalDate(-1300, 1, 1),
                PlayerKingdomId = 10,
                PlayerPolityName = "Kingdom of Mycenae",
                CapitalSettlementName = "Mycenae Citadel",
                GeographicRegion = "Peloponnese & Cyclades Islands",
                RecommendedDurationYears = 20,
                HistoricalContext = "Year 1300 BCE: Homeric Wanakes govern wealthy citadels behind Cyclopean walls. Mycenaean galleys dominate Aegean sea lanes, trading olive oil, bronze armor, and wine with Minoan Knossos."
            };
            aegean.StartingPressures.Add("Mediterranean Aridity: Rain-fed agriculture depends upon seasonal winter rainfall.");
            aegean.StartingPressures.Add("Maritime Pirate Raids: Sea routes are threatened by Lukka and early Sea Peoples flotillas.");
            aegean.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_AEGEAN_HEGEMONY",
                Title = "Thalassocracy of the Wanax",
                Description = "Drill 400 armored spearmen and accumulate 1,500 silver deben in maritime trade profits.",
                Category = ObjectiveCategory.Military,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.DrilledSoldiersCount,
                TargetValue = 400f,
                RequiredMonthsDuration = 6
            });
            aegean.AllowedVictories.Add(VictoryType.HistoricalVictory);
            aegean.AllowedVictories.Add(VictoryType.EconomicDominance);
            registry.Register(aegean);
        }
    }
}
