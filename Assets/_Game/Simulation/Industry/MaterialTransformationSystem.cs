using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class TransformationRecipe
    {
        public string Name { get; set; } = string.Empty;
        public MaterialType PrimaryInput { get; set; }
        public float PrimaryInputRatio { get; set; }
        public MaterialType SecondaryInput { get; set; }
        public float SecondaryInputRatio { get; set; }
        public MaterialType TertiaryInput { get; set; }
        public float TertiaryInputRatio { get; set; }

        public MaterialType OutputMaterial { get; set; }
        public float OutputYieldRatio { get; set; }
        public float SlagWasteRatio { get; set; }
        public float AtmosphericLossRatio { get; set; }
        public float RequiredEnergyMJPerTon { get; set; }

        // Invariant: Primary + Secondary + Tertiary == OutputYield + SlagWaste + AtmosphericLoss
        public float TotalInputMass => PrimaryInputRatio + SecondaryInputRatio + TertiaryInputRatio;
        public float TotalOutputMass => OutputYieldRatio + SlagWasteRatio + AtmosphericLossRatio;
    }

    public sealed class MaterialTransformationSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<(uint SettlementId, MaterialType Material), float> _stocks = new(256);
        private readonly List<TransformationRecipe> _recipes = new(16);

        public IReadOnlyList<TransformationRecipe> Recipes => _recipes;

        public MaterialTransformationSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            InitializeStandardRecipes();
        }

        public void ClearAll()
        {
            _stocks.Clear();
        }

        private void InitializeStandardRecipes()
        {
            _recipes.Clear();

            // 1. Charcoal Pyrolysis: 1.00 Timber -> 0.25 Charcoal + 0.05 Ash/Slag + 0.70 Gas
            _recipes.Add(new TransformationRecipe
            {
                Name = "CharcoalBurning",
                PrimaryInput = MaterialType.TimberLogs,
                PrimaryInputRatio = 1.0f,
                SecondaryInput = MaterialType.TimberLogs,
                SecondaryInputRatio = 0f,
                TertiaryInput = MaterialType.TimberLogs,
                TertiaryInputRatio = 0f,
                OutputMaterial = MaterialType.Charcoal,
                OutputYieldRatio = 0.25f,
                SlagWasteRatio = 0.05f,
                AtmosphericLossRatio = 0.70f,
                RequiredEnergyMJPerTon = 100f
            });

            // 2. Copper Smelting: 1.00 CopperOre + 0.50 Charcoal -> 0.30 RefinedCopper + 0.85 Slag + 0.35 Gas
            _recipes.Add(new TransformationRecipe
            {
                Name = "CopperSmelting",
                PrimaryInput = MaterialType.CopperOreRaw,
                PrimaryInputRatio = 1.0f,
                SecondaryInput = MaterialType.Charcoal,
                SecondaryInputRatio = 0.5f,
                TertiaryInput = MaterialType.CopperOreRaw,
                TertiaryInputRatio = 0f,
                OutputMaterial = MaterialType.RefinedCopper,
                OutputYieldRatio = 0.30f,
                SlagWasteRatio = 0.85f,
                AtmosphericLossRatio = 0.35f,
                RequiredEnergyMJPerTon = 1200f
            });

            // 3. Bronze Alloying: 0.88 RefinedCopper + 0.12 RefinedTin -> 0.98 BronzeIngot + 0.02 Dross
            _recipes.Add(new TransformationRecipe
            {
                Name = "BronzeAlloying",
                PrimaryInput = MaterialType.RefinedCopper,
                PrimaryInputRatio = 0.88f,
                SecondaryInput = MaterialType.RefinedTin,
                SecondaryInputRatio = 0.12f,
                TertiaryInput = MaterialType.RefinedCopper,
                TertiaryInputRatio = 0f,
                OutputMaterial = MaterialType.BronzeIngot,
                OutputYieldRatio = 0.98f,
                SlagWasteRatio = 0.02f,
                AtmosphericLossRatio = 0.00f,
                RequiredEnergyMJPerTon = 600f
            });

            // 4. Bloomery Iron: 1.00 IronOre + 1.00 Charcoal -> 0.25 WroughtIron + 1.25 Slag + 0.50 Gas
            _recipes.Add(new TransformationRecipe
            {
                Name = "BloomerySmelting",
                PrimaryInput = MaterialType.IronOreRaw,
                PrimaryInputRatio = 1.0f,
                SecondaryInput = MaterialType.Charcoal,
                SecondaryInputRatio = 1.0f,
                TertiaryInput = MaterialType.IronOreRaw,
                TertiaryInputRatio = 0f,
                OutputMaterial = MaterialType.WroughtIron,
                OutputYieldRatio = 0.25f,
                SlagWasteRatio = 1.25f,
                AtmosphericLossRatio = 0.50f,
                RequiredEnergyMJPerTon = 1800f
            });

            // 5. Blast Furnace Pig Iron: 1.00 IronOre + 0.60 Coke + 0.20 Limestone -> 0.50 PigIron + 0.80 Slag + 0.50 Gas
            _recipes.Add(new TransformationRecipe
            {
                Name = "BlastFurnacePigIron",
                PrimaryInput = MaterialType.IronOreRaw,
                PrimaryInputRatio = 1.0f,
                SecondaryInput = MaterialType.CokeMetallurgical,
                SecondaryInputRatio = 0.6f,
                TertiaryInput = MaterialType.Quicklime,
                TertiaryInputRatio = 0.2f,
                OutputMaterial = MaterialType.PigIron,
                OutputYieldRatio = 0.50f,
                SlagWasteRatio = 0.80f,
                AtmosphericLossRatio = 0.50f,
                RequiredEnergyMJPerTon = 2500f
            });

            // 6. Bessemer Converter: 1.00 PigIron -> 0.92 BessemerSteel + 0.05 Slag + 0.03 Gas
            _recipes.Add(new TransformationRecipe
            {
                Name = "BessemerSteelConversion",
                PrimaryInput = MaterialType.PigIron,
                PrimaryInputRatio = 1.0f,
                SecondaryInput = MaterialType.PigIron,
                SecondaryInputRatio = 0f,
                TertiaryInput = MaterialType.PigIron,
                TertiaryInputRatio = 0f,
                OutputMaterial = MaterialType.BessemerSteel,
                OutputYieldRatio = 0.92f,
                SlagWasteRatio = 0.05f,
                AtmosphericLossRatio = 0.03f,
                RequiredEnergyMJPerTon = 400f
            });
        }

        public float GetStock(uint settlementId, MaterialType material)
        {
            return _stocks.TryGetValue((settlementId, material), out float amt) ? amt : 0f;
        }

        public void AddStock(uint settlementId, MaterialType material, float amount)
        {
            if (amount <= 0f) return;
            var key = (settlementId, material);
            _stocks[key] = GetStock(settlementId, material) + amount;
        }

        public bool ConsumeStock(uint settlementId, MaterialType material, float amount)
        {
            if (amount <= 0f) return true;
            var key = (settlementId, material);
            float current = GetStock(settlementId, material);
            if (current < amount)
                return false;

            _stocks[key] = current - amount;
            return true;
        }

        public float ExecuteTransformation(
            uint provinceId,
            uint settlementId,
            TransformationRecipe recipe,
            float requestedOutputBatch,
            IndustrialEcologyAndWasteSystem ecology,
            out float actualProduced,
            out float slagProduced,
            out float atmosphericLost)
        {
            actualProduced = 0f;
            slagProduced = 0f;
            atmosphericLost = 0f;

            if (recipe.OutputYieldRatio <= 0.0001f)
                return 0f;

            float batches = requestedOutputBatch / recipe.OutputYieldRatio;

            float pNeed = batches * recipe.PrimaryInputRatio;
            float sNeed = batches * recipe.SecondaryInputRatio;
            float tNeed = batches * recipe.TertiaryInputRatio;

            // Check availability
            float pAvail = GetStock(settlementId, recipe.PrimaryInput);
            float sAvail = recipe.SecondaryInputRatio > 0f ? GetStock(settlementId, recipe.SecondaryInput) : float.MaxValue;
            float tAvail = recipe.TertiaryInputRatio > 0f ? GetStock(settlementId, recipe.TertiaryInput) : float.MaxValue;

            float maxBatchesP = recipe.PrimaryInputRatio > 0f ? (pAvail / recipe.PrimaryInputRatio) : batches;
            float maxBatchesS = recipe.SecondaryInputRatio > 0f ? (sAvail / recipe.SecondaryInputRatio) : batches;
            float maxBatchesT = recipe.TertiaryInputRatio > 0f ? (tAvail / recipe.TertiaryInputRatio) : batches;

            float executableBatches = Math.Min(batches, Math.Min(maxBatchesP, Math.Min(maxBatchesS, maxBatchesT)));
            if (executableBatches <= 0.0001f)
                return 0f;

            // Consume exact inputs
            if (recipe.PrimaryInputRatio > 0f)
                ConsumeStock(settlementId, recipe.PrimaryInput, executableBatches * recipe.PrimaryInputRatio);
            if (recipe.SecondaryInputRatio > 0f)
                ConsumeStock(settlementId, recipe.SecondaryInput, executableBatches * recipe.SecondaryInputRatio);
            if (recipe.TertiaryInputRatio > 0f)
                ConsumeStock(settlementId, recipe.TertiaryInput, executableBatches * recipe.TertiaryInputRatio);

            // Produce output and byproducts (Strict Mass Conservation)
            actualProduced = executableBatches * recipe.OutputYieldRatio;
            slagProduced = executableBatches * recipe.SlagWasteRatio;
            atmosphericLost = executableBatches * recipe.AtmosphericLossRatio;

            AddStock(settlementId, recipe.OutputMaterial, actualProduced);
            ecology.RecordIndustrialEmissions(provinceId, settlementId, atmosphericLost, slagProduced);

            return actualProduced;
        }

        public Dictionary<(uint SettlementId, MaterialType Material), float> GetAllStocksDirect() => _stocks;
    }
}
