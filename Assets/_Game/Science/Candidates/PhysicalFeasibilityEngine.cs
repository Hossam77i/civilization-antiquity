using System;
using Game.International.Labor;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Authoritative domain engine for physical feasibility assessment of CapabilityCandidates.
    /// Evaluates thermodynamic limits, pyrotechnic temperatures, material access, equipment,
    /// operator skills, and mass conservation.
    /// Answers: "Could this candidate physically work under current conditions?"
    /// Does NOT perform experiments or determine whether the hypothesis will succeed.
    /// </summary>
    public sealed class PhysicalFeasibilityEngine
    {
        public PhysicalFeasibilityResult EvaluateFeasibility(
            CapabilityCandidate candidate,
            CandidateGenerationContext context)
        {
            if (candidate == null)
            {
                return new PhysicalFeasibilityResult(
                    FeasibilityStatus.Infeasible,
                    FeasibilityDiagnosticReason.ProcessIncompatible,
                    0f,
                    0f,
                    0f,
                    "Candidate is null");
            }

            if (context == null)
            {
                return new PhysicalFeasibilityResult(
                    FeasibilityStatus.Unknown,
                    FeasibilityDiagnosticReason.UnknownMaterialProperty,
                    0.5f,
                    candidate.Process?.ProposedTemperatureC ?? 0f,
                    0f,
                    "Context is null; feasibility uncertain");
            }

            FeasibilityDiagnosticReason diagnostics = FeasibilityDiagnosticReason.None;
            string primaryBlocker = string.Empty;

            float reqTemp = candidate.Process?.ProposedTemperatureC ?? 0f;
            float maxTemp = context.MaxAchievableTemperatureC;
            float score = 1.0f;

            // 1. Thermodynamic & Temperature Feasibility
            if (reqTemp > 0f)
            {
                if (reqTemp > maxTemp + 100f)
                {
                    // Hard thermal impossibility under current regional apparatus
                    diagnostics |= FeasibilityDiagnosticReason.TemperatureInsufficient;
                    diagnostics |= FeasibilityDiagnosticReason.ThermodynamicViolation;
                    score -= 0.70f;
                    primaryBlocker = $"Required temperature ({reqTemp:F0}°C) exceeds apparatus maximum ({maxTemp:F0}°C) by >100°C.";
                }
                else if (reqTemp > maxTemp)
                {
                    // Achievable via forced draft or minor apparatus over-firing
                    diagnostics |= FeasibilityDiagnosticReason.TemperatureInsufficient;
                    score -= 0.20f;
                    primaryBlocker = $"Required temperature ({reqTemp:F0}°C) slightly exceeds standard apparatus ({maxTemp:F0}°C).";
                }
            }

            // 2. Material Availability Feasibility
            if (candidate.Inputs != null && candidate.Inputs.Count > 0)
            {
                for (int i = 0; i < candidate.Inputs.Count; i++)
                {
                    var input = candidate.Inputs[i];
                    if (!context.HasMaterial(input.MaterialId))
                    {
                        diagnostics |= FeasibilityDiagnosticReason.MissingMaterial;
                        score -= 0.25f;
                        if (string.IsNullOrEmpty(primaryBlocker))
                        {
                            primaryBlocker = $"Required material #{input.MaterialId} is unavailable in local inventory or trade.";
                        }
                    }
                }
            }

            // 3. Equipment Feasibility
            if (candidate.Process?.RequiredEquipmentTags != null && candidate.Process.RequiredEquipmentTags.Count > 0)
            {
                for (int i = 0; i < candidate.Process.RequiredEquipmentTags.Count; i++)
                {
                    string tag = candidate.Process.RequiredEquipmentTags[i];
                    if (!context.HasEquipment(tag))
                    {
                        diagnostics |= FeasibilityDiagnosticReason.MissingEquipment;
                        score -= 0.20f;
                        if (string.IsNullOrEmpty(primaryBlocker))
                        {
                            primaryBlocker = $"Required equipment tag '{tag}' is missing in workshop.";
                        }
                    }
                }
            }

            // 4. Operator Skill Feasibility
            if (candidate.Process != null && candidate.Process.RequiredMinSkill > (context.MaxAvailableArtisanSkill + 1))
            {
                diagnostics |= FeasibilityDiagnosticReason.InsufficientSkill;
                score -= 0.20f;
                if (string.IsNullOrEmpty(primaryBlocker))
                {
                    primaryBlocker = $"Required skill tier '{candidate.Process.RequiredMinSkill}' exceeds available artisan skill.";
                }
            }

            // 5. Mass Conservation & Physical Definition Feasibility
            if (candidate.Inputs != null && candidate.Outputs != null && candidate.Inputs.Count > 0 && candidate.Outputs.Count > 0)
            {
                float totalIn = 0f;
                for (int i = 0; i < candidate.Inputs.Count; i++) totalIn += candidate.Inputs[i].MassKg;

                float totalOut = 0f;
                for (int i = 0; i < candidate.Outputs.Count; i++) totalOut += candidate.Outputs[i].MassKg;

                if (totalIn <= 0.0001f || totalOut <= 0.0001f)
                {
                    diagnostics |= FeasibilityDiagnosticReason.MassConservationViolation;
                    score -= 0.50f;
                    primaryBlocker = "Candidate defines zero mass inputs or outputs.";
                }
            }

            // 6. Unknown Properties Check
            // If candidate explicitly carries unknown property flag or unverified property indicators
            if (candidate.Type == CandidateType.MaterialSubstitution && candidate.KeyStruct.SecondaryInputMaterialId == 0 && candidate.Prerequisites.RequiredKnowledgeIds.Count == 0)
            {
                // Unstudied or novel chemical combination without prior knowledge records
                diagnostics |= FeasibilityDiagnosticReason.UnknownMaterialProperty;
            }

            // 7. Determine Final Status
            score = Math.Clamp(score, 0f, 1.0f);
            FeasibilityStatus status;

            if ((diagnostics & FeasibilityDiagnosticReason.ThermodynamicViolation) != 0 ||
                (diagnostics & FeasibilityDiagnosticReason.MassConservationViolation) != 0 ||
                score < 0.20f)
            {
                status = FeasibilityStatus.Infeasible;
            }
            else if ((diagnostics & FeasibilityDiagnosticReason.UnknownMaterialProperty) != 0)
            {
                // CRITICAL INVARIANT: Unknown != Infeasible
                status = FeasibilityStatus.Unknown;
                score = Math.Max(0.40f, score);
                if (string.IsNullOrEmpty(primaryBlocker))
                {
                    primaryBlocker = "Material properties or reaction outcomes remain scientifically unobserved.";
                }
            }
            else if (diagnostics != FeasibilityDiagnosticReason.None)
            {
                status = FeasibilityStatus.ConditionallyFeasible;
            }
            else
            {
                status = FeasibilityStatus.Feasible;
                score = Math.Max(0.85f, score);
            }

            return new PhysicalFeasibilityResult(
                status,
                diagnostics,
                score,
                reqTemp,
                maxTemp,
                primaryBlocker);
        }
    }
}
