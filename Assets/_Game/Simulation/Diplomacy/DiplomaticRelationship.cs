using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Multi-dimensional bilateral relationship state between two political actors.
    /// Replaces monolithic 4X integer "opinion" with a causal, multi-axial vector of relational dimensions.
    /// </summary>
    public sealed class DiplomaticRelationship
    {
        public uint ActorIdA { get; }
        public uint ActorIdB { get; }

        // Primary relational axes (0.0f to 1.0f)
        public float Trust { get; set; }
        public float Hostility { get; set; }
        public float Respect { get; set; }
        public float Fear { get; set; }
        public float PrestigeDifference { get; set; } // -1.0f (A inferior to B) to +1.0f (A superior to B)
        public float LegitimacyRecognition { get; set; }
        public float Dependency { get; set; } // 0.0f (independent) to 1.0f (A totally dependent on B)
        public float EconomicInterdependence { get; set; }
        public float MilitaryCooperation { get; set; }
        public float CulturalAffinity { get; set; }
        public float ReligiousAffinity { get; set; }
        public float StrategicAlignment { get; set; }

        // Economic and moral obligations
        public float TributeObligationDeben { get; set; } // Positive: A owes B; Negative: B owes A
        public float GrievanceDebt { get; set; } // Unredressed injuries (0.0f to infinity)

        // State of War
        public bool AtWar { get; set; }
        public HistoricalDate? WarStartDate { get; set; }
        public uint WarAggressorId { get; set; }

        // Historical Memory Roster
        private readonly List<DiplomaticMemory> _memories = new(16);
        public IReadOnlyList<DiplomaticMemory> Memories => _memories;

        public DiplomaticRelationship(uint actorIdA, uint actorIdB)
        {
            if (actorIdA < actorIdB)
            {
                ActorIdA = actorIdA;
                ActorIdB = actorIdB;
            }
            else
            {
                ActorIdA = actorIdB;
                ActorIdB = actorIdA;
            }

            Trust = 0.50f;
            Hostility = 0.10f;
            Respect = 0.50f;
            Fear = 0.10f;
            PrestigeDifference = 0.0f;
            LegitimacyRecognition = 0.70f;
            Dependency = 0.0f;
            EconomicInterdependence = 0.20f;
            MilitaryCooperation = 0.0f;
            CulturalAffinity = 0.50f;
            ReligiousAffinity = 0.50f;
            StrategicAlignment = 0.50f;
            TributeObligationDeben = 0.0f;
            GrievanceDebt = 0.0f;
            AtWar = false;
        }

        public static ulong GetPairKey(uint a, uint b)
        {
            uint min = Math.Min(a, b);
            uint max = Math.Max(a, b);
            return ((ulong)min << 32) | max;
        }

        public void AddMemory(DiplomaticMemory memory)
        {
            if (memory == null) return;
            if (_memories.Count >= 32)
            {
                // Prune oldest memory with lowest magnitude
                int lowestIdx = 0;
                float lowestVal = float.MaxValue;
                for (int i = 0; i < _memories.Count; i++)
                {
                    float mag = MathF.Abs(_memories[i].Impact);
                    if (mag < lowestVal)
                    {
                        lowestVal = mag;
                        lowestIdx = i;
                    }
                }
                _memories.RemoveAt(lowestIdx);
            }
            _memories.Add(memory);
        }

        public void ClearMemories()
        {
            _memories.Clear();
        }

        /// <summary>
        /// Computes a composite disposition score (-1.0f to +1.0f) from the multi-dimensional axes.
        /// Pure function with zero allocations.
        /// </summary>
        public float ComputeDisposition(uint evaluatingActor, HistoricalDate currentDate)
        {
            // Calculate memory sum
            float memoryContribution = 0f;
            for (int i = 0; i < _memories.Count; i++)
            {
                memoryContribution += _memories[i].GetEffectiveWeight(currentDate);
            }
            memoryContribution = Math.Clamp(memoryContribution, -0.6f, 0.6f);

            // Positive drivers: Trust, Respect, Economic Interdependence, Cultural Affinity, Religious Affinity, Strategic Alignment
            float amity = (Trust * 0.35f) +
                          (Respect * 0.15f) +
                          (EconomicInterdependence * 0.20f) +
                          (CulturalAffinity * 0.10f) +
                          (ReligiousAffinity * 0.10f) +
                          (StrategicAlignment * 0.10f);

            // Negative drivers: Hostility, Grievance debt, Fear, War
            float enmity = (Hostility * 0.40f) +
                           (Math.Min(GrievanceDebt / 500f, 1.0f) * 0.30f) +
                           (AtWar ? 0.30f : 0.0f);

            float rawDisposition = amity - enmity + memoryContribution;
            return Math.Clamp(rawDisposition, -1.0f, 1.0f);
        }

        /// <summary>
        /// Monthly update step. Decays temporary values and updates grievance debt.
        /// Zero allocations.
        /// </summary>
        public void StepMonthly(HistoricalDate currentDate)
        {
            // Natural baseline drift
            if (AtWar)
            {
                Hostility = Math.Min(1.0f, Hostility + 0.02f);
                Trust = Math.Max(0.0f, Trust - 0.03f);
            }
            else
            {
                // Slow peace healing
                if (Hostility > 0.05f)
                    Hostility = Math.Max(0.05f, Hostility - 0.005f);

                if (GrievanceDebt > 0f)
                    GrievanceDebt = Math.Max(0f, GrievanceDebt - 1.0f); // Slow grievance attrition
            }

            // Trust baseline reversion towards 0.50f if no memories or war
            if (!AtWar && _memories.Count == 0)
            {
                if (Trust < 0.50f) Trust = Math.Min(0.50f, Trust + 0.002f);
                else if (Trust > 0.50f) Trust = Math.Max(0.50f, Trust - 0.002f);
            }
        }
    }
}
