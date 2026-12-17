using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Labor;
using Game.Simulation.Population;

namespace Game.Simulation.Progression
{
    public sealed class DifficultyProfile
    {
        public GameDifficultyMode Mode { get; init; }
        public float StartingGrainMultiplier { get; init; }
        public float StartingSilverMultiplier { get; init; }
        public float RewardMultiplier { get; init; }
        public float StartingMarketStockMultiplier { get; init; }
        public int AssistanceCooldownDays { get; init; }
        public int MaxEmergencyReliefGrants { get; init; }
        public float DistressGrainThresholdTons { get; init; }
        public float DistressSilverThresholdDeben { get; init; }
    }

    public sealed class ProgressionRewardSpec
    {
        public float SilverDeben { get; init; }
        public float GrainTons { get; init; }
        public CommodityType SecondaryCommodity { get; init; }
        public float SecondaryCommodityTons { get; init; }
        public ushort AddCitizens { get; init; }
        public ProfessionCategory CitizenProfession { get; init; } = ProfessionCategory.BasicAgriculturalLabor;
        public float ResearchProgressBoost { get; init; }
        public ushort BoostTechId { get; init; }
        public float LegitimacyDelta { get; init; }
        public float StabilityDelta { get; init; }
        public float DiscontentReduction { get; init; }
        public float GranaryStorageCapacityDelta { get; init; }
        public float LiteracyBoost { get; init; }
        public FeatureUnlockId UnlockFeature { get; init; }
        public string UnlockLexiconTerm { get; init; } = string.Empty;
        public string MilestoneKey { get; init; } = string.Empty;
        public string SummaryFallback { get; init; } = string.Empty;
    }

    public sealed class ProgressionTaskDefinition
    {
        public string TaskId { get; init; } = string.Empty;
        public byte ChapterIndex { get; init; } // 1..12 (or 0 for recovery)
        public ProgressionTaskCategory Category { get; init; } = ProgressionTaskCategory.Primary;
        public string PrerequisiteTaskId { get; init; } = string.Empty;
        public string TitleKey { get; init; } = string.Empty;
        public string TitleFallback { get; init; } = string.Empty;
        public string DescriptionKey { get; init; } = string.Empty;
        public string DescriptionFallback { get; init; } = string.Empty;
        public string WhyKey { get; init; } = string.Empty;
        public string WhyFallback { get; init; } = string.Empty;
        public string HowKey { get; init; } = string.Empty;
        public string HowFallback { get; init; } = string.Empty;
        public float TargetValue { get; init; } = 1f;
        public ProgressionUiDomain TargetDomain { get; init; } = ProgressionUiDomain.Chronicle;
        public ProgressionFocusTarget FocusTarget { get; init; } = ProgressionFocusTarget.CapitalSettlement;
        public FeatureUnlockId RequiredFeatureForAction { get; init; } = FeatureUnlockId.None;
        public ProgressionRewardSpec Reward { get; init; } = new();
    }

    public sealed class ProgressionChapterDefinition
    {
        public byte ChapterIndex { get; init; }
        public string ChapterId { get; init; } = string.Empty;
        public string TitleKey { get; init; } = string.Empty;
        public string TitleFallback { get; init; } = string.Empty;
        public string SubtitleKey { get; init; } = string.Empty;
        public string SubtitleFallback { get; init; } = string.Empty;
        public string EraSummaryKey { get; init; } = string.Empty;
        public string EraSummaryFallback { get; init; } = string.Empty;
    }

    public static class ProgressionCatalog
    {
        private static readonly DifficultyProfile RelaxedProfile = new()
        {
            Mode = GameDifficultyMode.Relaxed,
            StartingGrainMultiplier = 1.35f,
            StartingSilverMultiplier = 1.35f,
            RewardMultiplier = 1.20f,
            StartingMarketStockMultiplier = 1.25f,
            AssistanceCooldownDays = 25,
            MaxEmergencyReliefGrants = 6,
            DistressGrainThresholdTons = 50f,
            DistressSilverThresholdDeben = 55f
        };

        private static readonly DifficultyProfile StandardProfile = new()
        {
            Mode = GameDifficultyMode.Standard,
            StartingGrainMultiplier = 1.00f,
            StartingSilverMultiplier = 1.00f,
            RewardMultiplier = 1.00f,
            StartingMarketStockMultiplier = 1.00f,
            AssistanceCooldownDays = 40,
            MaxEmergencyReliefGrants = 4,
            DistressGrainThresholdTons = 45f,
            DistressSilverThresholdDeben = 40f
        };

        private static readonly DifficultyProfile ChallengingProfile = new()
        {
            Mode = GameDifficultyMode.Challenging,
            StartingGrainMultiplier = 0.80f,
            StartingSilverMultiplier = 0.80f,
            RewardMultiplier = 0.85f,
            StartingMarketStockMultiplier = 0.85f,
            AssistanceCooldownDays = 60,
            MaxEmergencyReliefGrants = 3,
            DistressGrainThresholdTons = 35f,
            DistressSilverThresholdDeben = 28f
        };

        public static DifficultyProfile GetDifficultyProfile(GameDifficultyMode mode)
        {
            return mode switch
            {
                GameDifficultyMode.Relaxed => RelaxedProfile,
                GameDifficultyMode.Challenging => ChallengingProfile,
                _ => StandardProfile
            };
        }

