#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class ToolAndMachineSystem
    {
        private readonly SimulationWorld _world;
        private readonly List<MachineToolAssetRecord> _tools = new(64);
        private uint _nextAssetId = 1;

        public IReadOnlyList<MachineToolAssetRecord> Tools => _tools;

        public ToolAndMachineSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _tools.Clear();
            _nextAssetId = 1;
        }

        public MachineToolAssetRecord CreateMachineTool(
            uint facilityId,
            MachineToolType toolType,
            ToolTier tier)
        {
            float tolerance = GetBaseTolerance(toolType, tier);
            float prodMultiplier = GetBaseProductivity(tier);

            var asset = new MachineToolAssetRecord
            {
                AssetId = _nextAssetId++,
                FacilityId = facilityId,
                ToolType = toolType,
                Tier = tier,
                ToleranceMillimeters = tolerance,
                DurabilityMax = 100f,
                CurrentDurability = 100f,
                MaintenanceLevel = 1.0f,
                ProductivityMultiplier = prodMultiplier
            };

            _tools.Add(asset);
            _world.Industry?.MarkActiveWeekly();
            return asset;
        }

        public MachineToolAssetRecord? GetAsset(uint assetId)
        {
            for (int i = 0; i < _tools.Count; i++)
            {
                if (_tools[i].AssetId == assetId)
                    return _tools[i];
            }
            return null;
        }

        public bool IsInterchangeablePartsCapable(uint facilityId)
        {
            // Requires at least one precision machine tool with tolerance <= 0.05 mm
            for (int i = 0; i < _tools.Count; i++)
            {
                var t = _tools[i];
                if (t.FacilityId == facilityId && t.CurrentDurability > 20f && t.ToleranceMillimeters <= 0.05f)
                {
                    return true;
                }
            }
            return false;
        }

        public float GetFacilityToolMultiplier(uint facilityId)
        {
            float total = 1.0f;
            int count = 0;
            for (int i = 0; i < _tools.Count; i++)
            {
                var t = _tools[i];
                if (t.FacilityId == facilityId)
                {
                    float conditionFactor = Math.Clamp(t.CurrentDurability / t.DurabilityMax, 0.2f, 1.0f);
                    total += t.ProductivityMultiplier * conditionFactor;
                    count++;
                }
            }
            return count > 0 ? (total / count) : 1.0f;
        }

        public void StepWeekly()
        {
            for (int i = 0; i < _tools.Count; i++)
            {
                var t = _tools[i];
                // Wear from operations
                float wear = 0.5f * (2.0f - Math.Clamp(t.MaintenanceLevel, 0.1f, 1.0f));
                t.CurrentDurability = Math.Max(0f, t.CurrentDurability - wear);

                // If durability drops low, tolerance degrades
                if (t.CurrentDurability < 25f)
                {
                    t.ToleranceMillimeters *= 1.05f; // Precision loss
                }
            }
        }

        public void MaintainTool(uint assetId, float maintenanceEffort)
        {
            var t = GetAsset(assetId);
            if (t == null) return;

            t.MaintenanceLevel = Math.Clamp(t.MaintenanceLevel + maintenanceEffort * 0.25f, 0f, 1.0f);
            t.CurrentDurability = Math.Clamp(t.CurrentDurability + maintenanceEffort * 15f, 0f, t.DurabilityMax);
            t.ToleranceMillimeters = GetBaseTolerance(t.ToolType, t.Tier); // Restore precision
        }

        public static float GetBaseTolerance(MachineToolType tool, ToolTier tier)
        {
            return tool switch
            {
                MachineToolType.HandLathe => 1.5f,
                MachineToolType.WaterPoweredBoringMill => 0.8f,
                MachineToolType.ScrewCuttingLathe => 0.1f,
                MachineToolType.MetalPlaner => 0.08f,
                MachineToolType.Shaper => 0.08f,
                MachineToolType.MillingMachine => 0.04f,
                MachineToolType.PrecisionMicrometerGauge => 0.005f,
                MachineToolType.TurretLathe => 0.03f,
                _ => 2.0f
            };
        }

        public static float GetBaseProductivity(ToolTier tier)
        {
            return tier switch
            {
                ToolTier.PrimitiveStoneBone => 1.0f,
                ToolTier.CastCopperBronze => 1.8f,
                ToolTier.ForgedWroughtIron => 2.8f,
                ToolTier.HardenedSteel => 4.2f,
                ToolTier.MachineToolPioneer => 7.5f,
                ToolTier.HighPrecisionInterchangeable => 15.0f,
                ToolTier.AutomatedCNC => 35.0f,
                _ => 1.0f
            };
        }
    }
}
