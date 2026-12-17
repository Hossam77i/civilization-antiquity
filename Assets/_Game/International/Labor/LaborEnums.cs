namespace Game.International.Labor
{
    public enum ProfessionCategory : byte
    {
        BasicAgriculturalLabor = 0,
        BasicConstructionLabor = 1,
        MiningLabor = 2,
        CraftCarpenter = 3,
        CraftMason = 4,
        CraftMetallurgist = 5,
        CraftShipbuilder = 6,
        SpecialistIrrigationEngineer = 7,
        SpecialistSurveyorAndArchitect = 8,
        SpecialistScribeAdministrator = 9,
        SpecialistPhysicianHealer = 10,
        SpecialistMilitaryInstructor = 11,
        SpecialistDiplomatScholar = 12,
        SpecialistAgronomistBotanist = 13,
        SpecialistAnimalBreeder = 14
    }

    public enum SkillTier : byte
    {
        TierI_Apprentice = 1,
        TierII_Journeyman = 2,
        TierIII_Craftsman = 3,
        TierIV_SeniorSpecialist = 4,
        TierV_MasterExpert = 5
    }

    public enum ExpertContractType : byte
    {
        TemporaryProjectAssignment = 0,
        ConsultingMission = 1,
        ApprenticeshipAndTeachingMission = 2,
        MilitaryTrainingMission = 3,
        PermanentMigration = 4
    }

    public enum WorkforceMarketStatus : byte
    {
        Listed = 0,
        UnderNegotiation = 1,
        Contracted = 2,
        Expired = 3,
        Cancelled = 4
    }
}
