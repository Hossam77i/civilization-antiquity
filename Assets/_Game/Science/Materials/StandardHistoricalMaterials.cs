using System;
using Game.Economy.Commerce;
using Game.International.Labor;

namespace Game.Science.Materials
{
    /// <summary>
    /// Grounded historical material archetypes, standard transformation processes,
    /// and pyrotechnic reaction recipes for the Bronze Age and early Antiquity.
    /// Strictly satisfies physical mass balance across all recipes.
    /// </summary>
    public static class StandardHistoricalMaterials
    {
        #region Material IDs

        public const uint MalachiteCopperOreId = 1;
        public const uint CassiteriteTinOreId = 2;
        public const uint RefinedCopperId = 3;
        public const uint RefinedTinId = 4;
        public const uint ClassicBronzeId = 5;
        public const uint ArsenicalBronzeId = 6;
        public const uint LeadBronzeId = 7;
        public const uint ArsenicMineralOreId = 8;
        public const uint GalenaLeadOreId = 9;
        public const uint LimestoneFluxId = 10;
        public const uint HardwoodCharcoalId = 11;
        public const uint DryHardwoodId = 12;
        public const uint GreenWoodId = 13;
        public const uint SilicateSlagId = 14;
        public const uint FlueGasEmissionsId = 15;
        public const uint RawAlluvialClayId = 16;
        public const uint RefractoryCrucibleClayId = 17;
        public const uint FiredPotteryCeramicId = 18;
        public const uint OakWoodAshId = 19;
        public const uint BoneAshId = 20;

        #endregion

        #region Process IDs

        public const uint CopperSmeltingProcessId = 101;
        public const uint TinSmeltingProcessId = 102;
        public const uint ClassicBronzeAlloyingProcessId = 103;
        public const uint ArsenicalBronzeAlloyingProcessId = 104;
        public const uint CeramicFiringProcessId = 105;

        #endregion

        public static void RegisterAll(MaterialSynthesisEngine engine, MaterialSubstitutionEngine substitutionEngine = null)
        {
            if (engine == null) return;

            // 1. Register Materials
            RegisterMaterials(engine);

            // 2. Register Processes
            RegisterProcesses(engine);

            // 3. Register Substitution Rules
            if (substitutionEngine != null)
            {
                RegisterSubstitutionRules(substitutionEngine);
            }
        }

