using Game.Time;

namespace Game.International.Chronicle
{
    public enum InternationalEventType : ushort
    {
        AidMissionDispatched = 100,
        AidReliefDelivered = 101,
        AidMissionDefaulted = 102,
        StrategicDependencyElevated = 103,
        
        WorkforceContractSigned = 200,
        ExpertApprenticeTrained = 201,
        ExpertContractExpired = 202,
        SpecialistDefection = 203,
        
        JointResearchFounded = 300,
        ResearchBreakthroughAchieved = 301,
        ResearchDeadEndEncountered = 302,
        TechnologyAdopted = 303,
        
        IntelligenceOperationDispatched = 400,
        IntelligenceReportAcquired = 401,
        InformationSoldOnMarket = 402,
        SpyCapturedAndExposed = 403,
        ForeignSubversionIntercepted = 404,
        DiplomaticCrisisErupted = 405,
        
        SeasonalHydrologyTransition = 500,
        AnnualAstronomicalMilestone = 501,
        ResourceDepleted = 502,
        TradeCaravanDispatched = 503,
        TradeCaravanDelivered = 504,
        MilitaryProcurementExecuted = 505,
        ProductionCycleCompleted = 506,

        CropIntroductionInitiated = 600,
        CropAcclimatizationTrialSucceeded = 601,
        CropAcclimatizationTrialFailed = 602,
        NewLandraceCultivarEstablished = 603,
        LivestockBreedingLineSelected = 604,
        LivestockEpidemicOutbreak = 605,

        ScientificObservationRecorded = 700,
        ScientificHypothesisProposed = 701,
        ScientificExperimentStarted = 702,
        ScientificExperimentCompleted = 703,
        ScientificKnowledgeCreated = 704,
        ScientificKnowledgeUpdated = 705,
        ScientificTechniqueDeveloped = 706,
        ScientificPrototypeCreated = 707,
        ScientificPrototypeTested = 708,
        ScientificValidationCompleted = 709,
        ScientificKnowledgeTransferred = 710,
        ResearchInstitutionFounded = 711,

        MaterialProcessAttempted = 720,
        MaterialProcessSucceeded = 721,
        MaterialProcessFailed = 722,
        MaterialTransformed = 723,
        MaterialWasteProduced = 724,
        MaterialSubstituted = 725,
        MaterialExperimentObserved = 726,

        ResearchProblemDetected = 730,
        ResearchProblemEscalated = 731,
        ResearchProblemUpdated = 732,
        ResearchProblemResolved = 733,
        ResearchProblemReactivated = 734,

        CandidateExperimentDesigned = 740,
        CandidateExperimentStarted = 741,
        CandidateExperimentFailed = 742,
        CandidateExperimentCompleted = 743,
        EmpiricalObservationRecorded = 744,
        ScientificKnowledgeUpdatedByExperiment = 745,
        ExperimentReplicationCompleted = 746,
        UnexpectedDiscoveryObserved = 747,

        ValidatedProcessCreated = 750,
        TechnologyValidated = 751,
        TechnologyDocumented = 752,
        TechnologyEquivalenceRecognized = 753,
        TechnologySuperseded = 754,

        RetoolingStarted = 760,
        EquipmentConstructed = 761,
        EquipmentInstalled = 762,
        WorkerTrainingStarted = 763,
        WorkerTrainingCompleted = 764,
        CalibrationCompleted = 765,
        TrialProductionCompleted = 766,
        ProductionCapabilityCreated = 767,
        RetoolingBlocked = 768,
        RetoolingFailed = 769,
        RetoolingRecovered = 770,

        EconomicEvaluationStarted = 780,
        InvestmentOpportunityCreated = 781,
        InvestmentAccepted = 782,
        CapitalCommitted = 783,
        WorkingCapitalReserved = 784,
        EconomicAdoptionStarted = 785,
        ProductionStarted = 786,
        ProductionScaled = 787,
        EconomicAdoptionSuspended = 788,
        EconomicAdoptionRejected = 789,
        EconomicAdoptionFailed = 790,
        EconomicAdoptionReactivated = 791,
        InvestmentReturned = 792,
        InvestmentLossRealized = 793,

        KnowledgeRecordCreated = 800,
        KnowledgeDerivedFromEvidence = 801,
        KnowledgeVersionCreated = 802,
        KnowledgeHoldingCreated = 803,
        KnowledgeHoldingUpdated = 804,
        KnowledgeTechnologyLinkCreated = 805,
        KnowledgeEquivalenceLinked = 806,

        ExpertiseGainedFromPractice = 810,
        ExpertiseGainedFromResearch = 811,
        CodifiedArtifactCreated = 820,
        CodifiedArtifactPreserved = 821,
        CodifiedArtifactDecayed = 822,
        KnowledgeNetworkNodeRegistered = 830,
        KnowledgeNetworkEdgeCreated = 831,
        KnowledgeNetworkEdgeUpdated = 832,
        TranslationAttempted = 840,
        TranslationCompleted = 841,
        TranslationImpairedByFriction = 842,

