using System;
using System.Collections.Generic;

namespace Game.Simulation.Society
{
    public sealed class SocialMovementRecord
    {
        public uint MovementId { get; init; }
        public uint KingdomId { get; init; }
        public SocialMovementType Type { get; init; }
        public float Intensity01 { get; set; }           // 0.0 to 1.0 (agitation level)
        public int MobilizedAdherents { get; set; }
        public int DurationMonths { get; set; }
        public bool IsActive { get; set; }
        public string PrimaryDemand { get; set; }

        public SocialMovementRecord(
            uint movementId,
            uint kingdomId,
            SocialMovementType type,
            float intensity,
            int adherents,
            string demand)
        {
            MovementId = movementId;
            KingdomId = kingdomId;
            Type = type;
            Intensity01 = Math.Clamp(intensity, 0f, 1f);
            MobilizedAdherents = Math.Max(10, adherents);
            DurationMonths = 0;
            IsActive = true;
            PrimaryDemand = demand ?? "Redress of grievances";
        }
    }

    /// <summary>
    /// Governs emergent collective action, social movements, protests, strikes, and rebellions.
    /// Invariant: Movements are NOT scripted random spawns, but emerge from underlying material grievances.
    /// </summary>
    public sealed class SocialConflictAndMovementSystem
    {
        private readonly List<SocialMovementRecord> _activeMovements = new(16);
        private uint _nextMovementId = 1;

        public IReadOnlyList<SocialMovementRecord> ActiveMovements => _activeMovements;

        public void Clear()
        {
            _activeMovements.Clear();
            _nextMovementId = 1;
        }

        public void RestoreMovement(SocialMovementRecord m)
        {
            if (m != null)
            {
                _activeMovements.Add(m);
                if (m.MovementId >= _nextMovementId) _nextMovementId = m.MovementId + 1;
            }
        }

        public SocialMovementRecord TriggerMovement(
            uint kingdomId,
            SocialMovementType type,
            float intensity,
            int adherents,
            string demand)
        {
            for (int i = 0; i < _activeMovements.Count; i++)
            {
                if (_activeMovements[i].KingdomId == kingdomId && _activeMovements[i].Type == type && _activeMovements[i].IsActive)
                {
                    _activeMovements[i].Intensity01 = Math.Max(_activeMovements[i].Intensity01, intensity);
                    _activeMovements[i].MobilizedAdherents += adherents;
                    return _activeMovements[i];
                }
            }

            var record = new SocialMovementRecord(_nextMovementId++, kingdomId, type, intensity, adherents, demand);
            _activeMovements.Add(record);
            return record;
        }

        /// <summary>
        /// Monthly scan of material conditions to evolve or disband collective movements.
        /// Feeds causal public discontent into political systems.
        /// </summary>
        public float StepMonthly(
            uint kingdomId,
            float foodSecurityIndex,
            float taxBurdenPressure,
            float multidimensionalPoverty,
            float giniInequality,
            float debtDistressRatio)
        {
            float totalDiscontentDelta = 0f;

            // 1. Evaluate Emergence Conditions
            // A. Famine / Grain Tax Revolt
            if (foodSecurityIndex < 0.60f || (foodSecurityIndex < 0.75f && taxBurdenPressure > 0.35f))
            {
                TriggerMovement(
                    kingdomId,
                    SocialMovementType.GrainTaxRevolt,
                    intensity: (1.0f - foodSecurityIndex) * 0.8f,
                    adherents: 450,
                    demand: "Emergency grain distribution and cancellation of palace grain tithes.");
            }

            // B. Debt Jubilee Movement (historical Near Eastern reform demand)
            if (debtDistressRatio > 0.40f)
            {
                TriggerMovement(
                    kingdomId,
                    SocialMovementType.AbolitionDebtJubilee,
                    intensity: debtDistressRatio * 0.75f,
                    adherents: 320,
                    demand: "General debt release (andurārum) and return of pledged ancestral fields.");
            }

            // C. Peasant Land Uprising
            if (multidimensionalPoverty > 0.45f && giniInequality > 0.55f)
            {
                TriggerMovement(
                    kingdomId,
                    SocialMovementType.PeasantLandUprising,
                    intensity: multidimensionalPoverty * 0.85f,
                    adherents: 600,
                    demand: "Redistribution of estate lands and abolition of forced labor corvée.");
            }

            // 2. Step and Resolve Active Movements
            for (int i = _activeMovements.Count - 1; i >= 0; i--)
            {
                var mov = _activeMovements[i];
                if (mov.KingdomId != kingdomId || !mov.IsActive) continue;

                mov.DurationMonths++;
                totalDiscontentDelta += mov.Intensity01 * 0.08f;

                // Resolution check: if underlying grievance subsided, movement dissolves
                bool shouldSubside = mov.Type switch
                {
                    SocialMovementType.GrainTaxRevolt => foodSecurityIndex > 0.85f && taxBurdenPressure < 0.35f,
                    SocialMovementType.AbolitionDebtJubilee => debtDistressRatio < 0.20f,
                    SocialMovementType.PeasantLandUprising => multidimensionalPoverty < 0.30f,
                    _ => false
                };

                if (shouldSubside || mov.DurationMonths > 36)
                {
                    mov.Intensity01 -= 0.15f;
                    if (mov.Intensity01 <= 0.05f)
                    {
                        mov.IsActive = false;
                    }
                }
            }

            return Math.Clamp(totalDiscontentDelta, 0f, 0.40f);
        }
    }
}
