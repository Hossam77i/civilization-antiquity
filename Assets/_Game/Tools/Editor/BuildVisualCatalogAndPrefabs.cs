using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Presentation.UnityRuntime;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Tools.Editor
{
    public static class BuildVisualCatalogAndPrefabs
    {
        private const string PrefabRoot = "Assets/Prefabs";
        private const string MatRoot = "Assets/Materials";
        private const string AnimRoot = "Assets/Animations";
        private const string CatalogAssetPath = "Assets/Resources/VisualAssetCatalog.asset";

        [MenuItem("Civilization/Rebuild Visual Asset Catalog & Prefabs")]
        public static void RunBuild()
        {
            EnsureDir("Assets/Resources");
            EnsureDir(MatRoot);
            EnsureDir(AnimRoot);
            EnsureDir(PrefabRoot);
            EnsureDir(PrefabRoot + "/Buildings");
            EnsureDir(PrefabRoot + "/Environment");
            EnsureDir(PrefabRoot + "/Agriculture");
            EnsureDir(PrefabRoot + "/Vehicles");
            EnsureDir(PrefabRoot + "/Props");
            EnsureDir(PrefabRoot + "/Characters");

            ConfigureKenneyUiSprites();

            var catalog = AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<VisualAssetCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            BuildMaterials(catalog);

            var maleCtrl = BuildCitizenAnimator("CitizenMale.controller",
                "Assets/Characters/Quaternius/CitizenMale_Linen.fbx",
                "HumanArmature|Man_Idle", "HumanArmature|Man_Walk", "HumanArmature|Man_Punch", "HumanArmature|Man_Run");
            var femaleCtrl = BuildCitizenAnimator("CitizenFemale.controller",
                "Assets/Characters/Quaternius/CitizenFemale_Dress.fbx",
                "HumanArmature|Female_Idle", "HumanArmature|Female_Walk", "HumanArmature|Female_Clapping", "HumanArmature|Female_Run");
            var oxCtrl = BuildCitizenAnimator("AnimalOx.controller",
                "Assets/Characters/Quaternius/Animal_Ox.fbx",
                "Armature|Idle", "Armature|WalkSlow", "Armature|Idle", "Armature|Run");
            var horseCtrl = BuildCitizenAnimator("AnimalHorse.controller",
                "Assets/Characters/Quaternius/Animal_Horse.fbx",
                "Armature|Idle", "Armature|Walk", "Armature|Idle", "Armature|Run");
            var sheepCtrl = BuildCitizenAnimator("AnimalSheep.controller",
                "Assets/Characters/Quaternius/Animal_Sheep.fbx",
                "Armature|Idle", "Armature|Jump", "Armature|Idle", "Armature|Jump");

            // Monuments & Buildings — normalized to exact historical Bronze Age scale (human = 1.8m)
            catalog.egyptianTemple = BuildNormalizedPrefab("Assets/Art/Buildings/Quaternius/EgyptianTemple.fbx", "Buildings/EgyptianTemple", 11.5f, warmShift: false);
            catalog.pantheon = BuildNormalizedPrefab("Assets/Art/Buildings/Quaternius/Pantheon.fbx", "Buildings/Pantheon", 8.5f, warmShift: true);
            catalog.granarySilo = BuildNormalizedPrefab("Assets/Art/Buildings/Quaternius/GranarySilo.fbx", "Buildings/GranarySilo", 6.2f, warmShift: true);
            RecolorEgyptianMudbrick(catalog.granarySilo);
            catalog.granaryHouse = BuildNormalizedPrefab("Assets/Art/Buildings/Quaternius/GranaryHouse.fbx", "Buildings/GranaryHouse", 5.8f, warmShift: true);
            RecolorEgyptianMudbrick(catalog.granaryHouse);
            catalog.farmBarn = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_grain.fbx", "Buildings/FarmBarn", 4.5f, warmShift: true);
            catalog.stoneWell = BuildNormalizedPrefab("Assets/Art/Buildings/Quaternius/StoneWell.fbx", "Buildings/StoneWell", 2.2f, warmShift: true);

            catalog.buildingCastle = catalog.pantheon;
            catalog.buildingMarket = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_market_yellow.fbx", "Buildings/BuildingMarket", 5.5f, warmShift: true);
            catalog.buildingBarracks = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_stage_B.fbx", "Buildings/BuildingBarracks", 6.5f, warmShift: true);
            catalog.buildingArcheryRange = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_stage_A.fbx", "Buildings/BuildingArcheryRange", 4.5f, warmShift: true);
            catalog.buildingBlacksmith = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_blacksmith_yellow.fbx", "Buildings/BuildingBlacksmith", 5.5f, warmShift: true);
            catalog.buildingTavern = catalog.granaryHouse;
            catalog.buildingHomeA = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_home_A_yellow.fbx", "Buildings/BuildingHomeA", 4.8f, warmShift: true);
            catalog.buildingHomeB = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_home_B_yellow.fbx", "Buildings/BuildingHomeB", 5.8f, warmShift: true);
            catalog.buildingGrain = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_grain.fbx", "Buildings/BuildingGrain", 3.8f, warmShift: true);
            catalog.buildingWatermill = catalog.granarySilo;
            catalog.buildingWell = catalog.stoneWell;
            catalog.buildingBridgeA = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_bridge_A.fbx", "Buildings/BuildingBridgeA", 5.5f, warmShift: true);
            catalog.buildingMine = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_mine_yellow.fbx", "Buildings/BuildingMine", 5.5f, warmShift: true);
            catalog.buildingScaffolding = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_scaffolding.fbx", "Buildings/BuildingScaffolding", 7.5f, warmShift: true);
            catalog.buildingStageA = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_stage_A.fbx", "Buildings/BuildingStageA", 4.2f, warmShift: true);
            catalog.buildingStageB = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_stage_B.fbx", "Buildings/BuildingStageB", 7.0f, warmShift: true);
            catalog.buildingStageC = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/building_stage_C.fbx", "Buildings/BuildingStageC", 10.5f, warmShift: true);

            catalog.wallStraight = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/wall_straight.fbx", "Buildings/WallStraight", 4.8f, warmShift: true);
            catalog.wallGate = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/wall_straight_gate.fbx", "Buildings/WallGate", 6.2f, warmShift: true);
            catalog.wallCornerGate = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/wall_corner_A_gate.fbx", "Buildings/WallCornerGate", 6.2f, warmShift: true);
            catalog.wallCornerOutside = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/wall_corner_A_outside.fbx", "Buildings/WallCornerOutside", 4.8f, warmShift: true);
            catalog.fenceWood = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/fence_wood_straight.fbx", "Buildings/FenceWood", 1.3f, warmShift: true);
            catalog.fenceStone = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/fence_stone_straight.fbx", "Buildings/FenceStone", 1.1f, warmShift: true);
            catalog.column = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/column.fbx", "Buildings/Column", 4.8f, warmShift: true);
            catalog.pillar = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/pillar.fbx", "Buildings/Pillar", 5.2f, warmShift: true);
            catalog.pillarDecorated = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/pillar_decorated.fbx", "Buildings/PillarDecorated", 5.2f, warmShift: true);
            catalog.torchLit = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/torch_lit.fbx", "Buildings/TorchLit", 2.4f, warmShift: false);
            catalog.bannerYellow = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/banner_patternA_yellow.fbx", "Buildings/BannerYellow", 3.6f, warmShift: false);
            catalog.bannerBlue = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/banner_patternB_blue.fbx", "Buildings/BannerBlue", 3.6f, warmShift: false);

            catalog.stall = BuildNormalizedPrefab("Assets/Art/Buildings/Kenney/stall.obj", "Buildings/Stall", 1.0f, warmShift: true);
            EnsurePrefabDiffuse(catalog.stall, "Assets/Art/Buildings/Kenney/colormap_fantasytown.png");
            catalog.stallRed = BuildNormalizedPrefab("Assets/Art/Buildings/Kenney/stall-red.obj", "Buildings/StallRed", 2.8f, warmShift: true);
            EnsurePrefabDiffuse(catalog.stallRed, "Assets/Art/Buildings/Kenney/colormap_fantasytown.png");
            catalog.stallGreen = BuildNormalizedPrefab("Assets/Art/Buildings/Kenney/stall-green.obj", "Buildings/StallGreen", 2.8f, warmShift: true);
            EnsurePrefabDiffuse(catalog.stallGreen, "Assets/Art/Buildings/Kenney/colormap_fantasytown.png");
            catalog.cart = BuildNormalizedPrefab("Assets/Art/Buildings/Kenney/cart.obj", "Buildings/Cart", 1.3f, warmShift: true);
            EnsurePrefabDiffuse(catalog.cart, "Assets/Art/Buildings/Kenney/colormap_fantasytown.png");
            catalog.lantern = BuildNormalizedPrefab("Assets/Art/Buildings/Kenney/lantern.obj", "Buildings/Lantern", 2.6f, warmShift: false);
            EnsurePrefabDiffuse(catalog.lantern, "Assets/Art/Buildings/Kenney/colormap_fantasytown.png");

            // Agriculture Crops
            catalog.cropSoilBed = BuildPrefabByMaxExtent("Assets/Art/Agriculture/crops_dirtDoubleRow.obj", "Agriculture/CropSoilBed", 4.6f, warmShift: false);
            catalog.cropSoilEnd = BuildPrefabByMaxExtent("Assets/Art/Agriculture/crops_dirtRowEnd.obj", "Agriculture/CropSoilEnd", 3.0f, warmShift: false);
            catalog.cropSeedling = BuildNormalizedPrefab("Assets/Art/Agriculture/crops_leafsStageA.obj", "Agriculture/CropSeedling", 0.9f, warmShift: false);
            EnsurePrefabDiffuseAndTint(catalog.cropSeedling, null, new Color(0.28f, 0.58f, 0.22f, 1f));
            catalog.cropWheatEarly = BuildNormalizedPrefab("Assets/Art/Agriculture/crops_wheatStageA.obj", "Agriculture/CropWheatEarly", 1.1f, warmShift: false);
            EnsurePrefabDiffuseAndTint(catalog.cropWheatEarly, null, new Color(0.45f, 0.66f, 0.25f, 1f));
            catalog.cropWheatRipe = BuildNormalizedPrefab("Assets/Art/Agriculture/crops_wheatStageB.obj", "Agriculture/CropWheatRipe", 1.6f, warmShift: false);
            EnsurePrefabDiffuseAndTint(catalog.cropWheatRipe, null, new Color(0.84f, 0.68f, 0.26f, 1f));
            catalog.cropCornEarly = BuildNormalizedPrefab("Assets/Art/Agriculture/crops_cornStageA.obj", "Agriculture/CropCornEarly", 1.1f, warmShift: false);
            EnsurePrefabDiffuseAndTint(catalog.cropCornEarly, null, new Color(0.32f, 0.58f, 0.22f, 1f));
            catalog.cropCornMid = BuildNormalizedPrefab("Assets/Art/Agriculture/crops_cornStageB.obj", "Agriculture/CropCornMid", 1.9f, warmShift: false);
            EnsurePrefabDiffuseAndTint(catalog.cropCornMid, null, new Color(0.38f, 0.62f, 0.24f, 1f));
            catalog.cropCornRipe = BuildNormalizedPrefab("Assets/Art/Agriculture/crops_cornStageC.obj", "Agriculture/CropCornRipe", 2.4f, warmShift: false);
            EnsurePrefabDiffuseAndTint(catalog.cropCornRipe, null, new Color(0.80f, 0.66f, 0.25f, 1f));
            catalog.cropCornFull = BuildNormalizedPrefab("Assets/Art/Agriculture/crops_cornStageD.obj", "Agriculture/CropCornFull", 2.6f, warmShift: false);

            // Environment & Flora
            catalog.palmStraight = BuildNormalizedPrefab("Assets/Art/Environment/palm-detailed-straight.obj", "Environment/PalmStraight", 8.5f, warmShift: false);
            EnsurePrefabDiffuse(catalog.palmStraight, "Assets/Art/Environment/colormap_pirate.png");
            catalog.palmBend = BuildNormalizedPrefab("Assets/Art/Environment/palm-detailed-bend.obj", "Environment/PalmBend", 8.5f, warmShift: false);
            EnsurePrefabDiffuse(catalog.palmBend, "Assets/Art/Environment/colormap_pirate.png");
            catalog.palmSimpleStraight = BuildNormalizedPrefab("Assets/Art/Environment/palm-straight.obj", "Environment/PalmSimpleStraight", 7.8f, warmShift: false);
            EnsurePrefabDiffuse(catalog.palmSimpleStraight, "Assets/Art/Environment/colormap_pirate.png");
            catalog.palmSimpleBend = BuildNormalizedPrefab("Assets/Art/Environment/palm-bend.obj", "Environment/PalmSimpleBend", 7.8f, warmShift: false);
            EnsurePrefabDiffuse(catalog.palmSimpleBend, "Assets/Art/Environment/colormap_pirate.png");
            catalog.reedClump = BuildNormalizedPrefab("Assets/Art/Environment/Reed/reed.fbx", "Environment/ReedClump", 1.8f, warmShift: false);
            EnsurePrefabDiffuseAndTint(catalog.reedClump, "Assets/Art/Environment/Reed/reed.png", new Color(0.75f, 0.85f, 0.55f, 1f));
            catalog.waterplantA = BuildNormalizedPrefab("Assets/Art/Environment/KayKit/waterplant_A.fbx", "Environment/WaterplantA", 1.1f, warmShift: false);
            catalog.waterplantB = BuildNormalizedPrefab("Assets/Art/Environment/KayKit/waterplant_B.fbx", "Environment/WaterplantB", 1.2f, warmShift: false);
            catalog.waterlilyA = BuildPrefabByMaxExtent("Assets/Art/Environment/KayKit/waterlily_A.fbx", "Environment/WaterlilyA", 1.5f, warmShift: false);
            catalog.waterlilyB = BuildPrefabByMaxExtent("Assets/Art/Environment/KayKit/waterlily_B.fbx", "Environment/WaterlilyB", 1.7f, warmShift: false);
            catalog.hillSingleA = BuildNormalizedPrefab("Assets/Art/Environment/KayKit/hill_single_A.fbx", "Environment/HillSingleA", 7.0f, warmShift: true);
            catalog.hillSingleB = BuildNormalizedPrefab("Assets/Art/Environment/KayKit/hill_single_B.fbx", "Environment/HillSingleB", 6.5f, warmShift: true);
            catalog.bridgeStone = BuildNormalizedPrefab("Assets/Art/Environment/bridge_stone.obj", "Environment/BridgeStone", 3.2f, warmShift: true);
            EnsurePrefabDiffuse(catalog.bridgeStone, "Assets/Art/Environment/colormap_pirate.png");
            catalog.bridgeWood = BuildNormalizedPrefab("Assets/Art/Environment/bridge_wood.obj", "Environment/BridgeWood", 2.4f, warmShift: false);
            EnsurePrefabDiffuse(catalog.bridgeWood, "Assets/Art/Environment/colormap_pirate.png");
            catalog.rockSandA = BuildNormalizedPrefab("Assets/Art/Environment/rocks-sand-a.obj", "Environment/RockSandA", 4.5f, warmShift: false);
            EnsurePrefabDiffuse(catalog.rockSandA, "Assets/Art/Environment/colormap_pirate.png");
            catalog.rockSandB = BuildNormalizedPrefab("Assets/Art/Environment/rocks-sand-b.obj", "Environment/RockSandB", 4.8f, warmShift: false);
            EnsurePrefabDiffuse(catalog.rockSandB, "Assets/Art/Environment/colormap_pirate.png");
            catalog.rockSandC = BuildNormalizedPrefab("Assets/Art/Environment/rocks-sand-c.obj", "Environment/RockSandC", 4.0f, warmShift: false);
            EnsurePrefabDiffuse(catalog.rockSandC, "Assets/Art/Environment/colormap_pirate.png");
            catalog.cliffBlock = BuildNormalizedPrefab("Assets/Art/Environment/cliff_block_rock.obj", "Environment/CliffBlock", 5.5f, warmShift: true);
            catalog.cliffLarge = BuildNormalizedPrefab("Assets/Art/Environment/cliff_large_rock.obj", "Environment/CliffLarge", 7.5f, warmShift: true);
            catalog.rockSingleA = BuildNormalizedPrefab("Assets/Art/Environment/KayKit/rock_single_A.fbx", "Environment/RockSingleA", 1.4f, warmShift: true);
            catalog.rockSingleB = BuildNormalizedPrefab("Assets/Art/Environment/KayKit/rock_single_B.fbx", "Environment/RockSingleB", 1.6f, warmShift: true);
            catalog.grassPatch = BuildNormalizedPrefab("Assets/Art/Environment/grass-patch.obj", "Environment/GrassPatch", 0.85f, warmShift: false);
            EnsurePrefabDiffuse(catalog.grassPatch, "Assets/Art/Environment/colormap_pirate.png");
            catalog.grassLarge = BuildNormalizedPrefab("Assets/Art/Environment/grass_large.obj", "Environment/GrassLarge", 0.95f, warmShift: false);
            EnsurePrefabDiffuse(catalog.grassLarge, "Assets/Art/Environment/colormap_pirate.png");
            catalog.dockPlatform = BuildNormalizedPrefab("Assets/Art/Environment/structure-platform-dock.obj", "Environment/DockPlatform", 2.8f, warmShift: true);
            EnsurePrefabDiffuse(catalog.dockPlatform, "Assets/Art/Environment/colormap_pirate.png");
            catalog.dockSmall = BuildNormalizedPrefab("Assets/Art/Environment/structure-platform-dock-small.obj", "Environment/DockSmall", 2.6f, warmShift: true);
            EnsurePrefabDiffuse(catalog.dockSmall, "Assets/Art/Environment/colormap_pirate.png");

            // Vehicles & Maritime
            catalog.nileFelucca = BuildNormalizedPrefab("Assets/Art/Vehicles/NileFeluccaSailBoat.fbx", "Vehicles/NileFelucca", 9.5f, warmShift: false);
            catalog.oaredGalley = BuildNormalizedPrefab("Assets/Art/Vehicles/OaredRiverGalley.fbx", "Vehicles/OaredGalley", 10.5f, warmShift: false);
            catalog.riverBoat = BuildNormalizedPrefab("Assets/Art/Vehicles/RiverBoat.fbx", "Vehicles/RiverBoat", 7.2f, warmShift: false);
            catalog.seaTradeVessel = BuildNormalizedPrefab("Assets/Art/Vehicles/SeaTradeVessel.fbx", "Vehicles/SeaTradeVessel", 13.5f, warmShift: false);
            catalog.rowBoat = BuildNormalizedPrefab("Assets/Art/Environment/boat-row-large.obj", "Vehicles/RowBoat", 1.8f, warmShift: false);
            EnsurePrefabDiffuse(catalog.rowBoat, "Assets/Art/Environment/colormap_pirate.png");

            // Props
            catalog.vase = BuildNormalizedPrefab("Assets/Art/Props/antique_ceramic_vase_01/antique_ceramic_vase_01.fbx", "Props/CeramicVase", 0.95f, warmShift: false);
            EnsurePrefabDiffuse(catalog.vase, "Assets/Art/Props/antique_ceramic_vase_01/textures/antique_ceramic_vase_01_diff_1k.jpg");
            catalog.brassPot = BuildNormalizedPrefab("Assets/Art/Props/brass_pot_01/brass_pot_01.fbx", "Props/BrassPot", 0.75f, warmShift: false);
            EnsurePrefabDiffuse(catalog.brassPot, "Assets/Art/Props/brass_pot_01/textures/brass_pot_01_diff_1k.jpg");
            catalog.crateWood = BuildNormalizedPrefab("Assets/Art/Props/wooden_crate_01/wooden_crate_01.fbx", "Props/WoodCrate", 0.95f, warmShift: false);
            EnsurePrefabDiffuse(catalog.crateWood, "Assets/Art/Props/wooden_crate_01/textures/wooden_crate_01_diff_1k.jpg");
            catalog.wickerBasket = BuildNormalizedPrefab("Assets/Art/Props/wicker_basket_01/wicker_basket_01.fbx", "Props/WickerBasket", 0.75f, warmShift: false);
            EnsurePrefabDiffuse(catalog.wickerBasket, "Assets/Art/Props/wicker_basket_01/textures/wicker_basket_01_diff_1k.jpg");
            catalog.barrel = BuildNormalizedPrefab("Assets/Art/Props/KayKit/barrel.fbx", "Props/Barrel", 1.1f, warmShift: false);
            catalog.bucketWater = BuildNormalizedPrefab("Assets/Art/Props/KayKit/bucket_water.fbx", "Props/BucketWater", 0.65f, warmShift: false);
            catalog.sack = BuildNormalizedPrefab("Assets/Art/Props/KayKit/sack.fbx", "Props/Sack", 0.75f, warmShift: false);
            catalog.cratesStacked = BuildNormalizedPrefab("Assets/Art/Buildings/KayKit/crates_stacked.fbx", "Props/CratesStacked", 2.0f, warmShift: false);
            catalog.tent = BuildNormalizedPrefab("Assets/Art/Props/KayKit/tent.fbx", "Props/Tent", 2.8f, warmShift: true);
            catalog.wheelbarrow = BuildNormalizedPrefab("Assets/Art/Props/KayKit/wheelbarrow.fbx", "Props/Wheelbarrow", 1.0f, warmShift: false);
            catalog.weaponRack = BuildNormalizedPrefab("Assets/Art/Props/KayKit/weaponrack.fbx", "Props/WeaponRack", 1.8f, warmShift: false);
            catalog.target = BuildNormalizedPrefab("Assets/Art/Props/KayKit/target.fbx", "Props/Target", 1.9f, warmShift: false);
            catalog.resourceLumber = BuildNormalizedPrefab("Assets/Art/Props/KayKit/resource_lumber.fbx", "Props/ResourceLumber", 1.3f, warmShift: false);
            catalog.resourceStone = BuildNormalizedPrefab("Assets/Art/Props/KayKit/resource_stone.fbx", "Props/ResourceStone", 1.4f, warmShift: false);
            catalog.flagYellow = BuildNormalizedPrefab("Assets/Art/Props/KayKit/flag_yellow.fbx", "Props/FlagYellow", 2.4f, warmShift: false);
            catalog.flagRed = BuildNormalizedPrefab("Assets/Art/Props/KayKit/flag_red.fbx", "Props/FlagRed", 2.4f, warmShift: false);
            catalog.papyrusRoll = BuildNormalizedPrefab("Assets/Art/Props/Quaternius/PapyrusRoll.fbx", "Props/PapyrusRoll", 0.45f, warmShift: false);
            catalog.scroll = BuildNormalizedPrefab("Assets/Art/Props/Quaternius/Scroll.fbx", "Props/Scroll", 0.48f, warmShift: false);
            catalog.shield = BuildNormalizedPrefab("Assets/Art/Props/Quaternius/Shield.fbx", "Props/Shield", 0.95f, warmShift: false);
            catalog.staff = BuildNormalizedPrefab("Assets/Art/Props/Quaternius/Staff.fbx", "Props/Staff", 1.75f, warmShift: false);
            catalog.sword = BuildNormalizedPrefab("Assets/Art/Props/Quaternius/Sword.fbx", "Props/Sword", 0.90f, warmShift: false);

            // Animated Characters & Animals
            catalog.citizenMaleLinen = BuildNormalizedPrefab("Assets/Characters/Quaternius/CitizenMale_Linen.fbx", "Characters/CitizenMaleLinen", 1.80f, false, maleCtrl);
            BrightenEgyptianClothing(catalog.citizenMaleLinen, isWorker: false);
            catalog.citizenMaleWorker = BuildNormalizedPrefab("Assets/Characters/Quaternius/CitizenMale_Worker.fbx", "Characters/CitizenMaleWorker", 1.80f, false, maleCtrl);
            BrightenEgyptianClothing(catalog.citizenMaleWorker, isWorker: true);
            catalog.citizenFemaleDress = BuildNormalizedPrefab("Assets/Characters/Quaternius/CitizenFemale_Dress.fbx", "Characters/CitizenFemaleDress", 1.72f, false, femaleCtrl);
            BrightenEgyptianClothing(catalog.citizenFemaleDress, isWorker: false);
            catalog.citizenFemaleWorker = BuildNormalizedPrefab("Assets/Characters/Quaternius/CitizenFemale_Worker.fbx", "Characters/CitizenFemaleWorker", 1.72f, false, femaleCtrl);
            BrightenEgyptianClothing(catalog.citizenFemaleWorker, isWorker: true);
            catalog.animalOx = BuildNormalizedPrefab("Assets/Characters/Quaternius/Animal_Ox.fbx", "Characters/AnimalOx", 1.55f, false, oxCtrl);
            catalog.animalHorse = BuildNormalizedPrefab("Assets/Characters/Quaternius/Animal_Horse.fbx", "Characters/AnimalHorse", 1.85f, false, horseCtrl);
            catalog.animalSheep = BuildNormalizedPrefab("Assets/Characters/Quaternius/Animal_Sheep.fbx", "Characters/AnimalSheep", 1.05f, false, sheepCtrl);

            // UI Sprites
            catalog.uiPanelBeige = LoadSprite("panel_beige.png");
            catalog.uiPanelBeigeLight = LoadSprite("panel_beigeLight.png");
            catalog.uiPanelBrown = LoadSprite("panel_brown.png");
            catalog.uiPanelInsetBeige = LoadSprite("panelInset_beige.png");
            catalog.uiPanelInsetBrown = LoadSprite("panelInset_brown.png");
            catalog.uiButtonBeige = LoadSprite("buttonLong_beige.png");
            catalog.uiButtonBeigePressed = LoadSprite("buttonLong_beige_pressed.png");
            catalog.uiButtonBrown = LoadSprite("buttonLong_brown.png");
            catalog.uiButtonBrownPressed = LoadSprite("buttonLong_brown_pressed.png");
            catalog.uiButtonBlue = LoadSprite("buttonLong_blue.png");
            catalog.uiButtonSquareBeige = LoadSprite("buttonSquare_beige.png");
            catalog.uiButtonSquareBrown = LoadSprite("buttonSquare_brown.png");
            catalog.uiIconCheckBeige = LoadSprite("iconCheck_beige.png");
            catalog.uiIconCheckBlue = LoadSprite("iconCheck_blue.png");
            catalog.uiIconCrossBeige = LoadSprite("iconCross_beige.png");
            catalog.uiIconCrossBrown = LoadSprite("iconCross_brown.png");
            catalog.uiArrowLeft = LoadSprite("arrowBeige_left.png");
            catalog.uiArrowRight = LoadSprite("arrowBeige_right.png");
            catalog.uiBarBackMid = LoadSprite("barBack_horizontalMid.png");
            catalog.uiBarGreenMid = LoadSprite("barGreen_horizontalMid.png");
            catalog.uiBarBlueMid = LoadSprite("barBlue_horizontalMid.png");
            catalog.uiBarYellowMid = LoadSprite("barYellow_horizontalMid.png");

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            BakeCardPortraits(catalog);
            Debug.Log("[BuildVisualCatalogAndPrefabs] Built VisualAssetCatalog, historical prefabs, and 3D card portraits successfully.");
        }

        public static void InspectCatalogBounds()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(CatalogAssetPath);
            if (catalog == null) return;
            var fields = typeof(VisualAssetCatalog).GetFields();
            foreach (var f in fields)
            {
                if (f.FieldType != typeof(GameObject)) continue;
                var go = f.GetValue(catalog) as GameObject;
                if (go == null) { Debug.Log($"[PREFAB_BOUNDS] {f.Name}: NULL"); continue; }
                var inst = UnityEngine.Object.Instantiate(go);
                Bounds b = ComputeCombinedBounds(inst);
                UnityEngine.Object.DestroyImmediate(inst);
                Debug.Log($"[PREFAB_BOUNDS] {f.Name}: size=({b.size.x:F2}, {b.size.y:F2}, {b.size.z:F2}) minY={b.min.y:F2} maxY={b.max.y:F2}");
            }
        }

        [MenuItem("Civilization/Bake 3D Card Portraits")]
        public static void BakeCardPortraitsMenu()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(CatalogAssetPath);
            if (catalog == null) catalog = VisualAssetCatalog.Instance;
            if (catalog != null) BakeCardPortraits(catalog);
        }

        private struct PortraitSpec
        {
            public string key;
            public GameObject mainPrefab;
            public GameObject secondaryPrefab;
            public Vector3 secondaryOffset;
            public float yawDeg;
            public float pitchDeg;
            public float zoomFill;

            public PortraitSpec(string key, GameObject mainPrefab, float yawDeg = 32f, float pitchDeg = 22f, float zoomFill = 0.88f, GameObject secondaryPrefab = null, Vector3 secondaryOffset = default)
            {
                this.key = key;
                this.mainPrefab = mainPrefab;
                this.yawDeg = yawDeg;
                this.pitchDeg = pitchDeg;
                this.zoomFill = zoomFill;
                this.secondaryPrefab = secondaryPrefab;
                this.secondaryOffset = secondaryOffset;
            }
        }

        public static void BakeCardPortraits(VisualAssetCatalog catalog)
        {
            if (catalog == null) return;
            const string outDir = "Assets/_Game/UI/Resources/CardPortraits";
            EnsureDir("Assets/_Game/UI");
            EnsureDir("Assets/_Game/UI/Resources");
            EnsureDir(outDir);

            var specs = new List<PortraitSpec>
            {
                // Throwaway warmup entry so URP main light buffer is hot for card_mil_guard
                new("_warmup", catalog.stoneWell, 35f, 24f, 0.90f),
                // Military
                new("card_mil_guard", catalog.citizenMaleLinen, 158f, 15f, 1.04f, catalog.staff, new Vector3(-0.55f, 0.0f, 0.12f)),
                new("card_mil_infantry", catalog.citizenMaleWorker, 158f, 15f, 1.04f, catalog.sword, new Vector3(-0.55f, 0.35f, 0.12f)),
                new("card_mil_drill", catalog.target, 28f, 20f, 0.94f, catalog.weaponRack, new Vector3(-1.15f, 0f, 0.25f)),
                new("card_mil_fort", catalog.wallGate, 32f, 22f, 0.90f, catalog.torchLit, new Vector3(2.2f, 0f, -0.6f)),
                new("card_mil_chariot", catalog.animalHorse, 208f, 16f, 0.88f, catalog.bannerYellow, new Vector3(-0.95f, 0f, 0.55f)),
                new("card_mil_barracks", catalog.buildingBarracks, 35f, 24f, 0.90f),

                // Agriculture
                new("card_ag_parcel", catalog.cropSoilBed, 35f, 28f, 0.90f, catalog.fenceWood, new Vector3(0f, 0f, 1.0f)),
                new("card_ag_seed", catalog.cropSeedling, 35f, 26f, 0.94f),
                new("card_ag_wheat", catalog.cropWheatRipe, 35f, 24f, 0.94f),
                new("card_ag_barley", catalog.cropCornRipe, 35f, 24f, 0.94f),
                new("card_ag_sluice", catalog.stoneWell, 35f, 24f, 0.94f, catalog.bucketWater, new Vector3(-0.95f, 0f, -0.45f)),
                new("card_ag_oxen", catalog.animalOx, 208f, 16f, 0.88f),
                new("card_ag_granary", catalog.granarySilo, 34f, 22f, 0.90f),
                new("card_ag_barn", catalog.farmBarn, 34f, 24f, 0.90f),

                // Construction
                new("card_con_granary", catalog.granarySilo, 34f, 22f, 0.90f),
                new("card_con_foundry", catalog.buildingBlacksmith, 35f, 24f, 0.90f),
                new("card_con_temple", catalog.egyptianTemple, 34f, 22f, 0.90f),
                new("card_con_palace", catalog.pantheon, 35f, 22f, 0.90f),
                new("card_con_market", catalog.buildingMarket, 35f, 24f, 0.90f),
                new("card_con_housing", catalog.buildingHomeB, 35f, 24f, 0.90f),
                new("card_con_tomb", catalog.buildingStageC, 34f, 22f, 0.90f),
                new("card_con_scaffold", catalog.buildingScaffolding, 35f, 22f, 0.92f, catalog.wheelbarrow, new Vector3(-1.8f, 0f, -0.9f)),

                // Realm, Population & Research
                new("card_pop_court", catalog.pantheon, 35f, 20f, 0.90f, catalog.bannerYellow, new Vector3(-2.3f, 0f, -0.8f)),
                new("card_pop_tax", catalog.scroll, 32f, 24f, 0.94f, catalog.brassPot, new Vector3(-0.65f, 0f, 0.10f)),
                new("card_pop_peasant", catalog.citizenMaleWorker, 158f, 15f, 1.04f, catalog.wickerBasket, new Vector3(-0.62f, 0f, 0.05f)),
                new("card_pop_artisan", catalog.citizenFemaleWorker, 158f, 15f, 1.04f, catalog.vase, new Vector3(-0.58f, 0f, 0.05f)),
                new("card_pop_housing", catalog.buildingHomeA, 35f, 24f, 0.90f),
                new("card_pop_scribe", catalog.citizenMaleLinen, 158f, 15f, 1.04f, catalog.papyrusRoll, new Vector3(-0.55f, 0.45f, 0.15f)),
                new("card_pop_papyrus", catalog.papyrusRoll, 32f, 26f, 0.94f),
                new("card_pop_metallurgy", catalog.buildingMine, 35f, 24f, 0.90f),
                new("card_pop_sheep", catalog.animalSheep, 208f, 16f, 0.88f),

                // Commerce & Diplomacy
                new("card_trd_wheat", catalog.sack, 32f, 24f, 0.94f, catalog.crateWood, new Vector3(-0.75f, 0f, 0.15f)),
                new("card_trd_copper", catalog.resourceStone, 35f, 24f, 0.94f, catalog.cratesStacked, new Vector3(-0.95f, 0f, 0.15f)),
                new("card_trd_voyage", catalog.seaTradeVessel, 42f, 20f, 0.88f),
                new("card_trd_caravan", catalog.cart, 40f, 22f, 0.92f, catalog.barrel, new Vector3(-0.85f, 0f, 0.35f)),
                new("card_trd_fleet", catalog.oaredGalley, 42f, 20f, 0.88f),
                new("card_trd_skiff", catalog.nileFelucca, 42f, 20f, 0.88f),
                new("card_trd_bazaar", catalog.stallRed, 35f, 22f, 0.92f),
                new("card_trd_dock", catalog.dockPlatform, 35f, 24f, 0.90f, catalog.riverBoat, new Vector3(-2.0f, 0f, -0.8f)),

                // Chronicle / Events
                new("card_chr_chronicle", catalog.papyrusRoll, 28f, 24f, 0.94f, catalog.scroll, new Vector3(-0.6f, 0f, 0.1f)),
                new("card_chr_flood", catalog.riverBoat, 40f, 20f, 0.88f),
                new("card_chr_crisis", catalog.torchLit, 30f, 18f, 0.94f),
                new("card_chr_decree", catalog.bannerYellow, 25f, 18f, 0.94f)
            };

            var camGo = new GameObject("PortraitStudioCam");
            var cam = camGo.AddComponent<Camera>();
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.cullingMask = 1 << 31;
            cam.allowHDR = false;

            var keyGo = new GameObject("PortraitKeyLight");
            var keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.96f, 0.86f);
            keyLight.intensity = 1.65f;
            keyLight.cullingMask = 1 << 31;

            var fillGo = new GameObject("PortraitFillLight");
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.84f, 0.90f, 0.98f);
            fillLight.intensity = 0.95f;
            fillLight.cullingMask = 1 << 31;

            var rimGo = new GameObject("PortraitRimLight");
            var rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(1.0f, 0.90f, 0.72f);
            rimLight.intensity = 0.65f;
            rimLight.cullingMask = 1 << 31;

            const int size = 192;
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var writtenPaths = new List<string>(specs.Count);

            // Warm-up render with real geometry so URP light/ambient buffers initialize before iteration 0
            var warmGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            warmGo.layer = 31;
            warmGo.transform.position = new Vector3(0f, -800f, 0f);
            camGo.transform.position = new Vector3(2f, -798f, -2f);
            camGo.transform.LookAt(warmGo.transform.position);
            keyGo.transform.position = warmGo.transform.position + new Vector3(5f, 8f, -6f);
            keyGo.transform.LookAt(warmGo.transform.position);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(warmGo);

            foreach (var s in specs)
            {
                if (s.mainPrefab == null) continue;
                var stage = new GameObject("PortraitStage");
                stage.transform.position = new Vector3(0f, -800f, 0f);

                var mainInst = UnityEngine.Object.Instantiate(s.mainPrefab, stage.transform, false);
                mainInst.transform.localPosition = Vector3.zero;
                mainInst.transform.localRotation = Quaternion.Euler(0f, s.yawDeg, 0f);

                if (s.secondaryPrefab != null)
                {
                    var secInst = UnityEngine.Object.Instantiate(s.secondaryPrefab, stage.transform, false);
                    secInst.transform.localPosition = s.secondaryOffset;
                    secInst.transform.localRotation = Quaternion.Euler(0f, s.yawDeg - 15f, 0f);
                    secInst.transform.localScale *= 0.82f;
                }

                // Force idle animation evaluation & offscreen skinned bounds
                foreach (var anim in stage.GetComponentsInChildren<Animator>(true))
                {
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    anim.Update(0.05f);
                }
                foreach (var smr in stage.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.updateWhenOffscreen = true;
                }
                foreach (var tf in stage.GetComponentsInChildren<Transform>(true))
                {
                    tf.gameObject.layer = 31;
                }

                Bounds b = ComputeCombinedBounds(stage);
                float radius = Mathf.Max(0.45f, b.extents.magnitude);
                float dist = (radius / Mathf.Sin(15f * Mathf.Deg2Rad)) * s.zoomFill;
                float pr = s.pitchDeg * Mathf.Deg2Rad;
                Vector3 camOffset = new Vector3(Mathf.Cos(pr) * 0.68f, Mathf.Sin(pr), -Mathf.Cos(pr) * 0.73f).normalized * dist;
                Vector3 lookTarget = b.center + new Vector3(0f, -b.extents.y * 0.04f, 0f);

                camGo.transform.position = lookTarget + camOffset;
                camGo.transform.LookAt(lookTarget);

                keyGo.transform.position = lookTarget + new Vector3(8f, 11f, -9f);
                keyGo.transform.LookAt(lookTarget);
                fillGo.transform.position = lookTarget + new Vector3(-9f, 5f, -5f);
                fillGo.transform.LookAt(lookTarget);
                rimGo.transform.position = lookTarget + new Vector3(-4f, 8f, 9f);
                rimGo.transform.LookAt(lookTarget);

                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;

                if (s.key != "_warmup")
                {
                    string pngPath = $"{outDir}/{s.key}.png";
                    File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                    writtenPaths.Add(pngPath);
                }

                UnityEngine.Object.DestroyImmediate(stage);
            }

            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
            UnityEngine.Object.DestroyImmediate(keyGo);
            UnityEngine.Object.DestroyImmediate(fillGo);
            UnityEngine.Object.DestroyImmediate(rimGo);

            AssetDatabase.Refresh();
            foreach (var p in writtenPaths)
            {
                if (AssetImporter.GetAtPath(p) is TextureImporter ti)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.npotScale = TextureImporterNPOTScale.None;
                    ti.maxTextureSize = 256;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.SaveAndReimport();
                }
            }
            Debug.Log($"[BuildVisualCatalogAndPrefabs] Baked {writtenPaths.Count} crisp 3D studio card portraits into {outDir}.");
        }

        public static void InspectSpawnedSceneNearThebes()
        {
            var rootGo = new GameObject("TempSceneInspect");
            var rt = rootGo.AddComponent<Game.Presentation.UnityRuntime.CivilizationRuntimeRoot>();
            rt.InitializeNewGame(null, 1);
            var renderers = UnityEngine.Object.FindObjectsOfType<Renderer>();
            foreach (var r in renderers)
            {
                Vector3 p = r.bounds.center;
                bool northThebes = p.x > -25f && p.x < 95f && p.z > 25f && p.z < 160f;
                bool saqqaraArea = p.x > -130f && p.x < 40f && p.z > 460f && p.z < 530f;
                if ((northThebes || saqqaraArea) && (r.bounds.size.x > 2f || r.bounds.size.y > 2f || r.bounds.size.z > 2f))
                {
                    string par = r.transform.parent != null ? r.transform.parent.name : "null";
                    string gp = (r.transform.parent != null && r.transform.parent.parent != null) ? r.transform.parent.parent.name : "null";
                    Debug.Log($"[SCENE_OBJ] {gp}/{par}/{r.gameObject.name} pos={p} size={r.bounds.size} mat={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}");
                }
            }
            UnityEngine.Object.DestroyImmediate(rootGo);
        }

        private static void EnsureDir(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            var parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            var folder = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureDir(parent);
            if (!string.IsNullOrEmpty(parent)) AssetDatabase.CreateFolder(parent, folder);
        }

        private static void ConfigureKenneyUiSprites()
        {
            string dir = "Assets/Art/UI/KenneyAdventure";
            if (!Directory.Exists(dir)) return;
            var pngs = Directory.GetFiles(dir, "*.png");
            foreach (var p in pngs)
            {
                string assetPath = p.Replace('\\', '/');
                var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (ti == null) continue;
                Vector4 border = Vector4.zero;
                string fn = Path.GetFileName(assetPath);
                if (fn.StartsWith("panel")) border = new Vector4(14, 14, 14, 14);
                else if (fn.StartsWith("buttonLong")) border = new Vector4(12, 12, 12, 12);
                else if (fn.StartsWith("buttonSquare")) border = new Vector4(10, 10, 10, 10);
                else if (fn.StartsWith("bar")) border = new Vector4(4, 4, 4, 4);

                bool dirty = ti.textureType != TextureImporterType.Sprite
                             || ti.spriteImportMode != SpriteImportMode.Single
                             || ti.spriteBorder != border
                             || ti.mipmapEnabled;
                if (dirty)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spriteBorder = border;
                    ti.mipmapEnabled = false;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.SaveAndReimport();
                }
            }
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/KenneyAdventure/" + fileName);
        }

        private static Texture2D LoadTex(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void BuildMaterials(VisualAssetCatalog catalog)
        {
            catalog.sandDiffuse = LoadTex("Assets/Art/TerrainTextures/coast_sand_01/coast_sand_01_diff.jpg");
            catalog.siltDiffuse = LoadTex("Assets/Art/TerrainTextures/brown_mud_02/brown_mud_02_diff.jpg");
            catalog.soilDiffuse = LoadTex("Assets/Art/TerrainTextures/farm_soil/farm_soil_diff.jpg");
            catalog.rockDiffuse = LoadTex("Assets/Art/TerrainTextures/large_sandstone_blocks_01/large_sandstone_blocks_01_diff.jpg");
            catalog.grassDiffuse = LoadTex("Assets/Art/TerrainTextures/leafy_grass/leafy_grass_diff.jpg");
            catalog.mudNormal = LoadTex("Assets/Art/TerrainTextures/brown_mud_02/brown_mud_02_nor_gl.jpg");

            var terrainMat = SaveOrUpdateMaterial("Mat_TerrainNile", Shader.Find("Custom/MobileTerrainBlend"));
            terrainMat.SetColor("_Color", Color.white);
            if (catalog.sandDiffuse) terrainMat.SetTexture("_SandTex", catalog.sandDiffuse);
            if (catalog.siltDiffuse) terrainMat.SetTexture("_SiltTex", catalog.siltDiffuse);
            if (catalog.soilDiffuse) terrainMat.SetTexture("_SoilTex", catalog.soilDiffuse);
            if (catalog.rockDiffuse) terrainMat.SetTexture("_RockTex", catalog.rockDiffuse);
            if (catalog.grassDiffuse) terrainMat.SetTexture("_GrassTex", catalog.grassDiffuse);
            terrainMat.SetFloat("_TileScale", 0.075f);
            terrainMat.enableInstancing = true;
            catalog.terrainBlendMaterial = terrainMat;

            var waterMat = SaveOrUpdateMaterial("Mat_NileWater", Shader.Find("Custom/MobileNileWater"));
            waterMat.SetColor("_Color", new Color(0.16f, 0.48f, 0.60f, 0.90f));
            if (catalog.mudNormal) waterMat.SetTexture("_NormalMap", catalog.mudNormal);
            waterMat.enableInstancing = true;
            catalog.nileWaterMaterial = waterMat;

            Shader urpLit = Shader.Find("Custom/MobileCivilizationLit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");

            catalog.mudbrickMaterial = CreateUrpLitMat("Mat_Mudbrick", urpLit,
                LoadTex("Assets/Art/TerrainTextures/clay_plaster/clay_plaster_diff.jpg"),
                LoadTex("Assets/Art/TerrainTextures/clay_plaster/clay_plaster_nor_gl.jpg"),
                new Color(0.86f, 0.72f, 0.56f, 1f), 0.12f, 0f);

            catalog.sandstoneMaterial = CreateUrpLitMat("Mat_Sandstone", urpLit,
                catalog.rockDiffuse,
                LoadTex("Assets/Art/TerrainTextures/large_sandstone_blocks_01/large_sandstone_blocks_01_nor_gl.jpg"),
                new Color(0.95f, 0.86f, 0.70f, 1f), 0.18f, 0f);

            catalog.limestoneMaterial = CreateUrpLitMat("Mat_Limestone", urpLit,
                catalog.rockDiffuse,
                LoadTex("Assets/Art/TerrainTextures/large_sandstone_blocks_01/large_sandstone_blocks_01_nor_gl.jpg"),
                new Color(0.98f, 0.95f, 0.87f, 1f), 0.22f, 0f);

            catalog.terracottaMaterial = CreateUrpLitMat("Mat_Terracotta", urpLit,
                LoadTex("Assets/Art/TerrainTextures/clay_plaster/clay_plaster_diff.jpg"),
                LoadTex("Assets/Art/TerrainTextures/clay_plaster/clay_plaster_nor_gl.jpg"),
                new Color(0.78f, 0.38f, 0.25f, 1f), 0.18f, 0f);

            catalog.goldLapisMaterial = CreateUrpLitMat("Mat_GoldLapis", urpLit, null, null,
                new Color(0.92f, 0.74f, 0.22f, 1f), 0.74f, 0.88f);

            catalog.cedarWoodMaterial = CreateUrpLitMat("Mat_CedarWood", urpLit,
                LoadTex("Assets/Art/TerrainTextures/dirt_floor/dirt_floor_diff.jpg"),
                LoadTex("Assets/Art/TerrainTextures/dirt_floor/dirt_floor_nor_gl.jpg"),
                new Color(0.54f, 0.36f, 0.22f, 1f), 0.16f, 0f);

            catalog.roadStoneMaterial = CreateUrpLitMat("Mat_RoadStone", urpLit,
                LoadTex("Assets/Art/TerrainTextures/cobblestone_05/cobblestone_05_diff.jpg"),
                LoadTex("Assets/Art/TerrainTextures/cobblestone_05/cobblestone_05_nor_gl.jpg"),
                new Color(0.88f, 0.80f, 0.68f, 1f), 0.15f, 0f);

            catalog.irrigationCanalMaterial = CreateUrpLitMat("Mat_CanalWater", urpLit,
                null, catalog.mudNormal,
                new Color(0.15f, 0.48f, 0.56f, 1f), 0.85f, 0f);
        }

        private static Material CreateUrpLitMat(string name, Shader shader, Texture2D albedo, Texture2D normal, Color tint, float smoothness, float metallic)
        {
            var m = SaveOrUpdateMaterial(name, shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (albedo != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", albedo);
            }
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.7f);
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material SaveOrUpdateMaterial(string name, Shader shader)
        {
            string path = $"{MatRoot}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                if (shader != null && existing.shader != shader) existing.shader = shader;
                return existing;
            }
            var m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static AnimatorController BuildCitizenAnimator(
            string fileName,
            string sourceFbxPath,
            string idleClipName,
            string walkClipName,
            string workClipName,
            string runClipName = null)
        {
            string path = $"{AnimRoot}/{fileName}";
            var clips = AssetDatabase.LoadAllAssetsAtPath(sourceFbxPath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                .ToList();

            AnimationClip idleClip = clips.FirstOrDefault(c => c.name.Equals(idleClipName, StringComparison.OrdinalIgnoreCase)) ?? clips.FirstOrDefault();
            AnimationClip walkClip = clips.FirstOrDefault(c => c.name.Equals(walkClipName, StringComparison.OrdinalIgnoreCase)) ?? idleClip;
            AnimationClip workClip = clips.FirstOrDefault(c => c.name.Equals(workClipName, StringComparison.OrdinalIgnoreCase)) ?? idleClip;
            AnimationClip runClip = (!string.IsNullOrEmpty(runClipName) ? clips.FirstOrDefault(c => c.name.Equals(runClipName, StringComparison.OrdinalIgnoreCase)) : null) ?? walkClip;

            SetLoop(idleClip);
            SetLoop(walkClip);
            SetLoop(workClip);
            SetLoop(runClip);

            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsWorking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("SpeedMult", AnimatorControllerParameterType.Float);

            var sm = controller.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var walkState = sm.AddState("Walk");
            walkState.motion = walkClip;
            walkState.speedParameterActive = true;
            walkState.speedParameter = "SpeedMult";

            var runState = sm.AddState("Run");
            runState.motion = runClip;
            runState.speedParameterActive = true;
            runState.speedParameter = "SpeedMult";

            var workState = sm.AddState("Work");
            workState.motion = workClip;

            var tIdleToWalk = idleState.AddTransition(walkState);
            tIdleToWalk.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            tIdleToWalk.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");
            tIdleToWalk.hasExitTime = false;
            tIdleToWalk.duration = 0.15f;

            var tIdleToRun = idleState.AddTransition(runState);
            tIdleToRun.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            tIdleToRun.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
            tIdleToRun.hasExitTime = false;
            tIdleToRun.duration = 0.15f;

            var tWalkToRun = walkState.AddTransition(runState);
            tWalkToRun.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
            tWalkToRun.hasExitTime = false;
            tWalkToRun.duration = 0.15f;

            var tRunToWalk = runState.AddTransition(walkState);
            tRunToWalk.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");
            tRunToWalk.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            tRunToWalk.hasExitTime = false;
            tRunToWalk.duration = 0.15f;

            var tWalkToIdle = walkState.AddTransition(idleState);
            tWalkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
            tWalkToIdle.hasExitTime = false;
            tWalkToIdle.duration = 0.15f;

            var tRunToIdle = runState.AddTransition(idleState);
            tRunToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
            tRunToIdle.hasExitTime = false;
            tRunToIdle.duration = 0.15f;

            var tIdleToWork = idleState.AddTransition(workState);
            tIdleToWork.AddCondition(AnimatorConditionMode.If, 0, "IsWorking");
            tIdleToWork.hasExitTime = false;
            tIdleToWork.duration = 0.15f;

            var tWorkToIdle = workState.AddTransition(idleState);
            tWorkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWorking");
            tWorkToIdle.hasExitTime = false;
            tWorkToIdle.duration = 0.15f;

            var tWorkToWalk = workState.AddTransition(walkState);
            tWorkToWalk.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            tWorkToWalk.hasExitTime = false;
            tWorkToWalk.duration = 0.12f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void SetLoop(AnimationClip clip)
        {
            if (clip == null) return;
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            if (!settings.loopTime)
            {
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
            }
        }

        private static GameObject BuildNormalizedPrefab(string modelPath, string relPrefabPath, float targetHeightMeters, bool warmShift, AnimatorController animController = null)
        {
            return BuildPrefabScaledInternal(modelPath, relPrefabPath, targetHeightMeters, useMaxExtent: false, warmShift, animController);
        }

        private static GameObject BuildPrefabByMaxExtent(string modelPath, string relPrefabPath, float targetMaxExtentMeters, bool warmShift)
        {
            return BuildPrefabScaledInternal(modelPath, relPrefabPath, targetMaxExtentMeters, useMaxExtent: true, warmShift, null);
        }

        private static GameObject BuildPrefabScaledInternal(string modelPath, string relPrefabPath, float targetMeters, bool useMaxExtent, bool warmShift, AnimatorController animController)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (src == null)
            {
                Debug.LogWarning($"[BuildVisualCatalogAndPrefabs] Missing source model: {modelPath}");
                return null;
            }

            string prefabPath = $"{PrefabRoot}/{relPrefabPath}.prefab";
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var child = (GameObject)PrefabUtility.InstantiatePrefab(src);
            child.transform.SetParent(root.transform, false);
            child.transform.localScale = Vector3.one;
            child.transform.localPosition = Vector3.zero;

            UpgradeModelMaterialsToUrp(child, relPrefabPath.Replace('/', '_'), warmShift);

            // Two-pass bounds normalization so centimeter/meter FBX scales always yield exact world meters
            Bounds b = ComputeCombinedBounds(child);
            float dim = useMaxExtent ? Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) : b.size.y;
            float scale = dim > 0.0005f ? (targetMeters / dim) : 1f;
            child.transform.localScale = Vector3.one * scale;

            Bounds b2 = ComputeCombinedBounds(child);
            float dim2 = useMaxExtent ? Mathf.Max(b2.size.x, Mathf.Max(b2.size.y, b2.size.z)) : b2.size.y;
            if (dim2 > 0.0005f && Mathf.Abs(dim2 - targetMeters) > 0.01f)
            {
                child.transform.localScale *= (targetMeters / dim2);
                b2 = ComputeCombinedBounds(child);
            }

            // Center horizontally and rest base cleanly at y = 0
            child.transform.localPosition = new Vector3(-b2.center.x, -b2.min.y, -b2.center.z);

            if (animController != null)
            {
                var anim = child.GetComponentInChildren<Animator>();
                if (anim == null) anim = child.AddComponent<Animator>();
                anim.runtimeAnimatorController = animController;
                anim.applyRootMotion = false;
            }

            var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void RecolorEgyptianMudbrick(GameObject prefab)
        {
            if (prefab == null) return;
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    string n = m.name.ToLowerInvariant();
                    Color c = (n.Contains("grey") || n.Contains("white") || n.Contains("silver"))
                        ? new Color(0.88f, 0.80f, 0.64f, 1f)  // Warm limestone plaster dome
                        : new Color(0.76f, 0.58f, 0.37f, 1f); // Baked Nile mudbrick ochre
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                    EditorUtility.SetDirty(m);
                }
            }
        }

        private static void BrightenEgyptianClothing(GameObject prefab, bool isWorker)
        {
            if (prefab == null) return;
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    string n = m.name.ToLowerInvariant();
                    Color? c = null;
                    if (n.Contains("shirt") || n.Contains("dress"))
                        c = isWorker ? new Color(0.86f, 0.72f, 0.50f, 1f) : new Color(0.96f, 0.92f, 0.80f, 1f);
                    else if (n.Contains("pants") || n.Contains("skirt") || n.Contains("belt"))
                        c = isWorker ? new Color(0.68f, 0.48f, 0.28f, 1f) : new Color(0.90f, 0.84f, 0.66f, 1f);
                    else if (n.Contains("skin"))
                        c = new Color(0.74f, 0.50f, 0.32f, 1f);
                    else if (n.Contains("hair"))
                        c = new Color(0.14f, 0.10f, 0.08f, 1f);

                    if (c.HasValue)
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c.Value);
                        if (m.HasProperty("_Color")) m.SetColor("_Color", c.Value);
                        EditorUtility.SetDirty(m);
                    }
                }
            }
        }

        private static Bounds ComputeCombinedBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds combined = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var r in renderers)
            {
                if (r is ParticleSystemRenderer) continue;
                if (!hasBounds)
                {
                    combined = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }
            if (!hasBounds) combined = new Bounds(Vector3.zero, Vector3.one);
            return combined;
        }

        private static void UpgradeModelMaterialsToUrp(GameObject go, string matPrefix, bool warmShift)
        {
            Shader urpLit = Shader.Find("Custom/MobileCivilizationLit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (urpLit == null) return;

            var matCache = new Dictionary<Material, Material>();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var orig = mats[i];
                    if (orig == null) continue;
                    if (matCache.TryGetValue(orig, out var mapped))
                    {
                        mats[i] = mapped;
                        changed = true;
                        continue;
                    }

                    bool isTargetUrp = orig.shader != null &&
                                       orig.shader.name.StartsWith("Custom/", StringComparison.OrdinalIgnoreCase);

                    if (!isTargetUrp || warmShift)
                    {
                        string baseSafe = $"{matPrefix}_{Sanitize(orig.name)}";
                        string safeMatName = baseSafe;
                        int suffix = 1;
                        while (!usedNames.Add(safeMatName)) safeMatName = $"{baseSafe}_{suffix++}";
                        string matPath = $"{MatRoot}/{safeMatName}.mat";
                        var newMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                        if (newMat == null)
                        {
                            newMat = new Material(urpLit) { name = safeMatName };
                            AssetDatabase.CreateAsset(newMat, matPath);
                        }
                        else if (newMat.shader != urpLit)
                        {
                            newMat.shader = urpLit;
                        }

                        Texture baseTex = null;
                        if (orig.HasProperty("_BaseMap")) baseTex = orig.GetTexture("_BaseMap");
                        if (baseTex == null && orig.HasProperty("_MainTex")) baseTex = orig.GetTexture("_MainTex");

                        Color baseCol = Color.white;
                        if (orig.HasProperty("_BaseColor")) baseCol = orig.GetColor("_BaseColor");
                        else if (orig.HasProperty("_Color")) baseCol = orig.GetColor("_Color");

                        if (warmShift)
                        {
                            // Warm medieval/slate hues into sunlit Egyptian sandstone/linen/terracotta
                            baseCol = new Color(
                                Mathf.Clamp01(baseCol.r * 1.03f + 0.04f),
                                Mathf.Clamp01(baseCol.g * 0.96f + 0.02f),
                                Mathf.Clamp01(baseCol.b * 0.82f),
                                baseCol.a);
                        }

                        if (newMat.HasProperty("_BaseMap") && baseTex != null) newMat.SetTexture("_BaseMap", baseTex);
                        if (newMat.HasProperty("_MainTex") && baseTex != null) newMat.SetTexture("_MainTex", baseTex);
                        if (newMat.HasProperty("_BaseColor")) newMat.SetColor("_BaseColor", baseCol);
                        if (newMat.HasProperty("_Color")) newMat.SetColor("_Color", baseCol);
                        if (newMat.HasProperty("_Smoothness")) newMat.SetFloat("_Smoothness", 0.18f);
                        if (newMat.HasProperty("_Metallic")) newMat.SetFloat("_Metallic", 0f);
                        newMat.enableInstancing = true;
                        EditorUtility.SetDirty(newMat);

                        matCache[orig] = newMat;
                        mats[i] = newMat;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static void EnsurePrefabDiffuse(GameObject prefab, string texturePath)
        {
            EnsurePrefabDiffuseAndTint(prefab, texturePath, Color.white);
        }

        private static void EnsurePrefabDiffuseAndTint(GameObject prefab, string texturePath, Color tint)
        {
            if (prefab == null) return;
            var tex = string.IsNullOrEmpty(texturePath) ? null : LoadTex(texturePath);
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (tex != null)
                    {
                        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
                    }
                    if (tint != Color.white)
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
                        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
                    }
                    EditorUtility.SetDirty(m);
                }
            }
        }

        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Mat";
            var chars = s.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
            return new string(chars);
        }
    }
}
