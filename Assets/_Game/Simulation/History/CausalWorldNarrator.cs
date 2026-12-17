using System;
using System.Collections.Generic;
using System.Text;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Simulation.History
{
    /// <summary>
    /// Generates structured historical annals, retrospective causal chains, and epoch summaries
    /// directly from the Chronicle causal DAG without creating a redundant secondary database.
    /// </summary>
    public sealed class CausalWorldNarrator
    {
        public string GenerateEpochSummary(
            SimulationChronicle chronicle,
            IReadOnlyList<MacroHistoricalArc> arcs,
            int startYear,
            int endYear)
        {
            if (chronicle == null) return "No chronicle available.";

            var sb = new StringBuilder(1024);
            sb.AppendLine($"=== HISTORICAL RETROSPECTIVE ({startYear} BCE to {endYear} BCE) ===");

            // 1. Major Arcs
            if (arcs != null && arcs.Count > 0)
            {
                sb.AppendLine("\n[MACRO-HISTORICAL EPOCHS]");
                for (int i = 0; i < arcs.Count; i++)
                {
                    var a = arcs[i];
                    if (a.StartDate.Year >= startYear && a.StartDate.Year <= endYear)
                    {
                        sb.AppendLine($"- {a.ArcType} of Kingdom #{a.PrimaryPolityId} (Begun {a.StartDate.ToEraString()}): {a.NarrativeSummary}");
                    }
                }
            }

            // 2. High-Severity Chronicle Milestones
            sb.AppendLine("\n[EPOCHAL CHRONICLE MILESTONES]");
            var all = chronicle.AllRecords;
            int count = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var r = all[i];
                if (r.OccurrenceDate.Year >= startYear && r.OccurrenceDate.Year <= endYear && r.SeverityTier >= 3)
                {
                    sb.AppendLine($"• [{r.OccurrenceDate.ToEraString()}] {r.EventType}: {r.NarrativeSummary}");
                    count++;
                    if (count >= 20) break; // Bounded summary
                }
            }

            return sb.ToString();
        }

        public string TraceCausalRetrospective(SimulationChronicle chronicle, uint leafRecordId)
        {
            if (chronicle == null) return "Chronicle missing.";

            var chain = chronicle.GetCausalChain(leafRecordId);
            if (chain == null || chain.Count == 0) return $"No causal antecedent found for event #{leafRecordId}.";

            var sb = new StringBuilder(512);
            sb.AppendLine($"=== CAUSAL ANTECEDENT CHAIN FOR EVENT #{leafRecordId} ===");

            for (int i = 0; i < chain.Count; i++)
            {
                var rec = chain[i];
                string arrow = i < chain.Count - 1 ? "  ↓ (caused)" : "  ∎ (consequence)";
                sb.AppendLine($"[{i + 1}] [{rec.OccurrenceDate.ToEraString()}] {rec.EventType}: {rec.NarrativeSummary}");
                sb.AppendLine(arrow);
            }

            return sb.ToString();
        }
    }
}
