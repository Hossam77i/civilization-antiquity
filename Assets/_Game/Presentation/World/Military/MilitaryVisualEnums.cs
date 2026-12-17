using System;

namespace Game.Presentation.World.Military
{
    public enum FormationVisualStance : byte
    {
        StationedInGarrison = 0,
        DrillingOnParadeGround = 1,
        MarchingInColumn = 2,
        FortifiedEntrenchedCamp = 3,
        BattlePhalanxDeployed = 4,
        RoutingDisorganized = 5
    }

    public enum BattlefieldOutcomeVisual : byte
    {
        DecisivePharaonicTriumph = 0,
        CostlyPyrrhicVictory = 1,
        StalemateMutualWithdrawal = 2,
        CrushingDefeat = 3
    }
}
