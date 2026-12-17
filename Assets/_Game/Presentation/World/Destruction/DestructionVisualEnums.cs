using System;

namespace Game.Presentation.World.Destruction
{
    public enum DisasterVisualType : byte
    {
        CatastrophicFloodBreach = 0,
        SevereDroughtAridity = 1,
        VirulentContagionOutbreak = 2,
        EarthquakeStructuralRubble = 3,
        WarfarePlunderAndBurn = 4
    }

    public enum DisasterRecoveryStage : byte
    {
        ActiveCrisisDevastation = 0,
        EmergencyDebrisClearing = 1,
        CivicReconstructionInProgress = 2,
        RestoredWithResilienceScars = 3
    }
}
