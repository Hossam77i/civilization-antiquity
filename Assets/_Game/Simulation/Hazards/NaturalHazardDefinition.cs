using System.Collections.Generic;
using Game.Simulation.Health;

namespace Game.Simulation.Hazards
{
    /// <summary>
    /// Physical characteristics and baseline impact parameters of a specific hazard class.
    /// </summary>
    public sealed class NaturalHazardDefinition
    {
        public HazardType Type { get; init; }
        public string Name { get; init; }
        public float BaseCasualtyRate { get; init; }               // Fraction of exposed population affected
        public float InfrastructureDamageRate { get; init; }       // Structural destruction ratio
        public float AgriculturalDamageRate { get; init; }         // Crop parcel and livestock devastation
        public float MarketStockDestructionRate { get; init; }     // Warehouse grain and cargo destruction
        public float DiseaseOutbreakTriggerChance { get; init; }   // Probability of triggering secondary epidemic
        public uint SecondaryDiseaseId { get; init; }              // Associated clinical pathology

        public NaturalHazardDefinition(
            HazardType type,
            string name,
            float baseCasualtyRate,
            float infrastructureDamageRate,
            float agriculturalDamageRate,
            float marketStockDestructionRate,
            float diseaseOutbreakTriggerChance,
            uint secondaryDiseaseId)
        {
            Type = type;
            Name = name;
            BaseCasualtyRate = baseCasualtyRate;
            InfrastructureDamageRate = infrastructureDamageRate;
            AgriculturalDamageRate = agriculturalDamageRate;
            MarketStockDestructionRate = marketStockDestructionRate;
            DiseaseOutbreakTriggerChance = diseaseOutbreakTriggerChance;
            SecondaryDiseaseId = secondaryDiseaseId;
        }

        public static Dictionary<HazardType, NaturalHazardDefinition> GetStandardDefinitions()
        {
            return new Dictionary<HazardType, NaturalHazardDefinition>(8)
            {
                [HazardType.RiverineFlood] = new(
                    HazardType.RiverineFlood,
                    "Catastrophic Riverine Inundation",
                    baseCasualtyRate: 0.015f,
                    infrastructureDamageRate: 0.25f,
                    agriculturalDamageRate: 0.35f,
                    marketStockDestructionRate: 0.20f,
                    diseaseOutbreakTriggerChance: 0.65f,
                    secondaryDiseaseId: DiseaseDefinition.DysenteryId),

                [HazardType.FlashFloodTorrents] = new(
                    HazardType.FlashFloodTorrents,
                    "Wadi Flash Flood Torrents",
                    baseCasualtyRate: 0.025f,
                    infrastructureDamageRate: 0.30f,
                    agriculturalDamageRate: 0.20f,
                    marketStockDestructionRate: 0.15f,
                    diseaseOutbreakTriggerChance: 0.40f,
                    secondaryDiseaseId: DiseaseDefinition.DysenteryId),

                [HazardType.SeismicEarthquake] = new(
                    HazardType.SeismicEarthquake,
                    "Tectonic Fault Rupture Earthquake",
                    baseCasualtyRate: 0.040f,
                    infrastructureDamageRate: 0.50f,
                    agriculturalDamageRate: 0.05f,
                    marketStockDestructionRate: 0.30f,
                    diseaseOutbreakTriggerChance: 0.50f,
                    secondaryDiseaseId: DiseaseDefinition.BattlefieldWoundSepsisId),

                [HazardType.ExtremeDrought] = new(
                    HazardType.ExtremeDrought,
                    "Multi-Season Megadrought",
                    baseCasualtyRate: 0.010f,
                    infrastructureDamageRate: 0.05f,
                    agriculturalDamageRate: 0.60f,
                    marketStockDestructionRate: 0.40f,
                    diseaseOutbreakTriggerChance: 0.75f,
                    secondaryDiseaseId: DiseaseDefinition.ScurvyMalnutritionId),

                [HazardType.SevereDustSandstorm] = new(
                    HazardType.SevereDustSandstorm,
                    "Khamsin Desert Dust Gale",
                    baseCasualtyRate: 0.005f,
                    infrastructureDamageRate: 0.10f,
                    agriculturalDamageRate: 0.15f,
                    marketStockDestructionRate: 0.05f,
                    diseaseOutbreakTriggerChance: 0.45f,
                    secondaryDiseaseId: DiseaseDefinition.OphthalmiaTrachomaId),

                [HazardType.ExtremeHeatwave] = new(
                    HazardType.ExtremeHeatwave,
                    "Extreme Summer Hyperthermia Wave",
                    baseCasualtyRate: 0.020f,
                    infrastructureDamageRate: 0.02f,
                    agriculturalDamageRate: 0.25f,
                    marketStockDestructionRate: 0.10f,
                    diseaseOutbreakTriggerChance: 0.30f,
                    secondaryDiseaseId: DiseaseDefinition.DysenteryId),

                [HazardType.WildfireInferno] = new(
                    HazardType.WildfireInferno,
                    "Arid Scrubland Wildfire",
                    baseCasualtyRate: 0.030f,
                    infrastructureDamageRate: 0.40f,
                    agriculturalDamageRate: 0.45f,
                    marketStockDestructionRate: 0.25f,
                    diseaseOutbreakTriggerChance: 0.20f,
                    secondaryDiseaseId: DiseaseDefinition.BronchialEpidemicId),

                [HazardType.LandslideRockfall] = new(
                    HazardType.LandslideRockfall,
                    "Mountain Escarpment Landslide",
                    baseCasualtyRate: 0.035f,
                    infrastructureDamageRate: 0.35f,
                    agriculturalDamageRate: 0.10f,
                    marketStockDestructionRate: 0.10f,
                    diseaseOutbreakTriggerChance: 0.25f,
                    secondaryDiseaseId: DiseaseDefinition.BattlefieldWoundSepsisId)
            };
        }
    }
}
