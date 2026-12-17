using System;
using Game.Economy.Commerce;

namespace Game.Science.Materials
{
    /// <summary>
    /// Immutable archetype definition for a physical material.
    /// Encapsulates baseline thermodynamic and mechanical properties,
    /// commercial commodity mapping, and chemical classification.
    /// </summary>
    public sealed class MaterialDefinition
    {
        public uint MaterialId { get; }
        public string CanonicalTag { get; }
        public string DisplayName { get; }
        public MaterialClassification Classification { get; }
        public MaterialState DefaultState { get; }
        public MaterialPropertyVector BaseProperties { get; }
        public CommodityType AssociatedCommodity { get; }
        public float EnergyDensityMJPerKg { get; }

        public bool IsCombustibleFuel => EnergyDensityMJPerKg > 0f;

        public MaterialDefinition(
            uint materialId,
            string canonicalTag,
            string displayName,
            MaterialClassification classification,
            MaterialState defaultState,
            MaterialPropertyVector baseProperties,
            CommodityType associatedCommodity = CommodityType.None,
            float energyDensityMJPerKg = 0f)
        {
            MaterialId = materialId;
            CanonicalTag = canonicalTag ?? throw new ArgumentNullException(nameof(canonicalTag));
            DisplayName = displayName ?? canonicalTag;
            Classification = classification;
            DefaultState = defaultState;
            BaseProperties = baseProperties;
            AssociatedCommodity = associatedCommodity;
            EnergyDensityMJPerKg = Math.Max(0f, energyDensityMJPerKg);
        }
    }
}