        public static readonly IReadOnlyList<ProgressionChapterDefinition> Chapters = new[]
        {
            new ProgressionChapterDefinition { ChapterIndex = 1, ChapterId = "ch01", TitleKey = "prog.ch1.title", TitleFallback = "Chapter 1: The First Settlement", SubtitleKey = "prog.ch1.sub", SubtitleFallback = "Survey young Thebes along the Nile banks and sow your first basin." },
            new ProgressionChapterDefinition { ChapterIndex = 2, ChapterId = "ch02", TitleKey = "prog.ch2.title", TitleFallback = "Chapter 2: Securing Food & Water", SubtitleKey = "prog.ch2.sub", SubtitleFallback = "Dredge irrigation channels, expand harvests, and raise a vaulted granary." },
            new ProgressionChapterDefinition { ChapterIndex = 3, ChapterId = "ch03", TitleKey = "prog.ch3.title", TitleFallback = "Chapter 3: Housing & Workforce", SubtitleKey = "prog.ch3.sub", SubtitleFallback = "Shelter growing families and strengthen the agricultural and craft labor force." },
            new ProgressionChapterDefinition { ChapterIndex = 4, ChapterId = "ch04", TitleKey = "prog.ch4.title", TitleFallback = "Chapter 4: Wood, Stone & Toolmaking", SubtitleKey = "prog.ch4.sub", SubtitleFallback = "Smelt copper tools and stockpile timber and limestone for civic works." },
            new ProgressionChapterDefinition { ChapterIndex = 5, ChapterId = "ch05", TitleKey = "prog.ch5.title", TitleFallback = "Chapter 5: Markets & Local Trade", SubtitleKey = "prog.ch5.sub", SubtitleFallback = "Charter a village bazaar and dispatch your first river or desert caravan." },
            new ProgressionChapterDefinition { ChapterIndex = 6, ChapterId = "ch06", TitleKey = "prog.ch6.title", TitleFallback = "Chapter 6: Civic Needs & Order", SubtitleKey = "prog.ch6.sub", SubtitleFallback = "Balance grain security, fair royal taxation, and public stability." },
            new ProgressionChapterDefinition { ChapterIndex = 7, ChapterId = "ch07", TitleKey = "prog.ch7.title", TitleFallback = "Chapter 7: Education & Early Tech", SubtitleKey = "prog.ch7.sub", SubtitleFallback = "Charter the House of Life scribal school and master foundational technologies." },
            new ProgressionChapterDefinition { ChapterIndex = 8, ChapterId = "ch08", TitleKey = "prog.ch8.title", TitleFallback = "Chapter 8: Culture & Temples", SubtitleKey = "prog.ch8.sub", SubtitleFallback = "Consecrate a temple sanctuary and unite the people in sacred festivals." },
            new ProgressionChapterDefinition { ChapterIndex = 9, ChapterId = "ch09", TitleKey = "prog.ch9.title", TitleFallback = "Chapter 9: Trade Networks & Diplomacy", SubtitleKey = "prog.ch9.sub", SubtitleFallback = "Dispatch royal envoys, forge pacts, and sail the Levant cedar corridor." },
            new ProgressionChapterDefinition { ChapterIndex = 10, ChapterId = "ch10", TitleKey = "prog.ch10.title", TitleFallback = "Chapter 10: Security & Defense", SubtitleKey = "prog.ch10.sub", SubtitleFallback = "Enlist, equip, drill, and fortify standing guards along the Nile frontier." },
            new ProgressionChapterDefinition { ChapterIndex = 11, ChapterId = "ch11", TitleKey = "prog.ch11.title", TitleFallback = "Chapter 11: A Complex Realm", SubtitleKey = "prog.ch11.sub", SubtitleFallback = "Coordinate multiple workshops, expanding urban districts, and advanced crafts." },
            new ProgressionChapterDefinition { ChapterIndex = 12, ChapterId = "ch12", TitleKey = "prog.ch12.title", TitleFallback = "Chapter 12: The Growing Kingdom", SubtitleKey = "prog.ch12.sub", SubtitleFallback = "Raise enduring monuments and crown a prosperous Bronze Age civilization." }
        };

        public static readonly IReadOnlyList<ProgressionTaskDefinition> Tasks = new[]
        {
            // CHAPTER 1
            new ProgressionTaskDefinition
            {
                TaskId = "t1_observe_realm",
                ChapterIndex = 1,
                Category = ProgressionTaskCategory.Primary,
                TitleKey = "prog.t1_1.title", TitleFallback = "Survey Waset & Begin the Chronicle",
                DescriptionKey = "prog.t1_1.desc", DescriptionFallback = "Inspect your settlement and let the Nile calendar turn for at least 1 day.",
                WhyKey = "prog.t1_1.why", WhyFallback = "Before issuing royal edicts, Pharaoh must understand seasonal flood timing and settlement stores.",
                HowKey = "prog.t1_1.how", HowFallback = "Tap 1x or +1d on the top bar to advance time by one day.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Chronicle,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 25f, GrainTons = 15f,
                    UnlockFeature = FeatureUnlockId.FarmlandPanel,
                    UnlockLexiconTerm = "Kemet",
                    SummaryFallback = "+25 Deben, +15t Grain, Unlocks Farmland"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t1_sow_first_field",
                ChapterIndex = 1,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t1_observe_realm",
                TitleKey = "prog.t1_2.title", TitleFallback = "Sow Your First Emmer Field",
                DescriptionKey = "prog.t1_2.desc", DescriptionFallback = "Assign villagers to plant Emmer Wheat on a fertile Nile floodplain parcel.",
                WhyKey = "prog.t1_2.why", WhyFallback = "Uncultivated silt yields nothing; early sowing secures the village against dry months.",
                HowKey = "prog.t1_2.how", HowFallback = "Open Farmland at the bottom bar and tap Sow Emmer Wheat.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Farmland,
                FocusTarget = ProgressionFocusTarget.FirstFarmParcel,
                RequiredFeatureForAction = FeatureUnlockId.FarmlandPanel,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 30f, GrainTons = 25f,
                    UnlockFeature = FeatureUnlockId.ConstructionPanel,
                    UnlockLexiconTerm = "Akhet",
                    SummaryFallback = "+30 Deben, +25t Grain, Unlocks Construction"
                }
            },