        SecrecyRegimeEstablished = 850,
        SecrecyBreached = 851,
        TrustEstablished = 852,
        TrustDegraded = 853,

        ApprenticeshipContractCreated = 860,
        ApprenticeshipContractCompleted = 861,
        ApprenticeshipContractTerminated = 862,

        ScholarMissionDispatched = 870,
        ScholarMissionCompleted = 871,
        ScholarMissionFailed = 872,

        LocalAssimilationStarted = 880,
        LocalAssimilationCompleted = 881,
        LocalAssimilationFailed = 882,

        KnowledgeHoldingDegraded = 890,
        KnowledgeHoldingLost = 891,
        KnowledgeHoldingObsolescent = 892,
        KnowledgeTransferAttempted = 893,
        KnowledgeTransferCompleted = 894,

        // Military Events (900-920)
        MilitaryCommandNodeCreated = 900,
        MilitaryOfficerCommissioned = 901,
        MilitaryOfficerPromoted = 902,
        MilitaryAcademyEstablished = 903,
        MilitaryAcademyGraduation = 904,
        MilitaryDoctrineAdopted = 905,
        MilitarySupplyDepotEstablished = 906,
        MilitarySupplyShortage = 907,
        BattlePlanned = 908,
        BattleCommenced = 909,
        BattleTacticalRoundExecuted = 910,
        BattleConcluded = 911,
        FormationRouted = 912,
        MilitaryCommandOverloaded = 913,
        BattleCasualtiesSustained = 914,
        WeaponWearProblemGenerated = 915,

        // Civics & Municipalities (920-935)
        CitySpecializationEmergence = 920,
        CitySpecializationShifted = 921,
        MunicipalDistrictDeveloped = 922,
        MunicipalInfrastructureCommissioned = 923,
        MunicipalWaterCrisis = 924,
        MunicipalSanitationFriction = 925,
        UrbanMigrationWave = 926,
        MunicipalBudgetDeficit = 927,
        MunicipalPublicWorksCompleted = 928,
        CityCharterGranted = 929,

        // Public Health & Pharmaceuticals (940-960)
        EpidemicOutbreak = 940,
        EpidemicContained = 941,
        EpidemicSpread = 942,
        WaterborneContaminationDetected = 943,
        MedicalInstitutionFounded = 944,
        PharmaceuticalRemedyFormulated = 945,
        MedicalClinicalTrialCompleted = 946,
        PublicHealthQuarantineEnacted = 947,
        MilitaryCampDiseaseOutbreak = 948,
        MedicalKnowledgeTransferred = 949,
        MedicalProblemGenerated = 950,

        // Stage 2.5: Culture, Tourism & Natural Hazards (960-999)
        CulturalElementFounded = 960,
        CulturalTraditionDiffused = 961,
        CulturalSynthesisFormed = 962,
        LanguageDialectDiverged = 963,
        CulturalFestivalCommenced = 964,
        CulturalFestivalConcluded = 965,
        CulturalArtifactCreated = 966,
        CulturalInstitutionEstablished = 967,
        TourismFlowEstablished = 970,
        TourismReputationElevated = 971,
        TourismReputationDegraded = 972,
        NaturalHazardErupted = 980,
        NaturalDisasterDamageSustained = 981,
        DisasterEmergencyResponseMobilized = 982,
        DisasterReconstructionCompleted = 983,
        DisasterEngineeringProblemGenerated = 984,
        DisasterMemorialConstituted = 985,

        // Stage 2.6: Factions, Politics, Elections & Succession (1000-1040)
        PoliticalFactionFormed = 1000,
        PoliticalFactionDissolved = 1001,
        PoliticalCoalitionFormed = 1002,
        PoliticalCoalitionFractured = 1003,
        PoliticalDemandIssued = 1004,
        PoliticalReformEnacted = 1005,
        RulerAccession = 1010,
        RulerAbdication = 1011,
        RulerDeceased = 1012,
        SuccessionCrisisTriggered = 1013,
        SuccessionCrisisResolved = 1014,
        RegencyEstablished = 1015,
        RegencyTerminated = 1016,
        ElectionConcluded = 1020,
        PoliticalOfficeAppointed = 1021,
        PoliticalOfficeDismissed = 1022,
        PoliticalViolenceAttempted = 1025,
        CoupAttempted = 1026,
        CoupSucceeded = 1027,
        RebellionDeclared = 1030,
        RebellionSuppressed = 1031,
        CivilWarErupted = 1032,
        CivilWarConcluded = 1033,
        GovernmentStructureTransformed = 1035,

