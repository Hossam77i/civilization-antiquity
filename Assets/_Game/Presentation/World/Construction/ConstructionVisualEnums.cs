using System;

namespace Game.Presentation.World.Construction
{
    public enum ProjectVisualStage : byte
    {
        SiteSurveyAndClearing = 0,    // Leveling ground, alignment stakes
        FoundationExcavation = 1,     // Trenches dug, bedrock leveling
        RampedScaffoldingCore = 2,    // Mudbrick construction ramps, rough limestone core
        RisingSuperstructure = 3,     // Monolithic lintels raised, middle tiers
        CasingAndPolishing = 4,       // Tura fine limestone casing, carving hieroglyphs
        DedicatedCompletedMonument = 5 // Finished, painted reliefs, golden pyramidion
    }

    public enum ConstructionCampActivityLevel : byte
    {
        DormantUnfunded = 0,
        ModerateLabor = 1,
        IntenseCorvéeMobilization = 2,
        MothballedStalled = 3
    }
}