            // CHAPTER 2
            new ProgressionTaskDefinition
            {
                TaskId = "t2_cultivate_two_fields",
                ChapterIndex = 2,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t1_sow_first_field",
                TitleKey = "prog.t2_1.title", TitleFallback = "Cultivate 2 Active Nile Basins",
                DescriptionKey = "prog.t2_1.desc", DescriptionFallback = "Ensure at least 2 floodplain parcels are actively planted with crops.",
                WhyKey = "prog.t2_1.why", WhyFallback = "A single plot cannot sustain a growing village across poor Nile floods.",
                HowKey = "prog.t2_1.how", HowFallback = "Cycle to Parcel #2 in Farmland and issue a sowing edict.",
                TargetValue = 2f,
                TargetDomain = ProgressionUiDomain.Farmland,
                FocusTarget = ProgressionFocusTarget.FirstFarmParcel,
                RequiredFeatureForAction = FeatureUnlockId.FarmlandPanel,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 35f, GrainTons = 20f,
                    UnlockFeature = FeatureUnlockId.IrrigationControls,
                    UnlockLexiconTerm = "Shaduf",
                    SummaryFallback = "+35 Deben, +20t Grain, Unlocks Irrigation Controls"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t2_irrigate_basin",
                ChapterIndex = 2,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t2_cultivate_two_fields",
                TitleKey = "prog.t2_2.title", TitleFallback = "Dredge Basin Irrigation Sluice",
                DescriptionKey = "prog.t2_2.desc", DescriptionFallback = "Open a basin feeder sluice or elevate parcel irrigation access to retain silt moisture.",
                WhyKey = "prog.t2_2.why", WhyFallback = "Channeling Nile water doubles harvest resilience when dry Shemu winds arrive.",
                HowKey = "prog.t2_2.how", HowFallback = "Open Farmland and tap Open Sluice (Shaduf Canal) on your parcel.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Farmland,
                FocusTarget = ProgressionFocusTarget.IrrigableParcel,
                RequiredFeatureForAction = FeatureUnlockId.IrrigationControls,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 40f, GrainTons = 35f,
                    SummaryFallback = "+40 Deben, +35t Grain"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t2_expand_granary",
                ChapterIndex = 2,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t2_irrigate_basin",
                TitleKey = "prog.t2_3.title", TitleFallback = "Raise a Vaulted Mudbrick Granary",
                DescriptionKey = "prog.t2_3.desc", DescriptionFallback = "Construct or expand granary storage in Construction so harvests do not spoil.",
                WhyKey = "prog.t2_3.why", WhyFallback = "Safe storage preserves seasonal grain surpluses across multiple months.",
                HowKey = "prog.t2_3.how", HowFallback = "Open Build in the bottom bar and construct Expand Royal Granary.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Construction,
                FocusTarget = ProgressionFocusTarget.GranarySite,
                RequiredFeatureForAction = FeatureUnlockId.ConstructionPanel,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 45f, GrainTons = 45f,
                    BoostTechId = 2, ResearchProgressBoost = 0.25f,
                    UnlockFeature = FeatureUnlockId.WorkforceAndHousing,
                    MilestoneKey = "prog.ms.granary",
                    SummaryFallback = "+45 Deben, +45t Grain, +25% Basin Tech, Unlocks Realm Workforce"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "opt_barley_resilience",
                ChapterIndex = 2,
                Category = ProgressionTaskCategory.Optional,
                PrerequisiteTaskId = "t2_cultivate_two_fields",
                TitleKey = "prog.opt_barley.title", TitleFallback = "Optional: Plant Drought-Hardy Barley",
                DescriptionKey = "prog.opt_barley.desc", DescriptionFallback = "Plant Six-Row Barley on at least one drier parcel for drought insurance.",
                WhyKey = "prog.opt_barley.why", WhyFallback = "Barley thrives on marginal sandy soil where emmer wheat struggles.",
                HowKey = "prog.opt_barley.how", HowFallback = "Open Farmland and tap Sow Six-Row Barley on an available parcel.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Farmland,
                FocusTarget = ProgressionFocusTarget.IrrigableParcel,
                RequiredFeatureForAction = FeatureUnlockId.IrrigationControls,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 40f, GrainTons = 25f,
                    UnlockLexiconTerm = "Peret",
                    SummaryFallback = "+40 Deben, +25t Grain"
                }
            },