        private static void RegisterMaterials(MaterialSynthesisEngine engine)
        {
            // Copper Ore (Malachite)
            engine.RegisterMaterial(new MaterialDefinition(
                MalachiteCopperOreId, "Ore.Copper.Malachite", "Malachite Copper Ore",
                MaterialClassification.RawMineral, MaterialState.Solid,
                new MaterialPropertyVector(3.8f, 120f, 250f, 0.05f, 1085f, 0.40f, 15f, 5f, 4.0f, 800f),
                CommodityType.CopperOre));

            // Tin Ore (Cassiterite)
            engine.RegisterMaterial(new MaterialDefinition(
                CassiteriteTinOreId, "Ore.Tin.Cassiterite", "Cassiterite Tin Ore",
                MaterialClassification.RawMineral, MaterialState.Solid,
                new MaterialPropertyVector(6.5f, 90f, 300f, 0.02f, 232f, 0.60f, 10f, 2f, 6.9f, 600f),
                CommodityType.TinOre));

            // Refined Copper (Ingot)
            engine.RegisterMaterial(new MaterialDefinition(
                RefinedCopperId, "Metal.Copper.Refined", "Refined Copper Ingot",
                MaterialClassification.RefinedElement, MaterialState.Solid,
                new MaterialPropertyVector(3.0f, 210f, 180f, 0.55f, 1085f, 0.50f, 385f, 58f, 8.96f, 900f),
                CommodityType.CopperIngot));

            // Refined Tin (Ingot)
            engine.RegisterMaterial(new MaterialDefinition(
                RefinedTinId, "Metal.Tin.Refined", "Refined Tin Ingot",
                MaterialClassification.RefinedElement, MaterialState.Solid,
                new MaterialPropertyVector(1.8f, 80f, 70f, 0.40f, 232f, 0.70f, 66f, 9f, 7.31f, 200f),
                CommodityType.TinIngot));

            // Classic Bronze (88% Cu, 12% Sn)
            engine.RegisterMaterial(new MaterialDefinition(
                ClassicBronzeId, "Alloy.Bronze.Classic", "Classic Tin Bronze",
                MaterialClassification.Alloy, MaterialState.Solid,
                new MaterialPropertyVector(5.5f, 420f, 380f, 0.35f, 980f, 0.85f, 65f, 15f, 8.80f, 850f),
                CommodityType.BronzeIngot));

            // Arsenical Bronze (96% Cu, 4% As) - Historical substitute
            engine.RegisterMaterial(new MaterialDefinition(
                ArsenicalBronzeId, "Alloy.Bronze.Arsenical", "Arsenical Copper Bronze",
                MaterialClassification.Alloy, MaterialState.Solid,
                new MaterialPropertyVector(5.0f, 360f, 320f, 0.28f, 1020f, 0.75f, 90f, 20f, 8.85f, 880f),
                CommodityType.BronzeIngot));

            // Lead Bronze (85% Cu, 3% Sn, 12% Pb) - Easy casting for statuary/vessels
            engine.RegisterMaterial(new MaterialDefinition(
                LeadBronzeId, "Alloy.Bronze.Leaded", "Leaded Bronze",
                MaterialClassification.Alloy, MaterialState.Solid,
                new MaterialPropertyVector(4.0f, 280f, 250f, 0.20f, 920f, 0.80f, 55f, 12f, 9.10f, 780f),
                CommodityType.BronzeIngot));

            // Arsenic Mineral Ore (Realgar / Orpiment)
            engine.RegisterMaterial(new MaterialDefinition(
                ArsenicMineralOreId, "Ore.Arsenic.Realgar", "Arsenic Realgar Ore",
                MaterialClassification.RawMineral, MaterialState.Solid,
                new MaterialPropertyVector(2.0f, 40f, 60f, 0.01f, 817f, 0.30f, 5f, 1f, 3.56f, 300f)));

            // Galena Lead Ore
            engine.RegisterMaterial(new MaterialDefinition(
                GalenaLeadOreId, "Ore.Lead.Galena", "Galena Lead Ore",
                MaterialClassification.RawMineral, MaterialState.Solid,
                new MaterialPropertyVector(2.5f, 50f, 90f, 0.15f, 327f, 0.50f, 35f, 5f, 7.60f, 400f)));

            // Limestone Flux
            engine.RegisterMaterial(new MaterialDefinition(
                LimestoneFluxId, "Mineral.Limestone.Flux", "Crushed Limestone Flux",
                MaterialClassification.RawMineral, MaterialState.Powder,
                new MaterialPropertyVector(3.0f, 20f, 120f, 0.01f, 1339f, 0.40f, 2f, 0f, 2.71f, 900f),
                CommodityType.LimestoneFlux));

            // Hardwood Charcoal (High-energy fuel)
            engine.RegisterMaterial(new MaterialDefinition(
                HardwoodCharcoalId, "Fuel.Charcoal.Hardwood", "Hardwood Lump Charcoal",
                MaterialClassification.FuelBiomass, MaterialState.Solid,
                new MaterialPropertyVector(1.0f, 5f, 10f, 0.01f, 3500f, 0.20f, 1f, 0f, 0.45f, 1350f),
                energyDensityMJPerKg: 30.0f));

            // Dry Hardwood (Medium fuel)
            engine.RegisterMaterial(new MaterialDefinition(
                DryHardwoodId, "Fuel.Wood.SeasonedHardwood", "Seasoned Hardwood",
                MaterialClassification.FuelBiomass, MaterialState.Solid,
                new MaterialPropertyVector(2.0f, 15f, 25f, 0.05f, 1200f, 0.20f, 0.5f, 0f, 0.70f, 950f),
                CommodityType.CedarTimber,
                energyDensityMJPerKg: 16.0f));

            // Green Wood
            engine.RegisterMaterial(new MaterialDefinition(
                GreenWoodId, "Fuel.Wood.GreenWood", "Unseasoned Green Wood",
                MaterialClassification.FuelBiomass, MaterialState.Solid,
                new MaterialPropertyVector(1.5f, 10f, 15f, 0.10f, 800f, 0.10f, 0.3f, 0f, 0.85f, 700f),
                energyDensityMJPerKg: 10.5f));

            // Silicate Slag (Byproduct / Waste)
            engine.RegisterMaterial(new MaterialDefinition(
                SilicateSlagId, "Waste.SilicateSlag", "Vitrified Silicate Slag",
                MaterialClassification.SlagWaste, MaterialState.Vitreous,
                new MaterialPropertyVector(6.0f, 30f, 280f, 0.01f, 1200f, 0.95f, 1.5f, 0f, 2.80f, 1100f),
                CommodityType.SlagByproduct));

            // Flue Gas Emissions (Gaseous Loss: CO, CO2, H2O, SO2)
            engine.RegisterMaterial(new MaterialDefinition(
                FlueGasEmissionsId, "Waste.Emissions.FlueGas", "Flue Gas Emissions",
                MaterialClassification.SlagWaste, MaterialState.Gas,
                new MaterialPropertyVector(0.1f, 0f, 0f, 0.99f, -100f, 0.10f, 0.05f, 0f, 0.001f, 1500f)));

            // Raw Alluvial Clay
            engine.RegisterMaterial(new MaterialDefinition(
                RawAlluvialClayId, "Earth.Clay.Alluvial", "Raw Nile Alluvial Clay",
                MaterialClassification.RawMineral, MaterialState.Solid,
                new MaterialPropertyVector(2.0f, 10f, 35f, 0.20f, 1150f, 0.60f, 1.0f, 0f, 1.95f, 750f)));

            // Refractory Crucible Clay
            engine.RegisterMaterial(new MaterialDefinition(
                RefractoryCrucibleClayId, "Earth.Clay.Refractory", "High-Alumina Refractory Clay",
                MaterialClassification.CeramicRefractory, MaterialState.Solid,
                new MaterialPropertyVector(4.5f, 40f, 160f, 0.05f, 1550f, 0.90f, 2.5f, 0f, 2.45f, 1400f)));

            // Fired Pottery Ceramic
            engine.RegisterMaterial(new MaterialDefinition(
                FiredPotteryCeramicId, "Ceramic.Pottery.Earthenware", "Fired Earthenware Ceramic",
                MaterialClassification.CeramicRefractory, MaterialState.Solid,
                new MaterialPropertyVector(5.0f, 45f, 220f, 0.02f, 1200f, 0.85f, 1.8f, 0f, 2.15f, 1050f),
                CommodityType.Pottery));

            // Oak Wood Ash
            engine.RegisterMaterial(new MaterialDefinition(
                OakWoodAshId, "Mineral.Ash.WoodAsh", "Alkaline Wood Ash",
                MaterialClassification.RawMineral, MaterialState.Powder,
                new MaterialPropertyVector(1.0f, 5f, 20f, 0.01f, 1100f, 0.20f, 0.8f, 0f, 1.40f, 800f)));

            // Bone Ash
            engine.RegisterMaterial(new MaterialDefinition(
                BoneAshId, "Mineral.Ash.BoneAsh", "Calcined Bone Ash",
                MaterialClassification.RawMineral, MaterialState.Powder,
                new MaterialPropertyVector(2.0f, 10f, 40f, 0.01f, 1400f, 0.30f, 1.2f, 0f, 1.80f, 1100f)));
        }

