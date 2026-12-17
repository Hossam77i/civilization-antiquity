using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Presentation.Map;
using Game.Simulation.Military;
using Game.Simulation.World;

namespace Game.Presentation.World.Military
{
    /// <summary>
    /// Pure C# presentation system translating military formations, tactical training,
    /// fortified encampments, and historical battlefield sites into visual descriptors.
    /// </summary>
    public sealed class MilitaryVisualSystem
    {
        private readonly Dictionary<uint, FormationVisualDescriptor> _formations = new(32);
        private readonly List<BattlefieldMarkerData> _battlefields = new(16);

        public Dictionary<uint, FormationVisualDescriptor> Formations => _formations;
        public IReadOnlyList<BattlefieldMarkerData> Battlefields => _battlefields;

        public bool TryGetFormation(uint formationId, out FormationVisualDescriptor descriptor)
        {
            return _formations.TryGetValue(formationId, out descriptor);
        }

        public void UpdateFromSimulation(SimulationWorld world)
        {
            if (world == null) return;

            for (int i = 0; i < world.Formations.Count; i++)
            {
                var f = world.Formations[i];
                if (!_formations.TryGetValue(f.FormationId, out var vForm))
                {
                    vForm = new FormationVisualDescriptor
                    {
                        FormationId = f.FormationId,
                        KingdomId = f.KingdomId,
                        Name = f.Name,
                        FormationType = f.FormationType,
                        Branch = f.Branch,
                        BannerStyleKey = f.KingdomId == 1 ? "pharaonic_falcon_standard" : "canaanite_sun_banner"
                    };
                    _formations[f.FormationId] = vForm;
                }

                vForm.SettlementId = f.SettlementId;
                vForm.TotalHeadcount = f.TotalHeadcount;
                vForm.CombatPower = f.CalculateEffectiveCombatPower();

                var basePos = MapCoordinateConverter.GetHistoricalSettlementPosition(f.SettlementId);
                // Offset military drill grounds just outside city walls
                vForm.Position = new MapPoint2D(basePos.X + 25f, basePos.Y - 20f);

                if (f.Morale < 0.20f)
                    vForm.Stance = FormationVisualStance.RoutingDisorganized;
                else if (f.Fatigue > 0.60f)
                    vForm.Stance = FormationVisualStance.FortifiedEntrenchedCamp;
                else if (f.TrainingReadiness > 0.70f)
                    vForm.Stance = FormationVisualStance.DrillingOnParadeGround;
                else
                    vForm.Stance = FormationVisualStance.StationedInGarrison;

                vForm.IsFortifiedCamp = vForm.Stance == FormationVisualStance.FortifiedEntrenchedCamp;
            }

            // Extract historical battles from Chronicle
            _battlefields.Clear();
            if (world.Chronicle != null)
            {
                var records = world.Chronicle.AllRecords;
                for (int i = 0; i < records.Count; i++)
                {
                    var r = records[i];
                    if (r.EventType == InternationalEventType.BattleConcluded)
                    {
                        _battlefields.Add(new BattlefieldMarkerData
                        {
                            BattleRecordId = r.RecordId,
                            Position = MapCoordinateConverter.GetHistoricalSettlementPosition(r.InitiatorKingdomId),
                            BattleDate = r.OccurrenceDate,
                            Summary = r.NarrativeSummary,
                            TotalCasualties = 150, // Aggregate indicator
                            Outcome = BattlefieldOutcomeVisual.DecisivePharaonicTriumph
                        });
                    }
                }
            }
        }
    }
}