        // Stage 2.7: Diplomacy, Intelligence & Non-State Actors (1050-1100)
        TreatySigned = 1050,
        TreatyViolated = 1051,
        TreatyExpired = 1052,
        AllianceFormed = 1053,
        AllianceBroken = 1054,
        WarDeclared = 1055,
        PeaceSigned = 1056,
        DiplomaticMissionDispatched = 1060,
        DiplomaticMissionConcluded = 1061,
        ForeignAidDispatched = 1065,
        TributePaid = 1066,
        VassalageEstablished = 1067,
        VassalageSevered = 1068,
        ForeignClaimantSupported = 1070,
        ForeignFactionFunded = 1071,
        ProxyConflictErupted = 1072,
        IntelligenceAcquired = 1080,
        SpyCaptured = 1081,
        DeceptionDisseminated = 1082,
        DeceptionExposed = 1083,
        NonStateActorFormed = 1090,
        MercenaryContractSigned = 1091,
        MercenaryContractTerminated = 1092,
        PiracyRaidExecuted = 1093,
        TribalRaidExecuted = 1094,
        RefugeeWaveArrived = 1095,

        // Stage 2.8: Trade, Logistics & Maritime Networks (1100-1145)
        TradeRouteEstablished = 1100,
        TradeRouteSevered = 1101,
        TradeRouteRerouted = 1102,
        PortFacilityCommissioned = 1105,
        PortExpanded = 1106,
        PortBlockaded = 1107,
        PortBlockadeLifted = 1108,
        MaritimeStormEncountered = 1110,
        MaritimeCargoPlundered = 1111,
        CaravanDispatched = 1115,
        CaravanAmbushed = 1116,
        CustomsTariffImposed = 1120,
        SmugglingOperationDetected = 1121,
        SmuggledContrabandSeized = 1122,
        StorageDepotConstructed = 1125,
        CargoSpoilageRecorded = 1126,
        MerchantGuildChartered = 1130,
        ForeignTradingPostOpened = 1131,
        TradeHubElevated = 1135,
        StrategicCommodityEmbargoed = 1140,

        // Stage 2.9: Great Projects, Wonders & Monumental Architecture (1150-1190)
        ProjectProposed = 1150,
        ProjectApproved = 1151,
        ProjectRejected = 1152,
        ProjectConstructionBegan = 1155,
        ProjectMilestoneReached = 1156,
        ProjectConstructionDelayed = 1157,
        ProjectMaterialShortage = 1158,
        ProjectLaborDiscontent = 1159,
        ProjectCorruptionExposed = 1160,
        ProjectEngineeringFailure = 1161,
        ProjectCompleted = 1165,
        ProjectDedicated = 1166,
        ProjectRenovated = 1167,
        ProjectDamagedByDisaster = 1170,
        ProjectDamagedByWar = 1171,
        ProjectRepaired = 1172,
        ProjectAbandoned = 1175,
        ProjectDesecratedOrPlundered = 1176,
        EmergentWonderRecognized = 1180,
        PilgrimageInaugurated = 1185,

        // Stage 2.10 Macro-Historical, Emergent World & Causal Continua Events
        FamineErupted = 1200,
        FamineOvercome = 1201,
        DemographicBoom = 1202,
        DemographicCollapse = 1203,
        MassMigrationTriggered = 1205,
        MassMigrationSettled = 1206,
        UrbanizationSurge = 1208,
        DeurbanizationCrisis = 1209,
        GoldenAgeDawned = 1210,
        GoldenAgeConcluded = 1211,
        DarkAgeBegan = 1212,
        CivilizationRecovery = 1213,
        EpochalStateCollapse = 1215,
        SuccessorStateFormed = 1216,
        ImperialConsolidation = 1218,
        ImperialFragmentation = 1219,
        TradeNetworkBoom = 1222,
        CommercialCrossroadsEmerged = 1223,
        TechnologicalFlourishing = 1225,
        TechnologicalRegression = 1226,
        CulturalSyncretismEmerged = 1230,
        HistoricalMemoryCommemorated = 1235,
        MacroHistoricalArcRecognized = 1240
    }

    /// <summary>
    /// Immutable causal record payload for international events.
    /// Preserves strict historical causality through ParentRecordId references.
    /// </summary>
    public readonly struct InternationalChronicleRecord
    {
        public readonly uint RecordId;
        public readonly uint ParentRecordId; // 0 if root cause event
        public readonly InternationalEventType EventType;
        public readonly uint InitiatorKingdomId;
        public readonly uint TargetKingdomId;
        public readonly ushort TerritoryId;
        public readonly HistoricalDate OccurrenceDate;
        public readonly byte SeverityTier;   // 1=Minor, 2=Significant, 3=Major, 4=Catastrophic
        public readonly string NarrativeSummary;

        public InternationalChronicleRecord(
            uint recordId,
            uint parentRecordId,
            InternationalEventType eventType,
            uint initiatorId,
            uint targetId,
            ushort territoryId,
            HistoricalDate date,
            byte severity,
            string summary)
        {
            RecordId = recordId;
            ParentRecordId = parentRecordId;
            EventType = eventType;
            InitiatorKingdomId = initiatorId;
            TargetKingdomId = targetId;
            TerritoryId = territoryId;
            OccurrenceDate = date;
            SeverityTier = severity;
            NarrativeSummary = summary;
        }
    }
}
