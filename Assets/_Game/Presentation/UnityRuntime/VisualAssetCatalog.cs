using UnityEngine;

namespace Game.Presentation.UnityRuntime
{
    [CreateAssetMenu(fileName = "VisualAssetCatalog", menuName = "Civilization/Visual Asset Catalog")]
    public class VisualAssetCatalog : ScriptableObject
    {
        private static VisualAssetCatalog _cached;
        private static bool _searched;

        public static VisualAssetCatalog Instance
        {
            get
            {
                if (_cached == null && !_searched)
                {
                    _searched = true;
                    _cached = Resources.Load<VisualAssetCatalog>("VisualAssetCatalog");
                }
                return _cached;
            }
        }

        [Header("Materials & Textures")]
        public Material terrainBlendMaterial;
        public Material nileWaterMaterial;
        public Material mudbrickMaterial;
        public Material sandstoneMaterial;
        public Material limestoneMaterial;
        public Material terracottaMaterial;
        public Material goldLapisMaterial;
        public Material cedarWoodMaterial;
        public Material roadStoneMaterial;
        public Material irrigationCanalMaterial;
        public Texture2D sandDiffuse;
        public Texture2D siltDiffuse;
        public Texture2D soilDiffuse;
        public Texture2D rockDiffuse;
        public Texture2D grassDiffuse;
        public Texture2D mudNormal;

        [Header("Monuments & Major Buildings")]
        public GameObject egyptianTemple;
        public GameObject pantheon;
        public GameObject granarySilo;
        public GameObject granaryHouse;
        public GameObject farmBarn;
        public GameObject stoneWell;
        public GameObject buildingCastle;
        public GameObject buildingMarket;
        public GameObject buildingBarracks;
        public GameObject buildingArcheryRange;
        public GameObject buildingBlacksmith;
        public GameObject buildingTavern;
        public GameObject buildingHomeA;
        public GameObject buildingHomeB;
        public GameObject buildingGrain;
        public GameObject buildingWatermill;
        public GameObject buildingWell;
        public GameObject buildingBridgeA;
        public GameObject buildingMine;
        public GameObject buildingScaffolding;
        public GameObject buildingStageA;
        public GameObject buildingStageB;
        public GameObject buildingStageC;
        public GameObject wallStraight;
        public GameObject wallGate;
        public GameObject wallCornerGate;
        public GameObject wallCornerOutside;
        public GameObject fenceWood;
        public GameObject fenceStone;
        public GameObject column;
        public GameObject pillar;
        public GameObject pillarDecorated;
        public GameObject torchLit;
        public GameObject bannerYellow;
        public GameObject bannerBlue;
        public GameObject stall;
        public GameObject stallRed;
        public GameObject stallGreen;
        public GameObject cart;
        public GameObject lantern;

        [Header("Agriculture Crops")]
        public GameObject cropSoilBed;
        public GameObject cropSoilEnd;
        public GameObject cropSeedling;
        public GameObject cropWheatEarly;
        public GameObject cropWheatRipe;
        public GameObject cropCornEarly;
        public GameObject cropCornMid;
        public GameObject cropCornRipe;
        public GameObject cropCornFull;

        [Header("Environment & Flora")]
        public GameObject palmStraight;
        public GameObject palmBend;
        public GameObject palmSimpleStraight;
        public GameObject palmSimpleBend;
        public GameObject reedClump;
        public GameObject waterplantA;
        public GameObject waterplantB;
        public GameObject waterlilyA;
        public GameObject waterlilyB;
        public GameObject hillSingleA;
        public GameObject hillSingleB;
        public GameObject bridgeStone;
        public GameObject bridgeWood;
        public GameObject rockSandA;
        public GameObject rockSandB;
        public GameObject rockSandC;
        public GameObject cliffBlock;
        public GameObject cliffLarge;
        public GameObject rockSingleA;
        public GameObject rockSingleB;
        public GameObject grassPatch;
        public GameObject grassLarge;
        public GameObject dockPlatform;
        public GameObject dockSmall;

        [Header("Vehicles & Vessels")]
        public GameObject nileFelucca;
        public GameObject oaredGalley;
        public GameObject riverBoat;
        public GameObject seaTradeVessel;
        public GameObject rowBoat;

        [Header("Props")]
        public GameObject vase;
        public GameObject brassPot;
        public GameObject crateWood;
        public GameObject wickerBasket;
        public GameObject barrel;
        public GameObject bucketWater;
        public GameObject sack;
        public GameObject cratesStacked;
        public GameObject tent;
        public GameObject wheelbarrow;
        public GameObject weaponRack;
        public GameObject target;
        public GameObject resourceLumber;
        public GameObject resourceStone;
        public GameObject flagYellow;
        public GameObject flagRed;
        public GameObject papyrusRoll;
        public GameObject scroll;
        public GameObject shield;
        public GameObject staff;
        public GameObject sword;

        [Header("Characters & Animals")]
        public GameObject citizenMaleLinen;
        public GameObject citizenMaleWorker;
        public GameObject citizenFemaleDress;
        public GameObject citizenFemaleWorker;
        public GameObject animalOx;
        public GameObject animalHorse;
        public GameObject animalSheep;

        [Header("UI Sprites (Kenney Adventure)")]
        public Sprite uiPanelBeige;
        public Sprite uiPanelBeigeLight;
        public Sprite uiPanelBrown;
        public Sprite uiPanelInsetBeige;
        public Sprite uiPanelInsetBrown;
        public Sprite uiButtonBeige;
        public Sprite uiButtonBeigePressed;
        public Sprite uiButtonBrown;
        public Sprite uiButtonBrownPressed;
        public Sprite uiButtonBlue;
        public Sprite uiButtonSquareBeige;
        public Sprite uiButtonSquareBrown;
        public Sprite uiIconCheckBeige;
        public Sprite uiIconCheckBlue;
        public Sprite uiIconCrossBeige;
        public Sprite uiIconCrossBrown;
        public Sprite uiArrowLeft;
        public Sprite uiArrowRight;
        public Sprite uiBarBackMid;
        public Sprite uiBarGreenMid;
        public Sprite uiBarBlueMid;
        public Sprite uiBarYellowMid;
    }
}
