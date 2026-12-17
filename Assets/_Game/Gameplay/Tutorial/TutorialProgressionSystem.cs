using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.International.Chronicle;
using Game.Simulation.Government;
using Game.Simulation.Monuments;
using Game.Simulation.Society;
using Game.Simulation.World;
using Game.Time;

namespace Game.Gameplay.Tutorial
{
    public enum FastOnboardingStage : byte
    {
        FarmlandDiscovery = 0,
        ConstructionDiscovery = 1,
        PopulationAndEducation = 2,
        GovernanceAndTrade = 3,
        SandboxFreePlay = 4
    }

    public sealed class TutorialStep
    {
        public int StepIndex { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Instruction { get; init; } = string.Empty;
        public string HistoricalExplanation { get; init; } = string.Empty;
        public string ActionHint { get; init; } = string.Empty;
        public string CostAndConsequence { get; init; } = string.Empty;
        public string WhyItMatters { get; init; } = string.Empty;
        public string RecommendedActionKey { get; init; } = string.Empty;
        public bool IsCompleted { get; set; } = false;
    }

    public enum PriorityThreatLevel : byte
    {
        Stable = 0,
        Caution = 1,
        Critical = 2
    }

    public sealed class PriorityAssessment
    {
        public PriorityThreatLevel ThreatLevel { get; set; } = PriorityThreatLevel.Stable;
        public string Headline { get; set; } = string.Empty;
        public string Recommendation { get; set; } = string.Empty;
        public string Reasoning { get; set; } = string.Empty;
        public float DaysOfGrainRunway { get; set; } = 180f;
        public string ActionShortcut { get; set; } = string.Empty;
    }

    public sealed record GlossaryItem(
        string Term,
        string Pronunciation,
        string Category,
        string Definition,
        string HistoricalSignificance
    );

    /// <summary>
    /// Progressive disclosure onboarding and guided discovery engine.
    /// Evaluates live deterministic simulation state to produce contextual recommendations,
    /// action-oriented tutorial milestones, and historical terminology explanations.
    /// Strictly guarantees 0 B steady-state heap allocations during continuous evaluation.
    /// </summary>
    public sealed class TutorialProgressionSystem
    {
        private readonly List<TutorialStep> _steps = new(20);
        private readonly PriorityAssessment _cachedAssessment = new();
        private readonly Dictionary<string, GlossaryItem> _glossary = new(StringComparer.OrdinalIgnoreCase);
        private GlossaryItem[] _glossaryArray = Array.Empty<GlossaryItem>();

        public int CurrentStepIndex { get; private set; } = 0;
        public bool IsTutorialActive { get; set; } = true;
        public bool IsCompleted => CurrentStepIndex >= _steps.Count;
        public int CompletedStepsCount => CurrentStepIndex;
        public int TotalStepsCount => _steps.Count;

        // Fast Onboarding State
        public FastOnboardingStage FastStage { get; set; } = FastOnboardingStage.FarmlandDiscovery;
        public bool IsSandboxModeUnlocked => FastStage == FastOnboardingStage.SandboxFreePlay;

        public TutorialStep CurrentStep => CurrentStepIndex < _steps.Count ? _steps[CurrentStepIndex] : null;

        public event Action<TutorialStep> OnStepCompleted;

        public TutorialProgressionSystem()
        {
            InitializeSteps();
            InitializeGlossary();
        }

        public void CompleteCurrentStep()
        {
            if (CurrentStepIndex < _steps.Count)
            {
                var step = _steps[CurrentStepIndex];
                step.IsCompleted = true;
                CurrentStepIndex++;
                OnStepCompleted?.Invoke(step);
            }
        }

        public void SkipTutorial()
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                _steps[i].IsCompleted = true;
            }
            CurrentStepIndex = _steps.Count;
            IsTutorialActive = false;
        }

