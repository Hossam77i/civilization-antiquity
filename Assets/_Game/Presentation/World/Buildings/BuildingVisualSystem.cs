using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Presentation.World.Settlements;
using Game.Simulation.World;

namespace Game.Presentation.World.Buildings
{
    /// <summary>
    /// Pure C# presentation system managing modular architectural kits, material substitutions
    /// (mudbrick vs dressed limestone vs cedar timber), and physical maintenance degradation.
    /// </summary>
    public sealed class BuildingVisualSystem
    {
        private readonly Dictionary<uint, List<BuildingAssemblyDescriptor>> _settlementAssemblies = new(32);

        public Dictionary<uint, List<BuildingAssemblyDescriptor>> SettlementAssemblies => _settlementAssemblies;

        public IReadOnlyList<BuildingAssemblyDescriptor> GetAssemblies(uint settlementId)
        {
            return _settlementAssemblies.TryGetValue(settlementId, out var list) ? list : Array.Empty<BuildingAssemblyDescriptor>();
        }

        public void UpdateFromSimulation(SimulationWorld world, SettlementVisualSystem settlementVisuals)
        {
            if (world == null || settlementVisuals == null) return;

            foreach (var s in world.Settlements)
            {
                if (!settlementVisuals.TryGetLayout(s.SettlementId, out var layout)) continue;

                if (!_settlementAssemblies.TryGetValue(s.SettlementId, out var assemblies))
                {
                    assemblies = new List<BuildingAssemblyDescriptor>(16);
                    _settlementAssemblies[s.SettlementId] = assemblies;
                }

                assemblies.Clear();

                // Determine material availability from local market
                var market = world.GetMarket(s.SettlementId);
                float limestoneStock = 0f;
                float timberStock = 0f;
                if (market != null)
                {
                    if (market.TryGetRecord(CommodityType.LimestoneFlux, out var limeRec)) limestoneStock = limeRec.CurrentStock;
                    if (market.TryGetRecord(CommodityType.CedarTimber, out var timberRec)) timberStock = timberRec.CurrentStock;
                }

                var civilMaterial = BuildingMaterialTier.SunDriedMudbrick;
                var monumentalMaterial = limestoneStock > 50f
                    ? BuildingMaterialTier.DressedLimestoneAshlar
                    : BuildingMaterialTier.SunDriedMudbrick;

                // 1. Residential Blocks
                assemblies.Add(new BuildingAssemblyDescriptor
                {
                    AssemblyId = s.SettlementId * 100u + 1u,
                    SettlementId = s.SettlementId,
                    Name = $"{s.Name} Mudbrick Insulae",
                    Category = BuildingFunctionCategory.ResidentialDwelling,
                    PrimaryMaterial = civilMaterial,
                    Condition = layout.Decay.AbandonedStructuresCount > 0 ? BuildingConditionState.Weathered : BuildingConditionState.Maintained,
                    ArchitecturalStyle = layout.CulturalTraditionStyle,
                    FootprintRadius = layout.FootprintRadiusMeters * 0.5f
                });

                // 2. Granaries
                assemblies.Add(new BuildingAssemblyDescriptor
                {
                    AssemblyId = s.SettlementId * 100u + 2u,
                    SettlementId = s.SettlementId,
                    Name = $"{s.Name} Cylindrical Granary Silos",
                    Category = BuildingFunctionCategory.CylindricalGranarySilo,
                    PrimaryMaterial = BuildingMaterialTier.SunDriedMudbrick,
                    Condition = BuildingConditionState.Maintained,
                    ArchitecturalStyle = layout.CulturalTraditionStyle,
                    FootprintRadius = 25f
                });

                // 3. Workshops
                int wCount = 0;
                for (int w = 0; w < world.Workshops.Count; w++)
                {
                    if (world.Workshops[w].SettlementId == s.SettlementId) wCount++;
                }
                if (wCount > 0)
                {
                    assemblies.Add(new BuildingAssemblyDescriptor
                    {
                        AssemblyId = s.SettlementId * 100u + 3u,
                        SettlementId = s.SettlementId,
                        Name = $"{s.Name} Smelting & Artisan Foundries",
                        Category = BuildingFunctionCategory.CrucibleSmeltingWorkshop,
                        PrimaryMaterial = timberStock > 100f ? BuildingMaterialTier.ImportedCedarTimberFramework : BuildingMaterialTier.SunDriedMudbrick,
                        Condition = BuildingConditionState.Maintained,
                        ArchitecturalStyle = layout.CulturalTraditionStyle,
                        FootprintRadius = 30f
                    });
                }

                // 4. Monumental Temple / Palace & Settlement Evolution Expansion
                if (layout.SkylineTier >= SettlementSkylineTier.WalledTown)
                {
                    assemblies.Add(new BuildingAssemblyDescriptor
                    {
                        AssemblyId = s.SettlementId * 100u + 4u,
                        SettlementId = s.SettlementId,
                        Name = $"{s.Name} Sanctuary Pylon Gate",
                        Category = BuildingFunctionCategory.MonumentalPylonTemple,
                        PrimaryMaterial = monumentalMaterial,
                        Condition = BuildingConditionState.Pristine,
                        ArchitecturalStyle = layout.CulturalTraditionStyle,
                        FootprintRadius = 45f
                    });
                }

                // 5. Settlement evolution from real completed projects & civic expansion
                int completedLocal = 0;
                if (world.Monuments != null)
                {
                    var projs = world.Monuments.Projects;
                    for (int m = 0; m < projs.Count; m++)
                        if (projs[m].SettlementId == s.SettlementId && projs[m].IsOperational) completedLocal++;
                }

                if (completedLocal >= 1)
                {
                    assemblies.Add(new BuildingAssemblyDescriptor
                    {
                        AssemblyId = s.SettlementId * 100u + 5u,
                        SettlementId = s.SettlementId,
                        Name = $"{s.Name} Market Hall & Quay",
                        Category = BuildingFunctionCategory.HarborWaterfrontQuay,
                        PrimaryMaterial = civilMaterial,
                        Condition = BuildingConditionState.Maintained,
                        ArchitecturalStyle = layout.CulturalTraditionStyle,
                        FootprintRadius = 22f
                    });
                }
                if (completedLocal >= 2 || wCount >= 3)
                {
                    assemblies.Add(new BuildingAssemblyDescriptor
                    {
                        AssemblyId = s.SettlementId * 100u + 6u,
                        SettlementId = s.SettlementId,
                        Name = $"{s.Name} Guild Storehouses",
                        Category = BuildingFunctionCategory.CylindricalGranarySilo,
                        PrimaryMaterial = monumentalMaterial,
                        Condition = BuildingConditionState.Maintained,
                        ArchitecturalStyle = layout.CulturalTraditionStyle,
                        FootprintRadius = 24f
                    });
                }

                // 6. Cult Temples & Organic District Expansion (v1.3.0 World Evolution)
                int templeInstCount = 0;
                if (world.Culture != null && world.Culture.SettlementCulture.TryGetValue(s.SettlementId, out var sCult))
                {
                    for (int ci = 0; ci < sCult.Institutions.Count; ci++)
                    {
                        if (sCult.Institutions[ci].Type == Game.Simulation.Culture.CulturalInstitutionType.SacredTempleComplex)
                            templeInstCount++;
                    }
                }
                if (templeInstCount >= 1 && layout.SkylineTier < SettlementSkylineTier.WalledTown)
                {
                    assemblies.Add(new BuildingAssemblyDescriptor
                    {
                        AssemblyId = s.SettlementId * 100u + 4u,
                        SettlementId = s.SettlementId,
                        Name = $"{s.Name} Consecrated Sanctuary",
                        Category = BuildingFunctionCategory.MonumentalPylonTemple,
                        PrimaryMaterial = monumentalMaterial,
                        Condition = BuildingConditionState.Pristine,
                        ArchitecturalStyle = layout.CulturalTraditionStyle,
                        FootprintRadius = 38f
                    });
                }

                var muni = world.Municipalities?.GetMunicipality(s.SettlementId);
                int dCount = muni?.Districts?.Count ?? 0;
                if (dCount >= 3)
                {
                    assemblies.Add(new BuildingAssemblyDescriptor
                    {
                        AssemblyId = s.SettlementId * 100u + 7u,
                        SettlementId = s.SettlementId,
                        Name = $"{s.Name} Civic Market Quarter",
                        Category = BuildingFunctionCategory.HarborWaterfrontQuay,
                        PrimaryMaterial = civilMaterial,
                        Condition = BuildingConditionState.Maintained,
                        ArchitecturalStyle = layout.CulturalTraditionStyle,
                        FootprintRadius = 28f
                    });
                }
                if (dCount >= 5)
                {
                    assemblies.Add(new BuildingAssemblyDescriptor
                    {
                        AssemblyId = s.SettlementId * 100u + 8u,
                        SettlementId = s.SettlementId,
                        Name = $"{s.Name} Outer Residential Quarter",
                        Category = BuildingFunctionCategory.ResidentialDwelling,
                        PrimaryMaterial = civilMaterial,
                        Condition = BuildingConditionState.Maintained,
                        ArchitecturalStyle = layout.CulturalTraditionStyle,
                        FootprintRadius = 30f
                    });
                }
            }
        }
    }
}
