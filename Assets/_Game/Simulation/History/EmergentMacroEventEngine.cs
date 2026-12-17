using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Culture;
using Game.Simulation.Diplomacy;
using Game.Simulation.Government;
using Game.Simulation.Health;
using Game.Simulation.Military;
using Game.Simulation.Politics;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.History
{
    /// <summary>
    /// Analyzes multi-system state conditions across all simulation layers to detect
    /// emergent macro-historical milestones: Famines, Golden Ages, Dark Ages,
    /// Technological Flourishing/Regression, and State Collapse.
    /// Operates without pre-scripted narratives.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class EmergentMacroEventEngine
    {
        // Tracks consecutive years of prosperity or crisis per kingdom
        private readonly Dictionary<uint, int> _prosperityYears = new(16);
        private readonly Dictionary<uint, int> _crisisYears = new(16);
        private readonly Dictionary<uint, FamineSeverity> _famineStatus = new(16);

        public IReadOnlyDictionary<uint, int> ProsperityYearsDirect => _prosperityYears;
        public IReadOnlyDictionary<uint, int> CrisisYearsDirect => _crisisYears;
        public IReadOnlyDictionary<uint, FamineSeverity> FamineStatusDirect => _famineStatus;

        public void RestoreFamineStatus(uint settlementId, FamineSeverity severity)
        {
            _famineStatus[settlementId] = severity;
        }

        public void RestoreProsperityYears(uint kingdomId, int years)
        {
            _prosperityYears[kingdomId] = years;
        }

        public void RestoreCrisisYears(uint kingdomId, int years)
        {
            _crisisYears[kingdomId] = years;
        }

        public void Clear()
        {
            _prosperityYears.Clear();
            _crisisYears.Clear();
            _famineStatus.Clear();
        }

        public FamineSeverity GetFamineStatus(uint settlementId)
        {
            return _famineStatus.TryGetValue(settlementId, out var f) ? f : FamineSeverity.None;
        }

        public void StepWeeklyFamineEvaluation(
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MarketState> markets,
            PoliticsEngine politics,
            MacroMigrationEngine migration,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            if (markets == null || settlements == null) return;

            foreach (var kvp in markets)
            {
                var market = kvp.Value;
                if (!market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec)) continue;

                var previousSeverity = GetFamineStatus(market.SettlementId);
                var currentSeverity = FamineSeverity.None;

                if (grainRec.CurrentStock < 5f && grainRec.LastSpotPrice >= 2.0f)
                {
                    currentSeverity = FamineSeverity.CatastrophicFamine;
                }
                else if (grainRec.CurrentStock < 25f && grainRec.LastSpotPrice >= 1.5f)
                {
                    currentSeverity = FamineSeverity.SevereShortage;
                }
                else if (grainRec.CurrentStock < 60f)
                {
                    currentSeverity = FamineSeverity.LocalizedStress;
                }

                _famineStatus[market.SettlementId] = currentSeverity;

                // State transition: Famine Erupted
                if (currentSeverity >= FamineSeverity.SevereShortage && previousSeverity < FamineSeverity.SevereShortage)
                {
                    settlements.TryGetValue(market.SettlementId, out var settlement);
                    uint kingdomId = settlement != null ? settlement.KingdomId : (uint)market.SettlementId;

                    // Political feedback: food shortage radicalizes agrarian and urban cohorts
                    if (politics != null)
                    {
                        var polState = politics.GetPolityPolitics(kingdomId);
                        if (polState != null)
                        {
                            var farmers = polState.GetSocialGroup(SocialGroupType.AgrarianFarmers);
                            if (farmers != null)
                            {
                                farmers.Radicalization = Math.Min(1.0f, farmers.Radicalization + 0.15f);
                                farmers.Satisfaction = Math.Max(0.10f, farmers.Satisfaction - 0.20f);
                                farmers.GrievanceIntensity = Math.Min(1.0f, farmers.GrievanceIntensity + 0.25f);
                            }
                        }
                    }

                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.FamineErupted,
                        kingdomId,
                        market.SettlementId,
                        market.TerritoryId,
                        currentDate,
                        3,
                        $"Catastrophic grain shortage in {market.Name} erupted into severe famine; spot price spiked to {grainRec.LastSpotPrice:F2} debens!");
                }
                else if (currentSeverity == FamineSeverity.None && previousSeverity >= FamineSeverity.SevereShortage)
                {
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.FamineOvercome,
                        market.SettlementId,
                        market.SettlementId,
                        market.TerritoryId,
                        currentDate,
                        1,
                        $"Agricultural recovery in {market.Name}: grain supplies replenished to {grainRec.CurrentStock:F0} tons.");
                }
            }
        }

        public void StepAnnualMacroEvaluation(
            Dictionary<uint, PolityState> polities,
            PoliticsEngine politics,
            CultureEngine culture,
            DiplomacyEngine diplomacy,
            List<MacroHistoricalArc> activeArcs,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            if (polities == null) return;

            foreach (var kvp in polities)
            {
                var polity = kvp.Value;
                uint kId = polity.KingdomId;

                bool atWar = false;
                if (diplomacy != null)
                {
                    for (int r = 0; r < diplomacy.Relationships.Count; r++)
                    {
                        var rel = diplomacy.Relationships[r];
                        if ((rel.ActorIdA == kId || rel.ActorIdB == kId) && rel.AtWar)
                        {
                            atWar = true;
                            break;
                        }
                    }
                }

                float avgSatisfaction = 0.50f;
                float stability = 0.50f;
                if (politics != null)
                {
                    var polState = politics.GetPolityPolitics(kId);
                    if (polState != null)
                    {
                        float sumSat = 0f;
                        int groupCount = 0;
                        for (int g = 0; g < PolityPoliticalState.TotalSocialGroupTypes; g++)
                        {
                            var sg = polState.GetSocialGroup((SocialGroupType)g);
                            if (sg != null)
                            {
                                sumSat += sg.Satisfaction;
                                groupCount++;
                            }
                        }
                        if (groupCount > 0) avgSatisfaction = sumSat / groupCount;

                        float legitimacy = polState.Ruler != null ? polState.Ruler.CalculateCompositeLegitimacy() : 0.5f;
                        float loyalty = polState.CalculateAverageFactionLoyalty();
                        stability = Math.Clamp((legitimacy * 0.5f) + (loyalty * 0.5f), 0f, 1f);
                        if (polState.Conflict.CivilWarActive || polState.Conflict.RebellionActive)
                        {
                            stability *= 0.3f;
                        }
                    }
                }

                // Golden Age Conditions:
                // Treasury > 5000, avg satisfaction > 0.60, stability > 0.70, zero active wars
                if (polity.TreasurySilverDeben > 5000f && avgSatisfaction > 0.60f && stability > 0.70f && !atWar)
                {
                    int years = _prosperityYears.TryGetValue(kId, out var y) ? y + 1 : 1;
                    _prosperityYears[kId] = years;
                    _crisisYears[kId] = 0;

                    if (years == 3) // 3 consecutive years of peak civilizational harmony
                    {
                        chronicle?.RecordEvent(
                            0,
                            InternationalEventType.GoldenAgeDawned,
                            kId,
                            polity.CapitalSettlementId,
                            1,
                            currentDate,
                            4,
                            $"A glorious Golden Age has dawned for {polity.Name}! High treasury reserves, civic peace, and flourishing institutions define the era.");

                        activeArcs?.Add(new MacroHistoricalArc(
                            (uint)(activeArcs.Count + 1),
                            MacroHistoricalArcType.GoldenAge,
                            kId,
                            polity.CapitalSettlementId,
                            currentDate,
                            0,
                            80f,
                            $"Golden Age of {polity.Name}: Unprecedented civil harmony and economic wealth."));
                    }
                }
                // Dark Age / Crisis Conditions:
                // Treasury < 200, stability < 0.30, avg satisfaction < 0.35, or prolonged war
                else if (polity.TreasurySilverDeben < 200f && stability < 0.35f && avgSatisfaction < 0.35f)
                {
                    int crisis = _crisisYears.TryGetValue(kId, out var c) ? c + 1 : 1;
                    _crisisYears[kId] = crisis;
                    _prosperityYears[kId] = 0;

                    if (crisis == 2)
                    {
                        chronicle?.RecordEvent(
                            0,
                            InternationalEventType.DarkAgeBegan,
                            kId,
                            polity.CapitalSettlementId,
                            1,
                            currentDate,
                            4,
                            $"A dire Dark Age has fallen upon {polity.Name}: bankrupt royal coffers, civic unrest, and institutional decay.");

                        activeArcs?.Add(new MacroHistoricalArc(
                            (uint)(activeArcs.Count + 1),
                            MacroHistoricalArcType.DarkAge,
                            kId,
                            polity.CapitalSettlementId,
                            currentDate,
                            0,
                            75f,
                            $"Dark Age of {polity.Name}: Severe institutional collapse and fiscal insolvency."));
                    }
                }
                else
                {
                    _prosperityYears[kId] = 0;
                    _crisisYears[kId] = 0;
                }
            }
        }
    }
}
