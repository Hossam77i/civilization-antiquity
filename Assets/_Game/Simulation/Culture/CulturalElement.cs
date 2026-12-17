using System.Collections.Generic;
using Game.Economy.Commerce;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Discrete data-driven cultural element (belief, artistic style, custom, craftsmanship, or architectural tradition).
    /// </summary>
    public sealed class CulturalElement
    {
        public const uint AmunRaSolarRitualsId = 1;
        public const uint ThebanMonumentalAshlarId = 2;
        public const uint PhoenicianCedarShipwrightryId = 3;
        public const uint CanaanitePurpleDyeingId = 4;
        public const uint BronzeReliefEngravingId = 5;
        public const uint NiloticBreadAndBeerCuisineId = 6;
        public const uint PharaonicChanceryProtocolId = 7;

        public uint ElementId { get; init; }
        public string ElementKey { get; init; }
        public string Name { get; init; }
        public CulturalCategory Category { get; init; }
        public uint OriginKingdomId { get; init; }
        public ushort OriginTerritoryId { get; init; }

        public float InherentPrestige { get; init; }       // 0.0 to 1.0 (elevates settlement prestige)
        public float Persistence { get; init; }            // 0.0 to 1.0 (resistance to displacement/decay)
        public float DiffusionVolatility { get; init; }    // 0.0 to 1.0 (ease of spreading via trade/proximity)
        public float LinguisticAffinity { get; init; }      // 0.0 to 1.0 (correlation with language family)

        public CommodityType AssociatedCommodity { get; init; } // Physical commodity link (e.g. CedarTimber, LinenTextiles)
        public uint RequiredTechId { get; init; }

        public CulturalElement(
            uint elementId,
            string elementKey,
            string name,
            CulturalCategory category,
            uint originKingdomId,
            ushort originTerritoryId,
            float inherentPrestige,
            float persistence,
            float diffusionVolatility,
            float linguisticAffinity,
            CommodityType associatedCommodity = CommodityType.GrainEmmerWheat,
            uint requiredTechId = 0)
        {
            ElementId = elementId;
            ElementKey = elementKey;
            Name = name;
            Category = category;
            OriginKingdomId = originKingdomId;
            OriginTerritoryId = originTerritoryId;
            InherentPrestige = inherentPrestige;
            Persistence = persistence;
            DiffusionVolatility = diffusionVolatility;
            LinguisticAffinity = linguisticAffinity;
            AssociatedCommodity = associatedCommodity;
            RequiredTechId = requiredTechId;
        }

        public static List<CulturalElement> GetStandardHistoricalPresets()
        {
            return new List<CulturalElement>(8)
            {
                new(
                    AmunRaSolarRitualsId,
                    "culture.religion.amun_ra_rituals",
                    "Amun-Ra Theban Solar Rituals",
                    CulturalCategory.ReligionAndRitual,
                    originKingdomId: 1,
                    originTerritoryId: 1,
                    inherentPrestige: 0.85f,
                    persistence: 0.90f,
                    diffusionVolatility: 0.40f,
                    linguisticAffinity: 0.75f,
                    associatedCommodity: CommodityType.IncenseMyrrh),

                new(
                    ThebanMonumentalAshlarId,
                    "culture.arch.theban_monumental_pylons",
                    "Theban Monumental Ashlar Architecture",
                    CulturalCategory.ArchitectureAndMonument,
                    originKingdomId: 1,
                    originTerritoryId: 1,
                    inherentPrestige: 0.92f,
                    persistence: 0.85f,
                    diffusionVolatility: 0.35f,
                    linguisticAffinity: 0.50f,
                    associatedCommodity: CommodityType.LimestoneFlux),

                new(
                    PhoenicianCedarShipwrightryId,
                    "culture.craft.byblian_cedar_shipwrightry",
                    "Byblian Cedar Shipwrightry",
                    CulturalCategory.CraftAndMaterialArt,
                    originKingdomId: 3,
                    originTerritoryId: 3,
                    inherentPrestige: 0.88f,
                    persistence: 0.80f,
                    diffusionVolatility: 0.65f,
                    linguisticAffinity: 0.40f,
                    associatedCommodity: CommodityType.CedarTimber),

                new(
                    CanaanitePurpleDyeingId,
                    "culture.craft.canaanite_murex_dyeing",
                    "Canaanite Royal Purple Textile Dyeing",
                    CulturalCategory.CraftAndMaterialArt,
                    originKingdomId: 3,
                    originTerritoryId: 3,
                    inherentPrestige: 0.80f,
                    persistence: 0.75f,
                    diffusionVolatility: 0.70f,
                    linguisticAffinity: 0.30f,
                    associatedCommodity: CommodityType.LinenTextiles),

                new(
                    BronzeReliefEngravingId,
                    "culture.craft.archaic_bronze_relief",
                    "Bronze Votive Relief Engraving",
                    CulturalCategory.CraftAndMaterialArt,
                    originKingdomId: 1,
                    originTerritoryId: 1,
                    inherentPrestige: 0.75f,
                    persistence: 0.70f,
                    diffusionVolatility: 0.60f,
                    linguisticAffinity: 0.50f,
                    associatedCommodity: CommodityType.BronzeTools),

                new(
                    NiloticBreadAndBeerCuisineId,
                    "culture.culinary.nilotic_bread_and_beer",
                    "Nilotic Emmer Bread & Barley Beer Culinary Tradition",
                    CulturalCategory.CulinaryAndDietary,
                    originKingdomId: 1,
                    originTerritoryId: 1,
                    inherentPrestige: 0.50f,
                    persistence: 0.95f,
                    diffusionVolatility: 0.80f,
                    linguisticAffinity: 0.60f,
                    associatedCommodity: CommodityType.GrainEmmerWheat),

                new(
                    PharaonicChanceryProtocolId,
                    "culture.norm.pharaonic_chancery_protocol",
                    "Pharaonic Chancery Administrative Protocol",
                    CulturalCategory.SocialAndLegalNorm,
                    originKingdomId: 1,
                    originTerritoryId: 1,
                    inherentPrestige: 0.82f,
                    persistence: 0.88f,
                    diffusionVolatility: 0.50f,
                    linguisticAffinity: 0.80f,
                    associatedCommodity: CommodityType.PapyrusReeds)
            };
        }
    }
}
