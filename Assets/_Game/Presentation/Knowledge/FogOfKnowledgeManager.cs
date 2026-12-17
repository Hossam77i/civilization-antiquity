using System;
using System.Collections.Generic;
using Game.Presentation.Views;
using Game.Simulation.World;

namespace Game.Presentation.Knowledge
{
    /// <summary>
    /// Governs player knowledge limits, information uncertainty, and the Fog of Knowledge.
    /// Ensures foreign simulation state is never unrestrictedly exposed to the player
    /// unless verified through domestic observation, intelligence networks, or diplomatic treaties.
    /// </summary>
    public sealed class FogOfKnowledgeManager
    {
        public uint PlayerKingdomId { get; set; } = 1;

        /// <summary>
        /// Evaluates player's information confidence regarding a specific settlement or territory.
        /// </summary>
        public InformationConfidenceLevel EvaluateSettlementConfidence(SimulationWorld world, uint settlementId)
        {
            if (world == null) return InformationConfidenceLevel.UnknownFogOfKnowledge;

            var settlement = world.GetSettlement(settlementId);
            if (settlement == null) return InformationConfidenceLevel.UnknownFogOfKnowledge;

            // Domestic territory is always directly observed
            if (settlement.KingdomId == PlayerKingdomId)
            {
                return InformationConfidenceLevel.DirectObservation;
            }

            // Check if player has active intelligence on destination kingdom
            if (world.Diplomacy != null)
            {
                var reports = world.Diplomacy.IntelligenceReports;
                for (int i = 0; i < reports.Count; i++)
                {
                    var r = reports[i];
                    if (r.ObserverActorId == PlayerKingdomId && r.SubjectActorId == settlement.KingdomId)
                    {
                        if (r.Confidence > 0.7f) return InformationConfidenceLevel.HighConfidence;
                        if (r.Confidence > 0.3f) return InformationConfidenceLevel.RumorUncertain;
                        return InformationConfidenceLevel.OutdatedHistoric;
                    }
                }
            }

            // Check for diplomatic trade agreements
            if (world.Diplomacy != null)
            {
                for (int i = 0; i < world.Diplomacy.Treaties.Count; i++)
                {
                    var t = world.Diplomacy.Treaties[i];
                    if ((t.SignatoryA == PlayerKingdomId && t.SignatoryB == settlement.KingdomId) ||
                        (t.SignatoryB == PlayerKingdomId && t.SignatoryA == settlement.KingdomId))
                    {
                        if (t.IsActive) return InformationConfidenceLevel.HighConfidence;
                    }
                }
            }

            // Check for active merchant trading posts
            if (world.Trade != null)
            {
                for (int m = 0; m < world.Trade.Merchants.Count; m++)
                {
                    var merchant = world.Trade.Merchants[m];
                    if (merchant.HomeKingdomId == PlayerKingdomId)
                    {
                        for (int tp = 0; tp < merchant.ForeignTradingPostSettlementIds.Count; tp++)
                        {
                            if (merchant.ForeignTradingPostSettlementIds[tp] == settlementId)
                            {
                                return InformationConfidenceLevel.HighConfidence;
                            }
                        }
                    }
                }
            }

            // Known neighbor or historic trade node -> Rumor/Uncertain
            return InformationConfidenceLevel.RumorUncertain;
        }

        /// <summary>
        /// Applies noise/uncertainty to a foreign simulation metric if knowledge confidence is imperfect.
        /// </summary>
        public float ObfuscateValueForPlayer(float trueValue, InformationConfidenceLevel confidence)
        {
            return confidence switch
            {
                InformationConfidenceLevel.DirectObservation => trueValue,
                InformationConfidenceLevel.HighConfidence => (float)Math.Round(trueValue * 0.98f, 1),
                InformationConfidenceLevel.RumorUncertain => (float)Math.Round(trueValue * 0.85f, 0),
                InformationConfidenceLevel.OutdatedHistoric => (float)Math.Round(trueValue * 0.70f, 0),
                _ => 0f
            };
        }
    }
}
