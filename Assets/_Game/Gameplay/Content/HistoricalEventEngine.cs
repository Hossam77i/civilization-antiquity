using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.World;
using Game.Time;

namespace Game.Gameplay.Content
{
    /// <summary>
    /// Evaluates data-driven historical condition events during campaign time progression.
    /// Drives physical, economic, and political shifts through causal simulation mechanics.
    /// </summary>
    public sealed class HistoricalEventEngine
    {
        private readonly HashSet<string> _triggeredEvents = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyCollection<string> TriggeredEventIds => _triggeredEvents;
        public event Action<HistoricalEventDefinition> OnHistoricalEventTriggered;

        public void StepMonthly(SimulationWorld world, ContentRegistry registry, uint playerKingdomId, HistoricalDate? overrideDate = null)
        {
            if (world == null || registry == null) return;

            HistoricalDate date = overrideDate ?? world.Clock.CurrentDate;
            int year = date.Year;

            // Only evaluate once per month on Day 1
            if (date.Day != 1) return;

            var allEvents = registry.AllEvents;
            for (int i = 0; i < allEvents.Count; i++)
            {
                var evt = allEvents[i];
                if (_triggeredEvents.Contains(evt.EventId)) continue;
                if (year < evt.MinYear || year > evt.MaxYear) continue;

                // Deterministic probability check using hash of year, month, and event ID
                uint hash = HashCode((uint)playerKingdomId, (uint)Math.Abs(year), date.Month, evt.EventId);
                float roll = (hash % 1000) / 1000.0f;

                if (roll < evt.TriggerProbability)
                {
                    ExecuteEvent(world, evt, playerKingdomId, date);
                    _triggeredEvents.Add(evt.EventId);
                    OnHistoricalEventTriggered?.Invoke(evt);
                    break; // Max 1 major historical event per month to avoid event spam
                }
            }
        }

        public void ExecuteEvent(
            SimulationWorld world,
            HistoricalEventDefinition evt,
            uint playerKingdomId,
            HistoricalDate date)
        {
            if (world == null || evt == null) return;

            var polity = world.GetPolity(playerKingdomId);

            // 1. Physical Grain Impact
            if (evt.GrainDamagePercent > 0f)
            {
                if (polity != null)
                {
                    polity.GranaryGrainTons = Math.Max(0f, polity.GranaryGrainTons * (1.0f - evt.GrainDamagePercent));
                }

                foreach (var s in world.Settlements)
                {
                    if (s.KingdomId == playerKingdomId)
                    {
                        var mkt = world.GetMarket(s.AssociatedMarketId);
                        if (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var rec))
                        {
                            rec.CurrentStock = Math.Max(0f, rec.CurrentStock * (1.0f - evt.GrainDamagePercent));
                        }
                    }
                }
            }

            // 2. Treasury Impact
            if (polity != null && Math.Abs(evt.TreasuryImpactDeben) > 0.01f)
            {
                polity.TreasurySilverDeben += evt.TreasuryImpactDeben;
            }

            // 3. Political Discontent & Legitimacy
            if (polity != null)
            {
                if (Math.Abs(evt.DiscontentDelta) > 0.001f)
                    polity.PublicDiscontent = Math.Clamp(polity.PublicDiscontent + evt.DiscontentDelta, 0f, 1f);

                if (Math.Abs(evt.LegitimacyDelta) > 0.001f)
                    polity.Legitimacy = Math.Clamp(polity.Legitimacy + evt.LegitimacyDelta, 0f, 1f);
            }

            // 4. Chronicle Record
            world.Chronicle?.RecordEvent(
                0,
                InternationalEventType.ProductionCycleCompleted,
                playerKingdomId,
                polity?.CapitalSettlementId ?? 1,
                1,
                date,
                3,
                $"[Historical Event: {evt.Title}] {evt.ChronicleNarrative}");
        }

        public void Reset()
        {
            _triggeredEvents.Clear();
        }

        private static uint HashCode(ulong seed, uint year, uint month, string str)
        {
            uint hash = (uint)seed ^ 2166136261u;
            hash = (hash * 16777619u) ^ year;
            hash = (hash * 16777619u) ^ month;
            if (str != null)
            {
                for (int i = 0; i < str.Length; i++)
                {
                    hash = (hash * 16777619u) ^ str[i];
                }
            }
            return hash;
        }
    }
}
