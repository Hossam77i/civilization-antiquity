using System;
using System.Text;
using Game.Gameplay.Objectives;
using Game.Simulation.Campaign;
using Game.Simulation.World;

namespace Game.Gameplay.Campaign
{
    /// <summary>
    /// Evaluates objective progression, multi-path victory conditions, and causal defeat states.
    /// Connects to CausalExplanationEngine to generate explanatory post-mortems and triumph chronicles.
    /// </summary>
    public sealed class CampaignObjectiveEngine
    {
        public bool CheckVictoryOnAllPrimariesCompleted { get; set; } = true;

        public void EvaluateCampaign(PlayerCampaignState campaign, SimulationWorld world)
        {
            if (campaign == null || world == null || !campaign.IsActive) return;

            var polity = world.GetPolity(campaign.PlayerKingdomId);
            if (polity == null)
            {
                TriggerDefeat(campaign, world, DefeatType.StateCollapse, "The sovereign palace monarchy ceased to exist.");
                return;
            }

            // 1. Evaluate all active objectives
            bool allPrimariesCompleted = true;
            int totalPrimaries = 0;

            for (int i = 0; i < campaign.Objectives.Count; i++)
            {
                var obj = campaign.Objectives[i];
                if (obj.Status != ObjectiveStatus.Locked && obj.Status != ObjectiveStatus.Abandoned)
                {
                    obj.Evaluate(world, campaign.PlayerKingdomId);
                }

                if (obj.Class == ObjectiveClass.Primary)
                {
                    totalPrimaries++;
                    if (obj.Status != ObjectiveStatus.Completed)
                    {
                        allPrimariesCompleted = false;
                    }
                }
            }

            // 2. Check Defeat Conditions
            if (CheckDefeatConditions(campaign, world, polity, out var defeatReason, out var defeatType))
            {
                TriggerDefeat(campaign, world, defeatType, defeatReason);
                return;
            }

            // 3. Check Victory Conditions
            if (CheckVictoryOnAllPrimariesCompleted && totalPrimaries > 0 && allPrimariesCompleted)
            {
                TriggerVictory(campaign, world, VictoryType.HistoricalVictory);
                return;
            }

            // 4. Update multidimensional score
            campaign.UpdateMultidimensionalScore(world);
        }

        private static bool CheckDefeatConditions(
            PlayerCampaignState campaign,
            SimulationWorld world,
            PolityState polity,
            out string reason,
            out DefeatType defeatType)
        {
            reason = string.Empty;
            defeatType = DefeatType.None;

            // Condition A: Severe state collapse (total loss of legitimacy)
            if (polity.Legitimacy < 0.10f && polity.PublicDiscontent > 0.85f)
            {
                defeatType = DefeatType.StateCollapse;
                reason = "Palace legitimacy disintegrated completely as public discontent surged into catastrophic insurrection.";
                return true;
            }

            // Condition B: Fiscal insolvency (catastrophic deficit and treasury bankruptcy)
            if (polity.TreasurySilverDeben < -500f)
            {
                defeatType = DefeatType.FiscalInsolvency;
                reason = "Royal treasury suffered irreversible bankruptcy, leaving palace administrators, scribes, and guards unpaid.";
                return true;
            }

            // Condition C: Demographic collapse (1,500 for Sandbox / full-kingdom scenarios, 80 for small Guided Chronicle village)
            uint totalPop = 0;
            if (world.SettlementsMap != null)
            {
                foreach (var kvp in world.SettlementsMap)
                {
                    if (kvp.Value.KingdomId == campaign.PlayerKingdomId)
                    {
                        totalPop += kvp.Value.TotalPopulation;
                    }
                }
            }

            uint minPopThreshold = (world.Progression != null && world.Progression.IsGuidedChronicle) ? 80u : 1500u;
            if (totalPop < minPopThreshold)
            {
                defeatType = DefeatType.PopulationCollapse;
                reason = "Kingdom suffered catastrophic depopulation, falling below the critical threshold required for civilizational reproduction.";
                return true;
            }

            // Condition D: Prolonged famine (0 grain stores in extreme discontent)
            if (polity.GranaryGrainTons <= 0.01f && polity.PublicDiscontent > 0.80f)
            {
                defeatType = DefeatType.ProlongedFamine;
                reason = "Royal granaries were emptied during consecutive failed harvests, causing widespread unmitigated starvation.";
                return true;
            }

            return false;
        }

