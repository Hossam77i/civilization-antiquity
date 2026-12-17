using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Labor;
using Game.International.Research;

namespace Game.Simulation.Crafts
{
    /// <summary>
    /// Material component portion within a craft recipe.
    /// Supports multi-input recipes, multi-output products, and industrial byproducts.
    /// </summary>
    public readonly struct MaterialPortion
    {
        public readonly CommodityType Commodity;
        public readonly float Quantity;
        public readonly bool IsOptional;

        public MaterialPortion(CommodityType commodity, float quantity, bool isOptional = false)
        {
            Commodity = commodity;
            Quantity = Math.Max(0f, quantity);
            IsOptional = isOptional;
        }
    }

    /// <summary>
    /// Scalable, data-driven definition for a productive craft or manufacturing process.
    /// Supports N-inputs, M-outputs, byproducts, tooling requirements, and technology capability gates.
    /// Free of magic numbers: production requires real raw materials, physical labor, tools, and skill tiers.
    /// </summary>
    public sealed class CraftDefinition
    {
        public ushort CraftId { get; init; }
        public string Identifier { get; init; }
        public string DisplayName { get; init; }
        public ProfessionCategory Profession { get; init; }
        public SkillTier MinimumSkillTier { get; init; }
        public ushort RequiredTechnologyId { get; init; } // 0 if primitive/traditional
        public TechnologyAdoptionStage RequiredTechStage { get; init; }
        public float ToolRequirementTier { get; init; } // 1.0 = basic/stone, 1.5 = bronze, 2.0 = iron
        public float LaborHoursPerBatch { get; init; }
        public uint MaterialProcessId { get; init; } // 0 if traditional craft, >0 if driven by physical MaterialSynthesisEngine

        public IReadOnlyList<MaterialPortion> Inputs { get; init; }
        public IReadOnlyList<MaterialPortion> Outputs { get; init; }
        public IReadOnlyList<MaterialPortion> Byproducts { get; init; }

        // Backward-compatible accessors for single/dual input and single output code
        public CommodityType PrimaryInputCommodity => Inputs.Count > 0 ? Inputs[0].Commodity : CommodityType.None;
        public float PrimaryInputPerUnit => Inputs.Count > 0 ? Inputs[0].Quantity : 0f;
        public CommodityType SecondaryInputCommodity => Inputs.Count > 1 ? Inputs[1].Commodity : CommodityType.None;
        public float SecondaryInputPerUnit => Inputs.Count > 1 ? Inputs[1].Quantity : 0f;
        public CommodityType OutputCommodity => Outputs.Count > 0 ? Outputs[0].Commodity : CommodityType.None;
        public float OutputProducedPerBatch => Outputs.Count > 0 ? Outputs[0].Quantity : 0f;

        /// <summary>
        /// Full constructor for complex multi-input / multi-output industrial recipes with technology gating.
        /// </summary>
        public CraftDefinition(
            ushort craftId,
            string identifier,
            string displayName,
            ProfessionCategory profession,
            SkillTier minSkill,
            IReadOnlyList<MaterialPortion> inputs,
            IReadOnlyList<MaterialPortion> outputs,
            IReadOnlyList<MaterialPortion> byproducts,
            float laborHours,
            ushort requiredTechId = 0,
            TechnologyAdoptionStage requiredTechStage = TechnologyAdoptionStage.Discovery,
            float toolTier = 1.0f,
            uint materialProcessId = 0)
        {
            CraftId = craftId;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            DisplayName = displayName ?? identifier;
            Profession = profession;
            MinimumSkillTier = minSkill;
            Inputs = inputs ?? Array.Empty<MaterialPortion>();
            Outputs = outputs ?? Array.Empty<MaterialPortion>();
            Byproducts = byproducts ?? Array.Empty<MaterialPortion>();
            LaborHoursPerBatch = Math.Max(0.1f, laborHours);
            RequiredTechnologyId = requiredTechId;
            RequiredTechStage = requiredTechStage;
            ToolRequirementTier = toolTier;
            MaterialProcessId = materialProcessId;
        }

        /// <summary>
        /// Backward-compatible constructor for standard dual-input / single-output recipes.
        /// </summary>
        public CraftDefinition(
            ushort craftId,
            string identifier,
            string displayName,
            ProfessionCategory profession,
            SkillTier minSkill,
            CommodityType primaryInput,
            float primaryInputQty,
            CommodityType secondaryInput,
            float secondaryInputQty,
            CommodityType output,
            float outputQty,
            float laborHours,
            ushort requiredTechId = 0,
            TechnologyAdoptionStage requiredTechStage = TechnologyAdoptionStage.Discovery)
        {
            CraftId = craftId;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            DisplayName = displayName ?? identifier;
            Profession = profession;
            MinimumSkillTier = minSkill;
            RequiredTechnologyId = requiredTechId;
            RequiredTechStage = requiredTechStage;
            LaborHoursPerBatch = Math.Max(0.1f, laborHours);
            ToolRequirementTier = 1.0f;

            var inList = new List<MaterialPortion>(2);
            if (primaryInput != CommodityType.None && primaryInputQty > 0f)
                inList.Add(new MaterialPortion(primaryInput, primaryInputQty));
            if (secondaryInput != CommodityType.None && secondaryInputQty > 0f)
                inList.Add(new MaterialPortion(secondaryInput, secondaryInputQty));
            Inputs = inList;

            var outList = new List<MaterialPortion>(1);
            if (output != CommodityType.None && outputQty > 0f)
                outList.Add(new MaterialPortion(output, outputQty));
            Outputs = outList;

            Byproducts = Array.Empty<MaterialPortion>();
        }
    }
}
