using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Science.Engines;
using Game.Simulation.Chronicle;
using Game.Simulation.Culture;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Master simulation engine governing socio-economic groups, organized factions,
    /// institutional councils, state offices, multi-dimensional legitimacy, succession,
    /// era-appropriate elections, and political conflicts (coups, rebellions, civil wars).
    /// Zero managed heap allocations in steady-state weekly steps.
    /// </summary>
    public sealed class PoliticsEngine
    {
        private readonly Dictionary<uint, PolityPoliticalState> _states = new(8);
        private readonly List<PolityPoliticalState> _stateList = new(8);
        private uint _nextDemandId = 1;
        private uint _nextElectionId = 1;

        public IReadOnlyCollection<PolityPoliticalState> AllStates => _stateList;

        public void RegisterPolityPolitics(PolityPoliticalState state)
        {
            if (state != null)
            {
                _states[state.KingdomId] = state;
                if (!_stateList.Contains(state))
                {
                    _stateList.Add(state);
                }
            }
        }

        public PolityPoliticalState GetPolityPolitics(uint kingdomId)
        {
            _states.TryGetValue(kingdomId, out var state);
            return state;
        }

        public void ClearAll()
        {
            _states.Clear();
            _stateList.Clear();
            _nextDemandId = 1;
            _nextElectionId = 1;
        }

        #region Daily Cadence: Active Elections, Coups & Rebellions

        public void StepDaily(HistoricalDate currentDate, SimulationChronicle chronicle, IRandomStream random)
        {
            for (int sIdx = 0; sIdx < _stateList.Count; sIdx++)
            {
                var state = _stateList[sIdx];

                // 1. Advance Active Elections
                if (state.ActiveElection != null && state.ActiveElection.IsActive)
                {
                    bool finished = state.ActiveElection.StepDay();
                    if (finished)
                    {
                        uint winnerId = state.ActiveElection.WinnerAgentId;
                        var office = state.FindOffice(state.ActiveElection.TargetOffice);
                        if (office != null && winnerId != 0)
                        {
                            office.Appoint(winnerId, 0, 0.05f);
                        }

                        chronicle?.RecordEvent(
                            0,
                            InternationalEventType.ElectionConcluded,
                            state.KingdomId,
                            state.KingdomId,
                            1,
                            currentDate,
                            2,
                            $"Election concluded in kingdom {state.KingdomId}: Candidate {winnerId} elected to office {state.ActiveElection.TargetOffice}.");

                        state.ActiveElection = null;
                    }
                }

                // 2. Advance Active Political Conflicts
                if (state.Conflict.ActiveConflict != PoliticalConflictType.None)
                {
                    state.Conflict.StepDay();

                    // Active Armed Coup progression
                    if (state.Conflict.ActiveConflict == PoliticalConflictType.ArmedCoup && !state.Conflict.CoupAttempted)
                    {
                        var coupFaction = state.FindFaction(state.Conflict.CoupFactionId);
                        if (coupFaction != null)
                        {
                            state.Conflict.CoupPlanningProgress += 0.10f;
                            if (state.Conflict.CoupPlanningProgress >= 1.0f)
                            {
                                ResolveCoupAttempt(state, coupFaction, currentDate, chronicle, random);
                            }
                        }
                    }
                }

                // 3. Step Pending Demands in all factions
                for (int f = 0; f < state.FactionCount; f++)
                {
                    var faction = state.GetFaction(f);
                    for (int d = 0; d < faction.ActiveDemandCount; d++)
                    {
                        faction.GetDemand(d)?.StepDay();
                    }
                }
            }
        }

        private void ResolveCoupAttempt(
            PolityPoliticalState state,
            PoliticalFaction coupFaction,
            HistoricalDate currentDate,
            SimulationChronicle chronicle,
            IRandomStream random)
        {
            state.Conflict.CoupAttempted = true;

            // Success chance: Faction military coercion and organization vs ruler military legitimacy
            float coupPower = (coupFaction.MilitaryCoercionScore * 0.50f) + (coupFaction.OrganizationLevel * 0.30f) + (coupFaction.WealthScore * 0.20f);
            float loyalistDefense = (state.Ruler.MilitaryLegitimacy * 0.50f) + (state.Ruler.CalculateCompositeLegitimacy() * 0.50f);

            bool success = coupPower > loyalistDefense || (random != null && random.NextFloat() < 0.35f);

            if (success)
            {
                state.Conflict.CoupSucceeded = true;
                uint oldRulerId = state.Ruler.AgentId;
                uint newRulerId = coupFaction.LeaderAgentId != 0 ? coupFaction.LeaderAgentId : 999;

                // Create new ruler state for the usurper
                var usurperRuler = new RulerState(
                    newRulerId,
                    state.KingdomId,
                    $"Usurper Sovereign {newRulerId}",
                    coupFaction.FactionId + 100,
                    35,
                    1.0f,
                    militarySkill: coupFaction.MilitaryCoercionScore,
                    adminSkill: 0.50f,
                    diplomaticSkill: 0.40f);

                usurperRuler.DynasticLegitimacy = 0.40f; // Low dynastic pedigree initially
                usurperRuler.MilitaryLegitimacy = 0.90f; // High martial backing

                state.Ruler = usurperRuler;
                coupFaction.LoyaltyToRuler = 1.0f;
                coupFaction.Radicalization = 0.0f;

                chronicle?.RecordEvent(
                    0,
                    InternationalEventType.CoupSucceeded,
                    state.KingdomId,
                    state.KingdomId,
                    1,
                    currentDate,
                    4,
                    $"Palace coup succeeded in kingdom {state.KingdomId}! Faction {coupFaction.Name} seized sovereign power, deposing ruler {oldRulerId}.");

                state.Conflict.ResolveConflict();
            }
            else
            {
                state.Conflict.CoupSucceeded = false;
                coupFaction.OrganizationLevel = Math.Max(0.10f, coupFaction.OrganizationLevel - 0.40f);
                coupFaction.Radicalization = Math.Max(0.0f, coupFaction.Radicalization - 0.30f);
                state.Ruler.MilitaryLegitimacy = Math.Min(1.0f, state.Ruler.MilitaryLegitimacy + 0.15f);

                chronicle?.RecordEvent(
                    0,
                    InternationalEventType.CoupAttempted,
                    state.KingdomId,
                    state.KingdomId,
                    1,
                    currentDate,
                    3,
                    $"Palace coup crushed in kingdom {state.KingdomId}! Faction {coupFaction.Name}'s conspiracy was exposed and suppressed by loyalist guards.");

                state.Conflict.ResolveConflict();
            }
        }

        #endregion

        #region Weekly Cadence: Social Groups, Interests & Faction Leverage

        public void StepWeekly(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            IList<MarketState> markets,
            IList<MilitaryFormation> formations,
            Dictionary<uint, PolityState> polities,
            SimulationChronicle chronicle,
            IRandomStream random)
        {
            for (int sIdx = 0; sIdx < _stateList.Count; sIdx++)
            {
                var state = _stateList[sIdx];
                polities.TryGetValue(state.KingdomId, out var polity);

                // 1. Gather simulated macro-variables for the kingdom
                float taxPressure = 0.25f;
                if (polity != null && polity.TaxPolicies.Count > 0)
                {
                    taxPressure = Math.Clamp(polity.TaxPolicies.Count * 0.10f, 0.10f, 0.90f);
                }

                float foodSecurity = 0.85f;
                if (polity != null)
                {
                    if (polity.GranaryGrainTons > 0f)
                    {
                        foodSecurity = Math.Clamp(polity.GranaryGrainTons / 500f, 0.45f, 1.0f);
                    }
                    else
                    {
                        foodSecurity = 0.50f; // Basic foraging / pastoral herd subsistence
                    }
                }

                float safetyIndex = 0.85f;
                if (state.Conflict.ActiveConflict != PoliticalConflictType.None)
                {
                    safetyIndex = 0.40f;
                }

                float templeIntegrity = 0.80f;
                float militaryBurden = 0.20f;

                // 2. Update Social Groups
                for (int g = 0; g < PolityPoliticalState.TotalSocialGroupTypes; g++)
                {
                    var group = state.GetSocialGroup((SocialGroupType)g);
                    if (group == null) continue;

                    group.UpdateConditions(taxPressure, foodSecurity, safetyIndex, templeIntegrity, militaryBurden);

                    // Check for emergent political demands if severely radicalized (and not already petitioned)
                    if (group.Radicalization > 0.80f && group.GrievanceIntensity > 0.65f)
                    {
                        GenerateDemandFromGroup(state, group, currentDate, chronicle);
                    }
                }

                // 3. Update Faction Influence & Leverage
                for (int f = 0; f < state.FactionCount; f++)
                {
                    var faction = state.GetFaction(f);
                    UpdateFactionInfluence(state, faction, settlements, markets, formations);

                    // A coup requires high organization, high military coercion, extreme radicalization, and disloyalty
                    if (faction.Radicalization > 0.85f &&
                        faction.LoyaltyToRuler < 0.15f &&
                        faction.OrganizationLevel >= 0.70f &&
                        faction.MilitaryCoercionScore >= 0.60f &&
                        state.Conflict.ActiveConflict == PoliticalConflictType.None)
                    {
                        TriggerCoup(state.KingdomId, faction.FactionId, currentDate, chronicle);
                    }
                }
            }
        }

        private void GenerateDemandFromGroup(
            PolityPoliticalState state,
            SocialGroup group,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            // Find an affiliated faction to champion the demand
            PoliticalFaction championFaction = null;
            for (int f = 0; f < state.FactionCount; f++)
            {
                var faction = state.GetFaction(f);
                for (int m = 0; m < faction.MemberGroupCount; m++)
                {
                    if (faction.TryGetMemberGroup(m, out var gType, out _) && gType == group.GroupType)
                    {
                        championFaction = faction;
                        break;
                    }
                }
                if (championFaction != null) break;
            }

            // If the faction already has active pending demands, do not spawn duplicate demands
            if (championFaction != null && championFaction.ActiveDemandCount > 0)
            {
                return;
            }

            PoliticalReformType requestedReform = PoliticalReformType.TaxExemptionOrCut;
            if (group.PrimaryInterest == PoliticalInterestType.FamineEmergencyRelief)
                requestedReform = PoliticalReformType.GrainPriceCapAndRelief;
            else if (group.PrimaryInterest == PoliticalInterestType.TempleEndowment)
                requestedReform = PoliticalReformType.TempleEndowmentGrant;
            else if (group.PrimaryInterest == PoliticalInterestType.MilitaryExpenditure)
                requestedReform = PoliticalReformType.MilitaryCommandRestructure;

            uint factionId = championFaction != null ? championFaction.FactionId : 0;

            var demand = new PoliticalDemand(
                _nextDemandId++,
                state.KingdomId,
                factionId,
                group.GroupType,
                group.PrimaryInterest,
                requestedReform,
                group.GrievanceIntensity,
                $"Social group {group.GroupType} demands {requestedReform} due to acute grievances.");

            if (championFaction != null)
            {
                championFaction.AddDemand(demand);
                championFaction.ApplyPolicyReaction(-0.05f, +0.05f); // Friction with ruler
            }

            chronicle?.RecordEvent(
                0,
                InternationalEventType.PoliticalDemandIssued,
                state.KingdomId,
                state.KingdomId,
                1,
                currentDate,
                2,
                $"Political demand issued in kingdom {state.KingdomId}: {group.GroupType} petitioned for {requestedReform}.");
        }

        private void UpdateFactionInfluence(
            PolityPoliticalState state,
            PoliticalFaction faction,
            Dictionary<uint, SettlementState> settlements,
            IList<MarketState> markets,
            IList<MilitaryFormation> formations)
        {
            // Wealth Score: Aggregate wealth of member groups
            float totalWealth = 0f;
            float totalMass = 0f;

            for (int m = 0; m < faction.MemberGroupCount; m++)
            {
                if (faction.TryGetMemberGroup(m, out var gType, out var weight))
                {
                    var group = state.GetSocialGroup(gType);
                    if (group != null)
                    {
                        totalWealth += group.WealthSilverDeben * weight;
                        totalMass += group.DemographicMass * weight;
                    }
                }
            }

            faction.WealthScore = Math.Clamp(totalWealth / 5000f, 0.10f, 1.0f);
            faction.ManpowerScore = Math.Clamp(totalMass / 2000f, 0.10f, 1.0f);

            // Institutional Access: Number of offices held by this faction
            int officesHeld = 0;
            for (int o = 0; o < state.OfficeCount; o++)
            {
                var office = state.GetOffice(o);
                if (office != null && office.AffiliatedFactionId == faction.FactionId)
                {
                    officesHeld++;
                }
            }
            faction.InstitutionalAccessScore = Math.Clamp(officesHeld / 3f, 0.05f, 1.0f);

            // Military Coercion: High for military faction
            if (faction.Type == FactionType.MilitaryJunta)
            {
                faction.MilitaryCoercionScore = 0.85f;
            }
            else
            {
                faction.MilitaryCoercionScore = Math.Clamp(faction.InstitutionalAccessScore * 0.40f, 0.10f, 0.70f);
            }

            // Religious Authority: High for priesthood faction
            if (faction.Type == FactionType.TemplePriesthood)
            {
                faction.ReligiousAuthorityScore = 0.90f;
            }
            else
            {
                faction.ReligiousAuthorityScore = 0.15f;
            }
        }

        #endregion

        #region Monthly Cadence: Institutions, Succession, Offices & Transformations

        public void StepMonthly(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, PolityState> polities,
            ScienceEngine science,
            MunicipalEngine municipal,
            CultureEngine culture,
            SimulationChronicle chronicle,
            IRandomStream random)
        {
            for (int sIdx = 0; sIdx < _stateList.Count; sIdx++)
            {
                var state = _stateList[sIdx];
                polities.TryGetValue(state.KingdomId, out var polity);

                // 1. Institutional Sessions & Resolutions
                for (int i = 0; i < state.InstitutionCount; i++)
                {
                    var institution = state.GetInstitution(i);
                    if (institution != null && institution.StepDay())
                    {
                        // Institution convenes monthly session
                        // Review pending demands and pacify radicalization slightly
                        for (int f = 0; f < state.FactionCount; f++)
                        {
                            var faction = state.GetFaction(f);
                            if (faction.ActiveDemandCount > 0)
                            {
                                faction.ApplyPolicyReaction(+0.02f, -0.02f);
                            }
                        }
                    }
                }

                // 2. Offices Maintenance, Salaries & Corruption
                for (int o = 0; o < state.OfficeCount; o++)
                {
                    var office = state.GetOffice(o);
                    if (office == null || office.IsVacant) continue;

                    office.StepMonthly();

                    // Pay salary from treasury
                    if (polity != null && polity.TreasurySilverDeben >= office.MonthlySalaryDeben)
                    {
                        polity.TreasurySilverDeben -= office.MonthlySalaryDeben;

                        // Corruption leakage
                        float leakage = office.MonthlySalaryDeben * office.CorruptionLeakageRate;
                        polity.TreasurySilverDeben = Math.Max(0f, polity.TreasurySilverDeben - leakage);
                    }
                }

                // 3. Ruler Aging & Mortality Check
                state.Ruler.StepMonthly();
                if (!state.Ruler.IsAlive)
                {
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.RulerDeceased,
                        state.KingdomId,
                        state.KingdomId,
                        1,
                        currentDate,
                        3,
                        $"The sovereign {state.Ruler.Name} of kingdom {state.KingdomId} has passed away at age {state.Ruler.AgeYears}.");

                    ExecuteSuccession(state, chronicle, random, currentDate);
                }

                // 4. Succession State & Regency Management
                if (state.Ruler.IsMinor && !state.Succession.RegencyCouncilActive)
                {
                    // Establish regency for minor ruler
                    state.Succession.RegentAgentId = 501; // Queen mother or chief vizier
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.RegencyEstablished,
                        state.KingdomId,
                        state.KingdomId,
                        1,
                        currentDate,
                        2,
                        $"Regency council established for minor monarch {state.Ruler.Name} in kingdom {state.KingdomId}.");
                }
                else if (!state.Ruler.IsMinor && state.Succession.RegencyCouncilActive)
                {
                    state.Succession.RegentAgentId = 0;
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.RegencyTerminated,
                        state.KingdomId,
                        state.KingdomId,
                        1,
                        currentDate,
                        2,
                        $"Monarch {state.Ruler.Name} has attained adulthood; regency council in kingdom {state.KingdomId} is dissolved.");
                }

                // 5. Causal Government Structure Transformations
                EvaluateGovernmentTransformation(state, currentDate, chronicle);
            }
        }

        private void EvaluateGovernmentTransformation(
            PolityPoliticalState state,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            // Example: If a noble council or merchant oligarchy holds overwhelming leverage over an impotent monarchy
            float avgLoyalty = state.CalculateAverageFactionLoyalty();
            float rulerLegitimacy = state.Ruler.CalculateCompositeLegitimacy();

            if (state.Structure.StructureType == GovernmentStructureType.CentralizedPalaceMonarchy &&
                rulerLegitimacy < 0.30f && avgLoyalty < 0.30f)
            {
                // Council forces transition to Aristocratic Oligarchy / CityStateCouncil
                state.Structure = new GovernmentStructure(
                    GovernmentStructureType.CityStateCouncil,
                    "Aristocratic Council of Elders",
                    baselineLegitimacy: 0.70f,
                    corruptionResistance: 0.60f,
                    maxReachKm: 300f,
                    overloadThreshold: 1200f,
                    centralizationIndex: 0.50f);

                chronicle?.RecordEvent(
                    0,
                    InternationalEventType.GovernmentStructureTransformed,
                    state.KingdomId,
                    state.KingdomId,
                    1,
                    currentDate,
                    4,
                    $"Constitutional transformation in kingdom {state.KingdomId}: Absolute palace autocracy collapsed into an Aristocratic Council of Elders.");
            }
        }

        #endregion

        #region Succession, Elections & Conflict Commands

        public void ExecuteSuccession(
            PolityPoliticalState state,
            SimulationChronicle chronicle,
            IRandomStream random,
            HistoricalDate currentDate)
        {
            var successor = state.Succession.ResolveSuccessor();

            if (successor != null)
            {
                // Peaceful Succession confirmed
                var newRuler = new RulerState(
                    successor.AgentId,
                    state.KingdomId,
                    successor.Name,
                    successor.DynastyId,
                    successor.AgeYears,
                    1.0f,
                    militarySkill: 0.65f,
                    adminSkill: 0.70f,
                    diplomaticSkill: 0.70f);

                newRuler.DynasticLegitimacy = successor.ClaimStrength;

                state.Ruler = newRuler;
                state.Succession.CrisisState = SuccessionCrisisState.None;

                chronicle?.RecordEvent(
                    0,
                    InternationalEventType.RulerAccession,
                    state.KingdomId,
                    state.KingdomId,
                    1,
                    currentDate,
                    3,
                    $"Succession confirmed in kingdom {state.KingdomId}: {newRuler.Name} ascends the throne under {state.Succession.ActiveLaw}.");
            }
            else
            {
                // Succession Crisis: No undisputed heir
                state.Succession.CrisisState = SuccessionCrisisState.ContestedClaimants;

                chronicle?.RecordEvent(
                    0,
                    InternationalEventType.SuccessionCrisisTriggered,
                    state.KingdomId,
                    state.KingdomId,
                    1,
                    currentDate,
                    4,
                    $"Succession crisis erupted in kingdom {state.KingdomId}! The ruler died without an undisputed heir; rival factions contest the throne.");

                // Designate a caretaker regent ruler
                var caretaker = new RulerState(
                    990,
                    state.KingdomId,
                    "Interregnum Caretaker Council",
                    0,
                    50,
                    1.0f,
                    militarySkill: 0.40f,
                    adminSkill: 0.50f,
                    diplomaticSkill: 0.60f);

                caretaker.DynasticLegitimacy = 0.20f;
                state.Ruler = caretaker;
            }
        }

        public void AppointOffice(uint kingdomId, PoliticalOfficeType officeType, uint agentId, uint factionId)
        {
            var state = GetPolityPolitics(kingdomId);
            if (state == null) return;

            var office = state.FindOffice(officeType);
            if (office != null)
            {
                office.Appoint(agentId, factionId);
            }
        }

        public void TriggerCoup(uint kingdomId, uint factionId, HistoricalDate currentDate, SimulationChronicle chronicle)
        {
            var state = GetPolityPolitics(kingdomId);
            if (state == null) return;

            state.Conflict.TriggerCoup(factionId);
            var faction = state.FindFaction(factionId);

            chronicle?.RecordEvent(
                0,
                InternationalEventType.PoliticalViolenceAttempted,
                kingdomId,
                kingdomId,
                1,
                currentDate,
                3,
                $"Palace conspiracy mobilized in kingdom {state.KingdomId} by faction {faction?.Name ?? "Unknown"}.");
        }

        public void TriggerRebellion(
            uint kingdomId,
            uint factionId,
            uint settlementId,
            uint initialRebels,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            var state = GetPolityPolitics(kingdomId);
            if (state == null) return;

            state.Conflict.TriggerRebellion(factionId, settlementId, initialRebels);

            chronicle?.RecordEvent(
                0,
                InternationalEventType.RebellionDeclared,
                kingdomId,
                kingdomId,
                (ushort)settlementId,
                currentDate,
                4,
                $"Provincial rebellion erupted in settlement {settlementId} of kingdom {kingdomId} with {initialRebels} armed insurgents.");
        }

        public void TriggerCivilWar(
            uint kingdomId,
            uint loyalistFactionId,
            uint insurgentFactionId,
            uint claimantAgentId,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            var state = GetPolityPolitics(kingdomId);
            if (state == null) return;

            state.Conflict.TriggerCivilWar(loyalistFactionId, insurgentFactionId, claimantAgentId);

            chronicle?.RecordEvent(
                0,
                InternationalEventType.CivilWarErupted,
                kingdomId,
                kingdomId,
                1,
                currentDate,
                4,
                $"Dynastic civil war erupted in kingdom {kingdomId} between Loyalist faction {loyalistFactionId} and Insurgent faction {insurgentFactionId}!");
        }

        public ElectionState TriggerElection(
            uint kingdomId,
            PoliticalOfficeType officeType,
            ElectionSystemType systemType,
            int durationDays = 14)
        {
            var state = GetPolityPolitics(kingdomId);
            if (state == null) return null;

            var election = new ElectionState(_nextElectionId++, kingdomId, officeType, systemType, durationDays);
            state.ActiveElection = election;
            return election;
        }

        public void EnactReform(
            uint kingdomId,
            PoliticalReformType reformType,
            uint targetFactionId,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            var state = GetPolityPolitics(kingdomId);
            if (state == null) return;

            var faction = state.FindFaction(targetFactionId);
            if (faction != null)
            {
                faction.ApplyPolicyReaction(+0.25f, -0.30f); // Placates faction
                for (int d = 0; d < faction.ActiveDemandCount; d++)
                {
                    var dem = faction.GetDemand(d);
                    if (dem != null && dem.RequestedReform == reformType)
                    {
                        dem.Resolve(conceded: true);
                    }
                }
            }

            chronicle?.RecordEvent(
                0,
                InternationalEventType.PoliticalReformEnacted,
                kingdomId,
                kingdomId,
                1,
                currentDate,
                3,
                $"Royal reform enacted in kingdom {kingdomId}: Decree of {reformType} officially proclaimed.");
        }

        public void ExecuteRepression(
            uint kingdomId,
            uint targetFactionId,
            float intensity,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            var state = GetPolityPolitics(kingdomId);
            if (state == null) return;

            var faction = state.FindFaction(targetFactionId);
            if (faction != null)
            {
                faction.OrganizationLevel = Math.Max(0.10f, faction.OrganizationLevel - intensity * 0.40f);
                faction.ApplyPolicyReaction(-intensity * 0.35f, +intensity * 0.20f); // Lowers immediate power but spurs bitterness
            }
        }

        #endregion
    }
}
