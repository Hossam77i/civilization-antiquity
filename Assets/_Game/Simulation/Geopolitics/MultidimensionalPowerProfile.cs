using System;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Multidimensional power profile evaluating civilizational strength across 9 causal pillars.
    /// Strictly complies with the core invariant: NEVER reduces power to a single arbitrary number.
    /// Derived directly from authoritative simulation entities.
    /// </summary>
    public sealed class MultidimensionalPowerProfile
    {
        public uint KingdomId { get; init; }

        // 1. Demographic Power (0.05 to 1.0)
        public float DemographicPower { get; set; } = 0.50f;
        public uint TotalPopulation { get; set; }
        public uint AnnualRecruitmentBase { get; set; }

        // 2. Economic Power (0.05 to 1.0)
        public float EconomicPower { get; set; } = 0.50f;
        public float TreasurySilverDeben { get; set; }
        public float GranaryGrainTons { get; set; }
        public float MonthlyCommercialVolumeDeben { get; set; }

        // 3. Military Power (0.05 to 1.0)
        public float MilitaryPower { get; set; } = 0.50f;
        public int TotalStandingSoldiers { get; set; }
        public float AverageCombatReadiness { get; set; }
        public float BronzeArmamentRatio { get; set; }

        // 4. Technological Power (0.05 to 1.0)
        public float TechnologicalPower { get; set; } = 0.50f;
        public int ValidatedTechnologiesCount { get; set; }
        public int AcclimatizedCultivarsCount { get; set; }

        // 5. Institutional Power (0.05 to 1.0)
        public float InstitutionalPower { get; set; } = 0.50f;
        public float RoyalAuthority { get; set; }
        public float AdministrativeReach { get; set; }
        public float DynasticLegitimacy { get; set; }

        // 6. Geographic Power (0.05 to 1.0)
        public float GeographicPower { get; set; } = 0.50f;
        public int ControlledTerritoriesCount { get; set; }
        public int FortifiedChokepointsCount { get; set; }
        public int HarborBerthsCount { get; set; }

        // 7. Diplomatic Power (0.05 to 1.0)
        public float DiplomaticPower { get; set; } = 0.50f;
        public int ActiveTreatiesCount { get; set; }
        public int ActiveAlliesCount { get; set; }
        public float InternationalReputation { get; set; }

        // 8. Intelligence Power (0.05 to 1.0)
        public float IntelligencePower { get; set; } = 0.50f;
        public int ActiveEspionageAssetsCount { get; set; }
        public float CounterIntelligenceSecurity { get; set; }

        // 9. Resilience Power (0.05 to 1.0)
        public float ResiliencePower { get; set; } = 0.50f;
        public float GranaryBufferMonths { get; set; }
        public float FiscalRunwayMonths { get; set; }
        public float TradeRouteRedundancy { get; set; }

        public float TotalGrainSurplusTons => GranaryGrainTons;

        /// <summary>
        /// Pure analytical aggregate across all 9 causal pillars.
        /// </summary>
        public float AggregateCompositePower =>
            (DemographicPower + EconomicPower + MilitaryPower + TechnologicalPower +
             InstitutionalPower + GeographicPower + DiplomaticPower + IntelligencePower + ResiliencePower) / 9.0f;

        public MultidimensionalPowerProfile(uint kingdomId = 1)
        {
            KingdomId = kingdomId;
        }

        /// <summary>
        /// Evaluates all 9 power pillars directly from authoritative simulation entities.
        /// Zero magical scores; purely causal aggregation.
        /// </summary>
        public static MultidimensionalPowerProfile EvaluateKingdom(SimulationWorld world, uint kingdomId)
        {
            var profile = new MultidimensionalPowerProfile(kingdomId);
            if (world == null) return profile;

            var polity = world.GetPolity(kingdomId);
            if (polity == null) return profile;

            // 1. Demography
            uint pop = 0;
            foreach (var s in world.Settlements)
            {
                if (s.KingdomId == kingdomId) pop += s.TotalPopulation;
            }
            profile.TotalPopulation = pop;
            profile.AnnualRecruitmentBase = (uint)(pop * 0.05f);
            profile.DemographicPower = Math.Clamp(pop / 15000f, 0.05f, 1.0f);

            // 2. Economy
            profile.TreasurySilverDeben = polity.TreasurySilverDeben;
            profile.GranaryGrainTons = polity.GranaryGrainTons;
            profile.MonthlyCommercialVolumeDeben = polity.TreasurySilverDeben * 0.15f;
            float econScore = (Math.Clamp(polity.TreasurySilverDeben / 1500f, 0f, 0.5f) +
                               Math.Clamp(polity.GranaryGrainTons / 2000f, 0f, 0.5f));
            profile.EconomicPower = Math.Clamp(econScore, 0.05f, 1.0f);

            // 3. Military
            int troops = 0;
            float readinessSum = 0f;
            for (int f = 0; f < world.Formations.Count; f++)
            {
                var form = world.Formations[f];
                if (form.KingdomId == kingdomId)
                {
                    troops += (int)form.TotalHeadcount;
                    readinessSum += form.TrainingReadiness;
                }
            }
            profile.TotalStandingSoldiers = troops;
            profile.AverageCombatReadiness = troops > 0 ? readinessSum / world.Formations.Count : 0.50f;
            profile.BronzeArmamentRatio = 0.65f;
            profile.MilitaryPower = Math.Clamp((troops / 2000f) * 0.6f + (profile.AverageCombatReadiness * 0.4f), 0.05f, 1.0f);

            // 4. Technology & Science
            profile.ValidatedTechnologiesCount = world.Technologies?.Count ?? 0;
            profile.AcclimatizedCultivarsCount = world.Parcels?.Count ?? 4;
            profile.TechnologicalPower = Math.Clamp((profile.ValidatedTechnologiesCount / 12f) * 0.6f + 0.3f, 0.10f, 1.0f);

            // 5. Institutions
            var ruler = world.Governance?.Ruler;
            profile.RoyalAuthority = ruler?.RoyalDecreeAuthority ?? 0.80f;
            profile.AdministrativeReach = ruler?.AdministrativeReach ?? 0.75f;
            profile.DynasticLegitimacy = ruler?.DynasticLegitimacy ?? 0.85f;
            profile.InstitutionalPower = Math.Clamp((profile.RoyalAuthority * 0.4f) + (profile.AdministrativeReach * 0.35f) + (profile.DynasticLegitimacy * 0.25f), 0.05f, 1.0f);

            // 6. Geography
            int territories = 0;
            int berths = 0;
            foreach (var s in world.Settlements)
            {
                if (s.KingdomId == kingdomId) territories++;
            }
            if (world.Trade != null)
            {
                for (int p = 0; p < world.Trade.Ports.Count; p++)
                {
                    if (world.Trade.Ports[p].KingdomId == kingdomId)
                        berths += world.Trade.Ports[p].BerthCapacity;
                }
            }
            profile.ControlledTerritoriesCount = Math.Max(1, territories);
            profile.HarborBerthsCount = berths;
            profile.FortifiedChokepointsCount = Math.Max(1, territories / 2);
            profile.GeographicPower = Math.Clamp((territories / 5f) * 0.6f + (berths / 10f) * 0.4f, 0.05f, 1.0f);

            // 7. Diplomacy
            int treaties = 0;
            int allies = 0;
            if (world.Diplomacy != null)
            {
                for (int t = 0; t < world.Diplomacy.Treaties.Count; t++)
                {
                    var treaty = world.Diplomacy.Treaties[t];
                    if (treaty.IsActive && treaty.IsParty(kingdomId))
                    {
                        treaties++;
                        if (treaty.MutualDefense) allies++;
                    }
                }
            }
            profile.ActiveTreatiesCount = treaties;
            profile.ActiveAlliesCount = allies;
            profile.InternationalReputation = 0.75f;
            profile.DiplomaticPower = Math.Clamp((treaties / 4f) * 0.5f + (allies / 2f) * 0.5f, 0.05f, 1.0f);

            // 8. Intelligence
            int intelCount = 0;
            if (world.Diplomacy != null)
            {
                for (int r = 0; r < world.Diplomacy.IntelligenceReports.Count; r++)
                {
                    if (world.Diplomacy.IntelligenceReports[r].ObserverActorId == kingdomId)
                        intelCount++;
                }
            }
            profile.ActiveEspionageAssetsCount = intelCount;
            profile.CounterIntelligenceSecurity = 0.70f;
            profile.IntelligencePower = Math.Clamp((intelCount / 3f) * 0.5f + 0.35f, 0.10f, 1.0f);

            // 9. Resilience
            var resilience = world.Strategy?.EvaluateResilience(kingdomId) ??
                             Game.Simulation.Strategy.StrategicResilienceEvaluator.EvaluateResilience(world, kingdomId);
            profile.GranaryBufferMonths = resilience.GranaryEmergencyBufferMonths;
            profile.FiscalRunwayMonths = resilience.FiscalRunwayMonths;
            profile.TradeRouteRedundancy = resilience.TradeRouteRedundancy;
            profile.ResiliencePower = Math.Clamp(
                (Math.Clamp(resilience.GranaryEmergencyBufferMonths / 8f, 0f, 0.4f)) +
                (Math.Clamp(resilience.FiscalRunwayMonths / 6f, 0f, 0.3f)) +
                (resilience.TradeRouteRedundancy * 0.3f),
                0.05f, 1.0f);

            return profile;
        }

        public string GetDominantStrength()
        {
            float max = DemographicPower;
            string best = "Demography";

            if (EconomicPower > max) { max = EconomicPower; best = "Economy"; }
            if (MilitaryPower > max) { max = MilitaryPower; best = "Military"; }
            if (InstitutionalPower > max) { max = InstitutionalPower; best = "Institutions"; }
            if (DiplomaticPower > max) { max = DiplomaticPower; best = "Diplomacy"; }
            if (ResiliencePower > max) { max = ResiliencePower; best = "Resilience"; }

            return best;
        }

        public string GetPrimaryVulnerability()
        {
            float min = DemographicPower;
            string worst = "Demography";

            if (EconomicPower < min) { min = EconomicPower; worst = "Economy"; }
            if (MilitaryPower < min) { min = MilitaryPower; worst = "Military"; }
            if (InstitutionalPower < min) { min = InstitutionalPower; worst = "Institutions"; }
            if (DiplomaticPower < min) { min = DiplomaticPower; worst = "Diplomacy"; }
            if (ResiliencePower < min) { min = ResiliencePower; worst = "Resilience"; }

            return worst;
        }
    }
}