        private static void RegisterProcesses(MaterialSynthesisEngine engine)
        {
            // Process 1: Malachite Copper Smelting
            // 100 kg Malachite (15% Cu) + 12 kg Limestone + 45 kg Charcoal + 5 kg Crucible Wear = 162.0 kg
            // Outputs: 13.8 kg Copper + 80.2 kg Slag + 68.0 kg Flue Gas = 162.0 kg
            engine.RegisterProcess(new TransformationProcess(
                CopperSmeltingProcessId,
                "Smelting.Copper.Malachite",
                "Direct Crucible Copper Smelting",
                ScientificDomain.Metallurgy,
                new ThermalConditions(1085f, 1250f, 8f, AtmosphereType.ReducingCarbonMonoxide, requiresForcedDraft: true),
                minFurnaceTier: 0.60f,
                laborHours: 24f,
                FuelType.Charcoal,
                fuelMassKg: 45f,
                inputs: new[]
                {
                    new MassInputComponent(MalachiteCopperOreId, 100.0f, minPurity: 0.15f),
                    new MassInputComponent(LimestoneFluxId, 12.0f, minPurity: 0.80f, allowSubstitution: true),
                    new MassInputComponent(HardwoodCharcoalId, 45.0f, minPurity: 0.85f),
                    new MassInputComponent(RefractoryCrucibleClayId, 5.0f, minPurity: 0.70f)
                },
                outputs: new[]
                {
                    new MassOutputComponent(RefinedCopperId, 13.8f, isPrimaryTarget: true, expectedPurity: 0.96f),
                    new MassOutputComponent(SilicateSlagId, 80.2f, isSlagWaste: true),
                    new MassOutputComponent(FlueGasEmissionsId, 68.0f, isGaseousLoss: true)
                },
                baseResultingProperties: new MaterialPropertyVector(3.0f, 210f, 180f, 0.55f, 1085f, 0.50f, 385f, 58f, 8.96f, 900f),
                requiredEquipmentTags: new[] { "furnace", "bellows", "crucible" },
                minSkill: SkillTier.TierII_Journeyman));

            // Process 2: Cassiterite Tin Smelting
            // 50 kg Cassiterite + 6 kg Limestone + 20 kg Charcoal = 76.0 kg
            // Outputs: 32.5 kg Tin + 18.5 kg Slag + 25.0 kg Flue Gas = 76.0 kg
            engine.RegisterProcess(new TransformationProcess(
                TinSmeltingProcessId,
                "Smelting.Tin.Cassiterite",
                "Crucible Cassiterite Tin Reduction",
                ScientificDomain.Metallurgy,
                new ThermalConditions(950f, 1150f, 6f, AtmosphereType.ReducingCarbonMonoxide, requiresForcedDraft: true),
                minFurnaceTier: 0.50f,
                laborHours: 16f,
                FuelType.Charcoal,
                fuelMassKg: 20f,
                inputs: new[]
                {
                    new MassInputComponent(CassiteriteTinOreId, 50.0f, minPurity: 0.65f),
                    new MassInputComponent(LimestoneFluxId, 6.0f, minPurity: 0.80f, allowSubstitution: true),
                    new MassInputComponent(HardwoodCharcoalId, 20.0f, minPurity: 0.85f)
                },
                outputs: new[]
                {
                    new MassOutputComponent(RefinedTinId, 32.5f, isPrimaryTarget: true, expectedPurity: 0.98f),
                    new MassOutputComponent(SilicateSlagId, 18.5f, isSlagWaste: true),
                    new MassOutputComponent(FlueGasEmissionsId, 25.0f, isGaseousLoss: true)
                },
                baseResultingProperties: new MaterialPropertyVector(1.8f, 80f, 70f, 0.40f, 232f, 0.70f, 66f, 9f, 7.31f, 200f),
                requiredEquipmentTags: new[] { "furnace", "bellows", "crucible" },
                minSkill: SkillTier.TierII_Journeyman));

            // Process 3: Classic Tin Bronze Alloying
            // 88 kg Copper + 12 kg Tin + 10 kg Charcoal = 110.0 kg
            // Outputs: 98.0 kg Bronze Ingot + 2.0 kg Oxidation Slag + 10.0 kg Carbon Flue Gas = 110.0 kg
            engine.RegisterProcess(new TransformationProcess(
                ClassicBronzeAlloyingProcessId,
                "Alloying.Bronze.Classic",
                "Crucible Tin-Bronze Alloying",
                ScientificDomain.Metallurgy,
                new ThermalConditions(980f, 1150f, 4f, AtmosphereType.VariableDraft, requiresForcedDraft: true),
                minFurnaceTier: 0.70f,
                laborHours: 12f,
                FuelType.Charcoal,
                fuelMassKg: 10f,
                inputs: new[]
                {
                    new MassInputComponent(RefinedCopperId, 88.0f, minPurity: 0.95f),
                    new MassInputComponent(RefinedTinId, 12.0f, minPurity: 0.95f, allowSubstitution: true),
                    new MassInputComponent(HardwoodCharcoalId, 10.0f, minPurity: 0.85f)
                },
                outputs: new[]
                {
                    new MassOutputComponent(ClassicBronzeId, 98.0f, isPrimaryTarget: true, expectedPurity: 0.97f),
                    new MassOutputComponent(SilicateSlagId, 2.0f, isSlagWaste: true),
                    new MassOutputComponent(FlueGasEmissionsId, 10.0f, isGaseousLoss: true)
                },
                baseResultingProperties: new MaterialPropertyVector(5.5f, 420f, 380f, 0.35f, 980f, 0.85f, 65f, 15f, 8.80f, 850f),
                requiredEquipmentTags: new[] { "furnace", "crucible", "bellows", "ingot_mold" },
                minSkill: SkillTier.TierIII_Craftsman));

            // Process 4: Arsenical Bronze Alloying (Substitute Pathway)
            // 96 kg Copper + 4 kg Arsenic Ore + 10 kg Charcoal = 110.0 kg
            // Outputs: 96.5 kg Arsenical Bronze + 3.5 kg Slag + 10.0 kg Flue Gas = 110.0 kg
            engine.RegisterProcess(new TransformationProcess(
                ArsenicalBronzeAlloyingProcessId,
                "Alloying.Bronze.Arsenical",
                "Arsenical Copper Alloying",
                ScientificDomain.Metallurgy,
                new ThermalConditions(1020f, 1180f, 5f, AtmosphereType.ReducingCarbonMonoxide, requiresForcedDraft: true),
                minFurnaceTier: 0.65f,
                laborHours: 14f,
                FuelType.Charcoal,
                fuelMassKg: 10f,
                inputs: new[]
                {
                    new MassInputComponent(RefinedCopperId, 96.0f, minPurity: 0.95f),
                    new MassInputComponent(ArsenicMineralOreId, 4.0f, minPurity: 0.70f),
                    new MassInputComponent(HardwoodCharcoalId, 10.0f, minPurity: 0.85f)
                },
                outputs: new[]
                {
                    new MassOutputComponent(ArsenicalBronzeId, 96.5f, isPrimaryTarget: true, expectedPurity: 0.95f),
                    new MassOutputComponent(SilicateSlagId, 3.5f, isSlagWaste: true),
                    new MassOutputComponent(FlueGasEmissionsId, 10.0f, isGaseousLoss: true)
                },
                baseResultingProperties: new MaterialPropertyVector(5.0f, 360f, 320f, 0.28f, 1020f, 0.75f, 90f, 20f, 8.85f, 880f),
                requiredEquipmentTags: new[] { "furnace", "crucible", "bellows", "ingot_mold" },
                minSkill: SkillTier.TierIII_Craftsman));

            // Process 5: Ceramic Pottery Kiln Firing
            // 25 kg Raw Alluvial Clay + 15 kg Dry Wood = 40.0 kg
            // Outputs: 21.5 kg Pottery + 3.5 kg Moisture Loss + 15.0 kg Combustion Flue Gas = 40.0 kg
            engine.RegisterProcess(new TransformationProcess(
                CeramicFiringProcessId,
                "Firing.Ceramic.Pottery",
                "Updraft Pottery Kiln Firing",
                ScientificDomain.CeramicsAndRefractories,
                new ThermalConditions(800f, 950f, 12f, AtmosphereType.VariableDraft, requiresForcedDraft: false),
                minFurnaceTier: 0.40f,
                laborHours: 10f,
                FuelType.DryHardwood,
                fuelMassKg: 15f,
                inputs: new[]
                {
                    new MassInputComponent(RawAlluvialClayId, 25.0f, minPurity: 0.80f),
                    new MassInputComponent(DryHardwoodId, 15.0f, minPurity: 0.90f)
                },
                outputs: new[]
                {
                    new MassOutputComponent(FiredPotteryCeramicId, 21.5f, isPrimaryTarget: true, expectedPurity: 0.92f),
                    new MassOutputComponent(FlueGasEmissionsId, 18.5f, isGaseousLoss: true)
                },
                baseResultingProperties: new MaterialPropertyVector(5.0f, 45f, 220f, 0.02f, 1200f, 0.85f, 1.8f, 0f, 2.15f, 1050f),
                requiredEquipmentTags: new[] { "kiln" },
                minSkill: SkillTier.TierII_Journeyman));
        }

