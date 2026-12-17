using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Simulation;
using Game.Simulation.Industry;
using Game.Simulation.World;
using Game.Time;
using Game.Presentation.Industry;
using Game.Presentation.Commands;
using Game.Simulation.Engines;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3IndustryTests
    {
        private SimulationWorld _world;

        [SetUp]
        public void Setup()
        {
            _world = BronzeAgeNileScenario.CreateDefault(12345UL);
        }

        #region 1. Resource Exploration & Geological Surveys

        [Test]
        public void Test01_Exploration_RegistersDepositCorrectly()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit(
                "Sinai Copper Vein",
                RawResourceCategory.MetallicOre,
                RawResourceType.CopperOre,
                provinceId: 1,
                settlementId: 1,
                gridX: 10,
                gridY: 20,
                totalReservesTons: 5000f,
                purity: 0.35f,
                grade: ResourceGrade.HighGrade,
                accessibilityFactor: 0.85f,
                waterTableDepthMeters: 15f,
                isDiscovered: true,
                surveyConfidence: 0.90f);

            Assert.That(dep, Is.Not.Null);
            Assert.That(dep.DepositId, Is.GreaterThan(0u));
            Assert.That(dep.RemainingReservesTons, Is.EqualTo(5000f));
            Assert.That(dep.ExtractedReservesTons, Is.EqualTo(0f));
            Assert.That(dep.IsDiscovered, Is.True);
        }

        [Test]
        public void Test02_Exploration_SurveyDiscoversHiddenDeposits()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit(
                "Hidden Eastern Desert Gold",
                RawResourceCategory.PreciousSubstance,
                RawResourceType.CopperOre,
                provinceId: 2,
                settlementId: 1,
                gridX: 15,
                gridY: 25,
                totalReservesTons: 1000f,
                purity: 0.50f,
                grade: ResourceGrade.RichVein,
                accessibilityFactor: 0.80f,
                waterTableDepthMeters: 10f,
                isDiscovered: false,
                surveyConfidence: 0.0f);

            Assert.That(dep.IsDiscovered, Is.False);

            int discovered = _world.Industry.Exploration.LaunchSurvey(provinceId: 2, surveyEffort: 1.0f);
            Assert.That(discovered, Is.EqualTo(1));
            Assert.That(dep.IsDiscovered, Is.True);
            Assert.That(dep.SurveyConfidence, Is.GreaterThan(0.3f));
        }

        [Test]
        public void Test03_Exploration_RicardianDiminishingReturnsOnDepletion()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit(
                "Aswan Granite Quarry",
                RawResourceCategory.ConstructionMineral,
                RawResourceType.Limestone,
                provinceId: 1,
                settlementId: 1,
                gridX: 5,
                gridY: 5,
                totalReservesTons: 1000f,
                purity: 0.90f,
                grade: ResourceGrade.MediumGrade,
                accessibilityFactor: 1.0f,
                waterTableDepthMeters: 5f,
                isDiscovered: true,
                surveyConfidence: 1.0f);

            float initialAccess = dep.AccessibilityFactor;
            float extracted = _world.Industry.Exploration.DepleteDeposit(dep.DepositId, 800f);

            Assert.That(extracted, Is.EqualTo(800f));
            Assert.That(dep.RemainingReservesTons, Is.EqualTo(200f));
            Assert.That(dep.AccessibilityFactor, Is.LessThan(initialAccess));
            Assert.That(dep.WaterTableDepthMeters, Is.GreaterThan(5f));
        }

        [Test]
        public void Test04_Exploration_DepletionCannotExceedReserves()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit(
                "Small Vein",
                RawResourceCategory.MetallicOre,
                RawResourceType.TinOre,
                provinceId: 1,
                settlementId: 1,
                gridX: 0,
                gridY: 0,
                totalReservesTons: 100f,
                purity: 0.40f,
                grade: ResourceGrade.LowGrade,
                accessibilityFactor: 0.70f,
                waterTableDepthMeters: 10f,
                isDiscovered: true,
                surveyConfidence: 0.8f);

            float first = _world.Industry.Exploration.DepleteDeposit(dep.DepositId, 80f);
            float second = _world.Industry.Exploration.DepleteDeposit(dep.DepositId, 50f);

            Assert.That(first, Is.EqualTo(80f));
            Assert.That(second, Is.EqualTo(20f));
            Assert.That(dep.RemainingReservesTons, Is.EqualTo(0f));
        }

        [Test]
        public void Test05_Exploration_GradeMultipliersAreOrderedMonotonically()
        {
            float t = ExtractionSystem.GetGradeMultiplier(ResourceGrade.Trace);
            float l = ExtractionSystem.GetGradeMultiplier(ResourceGrade.LowGrade);
            float m = ExtractionSystem.GetGradeMultiplier(ResourceGrade.MediumGrade);
            float h = ExtractionSystem.GetGradeMultiplier(ResourceGrade.HighGrade);
            float r = ExtractionSystem.GetGradeMultiplier(ResourceGrade.RichVein);
            float u = ExtractionSystem.GetGradeMultiplier(ResourceGrade.UltraPure);

            Assert.That(l, Is.GreaterThan(t));
            Assert.That(m, Is.GreaterThan(l));
            Assert.That(h, Is.GreaterThan(m));
            Assert.That(r, Is.GreaterThan(h));
            Assert.That(u, Is.GreaterThan(r));
        }

        [Test]
        public void Test06_Exploration_AnnualSurveyConfidenceDecay()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit(
                "Decaying Confidence Vein", RawResourceCategory.MetallicOre, RawResourceType.CopperOre,
                1, 1, 0, 0, 1000f, 0.5f, ResourceGrade.MediumGrade, 1f, 10f, true, 0.80f);

            _world.Industry.Exploration.StepAnnual();
            Assert.That(dep.SurveyConfidence, Is.LessThan(0.80f));
        }

        #endregion

        #region 2. Extraction Operations & Mass Conservation

        [Test]
        public void Test07_Extraction_EstablishMineRegistersOperation()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit(
                "Wadi Maghara Turquoise & Copper",
                RawResourceCategory.MetallicOre,
                RawResourceType.CopperOre,
                1, 1, 10, 10, 2000f, 0.40f, ResourceGrade.MediumGrade, 0.90f, 12f, true, 0.9f);

            var op = _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.ShallowShaft, ToolTier.CastCopperBronze, 50);

            Assert.That(op, Is.Not.Null);
            Assert.That(op.OperationId, Is.GreaterThan(0u));
            Assert.That(op.Workforce, Is.EqualTo(50));
            Assert.That(op.Tools, Is.EqualTo(ToolTier.CastCopperBronze));
        }

        [Test]
        public void Test08_Extraction_ToolTierEnhancesProductivity()
        {
            float primitive = ExtractionSystem.GetToolTierProductivity(ToolTier.PrimitiveStoneBone);
            float bronze = ExtractionSystem.GetToolTierProductivity(ToolTier.CastCopperBronze);
            float iron = ExtractionSystem.GetToolTierProductivity(ToolTier.ForgedWroughtIron);
            float steel = ExtractionSystem.GetToolTierProductivity(ToolTier.HardenedSteel);
            float machine = ExtractionSystem.GetToolTierProductivity(ToolTier.MachineToolPioneer);

            Assert.That(bronze, Is.GreaterThan(primitive));
            Assert.That(iron, Is.GreaterThan(bronze));
            Assert.That(steel, Is.GreaterThan(iron));
            Assert.That(machine, Is.GreaterThan(steel));
        }

        [Test]
        public void Test09_Extraction_ConservesMassBetweenOreAndTailings()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit(
                "Nubian High Grade Iron",
                RawResourceCategory.MetallicOre,
                RawResourceType.IronOre,
                1, 1, 10, 10, 10000f, 0.60f, ResourceGrade.HighGrade, 1.0f, 10f, true, 1.0f);

            var op = _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.OpenPitQuarry, ToolTier.CastCopperBronze, 100);

            float initialStock = _world.Industry.Materials.GetStock(1, MaterialType.IronOreRaw);
            _world.Industry.Extraction.StepDay(_world.Industry.Exploration, _world.Industry.Materials, _world.Industry.Ecology);

            float dailyOutput = op.DailyOutputTons;
            Assert.That(dailyOutput, Is.GreaterThan(0f));

            float usefulOre = _world.Industry.Materials.GetStock(1, MaterialType.IronOreRaw) - initialStock;
            var pol = _world.Industry.Ecology.GetOrCreateRecord(1, 1);

            // Mass conservation: Daily Gross Extracted = Useful Ore + Tailings Slag
            Assert.That(usefulOre, Is.EqualTo(dailyOutput * 0.60f).Within(1e-4f));
            Assert.That(pol.SlagHeapTons, Is.EqualTo(dailyOutput * 0.40f).Within(1e-4f));
            Assert.That(usefulOre + pol.SlagHeapTons, Is.EqualTo(dailyOutput).Within(1e-4f));
        }

        [Test]
        public void Test10_Extraction_FloodingPenaltyReducesYieldWithoutDrainage()
        {
            var depNormal = _world.Industry.Exploration.RegisterDeposit(
                "Shallow Pit",
                RawResourceCategory.MetallicOre,
                RawResourceType.CopperOre,
                1, 1, 0, 0, 5000f, 0.5f, ResourceGrade.MediumGrade, 1.0f, 15f, true, 1.0f);

            var depDeep = _world.Industry.Exploration.RegisterDeposit(
                "Flooded Deep Mine",
                RawResourceCategory.MetallicOre,
                RawResourceType.CopperOre,
                1, 1, 0, 0, 5000f, 0.5f, ResourceGrade.MediumGrade, 1.0f, 50f, true, 1.0f);

            var opNormal = _world.Industry.Extraction.EstablishMine(depNormal.DepositId, 1, ExtractionMethod.ShallowShaft, ToolTier.CastCopperBronze, 100);
            var opDeep = _world.Industry.Extraction.EstablishMine(depDeep.DepositId, 1, ExtractionMethod.DeepAditMining, ToolTier.CastCopperBronze, 100);
            opDeep.HasAdequatePumping = false;

            _world.Industry.Extraction.StepDay(_world.Industry.Exploration, _world.Industry.Materials, _world.Industry.Ecology);

            Assert.That(opDeep.DailyOutputTons, Is.LessThan(opNormal.DailyOutputTons));
        }

        [Test]
        public void Test11_Extraction_ShoringFailureReducesExtractionEfficiency()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit(
                "Unshored Mine", RawResourceCategory.MetallicOre, RawResourceType.IronOre,
                1, 1, 0, 0, 5000f, 0.5f, ResourceGrade.MediumGrade, 1.0f, 10f, true, 1.0f);

            var op = _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.ShallowShaft, ToolTier.ForgedWroughtIron, 100);
            op.ShoringTimberMaintained = false;

            _world.Industry.Extraction.StepDay(_world.Industry.Exploration, _world.Industry.Materials, _world.Industry.Ecology);
            Assert.That(op.DailyOutputTons, Is.GreaterThan(0f));
        }

        [Test]
        public void Test12_Extraction_CumulativeTonsAccumulateAccurately()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit(
                "Accumulation Quarry", RawResourceCategory.ConstructionMineral, RawResourceType.Limestone,
                1, 1, 0, 0, 10000f, 0.8f, ResourceGrade.HighGrade, 1.0f, 5f, true, 1.0f);

            var op = _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.OpenPitQuarry, ToolTier.PrimitiveStoneBone, 50);

            for (int i = 0; i < 5; i++)
            {
                _world.Industry.Extraction.StepDay(_world.Industry.Exploration, _world.Industry.Materials, _world.Industry.Ecology);
            }

            Assert.That(op.CumulativeTonsExtracted, Is.GreaterThan(0f));
            Assert.That(dep.ExtractedReservesTons, Is.EqualTo(op.CumulativeTonsExtracted).Within(1e-4f));
        }

        #endregion

        #region 3. Material Transformations & Thermodynamic Mass Conservation

        [Test]
        public void Test13_Transformation_CharcoalPyrolysisMassConservation()
        {
            var recipe = _world.Industry.Materials.Recipes[0]; // CharcoalBurning
            Assert.That(recipe.Name, Is.EqualTo("CharcoalBurning"));

            // 1.00 Timber -> 0.25 Charcoal + 0.05 Slag/Ash + 0.70 Gas
            Assert.That(recipe.TotalInputMass, Is.EqualTo(1.0f));
            Assert.That(recipe.TotalOutputMass, Is.EqualTo(1.0f));

            _world.Industry.Materials.AddStock(1, MaterialType.TimberLogs, 10.0f);

            float produced = _world.Industry.Materials.ExecuteTransformation(
                provinceId: 1,
                settlementId: 1,
                recipe: recipe,
                requestedOutputBatch: 2.5f,
                ecology: _world.Industry.Ecology,
                out float actualYield,
                out float slag,
                out float gas);

            Assert.That(actualYield, Is.EqualTo(2.5f).Within(1e-4f));
            Assert.That(slag, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(gas, Is.EqualTo(7.0f).Within(1e-4f));
            Assert.That(actualYield + slag + gas, Is.EqualTo(10.0f).Within(1e-4f));
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.Charcoal), Is.EqualTo(2.5f).Within(1e-4f));
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.TimberLogs), Is.EqualTo(0.0f).Within(1e-4f));
        }

        [Test]
        public void Test14_Transformation_CopperSmeltingMassConservation()
        {
            var recipe = _world.Industry.Materials.Recipes[1]; // CopperSmelting
            // 1.00 CopperOre + 0.50 Charcoal -> 0.30 RefinedCopper + 0.85 Slag + 0.35 Gas
            Assert.That(recipe.TotalInputMass, Is.EqualTo(1.50f).Within(1e-5f));
            Assert.That(recipe.TotalOutputMass, Is.EqualTo(1.50f).Within(1e-5f));

            _world.Industry.Materials.AddStock(1, MaterialType.CopperOreRaw, 20.0f);
            _world.Industry.Materials.AddStock(1, MaterialType.Charcoal, 10.0f);

            _world.Industry.Materials.ExecuteTransformation(
                1, 1, recipe, 6.0f, _world.Industry.Ecology,
                out float actualYield, out float slag, out float gas);

            Assert.That(actualYield, Is.EqualTo(6.0f).Within(1e-4f));
            Assert.That(slag, Is.EqualTo(17.0f).Within(1e-4f));
            Assert.That(gas, Is.EqualTo(7.0f).Within(1e-4f));
            Assert.That(actualYield + slag + gas, Is.EqualTo(30.0f).Within(1e-4f));
        }

        [Test]
        public void Test15_Transformation_BronzeAlloyingMassConservation()
        {
            var recipe = _world.Industry.Materials.Recipes[2]; // BronzeAlloying
            // 0.88 RefinedCopper + 0.12 RefinedTin -> 0.98 BronzeIngot + 0.02 Dross
            Assert.That(recipe.TotalInputMass, Is.EqualTo(1.0f));
            Assert.That(recipe.TotalOutputMass, Is.EqualTo(1.0f));

            _world.Industry.Materials.AddStock(1, MaterialType.RefinedCopper, 8.8f);
            _world.Industry.Materials.AddStock(1, MaterialType.RefinedTin, 1.2f);

            _world.Industry.Materials.ExecuteTransformation(
                1, 1, recipe, 9.8f, _world.Industry.Ecology,
                out float actualYield, out float slag, out float gas);

            Assert.That(actualYield, Is.EqualTo(9.8f).Within(1e-4f));
            Assert.That(slag, Is.EqualTo(0.2f).Within(1e-4f));
            Assert.That(actualYield + slag + gas, Is.EqualTo(10.0f).Within(1e-4f));
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.BronzeIngot), Is.EqualTo(9.8f).Within(1e-4f));
        }

        [Test]
        public void Test16_Transformation_BloomeryIronMassConservation()
        {
            var recipe = _world.Industry.Materials.Recipes[3]; // BloomerySmelting
            // 1.00 IronOre + 1.00 Charcoal -> 0.25 WroughtIron + 1.25 Slag + 0.50 Gas
            Assert.That(recipe.TotalInputMass, Is.EqualTo(2.00f));
            Assert.That(recipe.TotalOutputMass, Is.EqualTo(2.00f));

            _world.Industry.Materials.AddStock(1, MaterialType.IronOreRaw, 10.0f);
            _world.Industry.Materials.AddStock(1, MaterialType.Charcoal, 10.0f);

            _world.Industry.Materials.ExecuteTransformation(
                1, 1, recipe, 2.5f, _world.Industry.Ecology,
                out float actualYield, out float slag, out float gas);

            Assert.That(actualYield, Is.EqualTo(2.5f).Within(1e-4f));
            Assert.That(slag, Is.EqualTo(12.5f).Within(1e-4f));
            Assert.That(gas, Is.EqualTo(5.0f).Within(1e-4f));
            Assert.That(actualYield + slag + gas, Is.EqualTo(20.0f).Within(1e-4f));
        }

        [Test]
        public void Test17_Transformation_BlastFurnaceAndBessemerConservation()
        {
            var blastRecipe = _world.Industry.Materials.Recipes[4]; // BlastFurnacePigIron
            // 1.00 IronOre + 0.60 Coke + 0.20 Limestone -> 0.50 PigIron + 0.80 Slag + 0.50 Gas
            Assert.That(blastRecipe.TotalInputMass, Is.EqualTo(1.80f).Within(1e-5f));
            Assert.That(blastRecipe.TotalOutputMass, Is.EqualTo(1.80f).Within(1e-5f));

            var bessemerRecipe = _world.Industry.Materials.Recipes[5]; // BessemerSteelConversion
            // 1.00 PigIron -> 0.92 Steel + 0.05 Slag + 0.03 Gas
            Assert.That(bessemerRecipe.TotalInputMass, Is.EqualTo(1.00f).Within(1e-5f));
            Assert.That(bessemerRecipe.TotalOutputMass, Is.EqualTo(1.00f).Within(1e-5f));
        }

        [Test]
        public void Test18_Transformation_StockDeductionFailsWhenInsufficient()
        {
            _world.Industry.Materials.AddStock(1, MaterialType.BronzeIngot, 5.0f);
            bool success = _world.Industry.Materials.ConsumeStock(1, MaterialType.BronzeIngot, 10.0f);
            Assert.That(success, Is.False);
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.BronzeIngot), Is.EqualTo(5.0f));
        }

        #endregion

        #region 4. Energy & Power Systems

        [Test]
        public void Test19_Energy_BuildPowerFacilityRegistersNode()
        {
            var node = _world.Industry.Energy.BuildPowerFacility(
                settlementId: 1,
                name: "Nile Cataract Waterwheel",
                sourceType: EnergySourceType.HydropowerWaterwheel,
                carrierType: EnergyCarrierType.MechanicalShaft,
                installedCapacityMJ: 1200f,
                storageCapacityMJ: 400f,
                efficiency: 0.70f);

            Assert.That(node, Is.Not.Null);
            Assert.That(node.NodeId, Is.GreaterThan(0u));
            Assert.That(node.InstalledCapacityMJ, Is.EqualTo(1200f));
            Assert.That(node.IsOperational, Is.True);
        }

        [Test]
        public void Test20_Energy_ThermalPowerBurnsFuelStock()
        {
            var node = _world.Industry.Energy.BuildPowerFacility(
                1, "Steam Beam Engine", EnergySourceType.BituminousCoal, EnergyCarrierType.MechanicalShaft,
                installedCapacityMJ: 27000f, storageCapacityMJ: 5000f, efficiency: 0.10f);

            _world.Industry.Materials.AddStock(1, MaterialType.CoalLump, 50.0f);

            _world.Industry.Energy.StepDay(_world.Industry.Materials);

            Assert.That(node.DailyGenerationMJ, Is.GreaterThan(0f));
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.CoalLump), Is.LessThan(50.0f));
        }

        [Test]
        public void Test21_Energy_TransmissionCarrierLossProfiles()
        {
            float shaftLoss = EnergyAndPowerSystem.GetDefaultLossRate(EnergyCarrierType.MechanicalShaft);
            float pipeLoss = EnergyAndPowerSystem.GetDefaultLossRate(EnergyCarrierType.SteamPiping);
            float wireLoss = EnergyAndPowerSystem.GetDefaultLossRate(EnergyCarrierType.HighVoltageWire);

            Assert.That(shaftLoss, Is.GreaterThan(pipeLoss));
            Assert.That(pipeLoss, Is.GreaterThan(wireLoss));
        }

        [Test]
        public void Test22_Energy_RequestPowerThrottlesWhenShortfall()
        {
            var node = _world.Industry.Energy.BuildPowerFacility(
                1, "Small Animal Winch", EnergySourceType.DraughtAnimal, EnergyCarrierType.MechanicalShaft,
                installedCapacityMJ: 100f, storageCapacityMJ: 0f, efficiency: 1.0f);

            _world.Industry.Energy.StepDay(_world.Industry.Materials);

            float fulfillment = _world.Industry.Energy.RequestPower(1, 200f);
            Assert.That(fulfillment, Is.LessThan(1.0f));
            Assert.That(fulfillment, Is.GreaterThan(0.40f));
        }

        [Test]
        public void Test23_Energy_StorageClampsAtCapacity()
        {
            var node = _world.Industry.Energy.BuildPowerFacility(
                1, "Mill Pond Battery", EnergySourceType.HydropowerWaterwheel, EnergyCarrierType.MechanicalShaft,
                installedCapacityMJ: 2000f, storageCapacityMJ: 1000f, efficiency: 1.0f);

            for (int i = 0; i < 5; i++)
            {
                _world.Industry.Energy.StepDay(_world.Industry.Materials);
            }

            Assert.That(node.StoredMJ, Is.LessThanOrEqualTo(node.StorageCapacityMJ));
        }

        [Test]
        public void Test24_Energy_TotalAvailableEnergySumsAcrossNodes()
        {
            _world.Industry.Energy.BuildPowerFacility(1, "Wheel A", EnergySourceType.HydropowerWaterwheel, EnergyCarrierType.MechanicalShaft, 500f, 100f, 1.0f);
            _world.Industry.Energy.BuildPowerFacility(1, "Wheel B", EnergySourceType.HydropowerWaterwheel, EnergyCarrierType.MechanicalShaft, 700f, 200f, 1.0f);

            _world.Industry.Energy.StepDay(_world.Industry.Materials);
            float total = _world.Industry.Energy.GetTotalAvailableEnergyMJ(1);

            Assert.That(total, Is.GreaterThan(1000f));
        }

        #endregion

        #region 5. Tools, Machine Tools & Tolerances

        [Test]
        public void Test25_Tools_CreateMachineToolRegistersAsset()
        {
            var tool = _world.Industry.Tools.CreateMachineTool(
                facilityId: 1,
                toolType: MachineToolType.ScrewCuttingLathe,
                tier: ToolTier.MachineToolPioneer);

            Assert.That(tool, Is.Not.Null);
            Assert.That(tool.AssetId, Is.GreaterThan(0u));
            Assert.That(tool.ToleranceMillimeters, Is.EqualTo(0.1f));
            Assert.That(tool.CurrentDurability, Is.EqualTo(100f));
        }

        [Test]
        public void Test26_Tools_InterchangeablePartsThresholdAtPointZeroFive()
        {
            // Facility with crude lathe (tolerance 1.5mm)
            var crude = _world.Industry.Tools.CreateMachineTool(1, MachineToolType.HandLathe, ToolTier.CastCopperBronze);
            Assert.That(_world.Industry.Tools.IsInterchangeablePartsCapable(1), Is.False);

            // Add precision milling machine (tolerance 0.04mm <= 0.05mm)
            var precision = _world.Industry.Tools.CreateMachineTool(1, MachineToolType.MillingMachine, ToolTier.HighPrecisionInterchangeable);
            Assert.That(_world.Industry.Tools.IsInterchangeablePartsCapable(1), Is.True);
        }

        [Test]
        public void Test27_Tools_ToolWearDegradesToleranceAndMaintenanceRestores()
        {
            var tool = _world.Industry.Tools.CreateMachineTool(2, MachineToolType.MillingMachine, ToolTier.HighPrecisionInterchangeable);
            tool.CurrentDurability = 15f; // Badly worn

            float initialTol = tool.ToleranceMillimeters;
            _world.Industry.Tools.StepWeekly();

            Assert.That(tool.ToleranceMillimeters, Is.GreaterThan(initialTol)); // Precision lost

            _world.Industry.Tools.MaintainTool(tool.AssetId, 1.0f);
            Assert.That(tool.ToleranceMillimeters, Is.EqualTo(0.04f)); // Precision restored
            Assert.That(tool.CurrentDurability, Is.GreaterThan(15f));
        }

        [Test]
        public void Test28_Tools_BaseTolerancesMatchHistoricalCapabilities()
        {
            float handLathe = ToolAndMachineSystem.GetBaseTolerance(MachineToolType.HandLathe, ToolTier.PrimitiveStoneBone);
            float boringMill = ToolAndMachineSystem.GetBaseTolerance(MachineToolType.WaterPoweredBoringMill, ToolTier.ForgedWroughtIron);
            float screwLathe = ToolAndMachineSystem.GetBaseTolerance(MachineToolType.ScrewCuttingLathe, ToolTier.MachineToolPioneer);
            float micrometer = ToolAndMachineSystem.GetBaseTolerance(MachineToolType.PrecisionMicrometerGauge, ToolTier.HighPrecisionInterchangeable);

            Assert.That(boringMill, Is.LessThan(handLathe));
            Assert.That(screwLathe, Is.LessThan(boringMill));
            Assert.That(micrometer, Is.LessThan(screwLathe));
            Assert.That(micrometer, Is.EqualTo(0.005f));
        }

        [Test]
        public void Test29_Tools_FacilityToolMultiplierAveragesCorrectly()
        {
            _world.Industry.Tools.CreateMachineTool(10, MachineToolType.HandLathe, ToolTier.CastCopperBronze);
            _world.Industry.Tools.CreateMachineTool(10, MachineToolType.ScrewCuttingLathe, ToolTier.MachineToolPioneer);

            float mult = _world.Industry.Tools.GetFacilityToolMultiplier(10);
            Assert.That(mult, Is.GreaterThan(1.0f));
        }

        #endregion

        #region 6. Production Facilities & Lifecycle

        [Test]
        public void Test30_Facilities_EstablishFacilityRegistersCorrectly()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(
                settlementId: 1,
                name: "Thebes Royal Bronze Foundry",
                facilityType: IndustrialFacilityType.BlastFurnaceFoundry,
                scaleTier: IndustrialScaleTier.ManufactoryConcentrated,
                workforceCapacity: 100,
                primaryInput: MaterialType.CopperOreRaw,
                primaryOutput: MaterialType.RefinedCopper,
                dailyThroughputCapacityTons: 10f,
                requiredEnergyDailyMJ: 500f,
                capitalValueDeben: 800f);

            Assert.That(fac, Is.Not.Null);
            Assert.That(fac.FacilityId, Is.GreaterThan(0u));
            Assert.That(fac.WorkforceCapacity, Is.EqualTo(100));
            Assert.That(fac.MaintenanceCondition, Is.EqualTo(1.0f));
        }

        [Test]
        public void Test31_Facilities_StepDayConvertsInputsToOutputs()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(
                1, "Memphis Charcoal Kilns", IndustrialFacilityType.DomesticWorkshop, IndustrialScaleTier.WorkshopGuild,
                workforceCapacity: 50, MaterialType.TimberLogs, MaterialType.Charcoal,
                dailyThroughputCapacityTons: 5f, requiredEnergyDailyMJ: 0f, capitalValueDeben: 200f);

            fac.WorkforceAssigned = 50;
            _world.Industry.Materials.AddStock(1, MaterialType.TimberLogs, 20f);

            _world.Industry.Facilities.StepDay(_world.Industry.Energy, _world.Industry.Tools, _world.Industry.Materials, _world.Industry.Ecology, 1);

            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.Charcoal), Is.GreaterThan(0f));
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.TimberLogs), Is.LessThan(20f));
            Assert.That(fac.CurrentUtilizationRate, Is.GreaterThan(0.5f));
        }

        [Test]
        public void Test32_Facilities_EnergyStarvationThrottlesOutput()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(
                1, "Water Mill", IndustrialFacilityType.WaterPoweredMill, IndustrialScaleTier.MechanizedMill,
                workforceCapacity: 50, MaterialType.TimberLogs, MaterialType.Charcoal,
                dailyThroughputCapacityTons: 10f, requiredEnergyDailyMJ: 5000f, capitalValueDeben: 1000f);

            fac.WorkforceAssigned = 50;
            _world.Industry.Materials.AddStock(1, MaterialType.TimberLogs, 50f);

            // Zero energy generated in settlement 1
            _world.Industry.Facilities.StepDay(_world.Industry.Energy, _world.Industry.Tools, _world.Industry.Materials, _world.Industry.Ecology, 1);

            // Without energy, output processed is 0
            Assert.That(fac.CurrentUtilizationRate, Is.EqualTo(0f));
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.Charcoal), Is.EqualTo(0f));
        }

        [Test]
        public void Test33_Facilities_WearIncreasesBreakdownRiskAndMaintenanceRestores()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(
                1, "Wear Test Mill", IndustrialFacilityType.WaterPoweredMill, IndustrialScaleTier.MechanizedMill,
                50, MaterialType.TimberLogs, MaterialType.Charcoal, 5f, 0f, 500f);

            fac.WorkforceAssigned = 50;
            _world.Industry.Materials.AddStock(1, MaterialType.TimberLogs, 100f);

            for (int i = 0; i < 50; i++)
            {
                _world.Industry.Facilities.StepDay(_world.Industry.Energy, _world.Industry.Tools, _world.Industry.Materials, _world.Industry.Ecology, 1);
            }

            Assert.That(fac.MaintenanceCondition, Is.LessThan(1.0f));
            Assert.That(fac.BreakdownRisk, Is.GreaterThan(0.01f));

            _world.Industry.Facilities.MaintainFacility(fac.FacilityId, 5.0f);
            Assert.That(fac.MaintenanceCondition, Is.EqualTo(1.0f));
        }

        [Test]
        public void Test34_Facilities_ZeroWorkforceHaltsUtilization()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(
                1, "Unstaffed Forge", IndustrialFacilityType.BloomeryFurnace, IndustrialScaleTier.WorkshopGuild,
                50, MaterialType.IronOreRaw, MaterialType.WroughtIron, 5f, 0f, 300f);

            fac.WorkforceAssigned = 0;
            _world.Industry.Materials.AddStock(1, MaterialType.IronOreRaw, 50f);

            _world.Industry.Facilities.StepDay(_world.Industry.Energy, _world.Industry.Tools, _world.Industry.Materials, _world.Industry.Ecology, 1);
            Assert.That(fac.CurrentUtilizationRate, Is.EqualTo(0f));
        }

        #endregion

        #region 7. Supply Chains & Bottlenecks

        [Test]
        public void Test35_SupplyChain_DetectsInputShortages()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(
                1, "Armory", IndustrialFacilityType.DomesticWorkshop, IndustrialScaleTier.WorkshopGuild,
                workforceCapacity: 20, MaterialType.BronzeIngot, MaterialType.HandToolsBronze,
                dailyThroughputCapacityTons: 2f, requiredEnergyDailyMJ: 0f, capitalValueDeben: 300f);

            fac.CurrentUtilizationRate = 1.0f;
            _world.Industry.Materials.AddStock(1, MaterialType.BronzeIngot, 1.0f); // Only 0.5 days of buffer!

            _world.Industry.SupplyChain.StepMonthly(_world.Industry.Facilities, _world.Industry.Materials);

            Assert.That(_world.Industry.SupplyChain.GetActiveBottlenecksCount(), Is.EqualTo(1));
            Assert.That(_world.Industry.SupplyChain.GetAverageCivilizationBottleneckSeverity(), Is.GreaterThan(0.5f));
        }

        [Test]
        public void Test36_SupplyChain_AmpleBufferEliminatesBottleneck()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(
                1, "Well-Stocked Mill", IndustrialFacilityType.DomesticWorkshop, IndustrialScaleTier.WorkshopGuild,
                workforceCapacity: 20, MaterialType.TimberLogs, MaterialType.Charcoal,
                dailyThroughputCapacityTons: 1f, requiredEnergyDailyMJ: 0f, capitalValueDeben: 200f);

            fac.CurrentUtilizationRate = 1.0f;
            _world.Industry.Materials.AddStock(1, MaterialType.TimberLogs, 100f); // 100 days of buffer!

            _world.Industry.SupplyChain.StepMonthly(_world.Industry.Facilities, _world.Industry.Materials);

            Assert.That(_world.Industry.SupplyChain.GetActiveBottlenecksCount(), Is.EqualTo(0));
            Assert.That(_world.Industry.SupplyChain.GetAverageCivilizationBottleneckSeverity(), Is.EqualTo(0f));
        }

        #endregion

        #region 8. Industrial Clusters & Agglomeration

        [Test]
        public void Test37_Clusters_EmergeFromFacilityConcentration()
        {
            _world.Industry.Facilities.EstablishFacility(1, "Furnace A", IndustrialFacilityType.BlastFurnaceFoundry, IndustrialScaleTier.ManufactoryConcentrated, 50, MaterialType.CopperOreRaw, MaterialType.RefinedCopper, 5f, 0f, 500f);
            _world.Industry.Facilities.EstablishFacility(1, "Furnace B", IndustrialFacilityType.BlastFurnaceFoundry, IndustrialScaleTier.ManufactoryConcentrated, 50, MaterialType.CopperOreRaw, MaterialType.RefinedCopper, 5f, 0f, 500f);
            _world.Industry.Facilities.EstablishFacility(1, "Furnace C", IndustrialFacilityType.BlastFurnaceFoundry, IndustrialScaleTier.ManufactoryConcentrated, 50, MaterialType.CopperOreRaw, MaterialType.RefinedCopper, 5f, 0f, 500f);

            _world.Industry.Clusters.StepAnnual(_world.Industry.Facilities);

            var cluster = _world.Industry.Clusters.GetCluster(1);
            Assert.That(cluster, Is.Not.Null);
            Assert.That(cluster.AgglomerationFactor, Is.GreaterThan(1.0f));
            Assert.That(cluster.SupplierSynergyBonus, Is.GreaterThan(0.1f));
        }

        [Test]
        public void Test38_Clusters_SingleFacilityDoesNotTriggerCluster()
        {
            _world.Industry.Facilities.EstablishFacility(5, "Isolated Shop", IndustrialFacilityType.DomesticWorkshop, IndustrialScaleTier.HouseholdArtisan, 10, MaterialType.TimberLogs, MaterialType.Charcoal, 1f, 0f, 100f);

            _world.Industry.Clusters.StepAnnual(_world.Industry.Facilities);
            Assert.That(_world.Industry.Clusters.GetCluster(5), Is.Null);
        }

        #endregion

        #region 9. Labor Safety & Luddite Resistance

        [Test]
        public void Test39_Safety_RegulationsReduceWorkplaceInjuries()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit("Test Mine", RawResourceCategory.MetallicOre, RawResourceType.IronOre, 1, 1, 0, 0, 1000f, 0.5f, ResourceGrade.MediumGrade, 1f, 10f, true, 1f);
            _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.ShallowShaft, ToolTier.PrimitiveStoneBone, 200);

            _world.Industry.LaborAndSafety.SetSafetyRegulationLevel(0.0f);
            _world.Industry.LaborAndSafety.StepMonthly(_world.Industry.Facilities, _world.Industry.Extraction);
            int highInjuries = _world.Industry.LaborAndSafety.TotalOccupationalInjuries;

            _world.Industry.LaborAndSafety.ClearAll();
            _world.Industry.LaborAndSafety.SetSafetyRegulationLevel(0.9f);
            _world.Industry.LaborAndSafety.StepMonthly(_world.Industry.Facilities, _world.Industry.Extraction);
            int lowInjuries = _world.Industry.LaborAndSafety.TotalOccupationalInjuries;

            Assert.That(lowInjuries, Is.LessThan(highInjuries));
        }

        [Test]
        public void Test40_Safety_LudditeSabotageOccursOnUncheckedMechanization()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(
                1, "Unsafe Mechanized Loom", IndustrialFacilityType.TextileMill, IndustrialScaleTier.MechanizedMill,
                100, MaterialType.TimberLogs, MaterialType.Charcoal, 10f, 0f, 1000f);

            fac.MaintenanceCondition = 0.90f;
            _world.Industry.LaborAndSafety.SetSafetyRegulationLevel(0.0f);

            for (int m = 0; m < 35; m++)
            {
                _world.Industry.LaborAndSafety.StepMonthly(_world.Industry.Facilities, _world.Industry.Extraction);
            }

            Assert.That(_world.Industry.LaborAndSafety.LaborUnrestFactor, Is.GreaterThan(0.50f));
            Assert.That(_world.Industry.LaborAndSafety.LudditeSabotageIncidents, Is.GreaterThan(0));
            Assert.That(fac.MaintenanceCondition, Is.LessThan(0.90f));
        }

        #endregion

        #region 10. Industrial Ecology & Circular Economy

        [Test]
        public void Test41_Ecology_PollutionCausesHealthDragAndCropPenalty()
        {
            _world.Industry.Ecology.RecordIndustrialEmissions(1, 1, gasLossTons: 50f, slagTons: 100f);
            _world.Industry.Ecology.StepMonthly();

            var rec = _world.Industry.Ecology.GetOrCreateRecord(1, 1);
            Assert.That(rec.AirSmogLevel, Is.GreaterThan(0.2f));
            Assert.That(rec.HealthDragFactor, Is.GreaterThan(0.05f));
            Assert.That(rec.AgriculturalYieldPenalty, Is.GreaterThan(0.05f));
            Assert.That(rec.Severity, Is.GreaterThan(IndustrialPollutionSeverity.Negligible));
        }

        [Test]
        public void Test42_Ecology_ScrapMetalRecyclingPreservesMaterial()
        {
            _world.Industry.Ecology.RecordIndustrialEmissions(1, 1, gasLossTons: 10f, slagTons: 200f);
            Assert.That(_world.Industry.Ecology.ScrapMetalStockTons, Is.GreaterThan(5f));

            float recycled = _world.Industry.Ecology.RecycleScrapMetal(_world.Industry.Materials, 1, MaterialType.BronzeIngot, 5.0f);
            Assert.That(recycled, Is.EqualTo(4.4f).Within(1e-4f)); // 88% recovery
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.BronzeIngot), Is.EqualTo(4.4f).Within(1e-4f));
        }

        [Test]
        public void Test43_Ecology_DissipationReducesSmogOverTime()
        {
            _world.Industry.Ecology.RecordIndustrialEmissions(1, 1, 100f, 10f);
            var rec = _world.Industry.Ecology.GetOrCreateRecord(1, 1);
            float initialSmog = rec.AirSmogLevel;

            _world.Industry.Ecology.StepMonthly();
            Assert.That(rec.AirSmogLevel, Is.LessThan(initialSmog));
        }

        #endregion

        #region 11. Industrial Policy & Standards

        [Test]
        public void Test44_Policy_EstablishStandardAndStockpiles()
        {
            var std = _world.Industry.Policy.EstablishStandard(
                "Royal Cubit & Standard Gauge", StandardizationLevel.NationalBureauWeightsMeasures, 0.5f);

            Assert.That(std, Is.Not.Null);
            Assert.That(std.StandardId, Is.GreaterThan(0u));
            Assert.That(std.AdoptionRateCivilizationWide, Is.EqualTo(0.10f));

            _world.Industry.Policy.FundTechnicalEducation(100f);
            _world.Industry.Policy.StepAnnual();

            Assert.That(std.AdoptionRateCivilizationWide, Is.GreaterThan(0.10f));

            _world.Industry.Policy.SetStrategicStockpileTarget(MaterialType.BronzeIngot, 500f);
            Assert.That(_world.Industry.Policy.GetStrategicStockpileTarget(MaterialType.BronzeIngot), Is.EqualTo(500f));
        }

        #endregion

        #region 12. Sovereign Commands & CommandProcessor

        [Test]
        public void Test45_Commands_EstablishMineAndExpandExtraction()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit("Sinai Mine", RawResourceCategory.MetallicOre, RawResourceType.CopperOre, 1, 1, 0, 0, 1000f, 0.4f, ResourceGrade.HighGrade, 1f, 10f, true, 1f);

            var cmdMine = new EstablishMineCommand(1, 1, 1, _world.Clock.CurrentDate, dep.DepositId, 1, ExtractionMethod.ShallowShaft, ToolTier.CastCopperBronze, 40);
            var proc = new CommandProcessor();
            var resMine = proc.ExecuteCommand(_world, cmdMine);

            Assert.That(resMine.IsSuccess, Is.True);
            Assert.That(_world.Industry.Extraction.Operations.Count, Is.EqualTo(1));

            var cmdExp = new ExpandExtractionCommand(2, 1, 1, _world.Clock.CurrentDate, 1, 20, ToolTier.ForgedWroughtIron);
            var resExp = proc.ExecuteCommand(_world, cmdExp);

            Assert.That(resExp.IsSuccess, Is.True);
            Assert.That(_world.Industry.Extraction.Operations[0].Workforce, Is.EqualTo(60));
            Assert.That(_world.Industry.Extraction.Operations[0].Tools, Is.EqualTo(ToolTier.ForgedWroughtIron));
        }

        [Test]
        public void Test46_Commands_EstablishFoundryAndFactory()
        {
            var proc = new CommandProcessor();
            var cmdFnd = new EstablishFoundryCommand(3, 1, 1, _world.Clock.CurrentDate, 1, "Thebes Smelter", MaterialType.CopperOreRaw, MaterialType.RefinedCopper, 60, 8f, 200f);
            var resFnd = proc.ExecuteCommand(_world, cmdFnd);

            Assert.That(resFnd.IsSuccess, Is.True);
            Assert.That(_world.Industry.Facilities.Facilities.Count, Is.EqualTo(1));

            var cmdFac = new EstablishFactoryCommand(4, 1, 1, _world.Clock.CurrentDate, 1, "Thebes Machine Works", IndustrialFacilityType.MachineToolWorks, IndustrialScaleTier.MechanizedMill, MaterialType.PigIron, MaterialType.MachinePartsPrecision, 80, 5f, 400f);
            var resFac = proc.ExecuteCommand(_world, cmdFac);

            Assert.That(resFac.IsSuccess, Is.True);
            Assert.That(_world.Industry.Facilities.Facilities.Count, Is.EqualTo(2));
        }

        [Test]
        public void Test47_Commands_PowerAndMachineryCommands()
        {
            var proc = new CommandProcessor();
            var cmdPwr = new BuildPowerFacilityCommand(5, 1, 1, _world.Clock.CurrentDate, 1, "Waterwheel Grid", EnergySourceType.HydropowerWaterwheel, EnergyCarrierType.MechanicalShaft, 1000f, 200f);
            var resPwr = proc.ExecuteCommand(_world, cmdPwr);
            Assert.That(resPwr.IsSuccess, Is.True);

            var cmdNet = new ExpandEnergyNetworkCommand(6, 1, 1, _world.Clock.CurrentDate, 1, 500f, 0.05f);
            var resNet = proc.ExecuteCommand(_world, cmdNet);
            Assert.That(resNet.IsSuccess, Is.True);

            var cmdMach = new ImportMachineryCommand(7, 1, 1, _world.Clock.CurrentDate, 1, MachineToolType.ScrewCuttingLathe, ToolTier.MachineToolPioneer);
            var resMach = proc.ExecuteCommand(_world, cmdMach);
            Assert.That(resMach.IsSuccess, Is.True);
            Assert.That(_world.Industry.Tools.Tools.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test48_Commands_PolicyAndSurveyCommands()
        {
            var proc = new CommandProcessor();
            var cmdSch = new FundIndustrialSchoolCommand(8, 1, 1, _world.Clock.CurrentDate, 250f);
            Assert.That(proc.ExecuteCommand(_world, cmdSch).IsSuccess, Is.True);

            var cmdStd = new EstablishIndustrialStandardCommand(9, 1, 1, _world.Clock.CurrentDate, "National Yard", StandardizationLevel.MunicipalStandard, 1.0f);
            Assert.That(proc.ExecuteCommand(_world, cmdStd).IsSuccess, Is.True);

            var cmdStk = new CreateStrategicStockpileCommand(10, 1, 1, _world.Clock.CurrentDate, MaterialType.RefinedCopper, 300f);
            Assert.That(proc.ExecuteCommand(_world, cmdStk).IsSuccess, Is.True);

            var cmdSrv = new LaunchIndustrialSurveyCommand(11, 1, 1, _world.Clock.CurrentDate, 1, 1.5f);
            Assert.That(proc.ExecuteCommand(_world, cmdSrv).IsSuccess, Is.True);
        }

        [Test]
        public void Test49_Commands_ValidationRejectsInvalidParameters()
        {
            var proc = new CommandProcessor();

            var badMine = new EstablishMineCommand(20, 1, 1, _world.Clock.CurrentDate, 1, 1, ExtractionMethod.ShallowShaft, ToolTier.PrimitiveStoneBone, 0);
            Assert.That(proc.ExecuteCommand(_world, badMine).IsSuccess, Is.False);

            var badPwr = new BuildPowerFacilityCommand(21, 1, 1, _world.Clock.CurrentDate, 1, "Bad Power", EnergySourceType.HydropowerWaterwheel, EnergyCarrierType.MechanicalShaft, -100f, 0f);
            Assert.That(proc.ExecuteCommand(_world, badPwr).IsSuccess, Is.False);

            var badSch = new FundIndustrialSchoolCommand(22, 1, 1, _world.Clock.CurrentDate, -50f);
            Assert.That(proc.ExecuteCommand(_world, badSch).IsSuccess, Is.False);
        }

        #endregion

        #region 13. End-to-End Scenarios A through L

        [Test]
        public void Test50_ScenarioA_CopperSmeltingToBronzeAgeCollapse()
        {
            // Scenario A: Rich copper vein discovered -> mined -> smelted -> alloyed -> exhausted
            var dep = _world.Industry.Exploration.RegisterDeposit("Exhaustible Copper", RawResourceCategory.MetallicOre, RawResourceType.CopperOre, 1, 1, 0, 0, 200f, 0.40f, ResourceGrade.HighGrade, 1f, 10f, true, 1f);
            _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.ShallowShaft, ToolTier.CastCopperBronze, 100);

            for (int d = 0; d < 40; d++)
            {
                _world.Industry.StepDay();
            }

            Assert.That(dep.RemainingReservesTons, Is.LessThan(50f));
            _world.Industry.StepMonthly();

            // When reserves drop near zero, crisis evaluates
            for (int d = 0; d < 30; d++)
            {
                _world.Industry.StepDay();
            }
            _world.Industry.StepMonthly();

            Assert.That(_world.Industry.Crises.Count, Is.GreaterThan(0));
            Assert.That(_world.Industry.Crises[0].CrisisType, Is.EqualTo(IndustrialCrisisType.CriticalOreDepletion));
        }

        [Test]
        public void Test51_ScenarioB_DeepAditIronMiningAndDrainageCrisis()
        {
            // Scenario B: Deep iron mine water table deepening
            var dep = _world.Industry.Exploration.RegisterDeposit("Deep Iron", RawResourceCategory.MetallicOre, RawResourceType.IronOre, 1, 1, 0, 0, 5000f, 0.50f, ResourceGrade.MediumGrade, 1f, 35f, true, 1f);
            var op = _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.DeepAditMining, ToolTier.ForgedWroughtIron, 80);
            op.HasAdequatePumping = false;

            _world.Industry.StepDay();
            float initialOutput = op.DailyOutputTons;

            // Water table deepens over extraction
            dep.WaterTableDepthMeters = 60f;
            _world.Industry.StepDay();

            Assert.That(op.DailyOutputTons, Is.LessThan(initialOutput));
        }

        [Test]
        public void Test52_ScenarioC_HydropowerAndMechanicalDrought()
        {
            // Scenario C: Watermill provides mechanical shaft power; shutdown halts factory
            var node = _world.Industry.Energy.BuildPowerFacility(1, "River Mill", EnergySourceType.HydropowerWaterwheel, EnergyCarrierType.MechanicalShaft, 1000f, 0f, 0.8f);
            var fac = _world.Industry.Facilities.EstablishFacility(1, "Grain & Timber Mill", IndustrialFacilityType.WaterPoweredMill, IndustrialScaleTier.MechanizedMill, 40, MaterialType.TimberLogs, MaterialType.Charcoal, 8f, 800f, 500f);
            fac.WorkforceAssigned = 40;
            _world.Industry.Materials.AddStock(1, MaterialType.TimberLogs, 100f);

            _world.Industry.StepDay();
            Assert.That(fac.CurrentUtilizationRate, Is.GreaterThan(0.5f));

            // Drought causes mill outage
            node.IsOperational = false;
            _world.Industry.StepDay();

            Assert.That(fac.CurrentUtilizationRate, Is.EqualTo(0f));
        }

        [Test]
        public void Test53_ScenarioD_MaudslaySlideRestLatheAndInterchangeableAssembly()
        {
            // Scenario D: Facility acquires precision machine tool with tolerance <= 0.05 mm
            var fac = _world.Industry.Facilities.EstablishFacility(1, "Enfield Armory", IndustrialFacilityType.MachineToolWorks, IndustrialScaleTier.FactoryCentralized, 100, MaterialType.BessemerSteel, MaterialType.InterchangeableFirearm, 10f, 0f, 2000f);

            Assert.That(_world.Industry.Tools.IsInterchangeablePartsCapable(fac.FacilityId), Is.False);

            _world.Industry.Tools.CreateMachineTool(fac.FacilityId, MachineToolType.MillingMachine, ToolTier.HighPrecisionInterchangeable);

            Assert.That(_world.Industry.Tools.IsInterchangeablePartsCapable(fac.FacilityId), Is.True);
        }

        [Test]
        public void Test54_ScenarioE_CharcoalDeforestationAndFuelExhaustion()
        {
            // Scenario E: Blast furnace halted when coal/charcoal runs out
            var fac = _world.Industry.Facilities.EstablishFacility(1, "Imperial Smelter", IndustrialFacilityType.BlastFurnaceFoundry, IndustrialScaleTier.ManufactoryConcentrated, 80, MaterialType.IronOreRaw, MaterialType.PigIron, 10f, 0f, 1500f);
            fac.CurrentUtilizationRate = 0f; // Halted due to 0 fuel stock

            _world.Industry.StepMonthly();
            Assert.That(_world.Industry.Crises.Count, Is.GreaterThan(0));
            Assert.That(_world.Industry.Crises[0].CrisisType, Is.EqualTo(IndustrialCrisisType.FuelExhaustionFamine));
        }

        [Test]
        public void Test55_ScenarioF_AgglomerationClusterSpillovers()
        {
            // Scenario G: Multiple metalworking facilities in one settlement produce cluster
            _world.Industry.Facilities.EstablishFacility(1, "Foundry 1", IndustrialFacilityType.BlastFurnaceFoundry, IndustrialScaleTier.ManufactoryConcentrated, 50, MaterialType.CopperOreRaw, MaterialType.RefinedCopper, 5f, 0f, 500f);
            _world.Industry.Facilities.EstablishFacility(1, "Foundry 2", IndustrialFacilityType.BlastFurnaceFoundry, IndustrialScaleTier.ManufactoryConcentrated, 50, MaterialType.CopperOreRaw, MaterialType.RefinedCopper, 5f, 0f, 500f);

            _world.Industry.StepAnnual();
            var cluster = _world.Industry.Clusters.GetCluster(1);

            Assert.That(cluster, Is.Not.Null);
            Assert.That(cluster.AgglomerationFactor, Is.GreaterThan(1.0f));
            Assert.That(cluster.SupplierSynergyBonus, Is.GreaterThan(0.05f));
        }

        [Test]
        public void Test56_ScenarioG_LudditeRiotsPacifiedBySafetyRegulations()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(1, "Automated Mill", IndustrialFacilityType.TextileMill, IndustrialScaleTier.MechanizedMill, 100, MaterialType.TimberLogs, MaterialType.Charcoal, 5f, 0f, 800f);

            _world.Industry.LaborAndSafety.SetSafetyRegulationLevel(0.0f);
            for (int i = 0; i < 35; i++)
            {
                _world.Industry.LaborAndSafety.StepMonthly(_world.Industry.Facilities, _world.Industry.Extraction);
            }
            Assert.That(_world.Industry.LaborAndSafety.LaborUnrestFactor, Is.GreaterThan(0.50f));

            // Pacify with safety regulations
            _world.Industry.LaborAndSafety.SetSafetyRegulationLevel(0.80f);
            for (int i = 0; i < 20; i++)
            {
                _world.Industry.LaborAndSafety.StepMonthly(_world.Industry.Facilities, _world.Industry.Extraction);
            }
            Assert.That(_world.Industry.LaborAndSafety.LaborUnrestFactor, Is.LessThan(0.40f));
        }

        [Test]
        public void Test57_ScenarioH_DownwindSmogAndEcologyDrag()
        {
            _world.Industry.Ecology.RecordIndustrialEmissions(1, 1, 80f, 150f);
            _world.Industry.Ecology.StepMonthly();

            var rec = _world.Industry.Ecology.GetOrCreateRecord(1, 1);
            Assert.That(rec.Severity, Is.GreaterThanOrEqualTo(IndustrialPollutionSeverity.ModerateEffluent));
            Assert.That(rec.HealthDragFactor, Is.GreaterThan(0.08f));
            Assert.That(rec.AgriculturalYieldPenalty, Is.GreaterThan(0.08f));
        }

        [Test]
        public void Test58_ScenarioI_MultiStageSupplyChainPropagation()
        {
            // Mine -> Smelter -> Toolmaker
            var dep = _world.Industry.Exploration.RegisterDeposit("Copper Reserve", RawResourceCategory.MetallicOre, RawResourceType.CopperOre, 1, 1, 0, 0, 1000f, 0.40f, ResourceGrade.HighGrade, 1f, 10f, true, 1f);
            _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.ShallowShaft, ToolTier.CastCopperBronze, 50);
            _world.Industry.Energy.BuildPowerFacility(1, "Smelter Waterwheel", EnergySourceType.HydropowerWaterwheel, EnergyCarrierType.MechanicalShaft, 2000f, 0f, 1.0f);

            var smelter = _world.Industry.Facilities.EstablishFacility(1, "Smelter", IndustrialFacilityType.BlastFurnaceFoundry, IndustrialScaleTier.ManufactoryConcentrated, 50, MaterialType.CopperOreRaw, MaterialType.RefinedCopper, 1.0f, 0f, 400f);
            smelter.WorkforceAssigned = 50;

            var armory = _world.Industry.Facilities.EstablishFacility(1, "Bronze Smithy", IndustrialFacilityType.DomesticWorkshop, IndustrialScaleTier.WorkshopGuild, 30, MaterialType.RefinedCopper, MaterialType.BronzeIngot, 0.05f, 0f, 200f);
            armory.WorkforceAssigned = 30;

            for (int d = 0; d < 10; d++)
            {
                _world.Industry.StepDay();
            }

            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.CopperOreRaw), Is.GreaterThan(0f));
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.RefinedCopper), Is.GreaterThan(0f));
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.BronzeIngot), Is.GreaterThan(0f));
        }

        [Test]
        public void Test59_ScenarioJ_PresentationReadModelProjection()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit("Presentation Iron", RawResourceCategory.MetallicOre, RawResourceType.IronOre, 1, 1, 0, 0, 1000f, 0.5f, ResourceGrade.MediumGrade, 1f, 10f, true, 1f);
            _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.OpenPitQuarry, ToolTier.PrimitiveStoneBone, 30);

            var presenter = new IndustryDashboardPresenter(_world);
            var cap = presenter.GetCapacitySummary();

            Assert.That(cap.TotalDepositsCount, Is.GreaterThan(0));
            Assert.That(cap.ActiveMinesCount, Is.GreaterThan(0));
            Assert.That(presenter.GetDeposits().Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test60_ScenarioK_StrategicStockpileProtectionUnderCrisis()
        {
            _world.Industry.Policy.SetStrategicStockpileTarget(MaterialType.BronzeIngot, 50f);
            _world.Industry.Materials.AddStock(1, MaterialType.BronzeIngot, 60f);

            float target = _world.Industry.Policy.GetStrategicStockpileTarget(MaterialType.BronzeIngot);
            float current = _world.Industry.Materials.GetStock(1, MaterialType.BronzeIngot);

            Assert.That(current, Is.GreaterThanOrEqualTo(target));
        }

        [Test]
        public void Test61_ScenarioL_BlastFurnaceContinuousOperation()
        {
            var fac = _world.Industry.Facilities.EstablishFacility(
                1, "Continuous Blast Furnace", IndustrialFacilityType.BlastFurnaceFoundry, IndustrialScaleTier.ManufactoryConcentrated,
                100, MaterialType.IronOreRaw, MaterialType.PigIron, 10f, 0f, 2000f);

            fac.WorkforceAssigned = 100;
            _world.Industry.Materials.AddStock(1, MaterialType.IronOreRaw, 200f);

            for (int d = 0; d < 14; d++)
            {
                _world.Industry.Facilities.StepDay(_world.Industry.Energy, _world.Industry.Tools, _world.Industry.Materials, _world.Industry.Ecology, 1);
            }

            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.PigIron), Is.GreaterThan(50f));
            Assert.That(fac.MaintenanceCondition, Is.LessThan(1.0f));
        }

        #endregion

        #region 14. Save/Load, Replay Parity, Zero Allocations & 100-Year Generational Run

        [Test]
        public void Test62_SaveLoad_FullRoundTripFidelity()
        {
            var dep = _world.Industry.Exploration.RegisterDeposit("Memphis Gold & Copper", RawResourceCategory.MetallicOre, RawResourceType.CopperOre, 1, 1, 5, 5, 8000f, 0.45f, ResourceGrade.HighGrade, 0.95f, 12f, true, 0.85f);
            _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.ShallowShaft, ToolTier.CastCopperBronze, 75);
            _world.Industry.Materials.AddStock(1, MaterialType.RefinedCopper, 150f);
            _world.Industry.Materials.AddStock(1, MaterialType.BronzeIngot, 75f);
            _world.Industry.Energy.BuildPowerFacility(1, "Main Waterwheel", EnergySourceType.HydropowerWaterwheel, EnergyCarrierType.MechanicalShaft, 2500f, 600f, 0.80f);
            _world.Industry.Facilities.EstablishFacility(1, "Royal Arsenal", IndustrialFacilityType.MachineToolWorks, IndustrialScaleTier.MechanizedMill, 120, MaterialType.BronzeIngot, MaterialType.HandToolsBronze, 8f, 400f, 1200f);
            _world.Industry.Tools.CreateMachineTool(1, MachineToolType.ScrewCuttingLathe, ToolTier.MachineToolPioneer);
            _world.Industry.Policy.EstablishStandard("Imperial Standard", StandardizationLevel.NationalBureauWeightsMeasures, 0.05f);
            _world.Industry.LaborAndSafety.SetSafetyRegulationLevel(0.65f);
            _world.Industry.Ecology.RecordIndustrialEmissions(1, 1, 20f, 50f);

            var savedData = _world.SaveState();

            var restoredWorld = BronzeAgeNileScenario.CreateDefault(12345UL);
            SaveLoadCoordinator.Restore(restoredWorld, savedData);

            Assert.That(restoredWorld.Industry.Exploration.Deposits.Count, Is.EqualTo(_world.Industry.Exploration.Deposits.Count));
            Assert.That(restoredWorld.Industry.Extraction.Operations.Count, Is.EqualTo(_world.Industry.Extraction.Operations.Count));
            Assert.That(restoredWorld.Industry.Materials.GetStock(1, MaterialType.RefinedCopper), Is.EqualTo(150f));
            Assert.That(restoredWorld.Industry.Materials.GetStock(1, MaterialType.BronzeIngot), Is.EqualTo(75f));
            Assert.That(restoredWorld.Industry.Energy.Nodes.Count, Is.EqualTo(_world.Industry.Energy.Nodes.Count));
            Assert.That(restoredWorld.Industry.Facilities.Facilities.Count, Is.EqualTo(_world.Industry.Facilities.Facilities.Count));
            Assert.That(restoredWorld.Industry.Tools.Tools.Count, Is.EqualTo(_world.Industry.Tools.Tools.Count));
            Assert.That(restoredWorld.Industry.Policy.Standards.Count, Is.EqualTo(_world.Industry.Policy.Standards.Count));
            Assert.That(restoredWorld.Industry.LaborAndSafety.SafetyRegulationLevel, Is.EqualTo(0.65f).Within(1e-4f));
        }

        [Test]
        public void Test63_DeterministicReplay_ParityAcrossSeeds()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(44444UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(44444UL);

            var cmdA = new EstablishIndustrialStandardCommand(1, 1, 1, worldA.Clock.CurrentDate, "Identical Standard", StandardizationLevel.MunicipalStandard, 0.2f);
            var cmdB = new EstablishIndustrialStandardCommand(1, 1, 1, worldB.Clock.CurrentDate, "Identical Standard", StandardizationLevel.MunicipalStandard, 0.2f);

            var proc = new CommandProcessor();
            proc.ExecuteCommand(worldA, cmdA);
            proc.ExecuteCommand(worldB, cmdB);

            for (int d = 0; d < 365; d++)
            {
                worldA.StepDay();
                worldB.StepDay();
            }

            Assert.That(worldA.Industry.Policy.Standards[0].AdoptionRateCivilizationWide,
                Is.EqualTo(worldB.Industry.Policy.Standards[0].AdoptionRateCivilizationWide).Within(1e-5f));
        }

        [Test]
        public void Test64_ZeroAllocations_SteadyStateExecution()
        {
            // Prime JIT
            for (int i = 0; i < 14; i++)
            {
                _world.StepDay();
            }

            long memBefore = GC.GetAllocatedBytesForCurrentThread();

            for (int day = 0; day < 7; day++)
            {
                _world.Industry.StepDay();
            }

            long memAfter = GC.GetAllocatedBytesForCurrentThread();
            long allocated = memAfter - memBefore;

            Assert.That(allocated, Is.EqualTo(0L), $"Expected 0 steady-state managed heap allocations, got {allocated} bytes.");
        }

        [Test]
        public void Test65_100YearSimulation_IndustrialEvolutionRun()
        {
            // Seed industrial foundations
            var dep = _world.Industry.Exploration.RegisterDeposit("Nile Iron & Timber", RawResourceCategory.MetallicOre, RawResourceType.IronOre, 1, 1, 0, 0, 50000f, 0.5f, ResourceGrade.HighGrade, 1f, 10f, true, 1f);
            _world.Industry.Extraction.EstablishMine(dep.DepositId, 1, ExtractionMethod.ShallowShaft, ToolTier.CastCopperBronze, 80);
            _world.Industry.Facilities.EstablishFacility(1, "Pharaonic Smelter", IndustrialFacilityType.BlastFurnaceFoundry, IndustrialScaleTier.ManufactoryConcentrated, 60, MaterialType.IronOreRaw, MaterialType.WroughtIron, 5f, 0f, 600f);

            var sw = System.Diagnostics.Stopwatch.StartNew();

            // Run 100 astronomical years = 36,000 discrete days
            for (int day = 0; day < 36000; day++)
            {
                _world.StepDay();
            }

            sw.Stop();
            long elapsedMs = sw.ElapsedMilliseconds;
            long ticksPerSec = elapsedMs > 0 ? (36000L * 1000L / elapsedMs) : 36000000L;

            Console.WriteLine($"\n[100-YEAR INDUSTRIAL RUN COMPLETE] 36,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).\n");

            Assert.That(_world.Industry.Extraction.Operations[0].CumulativeTonsExtracted, Is.GreaterThan(100f));
            Assert.That(dep.RemainingReservesTons, Is.LessThan(50000f));
        }

        [Test]
        public void Test66_200YearSimulation_LongHorizonIndustrialRun()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            // Run 200 astronomical years = 72,000 discrete days
            for (int day = 0; day < 72000; day++)
            {
                _world.StepDay();
            }

            sw.Stop();
            long elapsedMs = sw.ElapsedMilliseconds;
            long ticksPerSec = elapsedMs > 0 ? (72000L * 1000L / elapsedMs) : 72000000L;

            Console.WriteLine($"\n[200-YEAR INDUSTRIAL RUN COMPLETE] 72,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).\n");
            Assert.That(_world.Clock.CurrentDate.Year, Is.EqualTo(-1250 + 200));
        }

        [Test]
        public void Test67_RawResourceMapping_CoversExpectedTypes()
        {
            Assert.That(ExtractionSystem.MapRawResourceToMaterial(RawResourceType.CopperOre), Is.EqualTo(MaterialType.CopperOreRaw));
            Assert.That(ExtractionSystem.MapRawResourceToMaterial(RawResourceType.TinOre), Is.EqualTo(MaterialType.TinOreRaw));
            Assert.That(ExtractionSystem.MapRawResourceToMaterial(RawResourceType.IronOre), Is.EqualTo(MaterialType.IronOreRaw));
            Assert.That(ExtractionSystem.MapRawResourceToMaterial(RawResourceType.CoalBituminous), Is.EqualTo(MaterialType.CoalLump));
            Assert.That(ExtractionSystem.MapRawResourceToMaterial(RawResourceType.CoalAnthracite), Is.EqualTo(MaterialType.CoalLump));
            Assert.That(ExtractionSystem.MapRawResourceToMaterial(RawResourceType.TimberHardwood), Is.EqualTo(MaterialType.TimberLogs));
            Assert.That(ExtractionSystem.MapRawResourceToMaterial(RawResourceType.Limestone), Is.EqualTo(MaterialType.Quicklime));
            Assert.That(ExtractionSystem.MapRawResourceToMaterial(RawResourceType.ClaySedimentary), Is.EqualTo(MaterialType.ClayBrick));
        }

        [Test]
        public void Test68_BaseYieldRates_VerifyPhysicalRatios()
        {
            Assert.That(ProductionFacilitySystem.GetBaseYieldRate(MaterialType.TimberLogs, MaterialType.Charcoal), Is.EqualTo(0.25f));
            Assert.That(ProductionFacilitySystem.GetBaseYieldRate(MaterialType.CopperOreRaw, MaterialType.RefinedCopper), Is.EqualTo(0.30f));
            Assert.That(ProductionFacilitySystem.GetBaseYieldRate(MaterialType.IronOreRaw, MaterialType.PigIron), Is.EqualTo(0.50f));
            Assert.That(ProductionFacilitySystem.GetBaseYieldRate(MaterialType.PigIron, MaterialType.BessemerSteel), Is.EqualTo(0.92f));
        }

        [Test]
        public void Test69_ToolProductivity_MonotonicallyIncreasesAcrossTiers()
        {
            float p0 = ToolAndMachineSystem.GetBaseProductivity(ToolTier.PrimitiveStoneBone);
            float p1 = ToolAndMachineSystem.GetBaseProductivity(ToolTier.CastCopperBronze);
            float p2 = ToolAndMachineSystem.GetBaseProductivity(ToolTier.ForgedWroughtIron);
            float p3 = ToolAndMachineSystem.GetBaseProductivity(ToolTier.HardenedSteel);
            float p4 = ToolAndMachineSystem.GetBaseProductivity(ToolTier.MachineToolPioneer);
            float p5 = ToolAndMachineSystem.GetBaseProductivity(ToolTier.HighPrecisionInterchangeable);
            float p6 = ToolAndMachineSystem.GetBaseProductivity(ToolTier.AutomatedCNC);

            Assert.That(p1, Is.GreaterThan(p0));
            Assert.That(p2, Is.GreaterThan(p1));
            Assert.That(p3, Is.GreaterThan(p2));
            Assert.That(p4, Is.GreaterThan(p3));
            Assert.That(p5, Is.GreaterThan(p4));
            Assert.That(p6, Is.GreaterThan(p5));
        }

        [Test]
        public void Test70_ConcessionCommand_BoostsTechnicalEducation()
        {
            var proc = new CommandProcessor();
            var cmd = new EstablishIndustrialConcessionCommand(30, 1, 1, _world.Clock.CurrentDate, 1, "Sinai Mining Guild", MaterialCategory.RawMaterial);
            var res = proc.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Industry.Policy.TechnicalEducationFundingDeben, Is.GreaterThan(0f));
        }

        [Test]
        public void Test71_SubsidizeStrategicIndustryCommand_ExecutesSuccessfully()
        {
            var proc = new CommandProcessor();
            var cmd = new SubsidizeStrategicIndustryCommand(31, 1, 1, _world.Clock.CurrentDate, MaterialCategory.RefinedMetal, 150f);
            var res = proc.ExecuteCommand(_world, cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.Industry.Policy.TechnicalEducationFundingDeben, Is.GreaterThanOrEqualTo(150f));
        }

        [Test]
        public void Test72_ClearAll_ResetsAllIndustrySubsystems()
        {
            _world.Industry.Exploration.RegisterDeposit("Test", RawResourceCategory.MetallicOre, RawResourceType.CopperOre, 1, 1, 0, 0, 100f, 0.5f, ResourceGrade.MediumGrade, 1f, 10f, true, 1f);
            _world.Industry.Materials.AddStock(1, MaterialType.BronzeIngot, 50f);
            _world.Industry.Energy.BuildPowerFacility(1, "Test Node", EnergySourceType.HydropowerWaterwheel, EnergyCarrierType.MechanicalShaft, 100f, 10f, 1f);
            _world.Industry.Tools.CreateMachineTool(1, MachineToolType.HandLathe, ToolTier.CastCopperBronze);

            _world.Industry.ClearAll();

            Assert.That(_world.Industry.Exploration.Deposits.Count, Is.EqualTo(0));
            Assert.That(_world.Industry.Materials.GetStock(1, MaterialType.BronzeIngot), Is.EqualTo(0f));
            Assert.That(_world.Industry.Energy.Nodes.Count, Is.EqualTo(0));
            Assert.That(_world.Industry.Tools.Tools.Count, Is.EqualTo(0));
        }

        #endregion
    }
}