            // CHAPTER 3
            new ProgressionTaskDefinition
            {
                TaskId = "t3_build_housing",
                ChapterIndex = 3,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t2_expand_granary",
                TitleKey = "prog.t3_1.title", TitleFallback = "Expand Mudbrick Worker Housing",
                DescriptionKey = "prog.t3_1.desc", DescriptionFallback = "Commission civic housing quarters in Construction to house incoming families.",
                WhyKey = "prog.t3_1.why", WhyFallback = "Housing capacity limits settlement growth and protects worker health.",
                HowKey = "prog.t3_1.how", HowFallback = "Open Build and construct Civic Housing / Expansion works.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Construction,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                RequiredFeatureForAction = FeatureUnlockId.ConstructionPanel,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 35f,
                    AddCitizens = 40,
                    CitizenProfession = ProfessionCategory.BasicAgriculturalLabor,
                    SummaryFallback = "+40 Citizens, +35 Deben"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t3_grow_population",
                ChapterIndex = 3,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t3_build_housing",
                TitleKey = "prog.t3_2.title", TitleFallback = "Reach 560+ Residents in Your Realm",
                DescriptionKey = "prog.t3_2.desc", DescriptionFallback = "Grow your village population and stabilize daily grain rations.",
                WhyKey = "prog.t3_2.why", WhyFallback = "A larger workforce powers both farming plots and bronze workshops simultaneously.",
                HowKey = "prog.t3_2.how", HowFallback = "Maintain food reserves and inspect People & Realm growth.",
                TargetValue = 560f,
                TargetDomain = ProgressionUiDomain.RealmPeople,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                RequiredFeatureForAction = FeatureUnlockId.WorkforceAndHousing,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 65f, GrainTons = 30f, LegitimacyDelta = 0.04f,
                    UnlockLexiconTerm = "Fellah",
                    SummaryFallback = "+65 Deben, +30t Grain, +4% Legitimacy"
                }
            },

            // CHAPTER 4
            new ProgressionTaskDefinition
            {
                TaskId = "t4_operate_foundry",
                ChapterIndex = 4,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t3_grow_population",
                TitleKey = "prog.t4_1.title", TitleFallback = "Provision Royal Copper Foundry",
                DescriptionKey = "prog.t4_1.desc", DescriptionFallback = "Support workshop crafting or accumulate at least 15t Bronze Tools / Ingots.",
                WhyKey = "prog.t4_1.why", WhyFallback = "Bronze chisels and tools accelerate agriculture and monumental construction.",
                HowKey = "prog.t4_1.how", HowFallback = "Inspect Construction / Foundry Workshop or fund Craft Foundry Expansion.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Construction,
                FocusTarget = ProgressionFocusTarget.FoundryWorkshop,
                RequiredFeatureForAction = FeatureUnlockId.ConstructionPanel,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 45f,
                    SecondaryCommodity = CommodityType.CopperOre, SecondaryCommodityTons = 30f,
                    SummaryFallback = "+45 Deben, +30t Copper Ore"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t4_material_stockpile",
                ChapterIndex = 4,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t4_operate_foundry",
                TitleKey = "prog.t4_2.title", TitleFallback = "Accumulate Cedar Timber & Stone",
                DescriptionKey = "prog.t4_2.desc", DescriptionFallback = "Stockpile at least 45t Timber and 45t Limestone across your local market.",
                WhyKey = "prog.t4_2.why", WhyFallback = "Markets, river quays, and stone shrines require both cedar framing and cut ashlar.",
                HowKey = "prog.t4_2.how", HowFallback = "Run workshops/quarry works or advance production days to gather stock.",
                TargetValue = 90f,
                TargetDomain = ProgressionUiDomain.Construction,
                FocusTarget = ProgressionFocusTarget.FoundryWorkshop,
                RequiredFeatureForAction = FeatureUnlockId.ConstructionPanel,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 60f,
                    SecondaryCommodity = CommodityType.LimestoneFlux, SecondaryCommodityTons = 40f,
                    UnlockFeature = FeatureUnlockId.TradeAndMarkets,
                    UnlockLexiconTerm = "Deben",
                    MilestoneKey = "prog.ms.commerce",
                    SummaryFallback = "+60 Deben, +40t Stone, Unlocks Commerce & Markets"
                }
            },

            // CHAPTER 5
            new ProgressionTaskDefinition
            {
                TaskId = "t5_charter_market",
                ChapterIndex = 5,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t4_material_stockpile",
                TitleKey = "prog.t5_1.title", TitleFallback = "Charter Theban Marketplace",
                DescriptionKey = "prog.t5_1.desc", DescriptionFallback = "Establish an organized urban bazaar in Commerce or Build.",
                WhyKey = "prog.t5_1.why", WhyFallback = "Bazaars circulate grain and tools among citizens while raising municipal tariffs.",
                HowKey = "prog.t5_1.how", HowFallback = "Open Commerce and tap Charter Marketplace.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.CommerceTrade,
                FocusTarget = ProgressionFocusTarget.HarborQuay,
                RequiredFeatureForAction = FeatureUnlockId.TradeAndMarkets,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 75f,
                    AddCitizens = 15, CitizenProfession = ProfessionCategory.CraftMetallurgist,
                    UnlockLexiconTerm = "Tabun",
                    SummaryFallback = "+75 Deben, +15 Artisan Citizens"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t5_first_trade",
                ChapterIndex = 5,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t5_charter_market",
                TitleKey = "prog.t5_2.title", TitleFallback = "Dispatch Your First Trade Caravan",
                DescriptionKey = "prog.t5_2.desc", DescriptionFallback = "Send grain or regional goods along the Nile or Sinai corridor.",
                WhyKey = "prog.t5_2.why", WhyFallback = "External trade converts domestic agricultural surplus into silver and scarce metals.",
                HowKey = "prog.t5_2.how", HowFallback = "Open Commerce and dispatch a Sinai Caravan or Guided Cargo shipment.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.CommerceTrade,
                FocusTarget = ProgressionFocusTarget.HarborQuay,
                RequiredFeatureForAction = FeatureUnlockId.TradeAndMarkets,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 85f,
                    SecondaryCommodity = CommodityType.CopperOre, SecondaryCommodityTons = 25f,
                    UnlockFeature = FeatureUnlockId.GovernanceAndTaxation,
                    SummaryFallback = "+85 Deben, +25t Copper Ore, Unlocks Royal Governance"
                }
            },

            // CHAPTER 6
            new ProgressionTaskDefinition
            {
                TaskId = "t6_public_order",
                ChapterIndex = 6,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t5_first_trade",
                TitleKey = "prog.t6_1.title", TitleFallback = "Sustain Stability (>=68%) & Food (>=120t)",
                DescriptionKey = "prog.t6_1.desc", DescriptionFallback = "Keep citizen unrest low and royal granary reserves above 120 tons.",
                WhyKey = "prog.t6_1.why", WhyFallback = "Content households pay taxes reliably and avoid work stoppages.",
                HowKey = "prog.t6_1.how", HowFallback = "Monitor Food and Stability on the top bar; release relief if unrest rises.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.RealmGov,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                RequiredFeatureForAction = FeatureUnlockId.GovernanceAndTaxation,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 60f, GrainTons = 25f, LegitimacyDelta = 0.05f,
                    UnlockLexiconTerm = "Ma'at",
                    SummaryFallback = "+60 Deben, +25t Grain, +5% Legitimacy"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t6_fiscal_edict",
                ChapterIndex = 6,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t6_public_order",
                TitleKey = "prog.t6_2.title", TitleFallback = "Enact Fiscal Policy or Royal Reform",
                DescriptionKey = "prog.t6_2.desc", DescriptionFallback = "Adjust tax policy or enact an administrative reform in the Royal Court.",
                WhyKey = "prog.t6_2.why", WhyFallback = "Balanced taxation funds temples and troops without sparking peasant resistance.",
                HowKey = "prog.t6_2.how", HowFallback = "Open Realm -> Court and adjust Tax Policy or Enact Royal Reform.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.RealmGov,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                RequiredFeatureForAction = FeatureUnlockId.GovernanceAndTaxation,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 65f, StabilityDelta = 0.04f,
                    UnlockFeature = FeatureUnlockId.EducationAndResearch,
                    UnlockLexiconTerm = "Corvée",
                    MilestoneKey = "prog.ms.governance",
                    SummaryFallback = "+65 Deben, +4% Stability, Unlocks Scribes & Research"
                }
            },

            // CHAPTER 7
            new ProgressionTaskDefinition
            {
                TaskId = "t7_charter_school",
                ChapterIndex = 7,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t6_fiscal_edict",
                TitleKey = "prog.t7_1.title", TitleFallback = "Charter House of Life Scribal School",
                DescriptionKey = "prog.t7_1.desc", DescriptionFallback = "Establish a House of Life scribal academy to train administrators and researchers.",
                WhyKey = "prog.t7_1.why", WhyFallback = "Literate scribes raise research speed, tax precision, and institutional capacity.",
                HowKey = "prog.t7_1.how", HowFallback = "Open Realm -> Scribes and tap Charter Scribal School.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.RealmScribes,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                RequiredFeatureForAction = FeatureUnlockId.EducationAndResearch,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 80f,
                    AddCitizens = 20, CitizenProfession = ProfessionCategory.SpecialistScribeAdministrator,
                    LiteracyBoost = 0.04f,
                    SummaryFallback = "+80 Deben, +20 Scribes, +4% Literacy"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t7_adopt_first_tech",
                ChapterIndex = 7,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t7_charter_school",
                TitleKey = "prog.t7_2.title", TitleFallback = "Research & Adopt Your First Technology",
                DescriptionKey = "prog.t7_2.desc", DescriptionFallback = "Fund and complete theoretical and practical adoption of any Bronze Age technology.",
                WhyKey = "prog.t7_2.why", WhyFallback = "Adopted technologies permanently elevate irrigation, metallurgy, or statecraft.",
                HowKey = "prog.t7_2.how", HowFallback = "Open Realm -> Research & Scholars, fund research, and adopt a ready breakthrough.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.RealmScribes,
                FocusTarget = ProgressionFocusTarget.FoundryWorkshop,
                RequiredFeatureForAction = FeatureUnlockId.EducationAndResearch,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 95f,
                    SecondaryCommodity = CommodityType.BronzeTools, SecondaryCommodityTons = 20f,
                    LiteracyBoost = 0.04f,
                    UnlockFeature = FeatureUnlockId.CultureAndTemples,
                    SummaryFallback = "+95 Deben, +20t Bronze Tools, Unlocks Culture & Temples"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "opt_sothic_calendar",
                ChapterIndex = 7,
                Category = ProgressionTaskCategory.Optional,
                PrerequisiteTaskId = "t7_charter_school",
                TitleKey = "prog.opt_sothic.title", TitleFallback = "Optional: Raise Kingdom Literacy >= 18%",
                DescriptionKey = "prog.opt_sothic.desc", DescriptionFallback = "Fund multiple scribal sessions or adopt Hieroglyphic Administration / Sothic Calendar.",
                WhyKey = "prog.opt_sothic.why", WhyFallback = "Higher literacy accelerates every future research commission.",
                HowKey = "prog.opt_sothic.how", HowFallback = "Fund Research & Scholars in Realm -> Scribes.",
                TargetValue = 18f,
                TargetDomain = ProgressionUiDomain.RealmScribes,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                RequiredFeatureForAction = FeatureUnlockId.EducationAndResearch,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 90f, LegitimacyDelta = 0.04f,
                    SummaryFallback = "+90 Deben, +4% Legitimacy"
                }
            },

            // CHAPTER 8
            new ProgressionTaskDefinition
            {
                TaskId = "t8_found_temple",
                ChapterIndex = 8,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t7_adopt_first_tech",
                TitleKey = "prog.t8_1.title", TitleFallback = "Consecrate a Cult Temple Precinct",
                DescriptionKey = "prog.t8_1.desc", DescriptionFallback = "Found a temple sanctuary in Construction or Realm Culture to anchor civic devotion.",
                WhyKey = "prog.t8_1.why", WhyFallback = "Temples elevate cultural prestige, royal legitimacy, and spiritual harmony.",
                HowKey = "prog.t8_1.how", HowFallback = "Open Build and construct Temple Sanctuary.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Construction,
                FocusTarget = ProgressionFocusTarget.TempleSite,
                RequiredFeatureForAction = FeatureUnlockId.CultureAndTemples,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 100f, LegitimacyDelta = 0.06f,
                    UnlockLexiconTerm = "Malqaf",
                    SummaryFallback = "+100 Deben, +6% Legitimacy"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t8_hold_festival",
                ChapterIndex = 8,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t8_found_temple",
                TitleKey = "prog.t8_2.title", TitleFallback = "Celebrate a Royal & Religious Festival",
                DescriptionKey = "prog.t8_2.desc", DescriptionFallback = "Sponsor a sacred Nile or Harvest festival to uplift citizens across the realm.",
                WhyKey = "prog.t8_2.why", WhyFallback = "Festivals heal social tension and unite districts behind royal authority.",
                HowKey = "prog.t8_2.how", HowFallback = "Open Realm -> Court and sponsor a Sacred Festival.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.RealmGov,
                FocusTarget = ProgressionFocusTarget.TempleSite,
                RequiredFeatureForAction = FeatureUnlockId.CultureAndTemples,
                Reward = new ProgressionRewardSpec
                {
                    GrainTons = 40f, DiscontentReduction = 0.08f, StabilityDelta = 0.04f,
                    UnlockFeature = FeatureUnlockId.DiplomacyAndEnvoys,
                    MilestoneKey = "prog.ms.culture",
                    SummaryFallback = "+40t Grain, -8% Unrest, Unlocks Diplomacy & Envoys"
                }
            },

            // CHAPTER 9
            new ProgressionTaskDefinition
            {
                TaskId = "t9_send_envoy",
                ChapterIndex = 9,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t8_hold_festival",
                TitleKey = "prog.t9_1.title", TitleFallback = "Dispatch a Royal Envoy Abroad",
                DescriptionKey = "prog.t9_1.desc", DescriptionFallback = "Open foreign diplomacy with Byblos, Per-Ramses, or Timna via envoy or diplomatic gift.",
                WhyKey = "prog.t9_1.why", WhyFallback = "Trusted neighbors lower maritime tariffs and share scarce bronze materials.",
                HowKey = "prog.t9_1.how", HowFallback = "Open Commerce -> Foreign Courts and dispatch an Envoy or Gift.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.CommerceDiplo,
                FocusTarget = ProgressionFocusTarget.ByblosPartner,
                RequiredFeatureForAction = FeatureUnlockId.DiplomacyAndEnvoys,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 95f,
                    SecondaryCommodity = CommodityType.CedarTimber, SecondaryCommodityTons = 35f,
                    SummaryFallback = "+95 Deben, +35t Cedar Timber"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t9_trade_accord",
                ChapterIndex = 9,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t9_send_envoy",
                TitleKey = "prog.t9_2.title", TitleFallback = "Sign a Bilateral Trade Accord & Sail",
                DescriptionKey = "prog.t9_2.desc", DescriptionFallback = "Propose a bilateral trade pact and dispatch a second maritime/caravan shipment.",
                WhyKey = "prog.t9_2.why", WhyFallback = "Treaty discounts and reliable sea corridors sustain an expanding bronze economy.",
                HowKey = "prog.t9_2.how", HowFallback = "In Commerce -> Courts, tap Propose Trade Pact, then sail a Byblos cargo fleet.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.CommerceDiplo,
                FocusTarget = ProgressionFocusTarget.ByblosPartner,
                RequiredFeatureForAction = FeatureUnlockId.DiplomacyAndEnvoys,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 135f,
                    SecondaryCommodity = CommodityType.BronzeIngot, SecondaryCommodityTons = 30f,
                    UnlockFeature = FeatureUnlockId.MilitaryDefense,
                    UnlockLexiconTerm = "Shemu",
                    SummaryFallback = "+135 Deben, +30t Bronze Ingot, Unlocks Military Defense"
                }
            },

            // CHAPTER 10
            new ProgressionTaskDefinition
            {
                TaskId = "t10_recruit_guards",
                ChapterIndex = 10,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t9_trade_accord",
                TitleKey = "prog.t10_1.title", TitleFallback = "Muster & Equip Standing Guards",
                DescriptionKey = "prog.t10_1.desc", DescriptionFallback = "Enlist additional spearmen to protect trade routes and reach 75+ soldiers.",
                WhyKey = "prog.t10_1.why", WhyFallback = "Prosperous granaries attract desert raiders unless deterred by armed patrols.",
                HowKey = "prog.t10_1.how", HowFallback = "Open Military and tap Enlist (+25).",
                TargetValue = 75f,
                TargetDomain = ProgressionUiDomain.Military,
                FocusTarget = ProgressionFocusTarget.GarrisonCamp,
                RequiredFeatureForAction = FeatureUnlockId.MilitaryDefense,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 100f,
                    SecondaryCommodity = CommodityType.BronzeWeapons, SecondaryCommodityTons = 25f,
                    LegitimacyDelta = 0.04f,
                    SummaryFallback = "+100 Deben, +25 Bronze Weapons"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t10_fortify_and_drill",
                ChapterIndex = 10,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t10_recruit_guards",
                TitleKey = "prog.t10_2.title", TitleFallback = "Drill Regiment & Fortify Frontier Camp",
                DescriptionKey = "prog.t10_2.desc", DescriptionFallback = "Train your soldiers to 70%+ readiness and build frontier fortifications.",
                WhyKey = "prog.t10_2.why", WhyFallback = "Disciplined fortified garrisons shield caravans and calm border provinces.",
                HowKey = "prog.t10_2.how", HowFallback = "Open Military and tap Drill Regiment and Fortify Frontier.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Military,
                FocusTarget = ProgressionFocusTarget.GarrisonCamp,
                RequiredFeatureForAction = FeatureUnlockId.MilitaryDefense,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 120f,
                    UnlockFeature = FeatureUnlockId.StrategicOverlays,
                    MilestoneKey = "prog.ms.defense",
                    SummaryFallback = "+120 Deben, Unlocks Strategic Map Overlays Mastery"
                }
            },

            // CHAPTER 11
            new ProgressionTaskDefinition
            {
                TaskId = "t11_diversify_economy",
                ChapterIndex = 11,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t10_fortify_and_drill",
                TitleKey = "prog.t11_1.title", TitleFallback = "Sustain 700+ Citizens & Active Industry",
                DescriptionKey = "prog.t11_1.desc", DescriptionFallback = "Maintain 700+ citizens, 180t+ grain, and at least 2 operating craft/civic workshops.",
                WhyKey = "prog.t11_1.why", WhyFallback = "A complex kingdom balances agriculture, specialized crafts, and healthy stockpiles.",
                HowKey = "prog.t11_1.how", HowFallback = "Ensure your workshops are supplied and your harvests remain steady.",
                TargetValue = 700f,
                TargetDomain = ProgressionUiDomain.Construction,
                FocusTarget = ProgressionFocusTarget.FoundryWorkshop,
                RequiredFeatureForAction = FeatureUnlockId.ConstructionPanel,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 160f, GrainTons = 50f,
                    SecondaryCommodity = CommodityType.LinenTextiles, SecondaryCommodityTons = 25f,
                    SummaryFallback = "+160 Deben, +50t Grain, +25t Linen"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t11_research_mastery",
                ChapterIndex = 11,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t11_diversify_economy",
                TitleKey = "prog.t11_2.title", TitleFallback = "Adopt 2+ Technologies & Civic Growth",
                DescriptionKey = "prog.t11_2.desc", DescriptionFallback = "Complete at least 2 technologies and expand your civic works across districts.",
                WhyKey = "prog.t11_2.why", WhyFallback = "Cumulative scientific mastery marks the transition from chiefdom to Bronze Age state.",
                HowKey = "prog.t11_2.how", HowFallback = "Open Realm -> Research & Scholars to unlock a second Bronze Age technology.",
                TargetValue = 2f,
                TargetDomain = ProgressionUiDomain.RealmScribes,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                RequiredFeatureForAction = FeatureUnlockId.EducationAndResearch,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 180f, LegitimacyDelta = 0.06f,
                    UnlockFeature = FeatureUnlockId.MonumentsAndWonders,
                    SummaryFallback = "+180 Deben, +6% Legitimacy, Unlocks Great Monuments"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "opt_surplus_vault",
                ChapterIndex = 11,
                Category = ProgressionTaskCategory.Optional,
                PrerequisiteTaskId = "t11_diversify_economy",
                TitleKey = "prog.opt_vault.title", TitleFallback = "Optional: Strategic Reserve (400t / 400d)",
                DescriptionKey = "prog.opt_vault.desc", DescriptionFallback = "Accumulate 400t stored grain and 400 Silver Deben simultaneously.",
                WhyKey = "prog.opt_vault.why", WhyFallback = "Deep crown reserves weather multi-year Nile droughts effortlessly.",
                HowKey = "prog.opt_vault.how", HowFallback = "Balance farm harvests, bazaar tariffs, and Byblos shipping.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.CommerceTrade,
                FocusTarget = ProgressionFocusTarget.GranarySite,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 110f, StabilityDelta = 0.05f,
                    SummaryFallback = "+110 Deben, +5% Stability"
                }
            },

            // CHAPTER 12
            new ProgressionTaskDefinition
            {
                TaskId = "t12_build_monument",
                ChapterIndex = 12,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t11_research_mastery",
                TitleKey = "prog.t12_1.title", TitleFallback = "Raise a Royal Stone Monument",
                DescriptionKey = "prog.t12_1.desc", DescriptionFallback = "Commission or fund construction of an enduring royal monument or pylon complex.",
                WhyKey = "prog.t12_1.why", WhyFallback = "Great works inspire generational unity, craftsmanship, and historical memory.",
                HowKey = "prog.t12_1.how", HowFallback = "Open Build and fund Royal Monument works.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Construction,
                FocusTarget = ProgressionFocusTarget.TempleSite,
                RequiredFeatureForAction = FeatureUnlockId.MonumentsAndWonders,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 220f, LegitimacyDelta = 0.08f,
                    SummaryFallback = "+220 Deben, +8% Legitimacy"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "t12_crown_sovereignty",
                ChapterIndex = 12,
                Category = ProgressionTaskCategory.Primary,
                PrerequisiteTaskId = "t12_build_monument",
                TitleKey = "prog.t12_2.title", TitleFallback = "Crown of a Prosperous Civilization",
                DescriptionKey = "prog.t12_2.desc", DescriptionFallback = "Sustain 850+ citizens, 350+ Deben treasury, 70%+ stability, and active trade & defense.",
                WhyKey = "prog.t12_2.why", WhyFallback = "Your small Nile village has matured into a self-sustaining Bronze Age kingdom.",
                HowKey = "prog.t12_2.how", HowFallback = "Oversee prosperous farms, commerce, temples, and troops as all domains harmonize.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Chronicle,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 350f, GrainTons = 120f, LegitimacyDelta = 0.10f,
                    MilestoneKey = "prog.ms.sovereign",
                    SummaryFallback = "+350 Deben, +120t Grain, Sovereign Kingdom Crowned!"
                }
            }
        };

        // Contextual Economic Recovery Tasks (non-blocking, triggered dynamically by EconomicHealthMonitor)
        public static readonly IReadOnlyList<ProgressionTaskDefinition> RecoveryTasks = new[]
        {
            new ProgressionTaskDefinition
            {
                TaskId = "rec_food_emergency",
                ChapterIndex = 0,
                Category = ProgressionTaskCategory.Recovery,
                TitleKey = "prog.rec_food.title", TitleFallback = "Recovery: Secure Emergency Food",
                DescriptionKey = "prog.rec_food.desc", DescriptionFallback = "Sow fallow fields, request Royal Relief rations, or restore granary stock above 60t.",
                WhyKey = "prog.rec_food.why", WhyFallback = "Sustained hunger erodes public order and shrinks your village workforce.",
                HowKey = "prog.rec_food.how", HowFallback = "Sow free wheat/barley plots or tap Request Royal Relief.",
                TargetValue = 60f,
                TargetDomain = ProgressionUiDomain.Farmland,
                FocusTarget = ProgressionFocusTarget.FirstFarmParcel,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 25f, GrainTons = 25f, DiscontentReduction = 0.05f,
                    SummaryFallback = "+25 Deben, +25t Emergency Stabilization"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "rec_treasury_relief",
                ChapterIndex = 0,
                Category = ProgressionTaskCategory.Recovery,
                TitleKey = "prog.rec_silver.title", TitleFallback = "Recovery: Stabilize Royal Treasury",
                DescriptionKey = "prog.rec_silver.desc", DescriptionFallback = "Restore solvency above 60 Deben via caravan trade, taxation, or Royal Relief.",
                WhyKey = "prog.rec_silver.why", WhyFallback = "Empty coffers stall canal maintenance, research, and garrisons.",
                HowKey = "prog.rec_silver.how", HowFallback = "Tap Request Royal Relief or adjust Realm tax / dispatch caravan.",
                TargetValue = 60f,
                TargetDomain = ProgressionUiDomain.RealmGov,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 40f, StabilityDelta = 0.04f,
                    SummaryFallback = "+40 Deben Solvency Recovery Bonus"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "rec_repair_supply",
                ChapterIndex = 0,
                Category = ProgressionTaskCategory.Recovery,
                TitleKey = "prog.rec_chain.title", TitleFallback = "Recovery: Unblock Stalled Production",
                DescriptionKey = "prog.rec_chain.desc", DescriptionFallback = "Resupply stalled workshops with copper or timber via relief, extraction, or market inflow.",
                WhyKey = "prog.rec_chain.why", WhyFallback = "Idle foundries starve construction and tools.",
                HowKey = "prog.rec_chain.how", HowFallback = "Use Royal Relief or dispatch Sinai/Byblos trade to restore input stock.",
                TargetValue = 1f,
                TargetDomain = ProgressionUiDomain.Construction,
                FocusTarget = ProgressionFocusTarget.FoundryWorkshop,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 30f,
                    SecondaryCommodity = CommodityType.CopperOre, SecondaryCommodityTons = 20f,
                    SummaryFallback = "+30 Deben, +20t Copper Ore"
                }
            },
            new ProgressionTaskDefinition
            {
                TaskId = "rec_civic_unrest",
                ChapterIndex = 0,
                Category = ProgressionTaskCategory.Recovery,
                TitleKey = "prog.rec_unrest.title", TitleFallback = "Recovery: Restore Public Order",
                DescriptionKey = "prog.rec_unrest.desc", DescriptionFallback = "Lower public discontent below 35% through food relief, lower taxes, or festivals.",
                WhyKey = "prog.rec_unrest.why", WhyFallback = "Civil disorder halts artisan productivity and threatens state legitimacy.",
                HowKey = "prog.rec_unrest.how", HowFallback = "Lower taxes or release granary rations in Realm.",
                TargetValue = 65f,
                TargetDomain = ProgressionUiDomain.RealmGov,
                FocusTarget = ProgressionFocusTarget.CapitalSettlement,
                Reward = new ProgressionRewardSpec
                {
                    SilverDeben = 30f, LegitimacyDelta = 0.04f,
                    SummaryFallback = "+30 Deben, +4% Legitimacy"
                }
            }
        };

        public static ProgressionTaskDefinition FindTask(string taskId)
        {
            if (string.IsNullOrEmpty(taskId)) return null;
            for (int i = 0; i < Tasks.Count; i++)
            {
                if (string.Equals(Tasks[i].TaskId, taskId, StringComparison.Ordinal))
                    return Tasks[i];
            }
            for (int i = 0; i < RecoveryTasks.Count; i++)
            {
                if (string.Equals(RecoveryTasks[i].TaskId, taskId, StringComparison.Ordinal))
                    return RecoveryTasks[i];
            }
            return null;
        }
    }
}