        private static void RegisterSubstitutionRules(MaterialSubstitutionEngine substitutionEngine)
        {
            // Rule 1: Tin Ingot (4) replaced with Arsenic Mineral Ore (8) in copper bronze alloying
            // Mass ratio: 0.33x (4 kg arsenic replaces 12 kg tin)
            substitutionEngine.RegisterRule(new MaterialSubstitutionRule(
                originalMaterialId: RefinedTinId,
                substituteMaterialId: ArsenicMineralOreId,
                massRatio: 0.333f,
                minRequiredCompatibility: 0.50f,
                qualityPenalty: 0.12f,
                efficiencyPenalty: 0.15f,
                additionalFuelMultiplier: 1.10f,
                rationale: "Arsenic substitution creates arsenical copper bronze when tin trade routes are severed. High toxicity but comparable hardness."));

            // Rule 2: Tin Ingot (4) replaced with Galena Lead Ore (9) in decorative casting
            // Mass ratio: 1.0x (12 kg lead replaces 12 kg tin)
            substitutionEngine.RegisterRule(new MaterialSubstitutionRule(
                originalMaterialId: RefinedTinId,
                substituteMaterialId: GalenaLeadOreId,
                massRatio: 1.0f,
                minRequiredCompatibility: 0.60f,
                qualityPenalty: 0.25f,
                efficiencyPenalty: 0.05f,
                additionalFuelMultiplier: 0.90f,
                rationale: "Lead substitution yields low-melt casting bronze suitable for statuary and temple vessels, but inferior cutting edge."));

            // Rule 3: Limestone Flux (10) replaced with Alkaline Wood Ash (19)
            // Mass ratio: 1.25x (more ash needed to deliver equivalent alkaline fluxing)
            substitutionEngine.RegisterRule(new MaterialSubstitutionRule(
                originalMaterialId: LimestoneFluxId,
                substituteMaterialId: OakWoodAshId,
                massRatio: 1.25f,
                minRequiredCompatibility: 0.55f,
                qualityPenalty: 0.05f,
                efficiencyPenalty: 0.10f,
                additionalFuelMultiplier: 1.05f,
                rationale: "Alkaline wood ash acts as an effective alternative fluxing agent when high-purity limestone is geologically unavailable."));
        }
    }
}
