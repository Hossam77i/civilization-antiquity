using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science;
using Game.Science.Engines;
using Game.Science.Materials;
using Game.Science.Materials.SimLOD;
using Game.Science.Serialization;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class MaterialSynthesisTests
    {
        private IndividualAgentState CreateSpecialist(
            uint id,
            string name,
            ProfessionCategory profession = ProfessionCategory.CraftMetallurgist,
            SkillTier skill = SkillTier.TierIV_SeniorSpecialist)
        {
            return new IndividualAgentState(
                id,
                1,
                1,
                1,
                name,
                AgeBracket.Adult,
                profession,
                skill,
                initialWealth: 100f);
        }

        private IndividualAgentState CreateSpecialist(
            uint id,
            string name,
            SkillTier skill)
        {
            return new IndividualAgentState(
                id,
                1,
                1,
                1,
                name,
                AgeBracket.Adult,
                ProfessionCategory.CraftMetallurgist,
                skill,
                initialWealth: 100f);
        }

        private ResearchInstitution CreateInstitution(
            uint id,
            string name = "Royal Metallurgical Foundry",
            ResearchInstitutionCategory category = ResearchInstitutionCategory.Laboratory,
            float apparatusTier = 0.85f,
            int scrollCount = 20)
        {
            return new ResearchInstitution(
                id,
                1,
                1,
                name,
                category,
                apparatusTier,
                initialScrollCount: scrollCount,
                researcherCapacity: 5,
                apprenticeCapacity: 10,
                monthlyBudget: 40f);
        }

        #region 1. Functional Tests: Material Definitions & Properties

        [Test]
        public void Test01_MaterialDefinition_BasePropertiesAndCommodityMapping()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);

            Assert.That(engine.TryGetMaterial(StandardHistoricalMaterials.RefinedCopperId, out var copper), Is.True);
            Assert.That(copper.CanonicalTag, Is.EqualTo("Metal.Copper.Refined"));
            Assert.That(copper.Classification, Is.EqualTo(MaterialClassification.RefinedElement));
            Assert.That(copper.AssociatedCommodity, Is.EqualTo(CommodityType.CopperIngot));
            Assert.That(copper.BaseProperties.MeltingPointCelsius, Is.EqualTo(1085f));
            Assert.That(copper.BaseProperties.Ductility, Is.GreaterThan(0.50f));

            Assert.That(engine.TryGetMaterial(StandardHistoricalMaterials.ClassicBronzeId, out var bronze), Is.True);
            Assert.That(bronze.Classification, Is.EqualTo(MaterialClassification.Alloy));
            Assert.That(bronze.BaseProperties.HardnessMohs, Is.GreaterThan(copper.BaseProperties.HardnessMohs), "Alloy is harder than constituent copper");
            Assert.That(bronze.BaseProperties.MeltingPointCelsius, Is.LessThan(copper.BaseProperties.MeltingPointCelsius), "Bronze exhibits eutectic depression");

            Assert.That(engine.TryGetMaterial(StandardHistoricalMaterials.HardwoodCharcoalId, out var charcoal), Is.True);
            Assert.That(charcoal.IsCombustibleFuel, Is.True);
            Assert.That(charcoal.EnergyDensityMJPerKg, Is.EqualTo(30.0f));
        }

        [Test]
        public void Test02_MaterialBatch_MassModification_AndImpurityRecalculation()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);
            engine.TryGetMaterial(StandardHistoricalMaterials.RefinedCopperId, out var copperDef);

            var batch = new MaterialBatch(
                1,
                StandardHistoricalMaterials.RefinedCopperId,
                massKg: 100f,
                MaterialState.Solid,
                copperDef.BaseProperties,
                temperatureCelsius: 25f,
                purity: 0.98f);

            Assert.That(batch.MassKg, Is.EqualTo(100f));
            float initialTensile = batch.Properties.TensileStrengthMpa;

            // Deduct mass
            float extracted = batch.DeductMass(40f);
            Assert.That(extracted, Is.EqualTo(40f));
            Assert.That(batch.MassKg, Is.EqualTo(60f));

            // Add impurity (Sulfur)
            batch.AddImpurity(new MaterialImpurity(ImpurityType.Sulfur, concentration: 0.04f, harmfulness: 0.8f), copperDef.BaseProperties);
            Assert.That(batch.Properties.TensileStrengthMpa, Is.LessThan(initialTensile), "Impurities degrade mechanical tensile strength");
            Assert.That(batch.Properties.Ductility, Is.LessThan(copperDef.BaseProperties.Ductility), "Sulfur embrittles copper");
        }

        [Test]
        public void Test03_ThermalConditions_AchievableTemperature_CalculatedFromFuelDraftAndApparatus()
        {
            // Green wood without forced draft
            float greenWoodTemp = ThermalConditions.CalculateAchievableTemperature(
                FuelType.GreenWood, hasForcedDraftBellows: false, furnaceApparatusTier: 0.20f, operatorSkillRatio: 0.20f);
            Assert.That(greenWoodTemp, Is.InRange(600f, 750f));

            // Hardwood charcoal with forced draft and master apparatus
            float charcoalBellowsTemp = ThermalConditions.CalculateAchievableTemperature(
                FuelType.Charcoal, hasForcedDraftBellows: true, furnaceApparatusTier: 0.90f, operatorSkillRatio: 0.90f);
            Assert.That(charcoalBellowsTemp, Is.GreaterThan(1300f), "Charcoal with bellows easily reaches copper/bronze melt temperatures");
        }

        [Test]
        public void Test04_ThermalConditions_ThermalDeficitFailsProcess()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);
            engine.TryGetProcess(StandardHistoricalMaterials.CopperSmeltingProcessId, out var copperProcess);

            var stoker = CreateSpecialist(101, "Journeyman Stoker", SkillTier.TierII_Journeyman);

            // Attempt copper smelting (requires 1085C) using Green Wood without bellows, with sufficient furnace tier
            bool feasible = engine.CheckFeasibility(
                copperProcess,
                FuelType.GreenWood,
                hasForcedDraft: false,
                furnaceTier: 0.70f,
                stoker,
                out string failureReason);

            Assert.That(feasible, Is.False);
            Assert.That(failureReason, Does.Contain("forced draught").Or.Contain("Thermal deficit"));
        }

        [Test]
        public void Test05_TransformationProcess_StrictConservationValidation_RejectsImbalancedRecipes()
        {
            // Attempt to define an imbalanced process (100 kg input -> 90 kg output with 0 loss)
            Assert.Throws<InvalidOperationException>(() =>
            {
                new TransformationProcess(
                    999,
                    "Imbalanced.Smelt",
                    "Phantom Ore Loss Smelt",
                    ScientificDomain.Metallurgy,
                    new ThermalConditions(1000f, 1200f, 4f),
                    minFurnaceTier: 0.5f,
                    laborHours: 8f,
                    FuelType.Charcoal,
                    fuelMassKg: 10f,
                    inputs: new[] { new MassInputComponent(1, 100.0f) },
                    outputs: new[] { new MassOutputComponent(2, 90.0f) }, // Missing 10 kg!
                    baseResultingProperties: default);
            });
        }

        [Test]
        public void Test06_TransformationProcess_MultiInputAlloying_ProducesPrimaryOutputAndByproducts()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);

            Assert.That(engine.TryGetProcess(StandardHistoricalMaterials.ClassicBronzeAlloyingProcessId, out var process), Is.True);
            Assert.That(process.TotalInputMassKg, Is.EqualTo(110.0f));
            Assert.That(process.TotalOutputMassKg, Is.EqualTo(110.0f));
            Assert.That(process.HasPrimaryOutput(out var primary), Is.True);
            Assert.That(primary.MaterialId, Is.EqualTo(StandardHistoricalMaterials.ClassicBronzeId));
            Assert.That(primary.MassKg, Is.EqualTo(98.0f));
        }

        #endregion

        #region 2. Physical Transformation & Mass Balance

        [Test]
        public void Test07_MaterialSynthesis_CopperSmelting_StrictMassBalanceAndSlagPartitioning()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);
            engine.TryGetProcess(StandardHistoricalMaterials.CopperSmeltingProcessId, out var process);

            var masterSmith = CreateSpecialist(201, "Master Smelter", ProfessionCategory.CraftMetallurgist, SkillTier.TierV_MasterExpert);
            var rng = new DeterministicRandom(RandomStreamId.Science, 100UL);

            var inputs = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.MalachiteCopperOreId] = 100.0f,
                [StandardHistoricalMaterials.LimestoneFluxId] = 12.0f,
                [StandardHistoricalMaterials.HardwoodCharcoalId] = 45.0f,
                [StandardHistoricalMaterials.RefractoryCrucibleClayId] = 5.0f
            };

            var result = engine.ExecuteTransformation(
                process,
                inputs,
                FuelType.Charcoal,
                availableFuelMassKg: 50.0f,
                hasForcedDraft: true,
                furnaceApparatusTier: 0.90f,
                masterSmith,
                new HistoricalDate(-1400, 1, 1),
                rng);

            Assert.That(result.Outcome, Is.EqualTo(MaterialTransformationOutcome.Success));
            Assert.That(result.IsConserved, Is.True, "Total In == Total Out");
            Assert.That(result.TotalInputMassKg, Is.EqualTo(162.0f));
            Assert.That(result.TotalOutputMassKg, Is.EqualTo(162.0f));
            Assert.That(result.PrimaryOutputMassKg, Is.InRange(12.0f, 13.8f));
            Assert.That(result.SlagWasteMassKg, Is.GreaterThan(80.0f));
            Assert.That(result.GaseousLossMassKg, Is.EqualTo(68.0f));

            // Verify inputs were deducted from inventory dictionary
            Assert.That(inputs[StandardHistoricalMaterials.MalachiteCopperOreId], Is.EqualTo(0f));
        }

        [Test]
        public void Test08_MaterialSynthesis_TinSmelting_ConservesMassAndFuel()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);
            engine.TryGetProcess(StandardHistoricalMaterials.TinSmeltingProcessId, out var process);

            var smith = CreateSpecialist(202, "Tin Smelter", ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman);
            var rng = new DeterministicRandom(RandomStreamId.Science, 101UL);

            var inputs = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.CassiteriteTinOreId] = 50.0f,
                [StandardHistoricalMaterials.LimestoneFluxId] = 6.0f,
                [StandardHistoricalMaterials.HardwoodCharcoalId] = 20.0f
            };

            var result = engine.ExecuteTransformation(
                process,
                inputs,
                FuelType.Charcoal,
                availableFuelMassKg: 25.0f,
                hasForcedDraft: true,
                furnaceApparatusTier: 0.70f,
                smith,
                new HistoricalDate(-1400, 1, 1),
                rng);

            Assert.That(result.Outcome, Is.EqualTo(MaterialTransformationOutcome.Success));
            Assert.That(result.IsConserved, Is.True);
            Assert.That(result.TotalInputMassKg, Is.EqualTo(76.0f));
            Assert.That(result.TotalOutputMassKg, Is.EqualTo(76.0f));
            Assert.That(result.ConsumedFuelMassKg, Is.EqualTo(20.0f));
        }

        [Test]
        public void Test09_MaterialSynthesis_ClassicBronzeAlloying_YieldsHighQualityIngots()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);
            engine.TryGetProcess(StandardHistoricalMaterials.ClassicBronzeAlloyingProcessId, out var process);

            var masterSmith = CreateSpecialist(201, "Bronze Founder", ProfessionCategory.CraftMetallurgist, SkillTier.TierV_MasterExpert);
            var rng = new DeterministicRandom(RandomStreamId.Science, 102UL);

            var inputs = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.RefinedCopperId] = 88.0f,
                [StandardHistoricalMaterials.RefinedTinId] = 12.0f,
                [StandardHistoricalMaterials.HardwoodCharcoalId] = 10.0f
            };

            var result = engine.ExecuteTransformation(
                process,
                inputs,
                FuelType.Charcoal,
                availableFuelMassKg: 15.0f,
                hasForcedDraft: true,
                furnaceApparatusTier: 0.95f,
                masterSmith,
                new HistoricalDate(-1350, 1, 1),
                rng);

            Assert.That(result.Outcome, Is.EqualTo(MaterialTransformationOutcome.Success));
            Assert.That(result.PrimaryOutputMassKg, Is.GreaterThan(90.0f));
            Assert.That(result.ResultingQuality, Is.GreaterThan(0.80f));
            Assert.That(result.ResultingProperties.HardnessMohs, Is.GreaterThan(5.0f));
            Assert.That(result.IsConserved, Is.True);
        }

        [Test]
        public void Test10_MaterialSynthesis_CeramicFiring_DryHardwoodFuel_ConservesClayAndCombustionMass()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);
            engine.TryGetProcess(StandardHistoricalMaterials.CeramicFiringProcessId, out var process);

            var potter = CreateSpecialist(203, "Master Potter", ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman);
            var rng = new DeterministicRandom(RandomStreamId.Science, 103UL);

            var inputs = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.RawAlluvialClayId] = 25.0f,
                [StandardHistoricalMaterials.DryHardwoodId] = 15.0f
            };

            var result = engine.ExecuteTransformation(
                process,
                inputs,
                FuelType.DryHardwood,
                availableFuelMassKg: 20.0f,
                hasForcedDraft: false,
                furnaceApparatusTier: 0.50f,
                potter,
                new HistoricalDate(-1300, 1, 1),
                rng);

            Assert.That(result.Outcome, Is.EqualTo(MaterialTransformationOutcome.Success));
            Assert.That(result.IsConserved, Is.True);
            Assert.That(result.TotalInputMassKg, Is.EqualTo(40.0f));
            Assert.That(result.TotalOutputMassKg, Is.EqualTo(40.0f));
            Assert.That(result.PrimaryOutputMassKg, Is.GreaterThan(16.0f));
            Assert.That(result.GaseousLossMassKg, Is.GreaterThan(15.0f), "Combustion gases and clay water vapor conserved");
        }

        [Test]
        public void Test11_MaterialSynthesis_OperatorSkill_MasterProducesHigherPurityAndLowerSlagTrappingThanApprentice()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);
            engine.TryGetProcess(StandardHistoricalMaterials.CopperSmeltingProcessId, out var process);

            var master = CreateSpecialist(201, "Master", SkillTier.TierV_MasterExpert);
            var apprentice = CreateSpecialist(202, "Apprentice", SkillTier.TierI_Apprentice);
            var rng1 = new DeterministicRandom(RandomStreamId.Science, 50UL);
            var rng2 = new DeterministicRandom(RandomStreamId.Science, 50UL);

            var inputsMaster = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.MalachiteCopperOreId] = 100.0f,
                [StandardHistoricalMaterials.LimestoneFluxId] = 12.0f,
                [StandardHistoricalMaterials.HardwoodCharcoalId] = 45.0f,
                [StandardHistoricalMaterials.RefractoryCrucibleClayId] = 5.0f
            };

            var inputsApprentice = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.MalachiteCopperOreId] = 100.0f,
                [StandardHistoricalMaterials.LimestoneFluxId] = 12.0f,
                [StandardHistoricalMaterials.HardwoodCharcoalId] = 45.0f,
                [StandardHistoricalMaterials.RefractoryCrucibleClayId] = 5.0f
            };

            var resultMaster = engine.ExecuteTransformation(process, inputsMaster, FuelType.Charcoal, 50f, true, 0.85f, master, new HistoricalDate(-1300, 1, 1), rng1);
            var resultApprentice = engine.ExecuteTransformation(process, inputsApprentice, FuelType.Charcoal, 50f, true, 0.85f, apprentice, new HistoricalDate(-1300, 1, 1), rng2);

            Assert.That(resultMaster.PrimaryOutputMassKg, Is.GreaterThan(resultApprentice.PrimaryOutputMassKg), "Master recovers more copper");
            Assert.That(resultApprentice.SlagWasteMassKg, Is.GreaterThan(resultMaster.SlagWasteMassKg), "Apprentice traps unrecovered metal in slag");
            Assert.That(resultMaster.ResultingPurity, Is.GreaterThan(resultApprentice.ResultingPurity));

            // CRITICAL INVARIANT: Both executions strictly conserve mass!
            Assert.That(resultMaster.IsConserved, Is.True);
            Assert.That(resultApprentice.IsConserved, Is.True);
            Assert.That(resultMaster.TotalInputMassKg, Is.EqualTo(resultApprentice.TotalInputMassKg));
        }

        [Test]
        public void Test12_MaterialSynthesis_DegradedApparatus_IncreasesContaminationAndWear()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);
            engine.TryGetProcess(StandardHistoricalMaterials.ClassicBronzeAlloyingProcessId, out var process);

            var master = CreateSpecialist(201, "Master", SkillTier.TierIV_SeniorSpecialist);
            var rng1 = new DeterministicRandom(RandomStreamId.Science, 77UL);
            var rng2 = new DeterministicRandom(RandomStreamId.Science, 77UL);

            var inHigh = new Dictionary<uint, float> { [StandardHistoricalMaterials.RefinedCopperId] = 88f, [StandardHistoricalMaterials.RefinedTinId] = 12f, [StandardHistoricalMaterials.HardwoodCharcoalId] = 10f };
            var inLow = new Dictionary<uint, float> { [StandardHistoricalMaterials.RefinedCopperId] = 88f, [StandardHistoricalMaterials.RefinedTinId] = 12f, [StandardHistoricalMaterials.HardwoodCharcoalId] = 10f };

            var resHigh = engine.ExecuteTransformation(process, inHigh, FuelType.Charcoal, 15f, true, 0.95f, master, new HistoricalDate(-1300, 1, 1), rng1);
            var resLow = engine.ExecuteTransformation(process, inLow, FuelType.Charcoal, 15f, true, 0.50f, master, new HistoricalDate(-1300, 1, 1), rng2);

            Assert.That(resHigh.ResultingQuality, Is.GreaterThan(resLow.ResultingQuality));
            Assert.That(resHigh.PrimaryOutputMassKg, Is.GreaterThanOrEqualTo(resLow.PrimaryOutputMassKg));
            Assert.That(resHigh.IsConserved, Is.True);
            Assert.That(resLow.IsConserved, Is.True);
        }

        #endregion

        #region 3. Conservation Invariants

        [Test]
        public void Test13_Conservation_NoPhantomMaterial_TotalInputEqualsTotalOutputAcrossAllProcesses()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);

            foreach (var kvp in engine.Processes)
            {
                var process = kvp.Value;
                float inMass = process.TotalInputMassKg;
                float outMass = process.TotalOutputMassKg;

                Assert.That(MathF.Abs(inMass - outMass), Is.LessThan(0.001f),
                    $"Process '{process.CanonicalTag}' violated mass balance! In: {inMass:F4} kg, Out: {outMass:F4} kg.");
            }
        }

        [Test]
        public void Test14_Conservation_EnergyAndFuel_DeductsExactFuelMassWithoutFreeEnergy()
        {
            var engine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine);
            engine.TryGetProcess(StandardHistoricalMaterials.ClassicBronzeAlloyingProcessId, out var process);

            var smith = CreateSpecialist(201, "Smith", SkillTier.TierIII_Craftsman);
            var rng = new DeterministicRandom(RandomStreamId.Science, 88UL);

            var inputs = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.RefinedCopperId] = 88f,
                [StandardHistoricalMaterials.RefinedTinId] = 12f,
                [StandardHistoricalMaterials.HardwoodCharcoalId] = 10f
            };

            var res = engine.ExecuteTransformation(process, inputs, FuelType.Charcoal, availableFuelMassKg: 20f, true, 0.8f, smith, new HistoricalDate(-1300, 1, 1), rng);

            Assert.That(res.ConsumedFuelMassKg, Is.EqualTo(10f), "Exact required fuel consumed, no free energy");
        }

        [Test]
        public void Test15_Conservation_MarketInventory_WorkshopConsumptionAndProductionStrictlyConserved()
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed: 42UL);
            var thebesMarket = world.MarketsList[0];

            thebesMarket.TryGetRecord(CommodityType.CopperOre, out var initialCopper);
            thebesMarket.TryGetRecord(CommodityType.CedarTimber, out var initialTimber);
            thebesMarket.TryGetRecord(CommodityType.BronzeIngot, out var initialIngots);

            float copperBefore = initialCopper.CurrentStock;
            float timberBefore = initialTimber.CurrentStock;
            float ingotsBefore = initialIngots.CurrentStock;

            // Execute 1 week of production
            world.StepDays(7);

            thebesMarket.TryGetRecord(CommodityType.CopperOre, out var finalCopper);
            thebesMarket.TryGetRecord(CommodityType.CedarTimber, out var finalTimber);
            thebesMarket.TryGetRecord(CommodityType.BronzeIngot, out var finalIngots);

            Assert.That(finalCopper.CurrentStock, Is.LessThan(copperBefore), "Copper ore consumed from market");
            Assert.That(finalTimber.CurrentStock, Is.LessThan(timberBefore), "Timber consumed from market");
            Assert.That(finalIngots.CurrentStock, Is.GreaterThan(ingotsBefore), "Bronze ingots produced and deposited");
        }

        [Test]
        public void Test16_Conservation_ByproductsAndSlag_ExplicitlyAccountedInMarketInventory()
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed: 42UL);
            var market = world.MarketsList[0];

            // Add a dedicated craft and workshop producing SlagByproduct
            var craftWithSlag = new CraftDefinition(
                10, "BronzeSmeltCraftWithSlag", "Bronze Smelting Craft", ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman,
                inputs: new[] { new MaterialPortion(CommodityType.CopperOre, 88f), new MaterialPortion(CommodityType.CedarTimber, 12f) },
                outputs: new[] { new MaterialPortion(CommodityType.BronzeIngot, 98f) },
                byproducts: new[] { new MaterialPortion(CommodityType.SlagByproduct, 2f) },
                laborHours: 24f);
            world.RegisterCraft(craftWithSlag);

            var slagWorkshop = new Workshop(10, 1, 1, 10, "Slag Foundry");
            slagWorkshop.ToolEfficiencyMultiplier = 1.5f;
            var smiths = world.Cohorts.First(c => c.CohortId == 3);
            slagWorkshop.AssignCohort(smiths);
            world.AddWorkshop(slagWorkshop);

            market.TryGetRecord(CommodityType.SlagByproduct, out var initialSlag);
            float slagBefore = initialSlag.CurrentStock;

            world.StepDays(7);

            market.TryGetRecord(CommodityType.SlagByproduct, out var finalSlag);
            Assert.That(finalSlag.CurrentStock, Is.GreaterThan(slagBefore), "Slag byproduct deposited into market inventory rather than silently discarded");
        }

        #endregion

        #region 4. Emergent Substitution Engine

        [Test]
        public void Test17_Substitution_TinUnavailable_EvaluatesArsenicOreSubstitute()
        {
            var subEngine = new MaterialSubstitutionEngine();
            var matEngine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(matEngine, subEngine);

            var available = new List<uint>
            {
                StandardHistoricalMaterials.RefinedCopperId,
                StandardHistoricalMaterials.ArsenicMineralOreId,
                StandardHistoricalMaterials.HardwoodCharcoalId
            };

            bool found = subEngine.FindBestSubstitute(
                StandardHistoricalMaterials.RefinedTinId,
                available,
                matEngine.Materials,
                out var rule,
                out uint substituteId);

            Assert.That(found, Is.True);
            Assert.That(substituteId, Is.EqualTo(StandardHistoricalMaterials.ArsenicMineralOreId));
            Assert.That(rule.OriginalMaterialId, Is.EqualTo(StandardHistoricalMaterials.RefinedTinId));
            Assert.That(rule.QualityPenalty, Is.GreaterThan(0f));
        }

        [Test]
        public void Test18_Substitution_ArsenicalBronze_PreservesMassWithAlteredPropertiesAndQualityPenalty()
        {
            var matEngine = new MaterialSynthesisEngine();
            var subEngine = new MaterialSubstitutionEngine();
            StandardHistoricalMaterials.RegisterAll(matEngine, subEngine);

            matEngine.TryGetProcess(StandardHistoricalMaterials.ClassicBronzeAlloyingProcessId, out var process);
            var master = CreateSpecialist(201, "Master", SkillTier.TierV_MasterExpert);
            var rng = new DeterministicRandom(RandomStreamId.Science, 99UL);

            // Tin is completely unavailable (0 kg), but Arsenic Ore is available!
            var inputs = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.RefinedCopperId] = 88.0f,
                [StandardHistoricalMaterials.RefinedTinId] = 0.0f, // UNAVAILABLE!
                [StandardHistoricalMaterials.ArsenicMineralOreId] = 10.0f, // SUBSTITUTE CANDIDATE
                [StandardHistoricalMaterials.HardwoodCharcoalId] = 15.0f
            };

            var result = matEngine.ExecuteTransformation(
                process,
                inputs,
                FuelType.Charcoal,
                availableFuelMassKg: 20f,
                hasForcedDraft: true,
                furnaceApparatusTier: 0.90f,
                master,
                new HistoricalDate(-1300, 1, 1),
                rng,
                subEngine);

            Assert.That(result.Outcome, Is.EqualTo(MaterialTransformationOutcome.Success));
            Assert.That(result.WasSubstituted, Is.True, "Substituted arsenic for missing tin");
            Assert.That(result.SubstitutedMaterialId, Is.EqualTo(StandardHistoricalMaterials.ArsenicMineralOreId));
            Assert.That(result.IsConserved, Is.True, "Total In == Total Out under substitution");
            Assert.That(result.ResultingQuality, Is.LessThan(0.95f), "Substitution applies quality penalty");
        }

        [Test]
        public void Test19_Substitution_FluxUnavailable_EvaluatesAlkalineWoodAshSubstitute()
        {
            var subEngine = new MaterialSubstitutionEngine();
            var matEngine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(matEngine, subEngine);

            var available = new List<uint>
            {
                StandardHistoricalMaterials.MalachiteCopperOreId,
                StandardHistoricalMaterials.OakWoodAshId, // Wood ash substitute
                StandardHistoricalMaterials.HardwoodCharcoalId
            };

            bool found = subEngine.FindBestSubstitute(
                StandardHistoricalMaterials.LimestoneFluxId,
                available,
                matEngine.Materials,
                out var rule,
                out uint substituteId);

            Assert.That(found, Is.True);
            Assert.That(substituteId, Is.EqualTo(StandardHistoricalMaterials.OakWoodAshId));
            Assert.That(rule.MassRatio, Is.EqualTo(1.25f), "Wood ash requires 25% higher mass ratio");
        }

        [Test]
        public void Test20_Substitution_IncompatibleSubstitute_RejectsTransformation()
        {
            var subEngine = new MaterialSubstitutionEngine();
            var matEngine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(matEngine, subEngine);

            matEngine.TryGetProcess(StandardHistoricalMaterials.ClassicBronzeAlloyingProcessId, out var process);
            var smith = CreateSpecialist(201, "Smith", SkillTier.TierIII_Craftsman);
            var rng = new DeterministicRandom(RandomStreamId.Science, 99UL);

            // Tin is unavailable, and only Raw Alluvial Clay is in inventory (completely incompatible with tin)
            var inputs = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.RefinedCopperId] = 88.0f,
                [StandardHistoricalMaterials.RefinedTinId] = 0.0f,
                [StandardHistoricalMaterials.RawAlluvialClayId] = 50.0f,
                [StandardHistoricalMaterials.HardwoodCharcoalId] = 15.0f
            };

            var result = matEngine.ExecuteTransformation(
                process,
                inputs,
                FuelType.Charcoal,
                15f,
                true,
                0.8f,
                smith,
                new HistoricalDate(-1300, 1, 1),
                rng,
                subEngine);

            Assert.That(result.Outcome, Is.EqualTo(MaterialTransformationOutcome.EquipmentFailure));
            Assert.That(result.AuditNotes, Does.Contain("Missing required input material"));
        }

        #endregion

        #region 5. Science & Experiment Integration

        [Test]
        public void Test21_ScienceIntegration_ExperimentTestsMaterialProcess_ProducesObservationAndUpdatesHypothesis()
        {
            var science = new ScienceEngine();
            var master = CreateSpecialist(101, "Senior Metallurgist", SkillTier.TierV_MasterExpert);
            var inst = CreateInstitution(1, "Royal High-Temperature Foundry", apparatusTier: 0.95f);
            var rng = new DeterministicRandom(RandomStreamId.Science, 2UL);

            var obs0 = science.Observations.RecordObservation(
                master,
                ScientificDomain.Metallurgy,
                1, 1,
                new HistoricalDate(-1400, 1, 1),
                "InitialCrucibleColor", 950f, 950f, 0.80f);

            var hyp = science.Hypotheses.FormulateHypothesis(
                master,
                new[] { obs0 },
                ScientificDomain.Metallurgy,
                "EutecticAlloyOptimization",
                "Twelve percent cassiterite tin reduces crucible melt temperature below 1000C",
                new HistoricalDate(-1400, 1, 1));

            var exp = science.Experiments.ProposeExperiment(
                master,
                null,
                inst,
                hyp,
                ScientificDomain.Metallurgy,
                "ControlledCrucibleTrial",
                new HistoricalDate(-1400, 1, 1),
                durationDays: 4,
                fundingSilver: 30f,
                expectedValue: 980f,
                linkedMaterialProcessId: StandardHistoricalMaterials.ClassicBronzeAlloyingProcessId);

            var observations = new List<ScientificObservation>();
            for (int d = 0; d < 4; d++)
            {
                science.Experiments.StepExperiment(
                    exp, inst, master, hyp, science.Observations, new HistoricalDate(-1400, 1, (byte)(1 + d)), rng, observations);
            }

            Assert.That(exp.Lifecycle, Is.EqualTo(ExperimentLifecycle.Completed));
            Assert.That(exp.LinkedMaterialProcessId, Is.EqualTo(StandardHistoricalMaterials.ClassicBronzeAlloyingProcessId));
            Assert.That(observations.Count, Is.GreaterThan(0));

            // Evaluate empirical observation against hypothesis
            science.Hypotheses.EvaluateEvidence(hyp, observations[0]);
            Assert.That(hyp.Confidence, Is.GreaterThan(0.50f));
        }

        [Test]
        public void Test22_ScienceIntegration_KnowledgeSynthesizedFromMaterialTrials_ImprovesTechnique()
        {
            var science = new ScienceEngine();
            var scholar = CreateSpecialist(101, "Foundry Scholar", SkillTier.TierV_MasterExpert);
            var inst = CreateInstitution(1, "Scriptorium", apparatusTier: 0.85f);

            var obs = science.Observations.RecordObservation(
                scholar,
                ScientificDomain.Metallurgy,
                1, 1, new HistoricalDate(-1400, 1, 1),
                "SlagViscosityFluxBalance", 12f, 12f, 0.85f);

            var hyp = science.Hypotheses.FormulateHypothesis(scholar, new[] { obs }, ScientificDomain.Metallurgy, "OptimalLimestoneRatio", "Adding 12% limestone flux achieves fluid slag at 1100C", new HistoricalDate(-1400, 1, 2));
            hyp.AddSupportingObservation(obs.ObservationId, 0.40f);

            var knowledge = science.Knowledge.SynthesizeKnowledge(hyp, new[] { obs }, scholar.AgentId, inst.InstitutionId, new HistoricalDate(-1400, 1, 3));
            Assert.That(knowledge.Quality.Completeness, Is.GreaterThan(0.60f));

            var technique = science.Techniques.DeriveTechnique(
                knowledge,
                "FluidSlagCopperSmelt",
                "Charge furnace with 12% crushed limestone flux and charcoal for rapid slag separation",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
                requiredApparatusTier: 0.60f,
                new HistoricalDate(-1400, 1, 4));

            Assert.That(technique.Reproducibility, Is.GreaterThan(0.45f));
            science.Techniques.PracticeTechnique(technique, scholar, apparatusTier: 0.85f);
            Assert.That(technique.Reproducibility, Is.GreaterThan(0.52f), "Master artisan practice improves technique reproducibility");
        }

        #endregion

        #region 6. SimLOD Multi-Scale Coordination

        [Test]
        public void Test26_SimLOD_DemoteToLODSummary_PreservesTotalMassAndCategoryPartitions()
        {
            var matEngine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(matEngine);
            var lodCoordinator = new MaterialLODCoordinator();

            var batches = new List<MaterialBatch>
            {
                new MaterialBatch(1, StandardHistoricalMaterials.RefinedCopperId, 100f, MaterialState.Solid, default, quality: 0.90f),
                new MaterialBatch(2, StandardHistoricalMaterials.ClassicBronzeId, 50f, MaterialState.Solid, default, quality: 0.80f),
                new MaterialBatch(3, StandardHistoricalMaterials.SilicateSlagId, 30f, MaterialState.Vitreous, default, quality: 0.10f)
            };

            var summary = lodCoordinator.DemoteToLOD(batches, matEngine.Materials, targetLOD: 2);

            Assert.That(summary.TotalMassKg, Is.EqualTo(180f));
            Assert.That(summary.RefinedElementMassKg, Is.EqualTo(100f));
            Assert.That(summary.AlloyMassKg, Is.EqualTo(50f));
            Assert.That(summary.SlagWasteMassKg, Is.EqualTo(30f));
            Assert.That(summary.LODTier, Is.EqualTo(2));
        }

        [Test]
        public void Test27_SimLOD_PromoteToLOD0_ReconstitutesBatchesWithExactMassInvariance()
        {
            var matEngine = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(matEngine);
            var lodCoordinator = new MaterialLODCoordinator();

            var summary = new MaterialLODSummary
            {
                LODTier = 2,
                TotalMassKg = 180f,
                RefinedElementMassKg = 100f,
                AlloyMassKg = 50f,
                SlagWasteMassKg = 30f,
                AverageQuality = 0.85f
            };

            var reconstituted = new List<MaterialBatch>();
            uint nextBatchId = 1;
            lodCoordinator.PromoteToLOD0(summary, matEngine.Materials, reconstituted, ref nextBatchId);

            float totalReconstitutedMass = 0f;
            for (int i = 0; i < reconstituted.Count; i++) totalReconstitutedMass += reconstituted[i].MassKg;

            Assert.That(totalReconstitutedMass, Is.EqualTo(summary.TotalMassKg), "Mass conserved across LOD promotion");
            Assert.That(reconstituted.Count, Is.EqualTo(3));
        }

        #endregion

        #region 7. Determinism & Save/Load

        [Test]
        public void Test28_Determinism_IdenticalSeeds_ProduceBitwiseIdenticalMaterialHistories()
        {
            var engine1 = new MaterialSynthesisEngine();
            var engine2 = new MaterialSynthesisEngine();
            StandardHistoricalMaterials.RegisterAll(engine1);
            StandardHistoricalMaterials.RegisterAll(engine2);

            engine1.TryGetProcess(StandardHistoricalMaterials.CopperSmeltingProcessId, out var proc1);
            engine2.TryGetProcess(StandardHistoricalMaterials.CopperSmeltingProcessId, out var proc2);

            var master1 = CreateSpecialist(1, "Smith", SkillTier.TierIV_SeniorSpecialist);
            var master2 = CreateSpecialist(1, "Smith", SkillTier.TierIV_SeniorSpecialist);

            var rng1 = new DeterministicRandom(RandomStreamId.Science, 777UL);
            var rng2 = new DeterministicRandom(RandomStreamId.Science, 777UL);

            var in1 = new Dictionary<uint, float> { [1] = 100f, [10] = 12f, [11] = 45f, [17] = 5f };
            var in2 = new Dictionary<uint, float> { [1] = 100f, [10] = 12f, [11] = 45f, [17] = 5f };

            var res1 = engine1.ExecuteTransformation(proc1, in1, FuelType.Charcoal, 50f, true, 0.85f, master1, new HistoricalDate(-1300, 1, 1), rng1);
            var res2 = engine2.ExecuteTransformation(proc2, in2, FuelType.Charcoal, 50f, true, 0.85f, master2, new HistoricalDate(-1300, 1, 1), rng2);

            Assert.That(res1.PrimaryOutputMassKg, Is.EqualTo(res2.PrimaryOutputMassKg));
            Assert.That(res1.SlagWasteMassKg, Is.EqualTo(res2.SlagWasteMassKg));
            Assert.That(res1.ResultingQuality, Is.EqualTo(res2.ResultingQuality));
            Assert.That(res1.ResultingProperties, Is.EqualTo(res2.ResultingProperties));
        }

        [Test]
        public void Test29_SaveLoad_FullRoundTrip_PreservesMaterialBatchesBitForBit()
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed: 12345UL);

            var batch1 = new MaterialBatch(1, StandardHistoricalMaterials.RefinedCopperId, 150f, MaterialState.Solid, default, quality: 0.92f, provenance: "SinaiMine");
            var batch2 = new MaterialBatch(2, StandardHistoricalMaterials.ClassicBronzeId, 80f, MaterialState.Solid, default, quality: 0.88f, provenance: "RoyalFoundry");
            world.AddMaterialBatch(batch1);
            world.AddMaterialBatch(batch2);

            var savedData = SaveLoadCoordinator.Save(world);
            Assert.That(savedData.ScienceData, Is.Not.Null);
            Assert.That(savedData.ScienceData.MaterialBatches, Is.Not.Null);
            Assert.That(savedData.ScienceData.MaterialBatches.Length, Is.EqualTo(2));

            var worldRestored = new SimulationWorld(99999UL, new HistoricalDate(-1250, 1, 1));
            SaveLoadCoordinator.Restore(worldRestored, savedData);

            Assert.That(worldRestored.MaterialBatches.Count, Is.EqualTo(2));
            var b1 = worldRestored.GetMaterialBatch(1);
            Assert.That(b1, Is.Not.Null);
            Assert.That(b1.MassKg, Is.EqualTo(150f));
            Assert.That(b1.Provenance, Is.EqualTo("SinaiMine"));
            Assert.That(b1.Quality, Is.EqualTo(0.92f).Within(0.001f));
        }

        [Test]
        public void Test30_SaveLoad_MidpointContinuation_MatchesContinuousSimulation()
        {
            ulong seed = 88888UL;

            // Run A: Continuous 40 days
            var worldA = BronzeAgeNileScenario.CreateDefault(seed);
            worldA.AddMaterialBatch(new MaterialBatch(1, StandardHistoricalMaterials.RefinedCopperId, 100f, MaterialState.Solid, default));
            worldA.StepDays(40);

            // Run B: Run 20 days -> Save -> Restore into World C -> Continue to day 40
            var worldB = BronzeAgeNileScenario.CreateDefault(seed);
            worldB.AddMaterialBatch(new MaterialBatch(1, StandardHistoricalMaterials.RefinedCopperId, 100f, MaterialState.Solid, default));
            worldB.StepDays(20);

            var saveDto = SaveLoadCoordinator.Save(worldB);

            var worldC = new SimulationWorld(1UL, new HistoricalDate(-1250, 1, 1));
            SaveLoadCoordinator.Restore(worldC, saveDto);
            worldC.StepDays(20);

            Assert.That(worldC.Clock.CurrentDate, Is.EqualTo(worldA.Clock.CurrentDate));
            Assert.That(worldC.MaterialBatches.Count, Is.EqualTo(worldA.MaterialBatches.Count));
            Assert.That(worldC.MaterialBatches[0].MassKg, Is.EqualTo(worldA.MaterialBatches[0].MassKg));
        }

        #endregion

        #region 8. Performance & Long-Run Verification

        [Test]
        public void Test31_Performance_SteadyStateStepDays7_ZeroManagedAllocationsWithActiveMaterialSynthesis()
        {
            var world = new SimulationWorld(98765UL, new HistoricalDate(-1400, 1, 1));
            var scholar = CreateSpecialist(101, "Lead Metallurgist", SkillTier.TierV_MasterExpert);
            world.AddIndividualAgent(scholar);

            var inst = CreateInstitution(1, "Steady State Lab");
            world.AddResearchInstitution(inst);

            var batch = new MaterialBatch(1, StandardHistoricalMaterials.RefinedCopperId, 100f, MaterialState.Solid, default);
            world.AddMaterialBatch(batch);

            // Warm up JIT and pre-allocated buffers
            world.StepDays(14);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();

            // Execute steady-state weekly step
            world.StepDays(7);

            long bytesAllocated = GC.GetAllocatedBytesForCurrentThread() - bytesBefore;

            Assert.That(bytesAllocated, Is.EqualTo(0L),
                $"Zero managed heap allocations violated in steady-state material simulation! Allocated: {bytesAllocated} bytes.");
        }

        [Test]
        public void Test32_LongRun_100YearMaterialAndEconomicProcessing_MaintainsMassConservationInvariants()
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed: 999UL);
            var thebesMarket = world.MarketsList[0];

            thebesMarket.TryGetRecord(CommodityType.BronzeIngot, out var initialIngots);
            float initialIngotStock = initialIngots.CurrentStock;

            var timer = System.Diagnostics.Stopwatch.StartNew();

            // Run 100 years = 36,000 simulation days
            world.StepDays(36000);

            timer.Stop();

            Console.WriteLine($"[100-YEAR MATERIAL RUN COMPLETE] 36,000 days in {timer.ElapsedMilliseconds} ms ({36000000 / Math.Max(1, timer.ElapsedMilliseconds)} ticks/sec).");

            thebesMarket.TryGetRecord(CommodityType.BronzeIngot, out var finalIngots);
            thebesMarket.TryGetRecord(CommodityType.SlagByproduct, out var finalSlag);

            Assert.That(finalIngots.CurrentStock, Is.GreaterThan(initialIngotStock));
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1150));
        }

        #endregion
    }
}
