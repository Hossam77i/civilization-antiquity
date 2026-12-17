using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Research;
using Game.Simulation.Culture;
using Game.Simulation.Engines;
using Game.Simulation.Health;
using Game.Simulation.Industry;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.World;

namespace Game.Simulation.Governance
{
    /// <summary>
    /// Deterministic scanner that inspects authoritative simulation state
    /// and surfaces emergent situations, crises, and opportunities.
    /// Strictly causal: never produces scripted or artificial dilemmas.
    /// </summary>
    public static class SituationScanner
    {
        public static void ScanWorld(
            SimulationWorld world, 
            uint playerKingdomId, 
            List<EmergentSituation> activeSituations, 
            ref uint nextSituationId)
        {
            if (world == null || activeSituations == null) return;

            var currentDate = world.Clock.CurrentDate;
            var polity = world.GetPolity(playerKingdomId);
            if (polity == null) return;

            // Clear previously resolved non-critical situations
            for (int i = activeSituations.Count - 1; i >= 0; i--)
            {
                if (activeSituations[i].IsResolved) activeSituations.RemoveAt(i);
            }

            // 1. Scan for Famine / Subsistence Pressure
            foreach (var s in world.Settlements)
            {
                if (s.KingdomId != playerKingdomId) continue;

                var market = world.GetMarket(s.SettlementId);
                float grainStock = 0f;
                if (market != null && market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
                {
                    grainStock = grainRec.CurrentStock;
                }

                float monthlyNeed = (s.TotalPopulation * 0.025f); // ~25kg/head/month
                if (grainStock < monthlyNeed * 1.5f && polity.GranaryGrainTons < monthlyNeed * 2.0f)
                {
                    if (!HasActiveSituation(activeSituations, SituationCategory.FamineAndSubsistence, s.SettlementId))
                    {
                        var causes = new List<string>
                        {
                            $"Local grain stock in {s.Name} is only {grainStock:F0} tons against monthly demand of {monthlyNeed:F0} tons.",
                            "Royal granary reserves are depleted below emergency buffering thresholds.",
                            "Recent harvest yields reduced by low Nile inundation flood levels."
                        };

                        activeSituations.Add(new EmergentSituation(
                            nextSituationId++,
                            SituationCategory.FamineAndSubsistence,
                            SituationSeverity.SevereCrisis,
                            $"Threat of Famine in {s.Name}",
                            $"Grain reserves in {s.Name} have fallen below 45 days of civilian subsistence requirements.",
                            s.SettlementId,
                            currentDate,
                            causes
                        ));
                    }
                }
            }

            // 2. Scan for Epidemic & Public Sanitation Outbreaks
            if (world.Health != null)
            {
                foreach (var kvp in world.Health.SettlementHealth)
                {
                    uint sId = kvp.Key;
                    var health = kvp.Value;
                    var s = world.GetSettlement(sId);
                    if (s == null || s.KingdomId != playerKingdomId) continue;

                    if (health.OverallHealthScore < 0.70f || health.Outbreaks.Count > 0)
                    {
                        if (!HasActiveSituation(activeSituations, SituationCategory.EpidemicAndSanitation, sId))
                        {
                            var causes = new List<string>
                            {
                                $"Public health rating has dropped to {health.OverallHealthScore * 100f:F0}%.",
                                "Dense settlement insulae lack adequate public canal drainage and clean water.",
                                "Temple sanatorium remedies are operating near capacity."
                            };

                            activeSituations.Add(new EmergentSituation(
                                nextSituationId++,
                                SituationCategory.EpidemicAndSanitation,
                                SituationSeverity.SevereCrisis,
                                $"Pestilence Outbreak in {s.Name}",
                                $"Fever and contagion are spreading through the residential quarters of {s.Name}.",
                                sId,
                                currentDate,
                                causes
                            ));
                        }
                    }
                }
            }

            // 3. Scan for Military Insecurity & Border Vulnerability
            if (world.Trade != null)
            {
                var routes = world.Trade.Routes;
                for (int rIdx = 0; rIdx < routes.Count; rIdx++)
                {
                    var r = routes[rIdx];
                    if (r.InsecurityRisk > 0.50f)
                    {
                        if (!HasActiveSituation(activeSituations, SituationCategory.MilitaryInsecurity, r.OriginNodeId))
                        {
                            var causes = new List<string>
                            {
                                $"Trade corridor insecurity risk has risen to {r.InsecurityRisk * 100f:F0}%.",
                                "Raiding nomadic tribes and river brigands are intercepting grain barges.",
                                "Provincial border watchtowers report insufficient garrison patrols."
                            };

                            activeSituations.Add(new EmergentSituation(
                                nextSituationId++,
                                SituationCategory.MilitaryInsecurity,
                                SituationSeverity.ModerateConcern,
                                "Caravan & Maritime Route Insecurity",
                                "Merchants report frequent ambushes along the desert fringe and river corridors.",
                                r.OriginNodeId,
                                currentDate,
                                causes
                            ));
                        }
                    }
                }
            }

            // 4. Scan for Factional Discord & Political Grievances
            if (world.Politics != null)
            {
                var polState = world.Politics.GetPolityPolitics(playerKingdomId);
                if (polState != null)
                {
                    for (int g = 0; g < PolityPoliticalState.TotalSocialGroupTypes; g++)
                    {
                        var group = polState.GetSocialGroup((SocialGroupType)g);
                        if (group != null && group.GrievanceIntensity > 0.55f && group.Satisfaction < 0.35f)
                        {
                            if (!HasActiveSituation(activeSituations, SituationCategory.FactionalDiscord, 0))
                            {
                                var causes = new List<string>
                                {
                                    $"{group.GroupType} grievance intensity has reached {group.GrievanceIntensity * 100f:F0}%.",
                                    $"Satisfaction with the royal administration has fallen to {group.Satisfaction * 100f:F0}%.",
                                    "High taxation and heavy corvée labor levies are breeding political unrest."
                                };

                                activeSituations.Add(new EmergentSituation(
                                    nextSituationId++,
                                    SituationCategory.FactionalDiscord,
                                    SituationSeverity.ModerateConcern,
                                    $"Mounting Grievances among {group.GroupType}",
                                    $"The elders of the {group.GroupType} are voicing open discontent with crown decrees.",
                                    0,
                                    currentDate,
                                    causes
                                ));
                            }
                        }
                    }
                }
            }

            // 5. Scan for Fiscal Insolvency
            if (polity.TreasurySilverDeben < 60f)
            {
                if (!HasActiveSituation(activeSituations, SituationCategory.FiscalInsolvency, 0))
                {
                    var causes = new List<string>
                    {
                        $"Royal treasury holds only {polity.TreasurySilverDeben:F0} silver debens.",
                        "Monthly scribal, military, and maintenance obligations exceed tax revenues.",
                        "Risk of military mutiny and delayed public works if coffers run dry."
                    };

                    activeSituations.Add(new EmergentSituation(
                        nextSituationId++,
                        SituationCategory.FiscalInsolvency,
                        SituationSeverity.SevereCrisis,
                        "Impending Royal Treasury Depletion",
                        "The crown coffers are nearing exhaustion, threatening the payment of soldiers and administrators.",
                        0,
                        currentDate,
                        causes
                    ));
                }
            }

            // 6. Scan for Monument Project Bottlenecks
            if (world.Monuments != null)
            {
                var projs = world.Monuments.Projects;
                for (int pIdx = 0; pIdx < projs.Count; pIdx++)
                {
                    var proj = projs[pIdx];
                    if (proj.KingdomId == playerKingdomId && proj.CurrentPhase == MonumentProjectPhase.Suspended)
                    {
                        if (!HasActiveSituation(activeSituations, SituationCategory.InfrastructureDecay, proj.SettlementId))
                        {
                            var causes = new List<string>
                            {
                                $"Construction of {proj.Name} has stalled at {proj.TotalProgress * 100f:F0}% completion.",
                                "Quarry limestone shipments and timber scaffolding deliveries have halted.",
                                "Corvée labor camps are sitting idle on the desert plateau."
                            };

                            activeSituations.Add(new EmergentSituation(
                                nextSituationId++,
                                SituationCategory.InfrastructureDecay,
                                SituationSeverity.MinorOpportunity,
                                $"Stalled Construction: {proj.Name}",
                                $"Monumental progress on {proj.Name} has halted due to material and labor bottlenecks.",
                                proj.SettlementId,
                                currentDate,
                                causes
                            ));
                        }
                    }
                }
            }

            // 7. Scan for Workshop & Warehouse Production Bottlenecks
            for (int w = 0; w < world.Workshops.Count; w++)
            {
                var ws = world.Workshops[w];
                if (ws.KingdomId != playerKingdomId) continue;
                if (ws.OperationalStatus != Crafts.WorkshopOperationalStatus.Operating)
                {
                    if (!HasActiveSituation(activeSituations, SituationCategory.CommercialOpportunity, ws.SettlementId))
                    {
                        var causes = new List<string>
                        {
                            $"Workshop '{ws.Name}' halted: {ws.BlockedReason}.",
                            "Downstream trade goods and tools output paused until bottleneck is resolved."
                        };
                        activeSituations.Add(new EmergentSituation(
                            nextSituationId++,
                            SituationCategory.CommercialOpportunity,
                            SituationSeverity.ModerateConcern,
                            $"Production Bottleneck: {ws.Name}",
                            $"Manufacturing in {ws.Name} is blocked ({ws.OperationalStatus}).",
                            ws.SettlementId,
                            currentDate,
                            causes));
                        break;
                    }
                }
            }

            // 8. Scan for Nile Flood Anomaly (Low Drought / High Surge)
            if (world.Hydrology != null && world.Hydrology.CurrentFloodSeverity != NileFloodSeverity.OptimalInundation)
            {
                if (!HasActiveSituation(activeSituations, SituationCategory.NaturalDisasterRecovery, 1))
                {
                    bool lowDrought = world.Hydrology.CurrentFloodSeverity == NileFloodSeverity.LowDrought;
                    var causes = new List<string>
                    {
                        $"Nilometer crest recorded at {world.Hydrology.CurrentFloodLevelMeters:F1}m ({world.Hydrology.CurrentFloodSeverity}).",
                        lowDrought
                            ? "Insufficient silt and dry basin soil reduce upcoming Peret/Shemu harvest yields."
                            : "High flood crest strains embankment dikes and raises Delta soil drainage pressure."
                    };
                    activeSituations.Add(new EmergentSituation(
                        nextSituationId++,
                        SituationCategory.NaturalDisasterRecovery,
                        lowDrought ? SituationSeverity.SevereCrisis : SituationSeverity.ModerateConcern,
                        lowDrought ? "Weak Nile Inundation" : "High Nile Flood Surge",
                        causes[0],
                        1,
                        currentDate,
                        causes));
                }
            }

            // 9. Scan for Settlement Development Blockers (Municipal Evolution)
            if (world.Municipalities != null)
            {
                for (int m = 0; m < world.Municipalities.AllMunicipalities.Count; m++)
                {
                    var muni = world.Municipalities.AllMunicipalities[m];
                    if (muni.KingdomId != playerKingdomId) continue;
                    if (muni.DevelopmentScore01 >= 0.35f &&
                        muni.NextTierBlocker != "MaxTierReached" &&
                        muni.NextTierBlocker != "ReadyToEvolve" &&
                        !HasActiveSituation(activeSituations, SituationCategory.InfrastructureDecay, muni.SettlementId))
                    {
                        var causes = new List<string>
                        {
                            $"{muni.SettlementName} ({muni.DevelopmentTier}) is blocked by {muni.NextTierBlocker}.",
                            "Addressing housing, water/sanitation, trade, or temple prestige unlocks the next settlement tier."
                        };
                        activeSituations.Add(new EmergentSituation(
                            nextSituationId++,
                            SituationCategory.InfrastructureDecay,
                            SituationSeverity.MinorOpportunity,
                            $"Urban Evolution Bottleneck: {muni.SettlementName}",
                            causes[0],
                            muni.SettlementId,
                            currentDate,
                            causes));
                        break;
                    }
                }
            }

            // 10. Scan for Population Unmet Needs Deficits
            foreach (var s in world.Settlements)
            {
                if (s.KingdomId != playerKingdomId || s.Workforce == null || s.TotalPopulation < 100) continue;
                if (s.Workforce.OverallNeedSatisfaction01 < 0.74f &&
                    !HasActiveSituation(activeSituations, SituationCategory.FactionalDiscord, s.SettlementId))
                {
                    var causes = new List<string>
                    {
                        $"Overall household satisfaction in {s.Name} fell to {s.Workforce.OverallNeedSatisfaction01 * 100f:F0}% (Primary gap: {s.Workforce.PrimaryUnmetNeedToken}).",
                        "Sustained unmet household goods raise public discontent and erode political stability."
                    };
                    activeSituations.Add(new EmergentSituation(
                        nextSituationId++,
                        SituationCategory.FactionalDiscord,
                        SituationSeverity.ModerateConcern,
                        $"Unmet Household Needs: {s.Name}",
                        causes[0],
                        s.SettlementId,
                        currentDate,
                        causes));
                    break;
                }
            }

            // 11. Scan for Ready Technology Research Opportunity
            bool activeResearchRunning = false;
            for (int r = 0; r < world.ResearchProjects.Count; r++)
            {
                if (!world.ResearchProjects[r].IsCompleted) { activeResearchRunning = true; break; }
            }
            if (!activeResearchRunning && !HasActiveSituation(activeSituations, SituationCategory.IntellectualDiscovery, 1))
            {
                for (int t = 0; t < world.Technologies.Count; t++)
                {
                    var tech = world.Technologies[t];
                    if (tech.KingdomId != playerKingdomId || tech.CanManufacture) continue;
                    if (tech.ArePrerequisitesMet(world.Technologies))
                    {
                        var causes = new List<string>
                        {
                            $"House of Life scribes are idle; '{tech.Identifier}' satisfies all prerequisites.",
                            "Commissioning research unlocks compounding production, agricultural, or maritime modifiers."
                        };
                        activeSituations.Add(new EmergentSituation(
                            nextSituationId++,
                            SituationCategory.IntellectualDiscovery,
                            SituationSeverity.MinorOpportunity,
                            "Technology Research Opening",
                            causes[0],
                            1,
                            currentDate,
                            causes));
                        break;
                    }
                }
            }

            // 12. Scan for Foreign Trade Pact Opportunity (Diplomatic & Maritime Synergy)
            if (world.Diplomacy != null && !HasActiveSituation(activeSituations, SituationCategory.CommercialOpportunity, 3))
            {
                var relByblos = world.Diplomacy.FindRelationship(playerKingdomId, 3);
                if (relByblos != null && !relByblos.AtWar && world.Diplomacy.GetActiveTradeTariffDiscount(playerKingdomId, 3) <= 0.01f)
                {
                    var causes = new List<string>
                    {
                        "Maritime trade between the Nile and Byblos lacks a formal bilateral tariff accord.",
                        "Signing a Trade Agreement raises merchant net revenue and builds court trust."
                    };
                    activeSituations.Add(new EmergentSituation(
                        nextSituationId++,
                        SituationCategory.CommercialOpportunity,
                        SituationSeverity.MinorOpportunity,
                        "Levant Trade Accord Opportunity",
                        causes[0],
                        3,
                        currentDate,
                        causes));
                }
            }
        }

        private static bool HasActiveSituation(List<EmergentSituation> list, SituationCategory category, uint settlementId)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Category == category && list[i].SettlementId == settlementId && !list[i].IsResolved)
                    return true;
            }
            return false;
        }
    }
}