        public void UnlockSandboxMode()
        {
            FastStage = FastOnboardingStage.SandboxFreePlay;
            SkipTutorial();
        }

        public void Reset()
        {
            CurrentStepIndex = 0;
            IsTutorialActive = true;
            FastStage = FastOnboardingStage.FarmlandDiscovery;
            for (int i = 0; i < _steps.Count; i++)
            {
                _steps[i].IsCompleted = false;
            }
        }

        #region Physical Simulation Action Handlers (Fast Onboarding)

        public bool PlantCropOnParcel(SimulationWorld world, uint parcelId, ushort cropId, int laborAssigned)
        {
            if (world == null) return false;

            for (int i = 0; i < world.Parcels.Count; i++)
            {
                var parcel = world.Parcels[i];
                if (parcel.ParcelId == parcelId || (parcelId == 0 && i == 0))
                {
                    parcel.CurrentCropId = cropId;
                    parcel.GrowthStage = CropGrowthStage.SeedSown;
                    parcel.DaysInCurrentStage = 0;
                    parcel.BaseFertility = (byte)Math.Min(255, parcel.BaseFertility + 10);
                    world.Parcels[i] = parcel;

                    var polity = world.Polities != null && world.Polities.Count > 0 ? world.Polities[0] : null;
                    if (polity != null)
                    {
                        polity.GranaryGrainTons = Math.Max(0f, polity.GranaryGrainTons - 15f);
                    }

                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.CropIntroductionInitiated,
                        1, 1, 1,
                        world.Clock != null ? world.Clock.CurrentDate : new HistoricalDate(-1250, 1, 15),
                        1,
                        $"Cultivation commenced on parcel #{parcel.ParcelId}: Crop #{cropId} sown with {laborAssigned} labor assigned.");

                    if (FastStage == FastOnboardingStage.FarmlandDiscovery)
                    {
                        FastStage = FastOnboardingStage.ConstructionDiscovery;
                    }

                    if (CurrentStepIndex <= 4)
                    {
                        CompleteCurrentStep();
                    }
                    return true;
                }
            }
            return false;
        }

        public bool CommissionBuilding(SimulationWorld world, string buildingName, float debenCost, int laborRequired)
        {
            if (world == null) return false;

            var polity = world.Polities != null && world.Polities.Count > 0 ? world.Polities[0] : null;
            if (polity != null)
            {
                polity.TreasurySilverDeben = Math.Max(0f, polity.TreasurySilverDeben - debenCost);
            }

            var date = world.Clock != null ? world.Clock.CurrentDate : new HistoricalDate(-1250, 1, 15);
            if (world.Monuments != null)
            {
                world.Monuments.RegisterProject(
                    buildingName,
                    MonumentCategory.Urban,
                    "Municipal Expansion",
                    1, 1, 1,
                    ProjectSponsorType.SovereignRuler,
                    date,
                    3.5f,
                    EngineeringDiscipline.StructuralMasonry,
                    debenCost,
                    maintenanceDeben: 8.0f,
                    chronicle: world.Chronicle);
            }

            world.Chronicle?.RecordEvent(
                0,
                InternationalEventType.MunicipalInfrastructureCommissioned,
                1, 1, 1,
                date,
                2,
                $"Commissioned civic construction: {buildingName} ({debenCost:F0} Deben budget, {laborRequired} masons assigned).");

            if (FastStage == FastOnboardingStage.ConstructionDiscovery)
            {
                FastStage = FastOnboardingStage.PopulationAndEducation;
            }

            if (CurrentStepIndex <= 5)
            {
                CompleteCurrentStep();
            }
            return true;
        }

        public bool EstablishScribalSchool(SimulationWorld world, float debenCost)
        {
            if (world == null) return false;

            var polity = world.Polities != null && world.Polities.Count > 0 ? world.Polities[0] : null;
            if (polity != null)
            {
                polity.TreasurySilverDeben = Math.Max(0f, polity.TreasurySilverDeben - debenCost);
            }

            var date = world.Clock != null ? world.Clock.CurrentDate : new HistoricalDate(-1250, 1, 15);

            if (world.Society?.Education != null)
            {
                world.Society.Education.RegisterInstitution(
                    1,
                    "Thebes House of Life (Scribal School)",
                    EducationInstitutionType.ScribalAcademy,
                    capacity: 80,
                    teacherQuality: 1.25f,
                    maintenanceDeben: 2.0f);
            }

            if (world.Institutions != null)
            {
                world.Institutions.Add(new GovernmentInstitution(
                    (uint)(world.Institutions.Count + 1),
                    1, 1,
                    InstitutionCategory.ScribalChanceryAndArchives,
                    "Scribal House of Life",
                    4.5f));
            }

            world.Chronicle?.RecordEvent(
                0,
                InternationalEventType.ResearchInstitutionFounded,
                1, 1, 1,
                date,
                2,
                $"Chartered Thebes House of Life Scribal School to educate administrators and scribes.");

            if (FastStage == FastOnboardingStage.PopulationAndEducation)
            {
                FastStage = FastOnboardingStage.GovernanceAndTrade;
            }

            if (CurrentStepIndex <= 8)
            {
                CompleteCurrentStep();
            }
            return true;
        }

        public bool EnactGovernanceMinistry(SimulationWorld world, string ministryName, float debenCost)
        {
            if (world == null) return false;

            var polity = world.Polities != null && world.Polities.Count > 0 ? world.Polities[0] : null;
            if (polity != null)
            {
                polity.TreasurySilverDeben = Math.Max(0f, polity.TreasurySilverDeben - debenCost);
                polity.Legitimacy = Math.Min(1.0f, polity.Legitimacy + 0.05f);
            }

            var date = world.Clock != null ? world.Clock.CurrentDate : new HistoricalDate(-1250, 1, 15);

            if (world.Institutions != null)
            {
                world.Institutions.Add(new GovernmentInstitution(
                    (uint)(world.Institutions.Count + 1),
                    1, 1,
                    InstitutionCategory.TreasuryAndFiscalBureau,
                    ministryName,
                    5.0f));
            }

            world.Chronicle?.RecordEvent(
                0,
                InternationalEventType.PoliticalReformEnacted,
                1, 1, 1,
                date,
                2,
                $"Royal Vizier Decree: Established {ministryName}.");

            FastStage = FastOnboardingStage.SandboxFreePlay;
            SkipTutorial();
            return true;
        }

        public bool DispatchTradeCaravan(SimulationWorld world, float exportGrainTons, float importCopperDeben)
        {
            if (world == null) return false;

            var polity = world.Polities != null && world.Polities.Count > 0 ? world.Polities[0] : null;
            if (polity != null)
            {
                polity.GranaryGrainTons = Math.Max(0f, polity.GranaryGrainTons - exportGrainTons);
                polity.TreasurySilverDeben += importCopperDeben;
            }

            var date = world.Clock != null ? world.Clock.CurrentDate : new HistoricalDate(-1250, 1, 15);

            world.Chronicle?.RecordEvent(
                0,
                InternationalEventType.TradeCaravanDelivered,
                1, 3, 1,
                date,
                2,
                $"Nile Trade Expedition completed: Exported {exportGrainTons:F0}t grain to Byblos, returning +{importCopperDeben:F0} Deben copper and timber.");

            FastStage = FastOnboardingStage.SandboxFreePlay;
            SkipTutorial();
            return true;
        }

        #endregion

        #region State-Aware Action Triggers

        public void NotifyCameraMoved()
        {
            if (IsTutorialActive && CurrentStepIndex == 0)
            {
                CompleteCurrentStep();
            }
        }

        public void NotifyTimeSpeedChanged(bool isRunning)
        {
            if (IsTutorialActive && isRunning)
            {
                if (CurrentStepIndex == 2 || CurrentStepIndex == 15)
                {
                    CompleteCurrentStep();
                }
            }
        }

        public void NotifySettlementSelected(uint settlementId)
        {
            if (IsTutorialActive)
            {
                if (CurrentStepIndex == 1 && settlementId == 1) // Thebes
                {
                    CompleteCurrentStep();
                }
            }
        }

        public void NotifyLayerToggled(string layerName)
        {
            if (IsTutorialActive)
            {
                if (CurrentStepIndex == 3 && string.Equals(layerName, "Agriculture", StringComparison.OrdinalIgnoreCase))
                {
                    CompleteCurrentStep();
                }
                else if (CurrentStepIndex == 4 && string.Equals(layerName, "Environment", StringComparison.OrdinalIgnoreCase))
                {
                    CompleteCurrentStep();
                }
            }
        }

        public void NotifyDecreeEnacted(string decreeName)
        {
            if (IsTutorialActive)
            {
                if (CurrentStepIndex == 4 || CurrentStepIndex == 9 || CurrentStepIndex == 10 || CurrentStepIndex == 17)
                {
                    CompleteCurrentStep();
                }
            }
        }

        #endregion

        #region Contextual Priority Evaluation

        private const string CriticalHeadline = "🔴 CRITICAL: Royal Granary Food Reserves Depleting Rapidly";
        private const string CriticalRecommendation = "Action Required: Enact Emergency Grain Rationing in Thebes";
        private const string CriticalReasoning = "Grain reserves are falling rapidly. Reducing daily rationing slows consumption until the next annual harvest in Shemu.";

        private const string DredgeHeadline = "🟡 Silt Accumulation: Canal Dredging Window Closing";
        private const string DredgeRecommendation = "Recommended: Authorize Irrigation Canal Dredging";
        private const string DredgeReasoning = "The floodwaters will recede in less than 45 days. Dredging canal locks now ensures floodwater reaches high basin terraces, boosting emmer crop yields by +18%.";

        private const string UnrestHeadline = "🟡 Civil Unrest: Provincial Stability Fragile";
        private const string UnrestRecommendation = "Recommended: Lower Harvest Tithes or Supply Relief Grain";
        private const string UnrestReasoning = "Discontented citizens and temple priesthoods are refusing state labor obligations, threatening monument projects.";

        private const string StableHeadline = "🟢 Realm Prosperous: Food Runway Secure & Granaries Well Stocked";
        private const string StableRecommendation = "Focus: Expand Agricultural Acreage and Develop Craft Workshops";
        private const string StableReasoning = "The state granaries and royal treasury are stable. Investing surplus silver in copper foundries and carpentry boatyards expands civil capacity.";

        public PriorityAssessment EvaluateCurrentPriorities(SimulationWorld world)
        {
            if (world == null) return _cachedAssessment;

            var polity = world.Polities != null && world.Polities.Count > 0 ? world.Polities[0] : null;
            float grainStock = polity?.GranaryGrainTons ?? 4820f;
            float totalPop = 0f;
            if (world.Settlements != null && world.Settlements.Count > 0)
            {
                for (int i = 0; i < world.Settlements.Count; i++)
                {
                    totalPop += world.Settlements[i].TotalPopulation;
                }
            }
            if (totalPop <= 0f) totalPop = 32500f;

            float dailyGrainDemand = Math.Max(1f, totalPop * 0.00086f); // Approx 28 tons/day
            float grainRunwayDays = grainStock / dailyGrainDemand;

            _cachedAssessment.DaysOfGrainRunway = grainRunwayDays;

            int dayOfYear = 12;
            if (world.Clock != null)
            {
                var d = world.Clock.CurrentDate;
                dayOfYear = (d.Month - 1) * 30 + d.Day;
            }
            // Days: 1-120: Akhet (Flood), 121-240: Peret (Sowing/Growth), 241-360: Shemu (Harvest)

            if (grainRunwayDays < 60f)
            {
                _cachedAssessment.ThreatLevel = PriorityThreatLevel.Critical;
                _cachedAssessment.Headline = CriticalHeadline;
                _cachedAssessment.Recommendation = CriticalRecommendation;
                _cachedAssessment.Reasoning = CriticalReasoning;
                _cachedAssessment.ActionShortcut = "Rationing";
            }
            else if (dayOfYear >= 75 && dayOfYear <= 120) // Late Akhet: flood recedes soon
            {
                _cachedAssessment.ThreatLevel = PriorityThreatLevel.Caution;
                _cachedAssessment.Headline = DredgeHeadline;
                _cachedAssessment.Recommendation = DredgeRecommendation;
                _cachedAssessment.Reasoning = DredgeReasoning;
                _cachedAssessment.ActionShortcut = "Dredge";
            }
            else if (polity != null && polity.Stability < 0.50f)
            {
                _cachedAssessment.ThreatLevel = PriorityThreatLevel.Caution;
                _cachedAssessment.Headline = UnrestHeadline;
                _cachedAssessment.Recommendation = UnrestRecommendation;
                _cachedAssessment.Reasoning = UnrestReasoning;
                _cachedAssessment.ActionShortcut = "TaxPolicy";
            }
            else
            {
                _cachedAssessment.ThreatLevel = PriorityThreatLevel.Stable;
                _cachedAssessment.Headline = StableHeadline;
                _cachedAssessment.Recommendation = StableRecommendation;
                _cachedAssessment.Reasoning = StableReasoning;
                _cachedAssessment.ActionShortcut = "Inspect";
            }

            return _cachedAssessment;
        }

        #endregion

        #region Historical Terminology Glossary

        public GlossaryItem GetGlossaryDefinition(string term)
        {
            if (string.IsNullOrEmpty(term)) return null;
            _glossary.TryGetValue(term.Trim(), out var item);
            return item;
        }

        public GlossaryItem[] GetAllGlossaryItems() => _glossaryArray;

        private void InitializeGlossary()
        {
            _glossary.Clear();
            AddGlossary("Kemet", "kuh-MET", "Geography & State", 
                "The Black Land: Ancient Egyptian name for their realm, derived from the fertile black alluvium deposited by the annual Nile flood.",
                "Distinguished from Deshret ('The Red Land'), the arid, hostile desert surrounding the river corridor.");

            AddGlossary("Akhet", "AH-khet", "Calendar & Agriculture", 
                "The Season of Inundation (July–October). The Nile overflows its banks, depositing fresh volcanic silt across the agricultural plains.",
                "Farming is paused during the flood; seasonal labor is mobilized under state corvée for monumental architecture.");

            AddGlossary("Peret", "PEH-ret", "Calendar & Agriculture", 
                "The Season of Emergence / Planting (November–February). Floodwaters recede through regulated canal sluice gates.",
                "Farmers plow the soft silt mud with wooden ard plows and sow emmer wheat, barley, and flax.");

            AddGlossary("Shemu", "SHEH-moo", "Calendar & Agriculture", 
                "The Season of Low Water / Harvest (March–June). The dry season when grain is reaped with flint sickles and stored.",
                "The river drops to its lowest stage, exposing sandbars until the next annual flood cycle.");

            AddGlossary("Deben", "DEH-ben", "Economy & Weights", 
                "The standard New Kingdom Egyptian unit of weight (~91 grams of copper), functioning as the universal unit of account.",
                "Egypt operated a non-coinage barter economy where cattle, grain, beer, and linen were valued in copper Deben.");

            AddGlossary("Corvée", "kor-VAY", "Governance & Labor", 
                "Mandatory seasonal state labor obligation owed by citizens to the crown for maintaining dikes, canals, and temples.",
                "Workers received daily royal grain, beer, and garlic rations in exchange for physical civil service.");

            AddGlossary("Shaduf", "shah-DOOF", "Technology & Irrigation", 
                "A human-powered water-lifting lever consisting of a pivoting wooden beam, clay counterweight, and leather bucket.",
                "Invented during the New Kingdom, allowing farmers to irrigate elevated terraces above the natural river level.");

            AddGlossary("Tabun", "tah-BOON", "Domestic Architecture", 
                "A conical clay bread baking oven located within private residential courtyards.",
                "Heated with dried cattle dung and palm thatch, producing the staple flatbread diet of the population.");

            AddGlossary("Malqaf", "mahl-KAHF", "Climatic Architecture", 
                "An angled rooftop architectural windcatcher scoop facing northwest to capture cooling Mediterranean breezes.",
                "Passive cooling infrastructure channeling air down through living chambers and water jars.");

            AddGlossary("Ma'at", "mah-AHT", "Religion & Ethics", 
                "The central ancient Egyptian concept of truth, cosmic balance, universal order, justice, and righteousness.",
                "The supreme religious duty of the Pharaoh was to uphold Ma'at and repel Isfet (chaos, injustice, and famine).");

            AddGlossary("Fellah", "feh-LAH", "Social Castes", 
                "Agricultural peasant farmer cultivating the fertile basin floodplains of the Nile.",
                "Comprised over 80% of ancient Egypt's population, providing the agricultural grain base sustaining the kingdom.");

            _glossaryArray = new List<GlossaryItem>(_glossary.Values).ToArray();
        }

        private void AddGlossary(string term, string pron, string cat, string def, string hist)
        {
            _glossary[term] = new GlossaryItem(term, pron, cat, def, hist);
        }

        #endregion

        #region Steps Definition

        private void InitializeSteps()
        {
            _steps.Clear();
            AddStep(1, "World Navigation", 
                "Pan across the Nile Valley with WASD or arrow keys; zoom with scroll or pinch.", 
                "The Nile River carved a fertile green ribbon through the surrounding Sahara and Arabian deserts.",
                "Press WASD or drag the screen to explore your realm.",
                "Cost: None | Effect: Explores geography and neighboring provinces.",
                "Observing regional topography reveals where floodwaters naturally collect.",
                "Navigate");

            AddStep(2, "Settlement Inspection", 
                "Click on Thebes (Waset) or press '📍 Thebes' to inspect its civic administrative dashboard.", 
                "Thebes was the religious and ceremonial heart of the New Kingdom and cult center of Amun-Ra.",
                "Click '📍 Thebes' in the sub-bar or select the city in the 3D world.",
                "Cost: None | Effect: Opens Thebes civic dashboard, population health, and granary stores.",
                "Understanding your capital's grain consumption and labor reserves is essential to governance.",
                "InspectThebes");

            AddStep(3, "Time & The River", 
                "The simulation is paused. Press Play (▶ 1x) to watch history advance daily.", 
                "History moves in continuous daily increments governed by physical and seasonal laws.",
                "Click ▶ 1x in the top right to start the simulation clock.",
                "Cost: None | Effect: Advances calendar daily; population consumes grain.",
                "Time progress allows floodwaters to crest and economic transactions to resolve.",
                "PlayTime");

            AddStep(4, "Agricultural Basins", 
                "Toggle the Agriculture layer ('🌾 Agri') on the bottom dock to inspect field parcels.", 
                "The agricultural plain was divided into natural catchment basins that trapped the floodwaters.",
                "Click '○ 🌾 Agri' in the bottom dock to reveal field boundaries.",
                "Cost: None | Effect: Renders agricultural parcels, irrigation ditches, and fellahin.",
                "Visualizing fields reveals which parcels receive adequate flood silt.",
                "AgriLayer");

            AddStep(5, "Canal Infrastructure", 
                "Inspect irrigation canals. Authorize canal dredging in the Settlement card before Peret sowing.", 
                "Local governors managed canal locks to prevent premature drainage and ensure even silt distribution.",
                "Click '🌊 Dredge' in the Thebes settlement card.",
                "Cost: 250 Silver Deben | Effect: Cleans 3.5km of canal locks; +18% irrigation efficiency.",
                "Dredged canals prevent water stagnation and ensure high terrace fields receive moisture.",
                "DredgeCanals");

            AddStep(6, "Nile Inundation (Akhet)", 
                "Observe the seasonal flood ribbon expanding during Akhet.", 
                "The flood began around mid-July, depositing nutrient-rich black volcanic silt carried from Ethiopia.",
                "Watch the river width scale and alluvium darken as the flood reaches its peak.",
                "Cost: None | Effect: Annual alluvium fertilization for the upcoming crop cycle.",
                "A strong flood guarantees agricultural wealth; a weak flood signals drought.",
                "FloodWatch");

            AddStep(7, "Food Security & Granaries", 
                "Check the Royal Granary grain reserves on the Top HUD.", 
                "Granary stores were the central defense against years of low Nile flood (the 'Seven Lean Years').",
                "Observe the 'Grain' readout in the top bar. Keep runway above 120 days.",
                "Cost: 28 Tons/day consumption | Effect: Maintains civilian health and stability.",
                "Famine rapidly collapses state legitimacy and triggers temple strikes.",
                "FoodSecurity");

            AddStep(8, "Labor & Workshops", 
                "Inspect municipal workshops producing copper chisels, pottery, and linen.", 
                "Craft specialization depended entirely upon agricultural surpluses freeing labor from farming.",
                "Open the Settlement Inspector's Economy tab to view active artisan guilds.",
                "Cost: Labor and raw copper/clay | Effect: Produces finished tools and trade barter goods.",
                "High-tier crafts increase the trade value of Thebes in international markets.",
                "Workshops");

            AddStep(9, "Markets & Barter", 
                "Review commodity exchange rates in the municipal bazaar.", 
                "Bronze Age Egypt functioned as a barter economy utilizing the deben as a unit of account.",
                "Click '○ 🚢 Trade' on the dock to observe cargo barges and market stalls.",
                "Cost: None | Effect: Visualizes trade routes connecting Upper and Lower Egypt.",
                "Trade surpluses allow importing cedar timber from Byblos and copper from Timna.",
                "TradeReview");

            AddStep(10, "Palace Monarchy", 
                "Open the Realm / Governance panel to review institutional capacity.", 
                "Pharaoh was both divine intermediary and chief administrator of the realm.",
                "Click '👑 Realm' in the top bar to inspect royal decree authority.",
                "Cost: None | Effect: Displays royal legitimacy, vizier bureaucracy, and laws.",
                "Strong state capacity reduces provincial corruption and tax evasion.",
                "RealmReview");

            AddStep(11, "Taxation & Tithes", 
                "Examine harvest tithes and tariffs in the Policy Panel.", 
                "Taxes were collected in kind (grain, cattle, linen, wine) by palace scribes.",
                "Click '📜 Decrees' in the bottom dock to review tax policy.",
                "Cost: Unrest on high taxes | Effect: Generates royal treasury revenue.",
                "Balancing taxation against peasant satisfaction maintains cosmic order (Ma'at).",
                "TaxPolicy");

            AddStep(12, "Military Formations", 
                "Inspect the Theban garrison infantry and chariot brigades.", 
                "The New Kingdom army was a professional force combining composite bow archers and chariots.",
                "Click '○ ⚔ Mil' in the bottom dock to view garrisons and forts.",
                "Cost: Monthly grain and copper upkeep | Effect: Deters border incursions.",
                "A strong military deters Sea Peoples raids and secures southern gold mines.",
                "MilitaryReview");

            AddStep(13, "Regional Diplomacy", 
                "Review neighboring polities in Nubia and the Levant.", 
                "Egypt maintained vassal relationships and diplomatic marriages with regional powers.",
                "Pan north to Per-Ramses and northeast to Byblos across the Mediterranean coast.",
                "Cost: Diplomatic gifts | Effect: Maintains peace and open trade conduits.",
                "Secure borders protect trade convoys hauling precious lapis lazuli and silver.",
                "Diplomacy");

            AddStep(14, "Empirical Science", 
                "Observe problem generation and observation records in the Science view.", 
                "Egyptian science focused on geometry for land resurveying after floods and medicine.",
                "Inspect municipal workshops solving metal casting and canal grade problems.",
                "Cost: Dedicated artisan time | Effect: Unlocks superior agricultural yields.",
                "Scientific innovations permanently improve state productivity.",
                "ScienceReview");

            AddStep(15, "Monument Construction", 
                "Inspect active construction sites and stone hauling sleds.", 
                "Monumental architecture was built by well-fed corvée workers during the idle flood season.",
                "Observe stone barges bringing limestone downriver to the Karnak precinct.",
                "Cost: Large food and stone investments | Effect: Elevates divine royal legitimacy.",
                "Temples immortalize your reign and satisfy the priesthood of Amun-Ra.",
                "MonumentReview");

            AddStep(16, "Time Controls Mastery", 
                "Toggle simulation speeds (Play 1x, 2x, 5x, or Pause).", 
                "History moves in continuous daily increments governed by physical and demographic laws.",
                "Test '⏩ 2x' and '⚡ 5x' to observe seasonal transitions rapidly.",
                "Cost: Faster game pace | Effect: Rapidly advances through months.",
                "Use high speed during tranquil growing periods; pause when crises emerge.",
                "SpeedMastery");

            AddStep(17, "Ecological Consequences", 
                "Advance through the harvest season and review granary yield.", 
                "Actions taken during sowing directly manifest in harvest yields 120 days later.",
                "Observe granary reserves surge as the harvest is gathered in Shemu.",
                "Cost: Daily grain consumed | Effect: Granary restocked for the coming year.",
                "Harvest yields validate your irrigation investments.",
                "HarvestYield");

            AddStep(18, "Strategic Council", 
                "Set a strategic priority (e.g. Expand Agriculture or Defend Realm).", 
                "Strategic plans direct state investments and bureaucratic attention over multi-year horizons.",
                "Choose a multi-year national focus to guide administrative appointments.",
                "Cost: Political capital | Effect: Alignment bonuses to chosen state sector.",
                "Focusing state capacity accelerates progress toward victory conditions.",
                "StrategicFocus");

            AddStep(19, "Crisis Management", 
                "Review emerging problems in the Situation Center.", 
                "Unchecked drought, corruption, or epidemics trigger compounding cascading failures.",
                "Inspect alerts in the situation tracker whenever red warnings appear.",
                "Cost: Timely state intervention | Effect: Prevents civil collapse.",
                "Early intervention stops minor problems from turning into dynastic ruin.",
                "CrisisManage");

            AddStep(20, "Grand Objectives", 
                "Open the Campaign Objective Tracker to review your primary victory conditions.", 
                "Rule with justice (Ma'at) and achieve eternal glory for the Two Lands.",
                "Review your 5-year, 20-year, and 100-year dynastic campaign objectives.",
                "Cost: Lifelong dedication | Effect: Immortality in the historical chronicles.",
                "Lead the Two Lands to eternal harmony and defeat the Bronze Age Collapse.",
                "GrandVictory");
        }

        private void AddStep(int idx, string title, string instruction, string hist, string hint, string costEffect, string why, string key)
        {
            _steps.Add(new TutorialStep
            {
                StepIndex = idx,
                Title = title,
                Instruction = instruction,
                HistoricalExplanation = hist,
                ActionHint = hint,
                CostAndConsequence = costEffect,
                WhyItMatters = why,
                RecommendedActionKey = key
            });
        }

        #endregion
    }
}
