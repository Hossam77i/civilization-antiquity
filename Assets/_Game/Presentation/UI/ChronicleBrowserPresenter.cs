using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Presentation.Views;
using Game.Simulation.Chronicle;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    /// <summary>
    /// Interactive presenter for browsing the authoritative historical Chronicle.
    /// Supports causal DAG navigation: Antecedent Cause -> Selected Event -> Consequence Chain.
    /// </summary>
    public sealed class ChronicleBrowserPresenter
    {
        public uint SelectedRecordId { get; private set; } = 0;
        public ChronicleEventReadModel SelectedRecord { get; private set; }
        public ChronicleEventReadModel AntecedentCauseRecord { get; private set; }
        public IReadOnlyList<ChronicleEventReadModel> ConsequenceRecords { get; private set; } = Array.Empty<ChronicleEventReadModel>();
        public IReadOnlyList<ChronicleEventReadModel> FilteredEvents { get; private set; } = Array.Empty<ChronicleEventReadModel>();

        public event Action OnChronicleUpdated;

        public void Refresh(SimulationWorld world, InternationalEventType? filterType = null)
        {
            if (world?.Chronicle == null)
            {
                FilteredEvents = Array.Empty<ChronicleEventReadModel>();
                OnChronicleUpdated?.Invoke();
                return;
            }

            var all = world.Chronicle.AllRecords;
            var list = new List<ChronicleEventReadModel>(all.Count);

            for (int i = all.Count - 1; i >= 0; i--)
            {
                var r = all[i];
                if (filterType.HasValue && r.EventType != filterType.Value) continue;

                list.Add(new ChronicleEventReadModel
                {
                    RecordId = r.RecordId,
                    AntecedentRecordId = r.ParentRecordId,
                    EventType = r.EventType,
                    PrimaryActorId = r.InitiatorKingdomId,
                    SecondaryActorId = r.TargetKingdomId,
                    TerritoryId = r.TerritoryId,
                    OccurrenceDate = r.OccurrenceDate,
                    SeverityTier = r.SeverityTier,
                    NarrativeSummary = r.NarrativeSummary
                });
            }

            FilteredEvents = list;

            if (SelectedRecordId > 0)
            {
                SelectEvent(world, SelectedRecordId);
            }
            else if (list.Count > 0)
            {
                SelectEvent(world, list[0].RecordId);
            }

            OnChronicleUpdated?.Invoke();
        }

        public void SelectEvent(SimulationWorld world, uint recordId)
        {
            if (world?.Chronicle == null || recordId == 0) return;

            SelectedRecordId = recordId;
            if (!world.Chronicle.TryGetRecord(recordId, out var r)) return;

            SelectedRecord = new ChronicleEventReadModel
            {
                RecordId = r.RecordId,
                AntecedentRecordId = r.ParentRecordId,
                EventType = r.EventType,
                PrimaryActorId = r.InitiatorKingdomId,
                SecondaryActorId = r.TargetKingdomId,
                TerritoryId = r.TerritoryId,
                OccurrenceDate = r.OccurrenceDate,
                SeverityTier = r.SeverityTier,
                NarrativeSummary = r.NarrativeSummary
            };

            // Resolve direct antecedent cause
            if (r.ParentRecordId > 0 && world.Chronicle.TryGetRecord(r.ParentRecordId, out var ante))
            {
                AntecedentCauseRecord = new ChronicleEventReadModel
                {
                    RecordId = ante.RecordId,
                    AntecedentRecordId = ante.ParentRecordId,
                    EventType = ante.EventType,
                    PrimaryActorId = ante.InitiatorKingdomId,
                    SecondaryActorId = ante.TargetKingdomId,
                    TerritoryId = ante.TerritoryId,
                    OccurrenceDate = ante.OccurrenceDate,
                    SeverityTier = ante.SeverityTier,
                    NarrativeSummary = ante.NarrativeSummary
                };
            }
            else
            {
                AntecedentCauseRecord = null;
            }

            // Find immediate consequences that link back to this record as their antecedent
            var consequences = new List<ChronicleEventReadModel>();
            var all = world.Chronicle.AllRecords;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].ParentRecordId == recordId)
                {
                    var c = all[i];
                    consequences.Add(new ChronicleEventReadModel
                    {
                        RecordId = c.RecordId,
                        AntecedentRecordId = c.ParentRecordId,
                        EventType = c.EventType,
                        PrimaryActorId = c.InitiatorKingdomId,
                        SecondaryActorId = c.TargetKingdomId,
                        TerritoryId = c.TerritoryId,
                        OccurrenceDate = c.OccurrenceDate,
                        SeverityTier = c.SeverityTier,
                        NarrativeSummary = c.NarrativeSummary
                    });
                }
            }
            ConsequenceRecords = consequences;

            OnChronicleUpdated?.Invoke();
        }

        public void NavigateToAntecedent(SimulationWorld world)
        {
            if (AntecedentCauseRecord != null)
            {
                SelectEvent(world, AntecedentCauseRecord.RecordId);
            }
        }
    }
}
