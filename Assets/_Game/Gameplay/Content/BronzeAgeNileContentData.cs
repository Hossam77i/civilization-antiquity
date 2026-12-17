using System;
using Game.Simulation.Strategy;

namespace Game.Gameplay.Content
{
    /// <summary>
    /// Populates authentic historical content for the Bronze Age Nile (c. 1250 BCE New Kingdom Egypt).
    /// Pure data initialization without modifying simulation logic.
    /// </summary>
    public static class BronzeAgeNileContentData
    {
        public static void Populate(ContentRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));

            // ==================== 0. TECHNOLOGIES ====================
            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_BRONZE_METALLURGY",
                Name = "Bronze Lost-Wax Casting & Alloying",
                HistoricalEra = "Bronze Age",
                ResearchCost = 120f,
                HistoricalDescription = "Alloying copper with tin at precise ratios producing resilient arsenical and classic bronze for tools and bladed weapons."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_BASIN_IRRIGATION",
                Name = "Basin Inundation Control & Sluice Gates",
                HistoricalEra = "Bronze Age",
                ResearchCost = 100f,
                HistoricalDescription = "Earthen dikes and sluice gates trapping silty Nile floodwaters across regional agricultural basins."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_HIEROGLYPHIC_ADMIN",
                Name = "Hieroglyphic Papyrus Administration",
                HistoricalEra = "Bronze Age",
                ResearchCost = 80f,
                HistoricalDescription = "Standardized administrative record-keeping on papyrus rolls for granary yields, labor conscription, and tax assessments."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_MUDBRICK_VAULTING",
                Name = "Vaulted Mudbrick Granaries",
                HistoricalEra = "Bronze Age",
                ResearchCost = 90f,
                HistoricalDescription = "Sun-dried Nile mudbrick construction enabling vaulted domed granaries resistant to rodents and seasonal damp."
            });

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_POTTERY_KILNS",
                Name = "Rotary Wheel-Thrown Pottery Kilns",
                HistoricalEra = "Bronze Age",
                ResearchCost = 75f,
                HistoricalDescription = "Rotary kick-wheels producing standardized conical vessels and amphorae for domestic storage and Mediterranean shipment."
            });

            var techShadoof = new HistoricalTechnologyDefinition
            {
                Id = "TECH_SHADOOF_IRRIGATION",
                Name = "Shadoof Water-Lifting Lever",
                HistoricalEra = "Bronze Age",
                ResearchCost = 85f,
                HistoricalDescription = "Levered pivot poles with bucket counterweights elevating river water to elevated terrace plots during low-Nile dry spells."
            };
            techShadoof.Prerequisites.Add("TECH_BASIN_IRRIGATION");
            registry.RegisterTechnology(techShadoof);

            var techAshlar = new HistoricalTechnologyDefinition
            {
                Id = "TECH_ASHLAR_MASONRY",
                Name = "Monumental Ashlar Stone Masonry",
                HistoricalEra = "Bronze Age",
                ResearchCost = 150f,
                HistoricalDescription = "Pounding and copper chiseling of Tura limestone and Aswan pink granite for monumental temple pylons and royal monuments."
            };
            techAshlar.Prerequisites.Add("TECH_BRONZE_METALLURGY");
            registry.RegisterTechnology(techAshlar);

            var techGalleys = new HistoricalTechnologyDefinition
            {
                Id = "TECH_MARITIME_GALLEYS",
                Name = "Cedar-Hulled Seagoing Galleys",
                HistoricalEra = "Bronze Age",
                ResearchCost = 110f,
                HistoricalDescription = "Papyrus river skiffs for domestic Nile shipping paired with mortise-and-tenon Byblos cedar hulls for Levantine trade."
            };
            techGalleys.Prerequisites.Add("TECH_BRONZE_METALLURGY");
            registry.RegisterTechnology(techGalleys);

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_COPPER_SMELTING",
                Name = "Malachite Shaft Mining & Furnace Smelting",
                HistoricalEra = "Bronze Age",
                ResearchCost = 95f,
                HistoricalDescription = "Furnaces driven by blowpipes and foot bellows reducing carbonate copper ores in the Eastern Desert and Sinai."
            });

            var techSothic = new HistoricalTechnologyDefinition
            {
                Id = "TECH_SOTHIC_CALENDAR",
                Name = "Sothic Astronomical Calendar & Nilometer",
                HistoricalEra = "Bronze Age",
                ResearchCost = 130f,
                HistoricalDescription = "Astronomical observation of Sirius heliacal rising calibrated against Nilometer flood markers to predict annual inundation."
            };
            techSothic.Prerequisites.Add("TECH_HIEROGLYPHIC_ADMIN");
            registry.RegisterTechnology(techSothic);

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_ROYAL_LINEN",
                Name = "Fine Royal Linen Weaving",
                HistoricalEra = "Bronze Age",
                ResearchCost = 80f,
                HistoricalDescription = "Processing Linum usitatissimum fibers into sheer royal byssus linen for royal garments, bandages, and maritime sailcloth."
            });

            var techChariot = new HistoricalTechnologyDefinition
            {
                Id = "TECH_SPOKED_WHEEL_CHARIOT",
                Name = "Composite Bow & Spoked War Chariot",
                HistoricalEra = "Bronze Age",
                ResearchCost = 160f,
                HistoricalDescription = "Horn, sinew, and wood laminated recurve bows paired with dual-horse light spoked fighting platforms for mobile warfare."
            };
            techChariot.Prerequisites.Add("TECH_BRONZE_METALLURGY");
            registry.RegisterTechnology(techChariot);

            var techAccounting = new HistoricalTechnologyDefinition
            {
                Id = "TECH_SCRIBAL_ACCOUNTING",
                Name = "Double Granary Scribal Auditing",
                HistoricalEra = "Bronze Age",
                ResearchCost = 85f,
                HistoricalDescription = "Clay jar seals, inventory ostraca, and scribal audit checks preventing administrative shrinkage across regional granaries."
            };
            techAccounting.Prerequisites.Add("TECH_HIEROGLYPHIC_ADMIN");
            registry.RegisterTechnology(techAccounting);

            var techFaience = new HistoricalTechnologyDefinition
            {
                Id = "TECH_FAIENCE_GOLD",
                Name = "Faience Glass & Gold Granulation",
                HistoricalEra = "Bronze Age",
                ResearchCost = 115f,
                HistoricalDescription = "Crushed quartz sintered with alkaline plant ash into turquoise-blue Egyptian faience charms and royal gold pectorals."
            };
            techFaience.Prerequisites.Add("TECH_COPPER_SMELTING");
            registry.RegisterTechnology(techFaience);

            var techScaleArmor = new HistoricalTechnologyDefinition
            {
                Id = "TECH_BRONZE_SCALE_ARMOR",
                Name = "Bronze Scale Armor & Khopesh Blade",
                HistoricalEra = "Bronze Age",
                ResearchCost = 140f,
                HistoricalDescription = "Interlocking cast bronze scales stitched to leather corselets paired with sickle-shaped cutting blades for line infantry."
            };
            techScaleArmor.Prerequisites.Add("TECH_BRONZE_METALLURGY");
            registry.RegisterTechnology(techScaleArmor);

            var techCuneiform = new HistoricalTechnologyDefinition
            {
                Id = "TECH_CUNEIFORM_DIPLOMACY",
                Name = "Akkadian Cuneiform International Diplomacy",
                HistoricalEra = "Bronze Age",
                ResearchCost = 125f,
                HistoricalDescription = "Scribes trained in Babylonian cuneiform script and diplomatic clay tablets corresponding with Amarna and Boghazkoy chancelleries."
            };
            techCuneiform.Prerequisites.Add("TECH_HIEROGLYPHIC_ADMIN");
            registry.RegisterTechnology(techCuneiform);

            var techGlassmaking = new HistoricalTechnologyDefinition
            {
                Id = "TECH_GLASSMAKING",
                Name = "Core-Formed Polychrome Glassmaking",
                HistoricalEra = "Bronze Age",
                ResearchCost = 135f,
                HistoricalDescription = "Winding molten colored glass threads around a removable mud core to fashion cobalt-blue cosmetic amphoriskoi for elite diplomacy."
            };
            techGlassmaking.Prerequisites.Add("TECH_FAIENCE_GOLD");
            registry.RegisterTechnology(techGlassmaking);

            registry.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_ASPHALT_MUMMIFICATION",
                Name = "Dead Sea Bitumen Embalming & Sacred Mummification",
                HistoricalEra = "Bronze Age",
                ResearchCost = 90f,
                HistoricalDescription = "Importation of Dead Sea natural asphalt to preserve royal remains, guaranteeing eternal life in the Field of Reeds."
            });

            var techMining = new HistoricalTechnologyDefinition
            {
                Id = "TECH_DEEP_GALLERY_MINING",
                Name = "Deep Vein Timber-Shored Gallery Mining",
                HistoricalEra = "Bronze Age",
                ResearchCost = 145f,
                HistoricalDescription = "Shoring fractured Sinai rock faces with imported timber to extract deep malachite and turquoise nodules safely."
            };
            techMining.Prerequisites.Add("TECH_COPPER_SMELTING");
            registry.RegisterTechnology(techMining);

            // ==================== 1. CROPS & LIVESTOCK ====================
            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_EMMER_WHEAT",
                Name = "Emmer Wheat (Triticum dicoccum)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 120,
                YieldMultiplier = 1.2f,
                DroughtTolerance = 0.45f,
                SiltDemand = 0.85f,
                NutritionalValuePerTon = 1100f,
                SecondaryProducts = "Chaff, Straw for Mudbricks"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_BARLEY",
                Name = "Six-Row Barley (Hordeum vulgare)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 100,
                YieldMultiplier = 1.35f,
                DroughtTolerance = 0.65f,
                SiltDemand = 0.60f,
                NutritionalValuePerTon = 1050f,
                SecondaryProducts = "Malt for Pharaonic Beer, Fodder"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_FLAX",
                Name = "Nile Flax (Linum usitatissimum)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 90,
                YieldMultiplier = 0.90f,
                DroughtTolerance = 0.40f,
                SiltDemand = 0.90f,
                NutritionalValuePerTon = 300f,
                SecondaryProducts = "Linen Fibers, Linseed Oil"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_DATE_PALM",
                Name = "Date Palm (Phoenix dactylifera)",
                HistoricalEra = "Bronze Age",
                ThermalDays = 180,
                YieldMultiplier = 1.1f,
                DroughtTolerance = 0.90f,
                SiltDemand = 0.30f,
                NutritionalValuePerTon = 1400f,
                SecondaryProducts = "Fronds for Baskets, Timber"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_ONION_GARLIC",
                Name = "White Onion & Garlic",
                HistoricalEra = "Bronze Age",
                ThermalDays = 80,
                YieldMultiplier = 0.85f,
                DroughtTolerance = 0.50f,
                SiltDemand = 0.70f,
                NutritionalValuePerTon = 500f,
                SecondaryProducts = "Medicinal Rations for Corvée Builders"
            });

            registry.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_LEGUMES",
                Name = "Lentils & Chickpeas",
                HistoricalEra = "Bronze Age",
                ThermalDays = 110,
                YieldMultiplier = 1.0f,
                DroughtTolerance = 0.55f,
                SiltDemand = 0.60f,
                NutritionalValuePerTon = 1250f,
                SecondaryProducts = "Soil Nitrogen Fixation"
            });

            // ==================== 2. MATERIALS ====================
            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_COPPER_ORE",
                Name = "Malachite Copper Ore",
                Category = "Ore",
                DensityKgM3 = 4000f,
                Durability = 0.60f,
                ExtractionMethod = "Shaft & Gallery Mining",
                PrimarySourceRegion = "Wadi Maghara & Timna (Sinai)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_TIN_INGOT",
                Name = "Cassiterite Tin Ingot",
                Category = "Metal",
                DensityKgM3 = 7300f,
                Durability = 0.50f,
                ExtractionMethod = "Maritime Import",
                PrimarySourceRegion = "Anatolian & Zagros Trade Corridors"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_BRONZE",
                Name = "Alloyed Pharaonic Bronze",
                Category = "RefinedAlloy",
                DensityKgM3 = 8800f,
                Durability = 0.85f,
                ExtractionMethod = "Crucible Smelting",
                PrimarySourceRegion = "Thebes Royal Foundries"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_GOLD_NUBIAN",
                Name = "Nubian Alluvial Gold & Electrum",
                Category = "PreciousMetal",
                DensityKgM3 = 19300f,
                Durability = 0.95f,
                ExtractionMethod = "Alluvial Washing & Vein Crushing",
                PrimarySourceRegion = "Wadi Allaqi & Kush (Nubia)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_SILVER",
                Name = "Refined Silver (Deben Standard)",
                Category = "PreciousMetal",
                DensityKgM3 = 10490f,
                Durability = 0.90f,
                ExtractionMethod = "Import & Cupellation",
                PrimarySourceRegion = "Levant & Anatolia"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_LIMESTONE_TURA",
                Name = "White Tura Limestone",
                Category = "Stone",
                DensityKgM3 = 2600f,
                Durability = 0.80f,
                ExtractionMethod = "Quarry Sled Extraction",
                PrimarySourceRegion = "Tura Hills (Memphis)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_SANDSTONE_GEBEL",
                Name = "Gebel el-Silsila Sandstone",
                Category = "Stone",
                DensityKgM3 = 2400f,
                Durability = 0.75f,
                ExtractionMethod = "Riverbank Quarrying",
                PrimarySourceRegion = "Gebel el-Silsila (Upper Egypt)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_CEDAR_TIMBER",
                Name = "Lebanese Cedar Timber",
                Category = "Wood",
                DensityKgM3 = 560f,
                Durability = 0.85f,
                ExtractionMethod = "Maritime Cargo Barges",
                PrimarySourceRegion = "Byblos (Levant)"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_PAPYRUS_REEDS",
                Name = "Nile Delta Papyrus Reeds",
                Category = "Organic",
                DensityKgM3 = 250f,
                Durability = 0.40f,
                ExtractionMethod = "Marsh Harvesting",
                PrimarySourceRegion = "Delta Marshes & Faiyum"
            });

            registry.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_OX_LEATHER",
                Name = "Tanned Ox & Gazelle Leather",
                Category = "Leather",
                DensityKgM3 = 900f,
                Durability = 0.65f,
                ExtractionMethod = "Tannery Pits",
                PrimarySourceRegion = "Valley Cattle Pastures"
            });

            // ==================== 3. WORKSHOPS ====================
            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_BRONZE_FOUNDRY",
                Name = "Royal Bronze Smeltery & Tool Foundry",
                PrimaryInputMaterial = "MAT_COPPER_ORE",
                SecondaryInputMaterial = "MAT_TIN_INGOT",
                OutputGood = "MAT_BRONZE",
                ThroughputTonsPerMonth = 2.5f,
                CapitalCostDeben = 75f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_POTTERY_KILN",
                Name = "Nile Silt Ceramic & Amphora Kiln",
                PrimaryInputMaterial = "River Silt Clay",
                SecondaryInputMaterial = "Straw Chaff",
                OutputGood = "Storage Amphorae & Grain Pots",
                ThroughputTonsPerMonth = 6.0f,
                CapitalCostDeben = 25f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_LINEN_WEAVING",
                Name = "Temple Linen Weaving Atelier",
                PrimaryInputMaterial = "CROP_FLAX",
                SecondaryInputMaterial = "Natron Wash",
                OutputGood = "Royal Fine Linen Tunics & Mummy Wraps",
                ThroughputTonsPerMonth = 1.5f,
                CapitalCostDeben = 40f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_MASONRY_YARD",
                Name = "Sandstone Monumental Masonry Yard",
                PrimaryInputMaterial = "MAT_SANDSTONE_GEBEL",
                SecondaryInputMaterial = "MAT_BRONZE",
                OutputGood = "Dressed Temple Pylon Ashlars",
                ThroughputTonsPerMonth = 15.0f,
                CapitalCostDeben = 60f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_SHIPBUILDING_BERTH",
                Name = "Nile Barge & Galley Shipwright Berth",
                PrimaryInputMaterial = "MAT_CEDAR_TIMBER",
                SecondaryInputMaterial = "MAT_PAPYRUS_REEDS",
                OutputGood = "Stone-Hauling River Barges & Patrol Galleys",
                ThroughputTonsPerMonth = 1.0f,
                CapitalCostDeben = 100f
            });

            registry.RegisterWorkshop(new HistoricalWorkshopDefinition
            {
                Id = "WS_BAKERY_BREWERY",
                Name = "Municipal Granary Bakery & Brewery",
                PrimaryInputMaterial = "CROP_EMMER_WHEAT",
                SecondaryInputMaterial = "CROP_BARLEY",
                OutputGood = "Daily Bread Loaves & Fermented Beer Rations",
                ThroughputTonsPerMonth = 20.0f,
                CapitalCostDeben = 30f
            });

            // ==================== 4. INSTITUTIONS ====================
            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_ROYAL_PALACE",
                Name = "Per-Aa (Great House) Royal Palace Administration",
                InstitutionType = "Monarchy",
                AuthorityDemand = 0.45f,
                MaintenanceDebenMonthly = 50f,
                LegitimacyBonus = 0.20f,
                AdministrativeReach = 0.95f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_AMUN_TEMPLE",
                Name = "Amun-Ra Priesthood at Karnak",
                InstitutionType = "Religious",
                AuthorityDemand = 0.35f,
                MaintenanceDebenMonthly = 35f,
                LegitimacyBonus = 0.15f,
                AdministrativeReach = 0.70f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_HOUSE_OF_LIFE",
                Name = "Per Ankh (House of Life) Scribal Academy",
                InstitutionType = "Scholarly",
                AuthorityDemand = 0.20f,
                MaintenanceDebenMonthly = 20f,
                LegitimacyBonus = 0.08f,
                AdministrativeReach = 0.85f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_DOUBLE_GRANARY",
                Name = "Overseer of the Double Granary",
                InstitutionType = "AgrarianFiscal",
                AuthorityDemand = 0.30f,
                MaintenanceDebenMonthly = 25f,
                LegitimacyBonus = 0.10f,
                AdministrativeReach = 0.90f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_VIZIER_COURT",
                Name = "High Court of the Southern Vizier",
                InstitutionType = "Judicial",
                AuthorityDemand = 0.25f,
                MaintenanceDebenMonthly = 30f,
                LegitimacyBonus = 0.12f,
                AdministrativeReach = 0.80f
            });

            registry.RegisterInstitution(new HistoricalInstitutionDefinition
            {
                Id = "INST_NOMARCH_CHANCELLERY",
                Name = "Provincial Nomarch Chancellery",
                InstitutionType = "Provincial",
                AuthorityDemand = 0.20f,
                MaintenanceDebenMonthly = 15f,
                LegitimacyBonus = 0.05f,
                AdministrativeReach = 0.60f
            });

            // ==================== 5. MILITARY UNITS ====================
            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_EGYPTIAN_SPEARMEN",
                Name = "Pharaonic Regular Spearmen & Axemen",
                Branch = "HeavyInfantry",
                ArmorLevel = 0.40f,
                CombatPower = 120f,
                FoodConsumptionDailyKg = 1.3f,
                EquipmentCostDeben = 15f,
                RangeMeters = 0f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_MEDJAY_ARCHERS",
                Name = "Nubian Medjay Composite Bow Archers",
                Branch = "RangedArchery",
                ArmorLevel = 0.20f,
                CombatPower = 140f,
                FoodConsumptionDailyKg = 1.1f,
                EquipmentCostDeben = 20f,
                RangeMeters = 160f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_ROYAL_CHARIOTRY",
                Name = "Royal Two-Horse Chariot Brigade",
                Branch = "Chariotry",
                ArmorLevel = 0.65f,
                CombatPower = 280f,
                FoodConsumptionDailyKg = 4.5f,
                EquipmentCostDeben = 85f,
                RangeMeters = 100f
            });

            registry.RegisterMilitaryUnit(new HistoricalMilitaryUnitDefinition
            {
                Id = "UNIT_SHARDANA_GUARDS",
                Name = "Shardana Sea Guard Bodyguards",
                Branch = "EliteShockInfantry",
                ArmorLevel = 0.70f,
                CombatPower = 190f,
                FoodConsumptionDailyKg = 1.5f,
                EquipmentCostDeben = 40f,
                RangeMeters = 0f
            });

            // ==================== 6. BUILDINGS & MONUMENTS ====================
            registry.RegisterBuilding(new HistoricalBuildingDefinition
            {
                Id = "BLD_CENTRAL_GRANARY",
                Name = "Royal Mudbrick Vaulted Granary Complex",
                Category = "Storage",
                ConstructionCostDeben = 60f,
                MaintenanceCostDeben = 1.5f,
                CivicCapacity = 2000f,
                PublicOrderBonus = 0.08f
            });

            registry.RegisterBuilding(new HistoricalBuildingDefinition
            {
                Id = "BLD_NILOMETER_BASIN",
                Name = "Elephantine Nilometer Well & Measuring Basin",
                Category = "Hydraulic",
                ConstructionCostDeben = 45f,
                MaintenanceCostDeben = 1.0f,
                CivicCapacity = 0f,
                PublicOrderBonus = 0.10f
            });

            registry.RegisterBuilding(new HistoricalBuildingDefinition
            {
                Id = "BLD_ROYAL_SCRIBAL_ACADEMY",
                Name = "Per-Ankh Royal Scribal Academy & Archives",
                Category = "Civic",
                ConstructionCostDeben = 90f,
                MaintenanceCostDeben = 2.5f,
                CivicCapacity = 300f,
                PublicOrderBonus = 0.12f
            });

            registry.RegisterBuilding(new HistoricalBuildingDefinition
            {
                Id = "BLD_SHADOW_CLOCK_OBSERVATORY",
                Name = "Shadow Clock & Astrological Terrace",
                Category = "Scientific",
                ConstructionCostDeben = 70f,
                MaintenanceCostDeben = 1.5f,
                CivicCapacity = 150f,
                PublicOrderBonus = 0.08f
            });

            registry.RegisterBuilding(new HistoricalBuildingDefinition
            {
                Id = "BLD_CHARIOT_ARSENAL",
                Name = "Pharaonic Chariot Works & Equine Stables",
                Category = "Military",
                ConstructionCostDeben = 110f,
                MaintenanceCostDeben = 3.5f,
                CivicCapacity = 400f,
                PublicOrderBonus = 0.10f
            });

            registry.RegisterBuilding(new HistoricalBuildingDefinition
            {
                Id = "BLD_MEDITERRANEAN_QUAY",
                Name = "Pelusiac Seagoing Quay & Customs House",
                Category = "Maritime",
                ConstructionCostDeben = 95f,
                MaintenanceCostDeben = 2.0f,
                CivicCapacity = 600f,
                PublicOrderBonus = 0.06f
            });

            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_KARNAK_HYPOSTYLE",
                Name = "Great Hypostyle Hall of Amun-Ra at Karnak",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 8000,
                WorkforceSize = 3500,
                PrestigeValue = 0.50f,
                HistoricalSignificance = "134 sandstone columns carved with scenes of Ramesses II dedicating spoils to Amun."
            });

            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_RAMESSEUM_MORTUARY",
                Name = "The Ramesseum: Memorial Temple of Eternity",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 6500,
                WorkforceSize = 2500,
                PrestigeValue = 0.40f,
                HistoricalSignificance = "Colossal seated granodiorite statues of Ramesses the Great overlooking Western Thebes."
            });

            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_ABU_SIMBEL",
                Name = "Great Rock Temples of Abu Simbel",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 9500,
                WorkforceSize = 4000,
                PrestigeValue = 0.55f,
                HistoricalSignificance = "Four colossal seated statues of Ramesses II carved directly into the living rock of the Second Cataract cliff face."
            });

            registry.RegisterMonument(new HistoricalMonumentDefinition
            {
                Id = "MON_LION_GATE_MYCENAE",
                Name = "Cyclopean Lion Gate & Citadel of Mycenae",
                HistoricalEra = "Bronze Age",
                StoneBlocksRequired = 5000,
                WorkforceSize = 2200,
                PrestigeValue = 0.45f,
                HistoricalSignificance = "Monumental limestone relief of two heraldic lionesses flanked by megalithic cyclopean stone ashlar bastions."
            });

            // ==================== 7. TRADE GOODS ====================
            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_NUBIAN_GOLD",
                Name = "Nubian Electrum & Raw Gold Dust",
                BaseDebenValue = 100f,
                BulkWeightKg = 10f,
                OriginRegion = "Nubia (Wawat)",
                DestinationDemand = "Thebes Royal Treasury"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_BYBLOS_CEDAR",
                Name = "Lebanese Cedar Beams",
                BaseDebenValue = 40f,
                BulkWeightKg = 500f,
                OriginRegion = "Byblos",
                DestinationDemand = "Nile Shipyards & Temple Doors"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_PUNT_MYRRH",
                Name = "Puntite Myrrh, Frankincense & Ebony",
                BaseDebenValue = 60f,
                BulkWeightKg = 25f,
                OriginRegion = "Land of Punt",
                DestinationDemand = "Karnak Temple Incense Altars"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_BADAKHSHAN_LAPIS",
                Name = "Afghan Badakhshan Deep Blue Lapis Lazuli",
                BaseDebenValue = 120f,
                BulkWeightKg = 15f,
                OriginRegion = "Bactria & Oxus Corridors",
                DestinationDemand = "Thebes Royal Jewelers & Gold Amulets"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_DEAD_SEA_BITUMEN",
                Name = "Dead Sea Natural Asphalt & Bitumen",
                BaseDebenValue = 35f,
                BulkWeightKg = 80f,
                OriginRegion = "Dead Sea Basin",
                DestinationDemand = "Per-Ankh Embalming Workshops"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_BALTIC_AMBER",
                Name = "Baltic Sunstone Amber Beads",
                BaseDebenValue = 75f,
                BulkWeightKg = 10f,
                OriginRegion = "Northern Trans-Balkan Amber Route",
                DestinationDemand = "Amun-Ra Temple Treasury"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_FAYUM_WINE",
                Name = "Fayum Oasis Vintage Amphorae",
                BaseDebenValue = 25f,
                BulkWeightKg = 60f,
                OriginRegion = "Fayum Oasis Basins",
                DestinationDemand = "Memphis & Levant Banquets"
            });

            registry.RegisterTradeGood(new HistoricalTradeGoodDefinition
            {
                Id = "TG_CYPRIOT_OXHIDE_INGOTS",
                Name = "Alashiya (Cyprus) Copper Oxhide Ingots",
                BaseDebenValue = 50f,
                BulkWeightKg = 30f,
                OriginRegion = "Alashiya (Cyprus)",
                DestinationDemand = "Delta Bronze Foundries"
            });

            // ==================== 8. HISTORICAL ACTORS ====================
            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_KEMET_THEBES",
                Name = "Kingdom of Kemet (19th Dynasty Pharaoh)",
                Archetype = "DivineMonarchy",
                CapitalName = "Thebes (Waset)",
                PrimaryCulture = "Kemetic",
                BaselinePersonality = StrategicPersonality.Balanced,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Upper & Lower Egypt",
                StrategicInterests = "Nile flood security, monumental mortuary complexes, Levant frontier defense",
                StartingPopulation = 25000,
                StartingTreasuryDeben = 5000f,
                StartingGranaryTons = 1500f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_MEMPHIS_DELTA",
                Name = "Memphite Lower Egypt Nomarchies",
                Archetype = "ProvincialNobility",
                CapitalName = "Memphis (Men-nefer)",
                PrimaryCulture = "LowerEgyptian",
                BaselinePersonality = StrategicPersonality.Agrarian,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Delta Branches",
                StrategicInterests = "Agricultural grain production, Mediterranean trade berths",
                StartingPopulation = 18000,
                StartingTreasuryDeben = 1200f,
                StartingGranaryTons = 1600f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_KUSH_NUBIA",
                Name = "Kingdom of Kush & Wawat Chiefdoms",
                Archetype = "TribalKingdom",
                CapitalName = "Kerma",
                PrimaryCulture = "Nubian",
                BaselinePersonality = StrategicPersonality.Militaristic,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Second Cataract & South",
                StrategicInterests = "Gold mining monopoly, cattle raiding, cataract frontier integrity",
                StartingPopulation = 12000,
                StartingTreasuryDeben = 1800f,
                StartingGranaryTons = 800f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_BYBLOS",
                Name = "Maritime Principality of Byblos (Gubla)",
                Archetype = "CommercialMaritimeCityState",
                CapitalName = "Byblos",
                PrimaryCulture = "CanaanitePhoenician",
                BaselinePersonality = StrategicPersonality.Mercantile,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Levant Coastline",
                StrategicInterests = "Cedar export monopoly, sea cargo transit, Egyptian alliance",
                StartingPopulation = 8000,
                StartingTreasuryDeben = 1400f,
                StartingGranaryTons = 600f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_UGARIT",
                Name = "Merchant Realm of Ugarit",
                Archetype = "CommercialCityState",
                CapitalName = "Ugarit (Ras Shamra)",
                PrimaryCulture = "Levantine",
                BaselinePersonality = StrategicPersonality.Mercantile,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Northern Syrian Coast",
                StrategicInterests = "Bronze trade clearinghouse, cuneiform alphabetic archives",
                StartingPopulation = 9000,
                StartingTreasuryDeben = 1600f,
                StartingGranaryTons = 700f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_HITTITE_EMPIRE",
                Name = "Hittite Empire (Land of Hatti)",
                Archetype = "ImperialMonarchy",
                CapitalName = "Hattusa",
                PrimaryCulture = "HittiteAnatolian",
                BaselinePersonality = StrategicPersonality.Expansionist,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Central Anatolia & Northern Syria",
                StrategicInterests = "Syrian hegemony, iron ore testing, treaty enforcement",
                StartingPopulation = 22000,
                StartingTreasuryDeben = 2200f,
                StartingGranaryTons = 1400f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_LIBU_TRIBES",
                Name = "Libu & Meshwesh Pastoral Confederations",
                Archetype = "NomadicConfederation",
                CapitalName = "Marmarica Camps",
                PrimaryCulture = "LibyanBerber",
                BaselinePersonality = StrategicPersonality.Opportunistic,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Western Desert Oases",
                StrategicInterests = "Cattle pasturage, Delta grain raids during drought",
                StartingPopulation = 6000,
                StartingTreasuryDeben = 300f,
                StartingGranaryTons = 350f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_MYCENAE_ACHAEA",
                Name = "Achaean Wanax Hegemony of Mycenae",
                Archetype = "FeudalPalatialState",
                CapitalName = "Mycenae (Golden Peloponnese)",
                PrimaryCulture = "MycenaeanGreek",
                BaselinePersonality = StrategicPersonality.Militaristic,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Aegean Basin & Peloponnese",
                StrategicInterests = "Linear B palatial taxation, warrior chariot raids, Aegean maritime dominance",
                StartingPopulation = 14000,
                StartingTreasuryDeben = 1500f,
                StartingGranaryTons = 900f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_MINOAN_CRETE",
                Name = "Minoan Maritime Commonwealth of Crete",
                Archetype = "Thalassocracy",
                CapitalName = "Knossos Palace",
                PrimaryCulture = "Minoan",
                BaselinePersonality = StrategicPersonality.Mercantile,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Crete & Cyclades Islands",
                StrategicInterests = "Maritime tin and olive oil transit, peaceful harbor sanctuaries, palatial storage",
                StartingPopulation = 11000,
                StartingTreasuryDeben = 2000f,
                StartingGranaryTons = 800f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_KASSITE_BABYLON",
                Name = "Kassite Dynasty of Babylon (Karduniash)",
                Archetype = "ImperialMonarchy",
                CapitalName = "Dur-Kurigalzu & Babylon",
                PrimaryCulture = "Babylonian",
                BaselinePersonality = StrategicPersonality.Balanced,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Mesopotamian Alluvial Plains",
                StrategicInterests = "Kudurru boundary charters, horse breeding, cuneiform diplomatic marriage alliances",
                StartingPopulation = 24000,
                StartingTreasuryDeben = 2800f,
                StartingGranaryTons = 1700f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_MIDDLE_ASSYRIA",
                Name = "Middle Assyrian Empire of Ashur",
                Archetype = "MilitaristicEmpire",
                CapitalName = "Ashur",
                PrimaryCulture = "Assyrian",
                BaselinePersonality = StrategicPersonality.Expansionist,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Upper Tigris Valley",
                StrategicInterests = "Iron metallurgy experimentation, deportation of vassals, territorial expansion",
                StartingPopulation = 19000,
                StartingTreasuryDeben = 2100f,
                StartingGranaryTons = 1200f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_MITANNI_HURRIAN",
                Name = "Kingdom of Mitanni & the Maryannu (Hanigalbat)",
                Archetype = "ChariotAristocracy",
                CapitalName = "Washukanni",
                PrimaryCulture = "HurrianMitanni",
                BaselinePersonality = StrategicPersonality.Opportunistic,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Khabur River Basin",
                StrategicInterests = "Chariot horse training treaties, northern Syrian buffer zone defense",
                StartingPopulation = 13000,
                StartingTreasuryDeben = 1300f,
                StartingGranaryTons = 950f
            });

            registry.RegisterActor(new HistoricalActorDefinition
            {
                ActorId = "ACTOR_SEA_PEOPLES_COALITION",
                Name = "Sea Peoples Mediterranean Raider Confederation",
                Archetype = "PiraticNomadicFleet",
                CapitalName = "Levantine Coast Beachheads",
                PrimaryCulture = "SeaPeoples",
                BaselinePersonality = StrategicPersonality.Militaristic,
                HistoricalEra = "Bronze Age",
                StartingTerritory = "Eastern Mediterranean Waters",
                StrategicInterests = "Coastal harbor plundering, Delta grain seizures, breaking bronze trade monopolies",
                StartingPopulation = 8000,
                StartingTreasuryDeben = 600f,
                StartingGranaryTons = 400f
            });

            // ==================== 9. CAUSAL HISTORICAL EVENTS ====================
            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_LOW_NILE_FLOOD",
                Title = "The Crisis of the Shallow Nilometer",
                HistoricalEra = "Bronze Age",
                MinYear = -1250,
                MaxYear = -1220,
                TriggerProbability = 0.20f,
                Description = "The Nilometer well at Elephantine registers a crest 4 cubits below the fertile baseline. Basin silt coverage shrinks.",
                FloodHeightDeltaCubits = -4.0f,
                GrainDamagePercent = 0.30f,
                TreasuryImpactDeben = 0f,
                DiscontentDelta = 0.15f,
                LegitimacyDelta = -0.08f,
                ChronicleNarrative = "Low Nile inundation constrained basin harvests; Pharaoh ordered emergency granary audits."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_LIBU_WESTERN_RAID",
                Title = "Libu Desert Incursions Across the Western Delta",
                HistoricalEra = "Bronze Age",
                MinYear = -1245,
                MaxYear = -1215,
                TriggerProbability = 0.18f,
                Description = "Drought in the Western Sahara pushes Libu pastoral clans toward the green pastures of the Canopic Delta branch.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0.05f,
                TreasuryImpactDeben = -100f,
                DiscontentDelta = 0.10f,
                LegitimacyDelta = -0.05f,
                ChronicleNarrative = "Frontier garrisons clashed with migrating Libu clans; Pharaoh reinforced western bastions."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_PUNT_EXPEDITION_RETURN",
                Title = "Triumphant Return of the Red Sea Punt Expedition",
                HistoricalEra = "Bronze Age",
                MinYear = -1248,
                MaxYear = -1225,
                TriggerProbability = 0.15f,
                Description = "Royal merchant galleys arrive at the Red Sea port laden with aromatic myrrh trees, live baboons, and pure electrum.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = 450f,
                DiscontentDelta = -0.08f,
                LegitimacyDelta = 0.12f,
                ChronicleNarrative = "The divine expedition to Punt returned safely with abundant incense and electrum for Amun."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_KADESH_PEACE_TREATY",
                Title = "The Silver Tablet Treaty of Eternal Brotherhood",
                HistoricalEra = "Bronze Age",
                MinYear = -1246,
                MaxYear = -1230,
                TriggerProbability = 0.25f,
                Description = "Envoys from Hattusa deliver the silver tablet treaty sealed by Great King Hattusili III, establishing permanent peace.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = -50f,
                DiscontentDelta = -0.12f,
                LegitimacyDelta = 0.15f,
                ChronicleNarrative = "Hatti and Kemet bound themselves in eternal brotherhood; Syrian border trade flourished."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_DEIR_EL_MEDINA_STRIKE",
                Title = "Artisans' Grain Protest at the Valley of the Kings",
                HistoricalEra = "Bronze Age",
                MinYear = -1235,
                MaxYear = -1210,
                TriggerProbability = 0.16f,
                Description = "Royal scribes fail to deliver monthly grain rations to tomb artisans at Deir el-Medina; workers cross into the temples chanting 'We are hungry!'.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = -80f,
                DiscontentDelta = 0.18f,
                LegitimacyDelta = -0.06f,
                ChronicleNarrative = "Tomb artisans struck over grain arrears; vizier dispatched emergency grain rations."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_SEA_PEOPLES_INVASION",
                Title = "The Great Sea Peoples Assault on the Delta",
                HistoricalEra = "Bronze Age",
                MinYear = -1215,
                MaxYear = -1175,
                TriggerProbability = 0.22f,
                Description = "War fleets of the Sherden, Weshesh, and Peleset attempt landings in the Nile mouths. Coastal markets disrupted.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0.10f,
                TreasuryImpactDeben = -150f,
                DiscontentDelta = 0.15f,
                LegitimacyDelta = -0.05f,
                ChronicleNarrative = "The Sea Peoples coalition attacked the mouths of the Nile; Pharaoh deployed war galleys and river archers to repel the invasion."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_CYPRIOT_COPPER_BOOM",
                Title = "Alashiya Maritime Copper Trade Boom",
                HistoricalEra = "Bronze Age",
                MinYear = -1250,
                MaxYear = -1210,
                TriggerProbability = 0.20f,
                Description = "Fleet of Canaanite cargo vessels arrives bearing hundreds of oxhide copper ingots from the mines of Alashiya.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = 350f,
                DiscontentDelta = -0.05f,
                LegitimacyDelta = 0.08f,
                ChronicleNarrative = "Alashiyan copper ingots flooded into Mediterranean ports, boosting bronze weapon casting and artisan output."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_AKHENATEN_HERESY_AFTERMATH",
                Title = "The Restoration Edicts of Tutankhamun & Horemheb",
                HistoricalEra = "Bronze Age",
                MinYear = -1250,
                MaxYear = -1230,
                TriggerProbability = 0.15f,
                Description = "Priests of Amun-Ra complete the dismantling of Amarna talatat blocks, reconsecrating the old gods with divine fanfare.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = -120f,
                DiscontentDelta = -0.10f,
                LegitimacyDelta = 0.18f,
                ChronicleNarrative = "The traditional temples of Amun, Ptah, and Re were lavishly re-endowed, securing divine favor across the Two Lands."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_ASSYRIAN_EXPANSION_THREAT",
                Title = "Rise of the Middle Assyrian Empire at Ashur",
                HistoricalEra = "Bronze Age",
                MinYear = -1245,
                MaxYear = -1205,
                TriggerProbability = 0.18f,
                Description = "King Tukulti-Ninurta I campaigns west toward the Euphrates, unsettling trade routes and prompting urgent diplomatic envoys.",
                FloodHeightDeltaCubits = 0f,
                GrainDamagePercent = 0f,
                TreasuryImpactDeben = -60f,
                DiscontentDelta = 0.06f,
                LegitimacyDelta = 0.04f,
                ChronicleNarrative = "Assyrian militarism shook the northern Levant; diplomatic gifts and cuneiform tablets were dispatched to secure borders."
            });

            registry.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVENT_NILOMETER_DROUGHT_CRISIS",
                Title = "The Great Multi-Year Nile Failure",
                HistoricalEra = "Bronze Age",
                MinYear = -1230,
                MaxYear = -1195,
                TriggerProbability = 0.16f,
                Description = "Prolonged low floods leave basin soils cracked and barren. Bread prices soar across the delta markets.",
                FloodHeightDeltaCubits = -5.0f,
                GrainDamagePercent = 0.35f,
                TreasuryImpactDeben = -200f,
                DiscontentDelta = 0.25f,
                LegitimacyDelta = -0.15f,
                ChronicleNarrative = "Catastrophic low Nile floods dried irrigation canals; emergency grain tithes were mobilized to prevent famine."
            });
        }
    }
}