        private void TriggerDefeat(
            PlayerCampaignState campaign,
            SimulationWorld world,
            DefeatType defeatType,
            string proximateReason)
        {
            campaign.Status = CampaignLifecycleStatus.Defeat;
            campaign.Defeat = defeatType;

            // Generate causal explanation chain
            var sb = new StringBuilder();
            sb.AppendLine("=== CAMPAIGN DEFEAT: CAUSAL POST-MORTEM ===");
            sb.AppendLine($"Defeat Condition: {defeatType}");
            sb.AppendLine($"Proximate Trigger: {proximateReason}");
            sb.AppendLine();
            sb.AppendLine("Systemic Causal Chain:");

            switch (defeatType)
            {
                case DefeatType.ProlongedFamine:
                    sb.AppendLine("1. Nile Inundation failure (Low flood surge during Akhet)");
                    sb.AppendLine("2. Basin silt deposition contracted across agricultural parcels");
                    sb.AppendLine("3. Harvest yields fell below municipal consumption requirements");
                    sb.AppendLine("4. Granary reserves exhausted after sustained deficit");
                    sb.AppendLine("5. Malnutrition, labor impairment, and acute demographic mortality");
                    break;

                case DefeatType.FiscalInsolvency:
                    sb.AppendLine("1. Excessive state expenditures (monument construction and military procurement)");
                    sb.AppendLine("2. Tax tithe collection leakage through local provincial corruption");
                    sb.AppendLine("3. Silver treasury reserves depleted below emergency liquidity threshold");
                    sb.AppendLine("4. Unpaid royal guards and administrators abandoned municipal posts");
                    sb.AppendLine("5. Administrative paralysis and fiscal bankruptcy");
                    break;

                case DefeatType.StateCollapse:
                    sb.AppendLine("1. Prolonged economic friction and taxation burdens");
                    sb.AppendLine("2. Decline of religious and divine palace legitimacy");
                    sb.AppendLine("3. Provincial factional dissent and loss of elite consensus");
                    sb.AppendLine("4. Public discontent escalated past revolt threshold");
                    sb.AppendLine("5. Central state authority collapsed into regional fragmentation");
                    break;

                default:
                    sb.AppendLine("1. Systemic civilizational stress across ecological and economic domains");
                    sb.AppendLine("2. Compounding crisis propagation overwhelming administrative capacity");
                    sb.AppendLine("3. State failure to maintain demographic and institutional equilibrium");
                    break;
            }

            campaign.CausalOutcomeExplanation = sb.ToString();
        }

        private void TriggerVictory(
            PlayerCampaignState campaign,
            SimulationWorld world,
            VictoryType victoryType)
        {
            campaign.Status = CampaignLifecycleStatus.Victory;
            campaign.Victory = victoryType;

            var sb = new StringBuilder();
            sb.AppendLine("=== CAMPAIGN VICTORY: TRIUMPH OF THE CIVILIZATION ===");
            sb.AppendLine($"Victory Achievement: {victoryType}");
            sb.AppendLine($"Civilization: {campaign.PlayerPolityName}");
            sb.AppendLine($"Era: Late Bronze Age New Kingdom");
            sb.AppendLine();
            sb.AppendLine("Causal Foundation of Success:");
            sb.AppendLine("1. Sustained agricultural surpluses through mastery of the Nile inundation cycle.");
            sb.AppendLine("2. Robust fiscal management preserving royal treasury reserves.");
            sb.AppendLine("3. Institutional stability maintaining public order and royal legitimacy.");
            sb.AppendLine("4. Flourishing demographic resilience across municipal settlements.");
            sb.AppendLine("5. The eternal legacy of the Pharaoh has been etched into stone for future generations.");

            campaign.CausalOutcomeExplanation = sb.ToString();
            campaign.RecordMilestone("Campaign Victory Achieved");
        }
    }
}
