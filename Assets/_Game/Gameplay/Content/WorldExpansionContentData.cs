using System;
using Game.Simulation.Strategy;

namespace Game.Gameplay.Content
{
    /// <summary>
    /// Master content expansion registering historically verified civilizations, crops,
    /// materials, workshops, institutions, military units, monuments, trade goods,
    /// and causal events across the ancient Mediterranean, Near East, and Nile corridor.
    /// Strictly decouples data authoring from simulation mechanics.
    /// </summary>
    public static class WorldExpansionContentData
    {
        public static void Populate(ContentRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));

            // ==================== 0. EXPANDED TECHNOLOGIES ====================
            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_CUNEIFORM_TABLETS",
                Name = "Cuneiform Clay Tablet Archives & Diplomatic Postal Systems",
                HistoricalEra = "Bronze Age",
                ResearchCost = 110f,
                HistoricalDescription = "Standardized wedge-script stylus impressions on clay tablets enabling interstate diplomatic archives, postal relay couriers, and international treaties."
            });

            var techChariot = new HistoricalTechnologyDefinition
            {
                Id = "TECH_CHARIOT_ARCHERY_TACTICS",
                Name = "Chariot Mounted Archery Tactics",
                HistoricalEra = "Bronze Age",
                ResearchCost = 160f,
                HistoricalDescription = "Four- and six-spoke steam-bent wooden wheels paired with two-horse yokes, transforming warfare into high-speed mobile archery and javelin shock tactics."
            };
            techChariot.Prerequisites.Add("TECH_BRONZE_METALLURGY");
            registry.RegisterTechnology(techChariot);

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_TERRACE_VITICULTURE",
                Name = "Stone-Walled Hillside Terrace Viticulture",
                HistoricalEra = "Bronze Age",
                ResearchCost = 95f,
                HistoricalDescription = "Drystone retaining walls retaining soil moisture on Mediterranean hillsides for extensive grape vineyard cultivation and vintage wine production."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_OLIVE_CRUSHING_PRESS",
                Name = "Heavy Beam-and-Weight Olive Oil Press",
                HistoricalEra = "Bronze Age",
                ResearchCost = 90f,
                HistoricalDescription = "Large stone press beds and levered wooden beams extracting virgin and second-pressing olive oil for lamps, cosmetics, and food preservation."
            });

            var techIronBloom = new HistoricalTechnologyDefinition
            {
                Id = "TECH_BLOOMERY_IRON_SMELTING",
                Name = "Anatolian Bloomery Iron Smelting",
                HistoricalEra = "Late Bronze Age",
                ResearchCost = 190f,
                HistoricalDescription = "Natural draft and bellows-blown bloomery hearths reducing haematite iron ore into solid metallic sponge blooms, pioneering post-bronze toolmaking."
            };
            techIronBloom.Prerequisites.Add("TECH_BRONZE_METALLURGY");
            registry.RegisterTechnology(techIronBloom);

            var techCompositeBow = new HistoricalTechnologyDefinition
            {
                Id = "TECH_COMPOSITE_RECURVE_BOW",
                Name = "Laminated Horn & Sinew Composite Recurve Bow",
                HistoricalEra = "Bronze Age",
                ResearchCost = 130f,
                HistoricalDescription = "Animal sinew, horn strips, and seasoned wood laminated with fish glue, generating devastating draw weights exceeding 100 lbs for mounted archers."
            };
            registry.RegisterTechnology(techCompositeBow);

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_CANAL_LOCK_GATES",
                Name = "Alluvial Diversion Weirs & Levee Sluices",
                HistoricalEra = "Bronze Age",
                ResearchCost = 115f,
                HistoricalDescription = "Masonry and timber sluice regulators along the Euphrates and Tigris controlling high spring snowmelt floods and mitigating soil salinization."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_PURPLE_MUREX_DYE",
                Name = "Phoenician Tyrian Murex Snail Dye Extraction",
                HistoricalEra = "Bronze Age",
                ResearchCost = 105f,
                HistoricalDescription = "Processing millions of Bolinus brandaris predatory sea snails to produce light-fast, imperially coveted purple and indigo cloth dyes."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_CYLINDER_SEALS",
                Name = "Glyptic Hardstone Cylinder Seals",
                HistoricalEra = "Bronze Age",
                ResearchCost = 85f,
                HistoricalDescription = "Engraved lapis, hematite, and jasper cylinder seals rolled across damp clay contracts to authenticate property deeds, debts, and commercial consignments."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_KERMA_DEFFA_MASONRY",
                Name = "Nubian Monumental Western Deffa Mudbrick Architecture",
                HistoricalEra = "Bronze Age",
                ResearchCost = 125f,
                HistoricalDescription = "Massive multi-story solid mudbrick temple platforms rising over the Nile cataracts, anchoring ceremonial and trade dominance in Kush."
            });

            var techCyclopean = new HistoricalTechnologyDefinition
            {
                Id = "TECH_CYCLOPEAN_WALLS",
                Name = "Mycenaean Megalithic Cyclopean Citadel Masonry",
                HistoricalEra = "Bronze Age",
                ResearchCost = 140f,
                HistoricalDescription = "Enormous unworked limestone boulders fitted without mortar, shielding palatial megaron complexes and Lion Gate entry portals."
            };
            techCyclopean.Prerequisites.Add("TECH_BRONZE_METALLURGY");
            registry.RegisterTechnology(techCyclopean);

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_LINEAR_B_ADMIN",
                Name = "Mycenaean Linear B Syllabic Palatial Administration",
                HistoricalEra = "Bronze Age",
                ResearchCost = 100f,
                HistoricalDescription = "Early Greek syllabic script inscribed on leaf-shaped clay tablets recording palace grain rations, bronze allocations, and corvée rowers."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_MINOAN_FRESCO_PLASTER",
                Name = "Minoan Maritime Wet-Lime Fresco Artistry",
                HistoricalEra = "Bronze Age",
                ResearchCost = 90f,
                HistoricalDescription = "True buon fresco pigments applied to wet lime plaster, depicting marine life, saffron gatherers, and sacred bull-leaping rituals."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_GLASS_CORE_VESSELS",
                Name = "Core-Formed Polychrome Glass Vesseling",
                HistoricalEra = "Bronze Age",
                ResearchCost = 135f,
                HistoricalDescription = "Molten glass trailing around clay core mandrels creating vibrant striped unguent and perfume bottles for international royalty."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_CAMEL_CARAVAN_SADDLE",
                Name = "South Arabian Dromedary Camel Caravans",
                HistoricalEra = "Bronze Age",
                ResearchCost = 110f,
                HistoricalDescription = "Pack saddles on domesticated dromedary camels unlocking arid trans-Arabian incense routes from Dhofar and Hadramaut to the Mediterranean."
            });

            var techEquine = new HistoricalTechnologyDefinition
            {
                Id = "TECH_HORSE_EQUINE_BREEDING",
                Name = "Selective Warhorse Equine Husbandry & Kikkuli Training",
                HistoricalEra = "Bronze Age",
                ResearchCost = 150f,
                HistoricalDescription = "Rigorous interval conditioning and selective breeding of steppe horses documented in Hurrian horsemanship treatises for chariot teams."
            };
            techEquine.Prerequisites.Add("TECH_CHARIOT_ARCHERY_TACTICS");
            registry.RegisterTechnology(techEquine);

            // ==================== 1. EXPANDED CROPS & LIVESTOCK ====================
            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_OLIVES",
                Name = "Mediterranean Olive (Olea europaea)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 210,
                YieldMultiplier = 1.15f,
                DroughtTolerance = 0.95f,
                SiltDemand = 0.20f,
                NutritionalValuePerTon = 1800f,
                SecondaryProducts = "Virgin Lamp Oil, Olive Wood, Soap"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_GRAPES_WINE",
                Name = "Common Grapevine (Vitis vinifera)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 150,
                YieldMultiplier = 1.05f,
                DroughtTolerance = 0.70f,
                SiltDemand = 0.35f,
                NutritionalValuePerTon = 650f,
                SecondaryProducts = "Wine Amphorae, Vinegar, Dried Raisins"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_SESAME",
                Name = "Alluvial Sesame (Sesamum indicum)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 100,
                YieldMultiplier = 1.10f,
                DroughtTolerance = 0.80f,
                SiltDemand = 0.50f,
                NutritionalValuePerTon = 1600f,
                SecondaryProducts = "Cooking Oil, Oilcake Animal Fodder"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_PULSES_LENTILS",
                Name = "Highland Lentils (Lens culinaris)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 105,
                YieldMultiplier = 1.0f,
                DroughtTolerance = 0.75f,
                SiltDemand = 0.40f,
                NutritionalValuePerTon = 1350f,
                SecondaryProducts = "Soil Nitrogen Regeneration, Straw Fodder"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_ALLIUM_ONION_GARLIC",
                Name = "Garden Onions & Garlic (Allium cepa / sativum)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 90,
                YieldMultiplier = 1.25f,
                DroughtTolerance = 0.40f,
                SiltDemand = 0.80f,
                NutritionalValuePerTon = 450f,
                SecondaryProducts = "Antiseptic Medicine, Rations for Quarry Workers"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_BOVINE_CATTLE",
                Name = "African Longhorn & Zebu Cattle (Bos taurus)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 360,
                YieldMultiplier = 1.40f,
                DroughtTolerance = 0.60f,
                SiltDemand = 0.30f,
                NutritionalValuePerTon = 2200f,
                SecondaryProducts = "Heavy Plow Draft Power, Cowhide Leather, Milk"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_OVINE_SHEEP",
                Name = "Fat-Tailed Pastoral Sheep (Ovis aries)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 360,
                YieldMultiplier = 1.20f,
                DroughtTolerance = 0.85f,
                SiltDemand = 0.15f,
                NutritionalValuePerTon = 1750f,
                SecondaryProducts = "Spun Wool Fleece, Tallow Fat, Sheep Milk"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_CAPRINE_GOATS",
                Name = "Scrub & Mountain Goats (Capra hircus)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 360,
                YieldMultiplier = 1.10f,
                DroughtTolerance = 0.95f,
                SiltDemand = 0.10f,
                NutritionalValuePerTon = 1500f,
                SecondaryProducts = "Hard Cheese, Goatskin Waterskins, Hair Rope"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_EQUINE_HORSES",
                Name = "Near Eastern Hotblood Warhorses (Equus caballus)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 360,
                YieldMultiplier = 0.80f,
                DroughtTolerance = 0.70f,
                SiltDemand = 0.20f,
                NutritionalValuePerTon = 200f,
                SecondaryProducts = "Chariot Teams, High-Status Cavalry, Royal Gifts"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_PACK_DONKEYS",
                Name = "Nubian Wild & Pack Asses (Equus asinus)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 360,
                YieldMultiplier = 1.0f,
                DroughtTolerance = 0.95f,
                SiltDemand = 0.15f,
                NutritionalValuePerTon = 300f,
                SecondaryProducts = "Desert Caravan Transport, Grain Mill Turning"
            });

            // ==================== 2. EXPANDED MATERIALS ====================
            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_LAPIS_LAZULI",
                Name = "Badakhshan Deep-Blue Lapis Lazuli",
                Category = "PreciousGem",
                DensityKgM3 = 2800f,
                Durability = 0.75f,
                ExtractionMethod = "Mountain Open Pit Quarrying",
                PrimarySourceRegion = "Badakhshan (Trans-Zagros Silk Route)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_NUBIAN_IVORY",
                Name = "Upper Nile & Syrian Elephant Ivory",
                Category = "LuxuryAnimalProduct",
                DensityKgM3 = 1850f,
                Durability = 0.85f,
                ExtractionMethod = "Hunting & Tributary Tribute",
                PrimarySourceRegion = "Kush & Northern Orontes Valley"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_SALT_HALITE",
                Name = "Crystalline Rock Salt & Lagoon Halite",
                Category = "Mineral",
                DensityKgM3 = 2160f,
                Durability = 0.50f,
                ExtractionMethod = "Solar Pan Evaporation & Quarrying",
                PrimarySourceRegion = "Siwa Oasis & Pelusium Coastal Marshes"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_DEAD_SEA_BITUMEN",
                Name = "Dead Sea Liquid Asphalt & Bitumen",
                Category = "Hydrocarbon",
                DensityKgM3 = 1100f,
                Durability = 0.80f,
                ExtractionMethod = "Lake Surface Skimming & Shore Mining",
                PrimarySourceRegion = "Dead Sea Basin (Canaan)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_BLOOM_IRON",
                Name = "Sponge Iron Bloom Billet",
                Category = "Metal",
                DensityKgM3 = 7800f,
                Durability = 0.92f,
                ExtractionMethod = "Bloomery Furnace Reduction",
                PrimarySourceRegion = "Kizzuwatna & Central Anatolian Highlands"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_ASWAN_RED_GRANITE",
                Name = "Monumental Aswan Rose Granite",
                Category = "Stone",
                DensityKgM3 = 2750f,
                Durability = 0.98f,
                ExtractionMethod = "Dolerite Ball Pounding & Trench Burning",
                PrimarySourceRegion = "First Cataract (Elephantine)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_VOLCANIC_BASALT",
                Name = "Dense Black Volcanic Basalt",
                Category = "Stone",
                DensityKgM3 = 3000f,
                Durability = 0.95f,
                ExtractionMethod = "Surface Quarrying",
                PrimarySourceRegion = "Syro-Anatolian Plateau"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_TYRIAN_PURPLE",
                Name = "True Tyrian Imperial Murex Dye",
                Category = "PreciousExtract",
                DensityKgM3 = 1200f,
                Durability = 0.99f,
                ExtractionMethod = "Marine Snail Gland Fermentation",
                PrimarySourceRegion = "Tyre & Sidon (Phoenicia)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_CASSITERITE_TIN",
                Name = "High-Purity Cassiterite Ore",
                Category = "Ore",
                DensityKgM3 = 6900f,
                Durability = 0.55f,
                ExtractionMethod = "Stream Tin Panning & Shaft Digging",
                PrimarySourceRegion = "Taurus Mountains & Afghan High Passes"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_INCENSE_FRANKINCENSE",
                Name = "Sacred Dhofar Frankincense Resin",
                Category = "AromaticResin",
                DensityKgM3 = 1050f,
                Durability = 0.70f,
                ExtractionMethod = "Bark Tapping & Sun Drying",
                PrimarySourceRegion = "Land of Punt & South Arabian Hills"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_OBSIDIAN_ANATOLIAN",
                Name = "Vitreous Black Anatolian Obsidian",
                Category = "Mineral",
                DensityKgM3 = 2400f,
                Durability = 0.70f,
                ExtractionMethod = "Volcanic Seam Splitting",
                PrimarySourceRegion = "Cappadocia (Lake Van Region)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_TERRACOTTA_CLAY",
                Name = "Alluvial Riverbed Potters' Clay",
                Category = "Earth",
                DensityKgM3 = 1900f,
                Durability = 0.65f,
                ExtractionMethod = "Floodplain Pit Digging",
                PrimarySourceRegion = "Nile & Euphrates Silt Beds"
            });

            // ==================== 3. EXPANDED WORKSHOPS ====================
            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_CHARIOT_ARSENAL",
                Name = "Royal War Chariot Arsenal & Wheelwright Yard",
                PrimaryInputMaterial = "MAT_CEDAR_TIMBER",
                SecondaryInputMaterial = "MAT_BRONZE",
                OutputGood = "ChariotsComposite",
                ThroughputTonsPerMonth = 1.2f,
                CapitalCostDeben = 180f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_OLIVE_OIL_PRESS",
                Name = "Lever-Beam Olive Oil Presshouse",
                PrimaryInputMaterial = "CROP_OLIVES",
                SecondaryInputMaterial = "MAT_TERRACOTTA_CLAY",
                OutputGood = "OliveOil",
                ThroughputTonsPerMonth = 4.5f,
                CapitalCostDeben = 75f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_WINERY_PRESS",
                Name = "Treading Vat & Amphora Winery",
                PrimaryInputMaterial = "CROP_GRAPES_WINE",
                SecondaryInputMaterial = "MAT_TERRACOTTA_CLAY",
                OutputGood = "Wine",
                ThroughputTonsPerMonth = 5.0f,
                CapitalCostDeben = 80f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_IRON_BLOOMERY",
                Name = "Bellows Bloomery Iron Smelter",
                PrimaryInputMaterial = "MAT_BLOOM_IRON",
                SecondaryInputMaterial = "MAT_SANDSTONE_GEBEL",
                OutputGood = "IronWeapons",
                ThroughputTonsPerMonth = 1.0f,
                CapitalCostDeben = 160f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_SCRIBAL_SCRIPTORTIUM",
                Name = "House of Life Scribal Academy & Clay Tablet Kiln",
                PrimaryInputMaterial = "MAT_PAPYRUS_REEDS",
                SecondaryInputMaterial = "MAT_TERRACOTTA_CLAY",
                OutputGood = "Pottery",
                ThroughputTonsPerMonth = 2.5f,
                CapitalCostDeben = 90f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_GLASS_ATELIER",
                Name = "Royal Polychrome Core-Glass Atelier",
                PrimaryInputMaterial = "MAT_TERRACOTTA_CLAY",
                SecondaryInputMaterial = "MAT_COPPER_ORE",
                OutputGood = "GlassVessels",
                ThroughputTonsPerMonth = 0.8f,
                CapitalCostDeben = 120f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_MUREX_DYE_WORKS",
                Name = "Tyrian Purple Dye Vat & Snail Basin",
                PrimaryInputMaterial = "MAT_TYRIAN_PURPLE",
                SecondaryInputMaterial = "MAT_SALT_HALITE",
                OutputGood = "LinenTextiles",
                ThroughputTonsPerMonth = 1.5f,
                CapitalCostDeben = 140f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_LEATHER_TANNERY",
                Name = "Acacia Bark Hide Tannery & Cordage Yard",
                PrimaryInputMaterial = "CROP_BOVINE_CATTLE",
                SecondaryInputMaterial = "MAT_SALT_HALITE",
                OutputGood = "HidesLeather",
                ThroughputTonsPerMonth = 3.0f,
                CapitalCostDeben = 65f
            });

            // ==================== 4. EXPANDED INSTITUTIONS ====================
            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_BABYLONIAN_JUDGES",
                Name = "Babylonian Royal Judicial Assembly of Elders",
                InstitutionType = "JudicialCharter",
                AuthorityDemand = 0.35f,
                MaintenanceDebenMonthly = 14f,
                LegitimacyBonus = 0.08f,
                AdministrativeReach = 0.85f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_HITTITE_PANKUS",
                Name = "Hittite Assembly of Warrior Nobles (Panku)",
                InstitutionType = "MilitaryNobleCouncil",
                AuthorityDemand = 0.40f,
                MaintenanceDebenMonthly = 16f,
                LegitimacyBonus = 0.09f,
                AdministrativeReach = 0.75f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_TYRIAN_MERCHANT_BOARD",
                Name = "Tyrian Merchant Syndicate & Shipmaster Guild",
                InstitutionType = "CommercialSyndicate",
                AuthorityDemand = 0.25f,
                MaintenanceDebenMonthly = 12f,
                LegitimacyBonus = 0.06f,
                AdministrativeReach = 0.90f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_MYCENAEAN_WANAX_COURT",
                Name = "Achaean Wanax Megaron & Lawagetas Chancellery",
                InstitutionType = "PalatialFeudal",
                AuthorityDemand = 0.45f,
                MaintenanceDebenMonthly = 18f,
                LegitimacyBonus = 0.10f,
                AdministrativeReach = 0.80f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_MINOAN_HARBOR_BOARD",
                Name = "Knossos Thalassocracy Port & Sanctuary Board",
                InstitutionType = "MaritimeTheocratic",
                AuthorityDemand = 0.30f,
                MaintenanceDebenMonthly = 15f,
                LegitimacyBonus = 0.07f,
                AdministrativeReach = 0.88f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_KUSHITE_ROYAL_COUNCIL",
                Name = "Kerma Royal Elders & Queen Mother Council",
                InstitutionType = "TribalDynastic",
                AuthorityDemand = 0.35f,
                MaintenanceDebenMonthly = 11f,
                LegitimacyBonus = 0.08f,
                AdministrativeReach = 0.70f
            });

            // ==================== 5. EXPANDED MILITARY UNITS ====================
            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_HITTITE_HEAVY_CHARIOT",
                Name = "Hittite Three-Man Heavy Battle Chariot",
                Branch = "Chariotry",
                ArmorLevel = 0.65f,
                CombatPower = 280f,
                FoodConsumptionDailyKg = 4.5f,
                EquipmentCostDeben = 75f,
                RangeMeters = 30f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_SHERDEN_SWORDSMEN",
                Name = "Sherden Sea Peoples Horned-Helmet Marines",
                Branch = "ShockInfantry",
                ArmorLevel = 0.55f,
                CombatPower = 220f,
                FoodConsumptionDailyKg = 1.4f,
                EquipmentCostDeben = 40f,
                RangeMeters = 0f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_NUBIAN_LONGBOWMEN",
                Name = "Ta-Seti Nubian Longbow Archers",
                Branch = "Archery",
                ArmorLevel = 0.20f,
                CombatPower = 185f,
                FoodConsumptionDailyKg = 1.1f,
                EquipmentCostDeben = 30f,
                RangeMeters = 180f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_BABYLONIAN_LEVIES",
                Name = "Babylonian Bronze-Point Canal Levy Spearmen",
                Branch = "Infantry",
                ArmorLevel = 0.35f,
                CombatPower = 130f,
                FoodConsumptionDailyKg = 1.2f,
                EquipmentCostDeben = 22f,
                RangeMeters = 0f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_MYCENAEAN_DOPRATOI",
                Name = "Mycenaean Boar-Tusk Dendra Armored Spearmen",
                Branch = "HeavyInfantry",
                ArmorLevel = 0.75f,
                CombatPower = 250f,
                FoodConsumptionDailyKg = 1.5f,
                EquipmentCostDeben = 60f,
                RangeMeters = 0f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_CANAANITE_CHARIOT_RETINUE",
                Name = "Canaanite Maryannu Noble Charioteers",
                Branch = "Chariotry",
                ArmorLevel = 0.50f,
                CombatPower = 240f,
                FoodConsumptionDailyKg = 4.0f,
                EquipmentCostDeben = 65f,
                RangeMeters = 40f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_LIBYAN_JAVELIN_RAIDERS",
                Name = "Libu Desert Skirmishers & Javelinmen",
                Branch = "LightInfantry",
                ArmorLevel = 0.15f,
                CombatPower = 140f,
                FoodConsumptionDailyKg = 1.0f,
                EquipmentCostDeben = 18f,
                RangeMeters = 45f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_ASSYRIAN_IRON_SHOCK",
                Name = "Middle Assyrian Iron-Tipped Vanguard Lancers",
                Branch = "HeavyShock",
                ArmorLevel = 0.70f,
                CombatPower = 270f,
                FoodConsumptionDailyKg = 1.6f,
                EquipmentCostDeben = 55f,
                RangeMeters = 0f
            });

            // ==================== 6. EXPANDED MONUMENTS & WONDERS ====================
            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_HATTUSA_LION_GATE",
                Name = "Lion Gate Citadel Fortress of Hattusa",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 8000,
                WorkforceSize = 3500,
                PrestigeValue = 0.40f,
                HistoricalSignificance = "Massive cyclopean fortress gateway with guardian lion sculptures shielding the Anatolian capital of the Hittite Empire."
            });

            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_MYCENAE_CYCLOPEAN_WALLS",
                Name = "Lion Gate & Cyclopean Citadel of Mycenae",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 6500,
                WorkforceSize = 2800,
                PrestigeValue = 0.38f,
                HistoricalSignificance = "Megalithic citadel commanding the Argive plain, immortalizing the Homeric Wanax golden hegemony in Greece."
            });

            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_BABYLON_ESAGILA",
                Name = "Great Esagila Temple Precinct & Ziggurat of Marduk",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 12000,
                WorkforceSize = 6000,
                PrestigeValue = 0.50f,
                HistoricalSignificance = "Vast baked-brick temple complex rising over Babylon, housing the divine cult image of Marduk and state archives."
            });

            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_KNOSSOS_LABYRINTH_PALACE",
                Name = "Great Minoan Labyrinth Palace of Knossos",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 9000,
                WorkforceSize = 4000,
                PrestigeValue = 0.45f,
                HistoricalSignificance = "Multi-story palatial sanctuary on Crete with central theatrical court, lightwells, and extensive pithoi oil magazines."
            });

            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_KERMA_WESTERN_DEFFA",
                Name = "Western Deffa Mudbrick Tower Temple of Kush",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 7500,
                WorkforceSize = 3200,
                PrestigeValue = 0.42f,
                HistoricalSignificance = "Colossal solid mudbrick temple monument towering over the Third Cataract, projecting Nubian sovereign majesty."
            });

            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_UGARIT_ROYAL_ARCHIVE",
                Name = "Royal Diplomatic Tablet Archives of Ugarit",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 4000,
                WorkforceSize = 1800,
                PrestigeValue = 0.35f,
                HistoricalSignificance = "Stone palatial library housing international cuneiform diplomatic treaties in Akkadian, Hurrian, and Ugaritic alphabetic script."
            });

            // ==================== 7. EXPANDED TRADE GOODS ====================
            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_DILMUN_PEARLS",
                Name = "Dilmun Natural Gulf Pearls",
                BaseDebenValue = 45f,
                BulkWeightKg = 15f,
                OriginRegion = "Persian Gulf Coastline",
                DestinationDemand = "Mesopotamian Palaces"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_TYRIAN_PURPLE_ROBES",
                Name = "Murex-Dyed Royal Purple Linen",
                BaseDebenValue = 65f,
                BulkWeightKg = 10f,
                OriginRegion = "Phoenician Coastline",
                DestinationDemand = "Mesopotamia & Anatolia"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_DEAD_SEA_ASPHALT",
                Name = "Solidified Dead Sea Pitch Bitumen",
                BaseDebenValue = 18f,
                BulkWeightKg = 40f,
                OriginRegion = "Dead Sea Rift Valley",
                DestinationDemand = "Nile Delta Shipwrights"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_KUSHITE_IVORY_TUSKS",
                Name = "Elephant Ivory Tusks",
                BaseDebenValue = 55f,
                BulkWeightKg = 30f,
                OriginRegion = "Upper Nile & Kush",
                DestinationDemand = "Aegean Palaces"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_ANATOLIAN_BLOOM_IRON",
                Name = "Forged Iron Ingot Billet",
                BaseDebenValue = 35f,
                BulkWeightKg = 25f,
                OriginRegion = "Central Anatolia (Hatti)",
                DestinationDemand = "Egypt & Babylonia"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_DHOFAR_FRANKINCENSE",
                Name = "Aromatic Frankincense Gum",
                BaseDebenValue = 28f,
                BulkWeightKg = 20f,
                OriginRegion = "Southern Arabia & Punt",
                DestinationDemand = "Near East Temples"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_AEGEAN_OLIVE_AMPHORAE",
                Name = "Cold-Pressed Olive Oil Amphora",
                BaseDebenValue = 14f,
                BulkWeightKg = 35f,
                OriginRegion = "Crete & Peloponnese",
                DestinationDemand = "Nile Valley"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_ANATOLIAN_SILVER_BARS",
                Name = "Refined Anatolian Silver Bars",
                BaseDebenValue = 30f,
                BulkWeightKg = 30f,
                OriginRegion = "Taurus Mountains & Kanesh",
                DestinationDemand = "International Accounts"
            });

            // ==================== 8. EXPANDED HISTORICAL ACTORS ====================
            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_KERMA_KUSH",
                Name = "Kingdom of Kush at Kerma",
                Archetype = "CataractMonarchy",
                CapitalName = "Kerma (Dongola Reach)",
                PrimaryCulture = "KushiteNubian",
                BaselinePersonality = StrategicPersonality.Balanced,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Upper Nile Cataracts",
                StrategicInterests = "Gold panning corridors, cataract trade tolls, cattle wealth",
                StartingPopulation = 16000,
                StartingTreasuryDeben = 2400f,
                StartingGranaryTons = 1100f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_TYRE_PHOENICIA",
                Name = "Merchant Island Commonwealth of Tyre",
                Archetype = "CommercialMaritimeCityState",
                CapitalName = "Tyre (Sur)",
                PrimaryCulture = "Phoenician",
                BaselinePersonality = StrategicPersonality.Mercantile,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Southern Phoenician Coast",
                StrategicInterests = "Murex purple monopoly, deep-sea caravel galleys, Mediterranean colonies",
                StartingPopulation = 10000,
                StartingTreasuryDeben = 3200f,
                StartingGranaryTons = 650f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_HAZOR_CANAAN",
                Name = "Royal Canaanite Citadel of Hazor",
                Archetype = "FeudalCityState",
                CapitalName = "Hazor (Great Tel)",
                PrimaryCulture = "Canaanite",
                BaselinePersonality = StrategicPersonality.Defensive,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Galilee Inland Basin",
                StrategicInterests = "Caravan tolls, inland grain markets, chariot defensive garrisons",
                StartingPopulation = 12000,
                StartingTreasuryDeben = 1700f,
                StartingGranaryTons = 900f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_ARZAWA_LUWIAN",
                Name = "Luwian Confederation of Arzawa",
                Archetype = "TribalDynasticConfederation",
                CapitalName = "Apasa (Ephesus)",
                PrimaryCulture = "LuwianAnatolian",
                BaselinePersonality = StrategicPersonality.Opportunistic,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Western Anatolian Coast & River Valleys",
                StrategicInterests = "Aegean maritime raids, resisting Hittite vassalage, silver trade",
                StartingPopulation = 15000,
                StartingTreasuryDeben = 1400f,
                StartingGranaryTons = 950f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_AMURRU_KINGDOM",
                Name = "Principality of Amurru",
                Archetype = "BufferPrincipality",
                CapitalName = "Simyra",
                PrimaryCulture = "AmoriteLevantine",
                BaselinePersonality = StrategicPersonality.Opportunistic,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Orontes-Mediterranean Gap",
                StrategicInterests = "Playing Egypt against Hatti, timber tolls, Habiru mercenary alliances",
                StartingPopulation = 7500,
                StartingTreasuryDeben = 1100f,
                StartingGranaryTons = 550f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_KIZZUWATNA",
                Name = "Kingdom of Kizzuwatna (Cilicia)",
                Archetype = "MetallurgicalMonarchy",
                CapitalName = "Kummanni",
                PrimaryCulture = "HurroHittite",
                BaselinePersonality = StrategicPersonality.Balanced,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Taurus Passes & Cilician Plain",
                StrategicInterests = "Iron bloomery secrecy, sacred temple cults, mineral export treaties",
                StartingPopulation = 11000,
                StartingTreasuryDeben = 1900f,
                StartingGranaryTons = 800f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_PUNT_LAND",
                Name = "Sacred Sovereign Realm of Punt",
                Archetype = "CoastalTheocraticChiefdom",
                CapitalName = "Punt Red Sea Port",
                PrimaryCulture = "EastAfricanPunt",
                BaselinePersonality = StrategicPersonality.Mercantile,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Southern Red Sea & Horn of Africa",
                StrategicInterests = "Incense resin barter, live myrrh tree exports, electrum trade",
                StartingPopulation = 9000,
                StartingTreasuryDeben = 2500f,
                StartingGranaryTons = 500f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_CYPRUS_ALASHIYA",
                Name = "Copper Kingdom of Alashiya (Cyprus)",
                Archetype = "MiningMaritimeState",
                CapitalName = "Enkomi",
                PrimaryCulture = "CypriotAlashiyan",
                BaselinePersonality = StrategicPersonality.Mercantile,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Island of Cyprus",
                StrategicInterests = "Copper oxhide ingot exports, Aegean shipping hub, non-alignment",
                StartingPopulation = 13000,
                StartingTreasuryDeben = 3500f,
                StartingGranaryTons = 750f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_ELAM_SUSA",
                Name = "Kingdom of Elam & Anshan",
                Archetype = "HighlandMonarchy",
                CapitalName = "Susa",
                PrimaryCulture = "Elamite",
                BaselinePersonality = StrategicPersonality.Militaristic,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Zagros Foothills & Khuzestan",
                StrategicInterests = "Lapis and tin transit taxes, Mesopotamian border raids, ziggurat expansion",
                StartingPopulation = 18000,
                StartingTreasuryDeben = 2200f,
                StartingGranaryTons = 1300f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_DILMUN_GULF",
                Name = "Trading Commonwealth of Dilmun (Bahrain)",
                Archetype = "EntrepôtHarbor",
                CapitalName = "Qal'at al-Bahrain",
                PrimaryCulture = "GulfMaritime",
                BaselinePersonality = StrategicPersonality.Mercantile,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Persian Gulf Island & Oasis Belt",
                StrategicInterests = "Freshwater springs, Gulf pearl fishing, transshipment of Indus carnelian and copper",
                StartingPopulation = 7000,
                StartingTreasuryDeben = 2100f,
                StartingGranaryTons = 400f
            });

            // ==================== 9. EXPANDED CAUSAL HISTORICAL EVENTS ====================
            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_TIN_ROUTE_DISRUPTION",
                Title = "Severance of the Eastern Zagros Tin Corridors",
                HistoricalEra = "Bronze Age",
                MinYear = -1230,
                MaxYear = -1180,
                TriggerProbability = 0.22f,
                Description = "Highland nomadic insurrections cut camel caravans carrying Afghan cassiterite tin; bronze weaponsmithing costs double.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = -180f,
                DiscontentDelta = 0.12f,
                LegitimacyDelta = -0.05f,
                ChronicleNarrative = "The Zagros tin route was severed; bronze foundries idle as smiths scour markets for copper and scrap."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_BRONZE_AGE_MEGA_DROUGHT",
                Title = "The 300-Year Eastern Mediterranean Megadrought",
                HistoricalEra = "Bronze Age",
                MinYear = -1210,
                MaxYear = -1170,
                TriggerProbability = 0.25f,
                Description = "Pollen records show severe precipitation failure from Greece to Syria. Grain yields fall 40% across coastal tel cities.",
                FloodHeightDeltaCubits = -3.5f,
                GrainDamagePercent = 0.35f,
                TreasuryImpactDeben = -250f,
                DiscontentDelta = 0.22f,
                LegitimacyDelta = -0.12f,
                ChronicleNarrative = "A multi-decade megadrought dried rain-fed wheat fields; starving populations migrated toward river deltas."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_SEA_PEOPLES_SECOND_WAVE",
                Title = "The Cataclysmic Sea Peoples Maritime Incursion",
                HistoricalEra = "Bronze Age",
                MinYear = -1190,
                MaxYear = -1175,
                TriggerProbability = 0.30f,
                Description = "United war flotillas of Peleset, Denyen, and Tjekker lay waste to Ugarit and Cyprus before bearing down on the Nile Delta.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0.15f,
                TreasuryImpactDeben = -300f,
                DiscontentDelta = 0.20f,
                LegitimacyDelta = -0.10f,
                ChronicleNarrative = "Sea Peoples battle armadas overwhelmed northern coastal harbors; Pharaoh fortified the delta river mouths with archer galleys."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_NUBIAN_CATARACT_REBELLION",
                Title = "Uprising at the Gold Mines of Wadi Allaqi",
                HistoricalEra = "Bronze Age",
                MinYear = -1240,
                MaxYear = -1200,
                TriggerProbability = 0.18f,
                Description = "Nomadic desert Medjay and Kushite miners refuse labor levies at the southern gold vein quarries, halting bullion delivery.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = -220f,
                DiscontentDelta = 0.10f,
                LegitimacyDelta = -0.06f,
                ChronicleNarrative = "Rebellion flared at the Nubian gold washings; Pharaoh dispatched chariot archers and grain concessions to restore order."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_EUPHRATES_LEVEE_BREACH",
                Title = "Catastrophic Spring Flood of the Euphrates",
                HistoricalEra = "Bronze Age",
                MinYear = -1245,
                MaxYear = -1205,
                TriggerProbability = 0.17f,
                Description = "Early Anatolian snowmelt causes the Euphrates to overflow its earthen levees, drowning unharvested wheat fields in Babylonia.",
                FloodHeightDeltaCubits = 2.0f,
                GrainDamagePercent = 0.25f,
                TreasuryImpactDeben = -140f,
                DiscontentDelta = 0.14f,
                LegitimacyDelta = -0.08f,
                ChronicleNarrative = "The Euphrates burst its mud levees in spring; mudbrick towns were flooded and emergency canal repairs commanded."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_ANATOLIAN_IRON_REVELATION",
                Title = "Kizzuwatna Master Blacksmiths Reveal Tempered Iron",
                HistoricalEra = "Bronze Age",
                MinYear = -1235,
                MaxYear = -1190,
                TriggerProbability = 0.20f,
                Description = "Hittite vassal smiths in the Taurus mountains deliver swords of carburized bloomery iron, initiating the transition from bronze.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = 180f,
                DiscontentDelta = -0.05f,
                LegitimacyDelta = 0.10f,
                ChronicleNarrative = "Tempered bloomery iron weapons were presented to the royal armory; military commanders praised their sharpness and endurance."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_MINOAN_THALASSOCRACY_FESTIVAL",
                Title = "The Great Maritime Festival of Knossos",
                HistoricalEra = "Bronze Age",
                MinYear = -1250,
                MaxYear = -1215,
                TriggerProbability = 0.15f,
                Description = "Island flotillas from across the Cyclades arrive at Crete laden with oil and wine to celebrate the sacred bull-leaping rites.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = 220f,
                DiscontentDelta = -0.08f,
                LegitimacyDelta = 0.12f,
                ChronicleNarrative = "Aegean island envoys gathered at Knossos for sacred maritime games; merchant contracts were renewed with honor."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_MYCENAE_WANAX_EXPEDITION",
                Title = "Mycenaean Sea Raid on the Anatolian Coast",
                HistoricalEra = "Bronze Age",
                MinYear = -1230,
                MaxYear = -1195,
                TriggerProbability = 0.19f,
                Description = "Achaean war galleys led by the Wanax of Mycenae raid coastal Luwian harbors, seizing bronze cauldrons and captive weavers.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = 260f,
                DiscontentDelta = -0.04f,
                LegitimacyDelta = 0.08f,
                ChronicleNarrative = "Achaean warriors raided the eastern Aegean shores; rich spoils of bronze and textiles were dedicated at the citadel."
            });
        }
    }
}
