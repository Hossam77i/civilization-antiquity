using System.Collections.Generic;
using UnityEngine;

namespace Game.UI.Cards
{
    /// <summary>
    /// Runtime cache of baked 3D studio isometric card portrait sprites stored under
    /// Resources/CardPortraits/*.png. Eliminates runtime 3D rendering overhead on mobile
    /// while giving every gameplay card an authentic 3D-rendered asset visual.
    /// </summary>
    public static class CardPortraitCatalog
    {
        private static readonly Dictionary<string, Sprite> _cache = new();

        public const string MilGuard = "card_mil_guard";
        public const string MilInfantry = "card_mil_infantry";
        public const string MilDrill = "card_mil_drill";
        public const string MilFort = "card_mil_fort";
        public const string MilChariot = "card_mil_chariot";
        public const string MilBarracks = "card_mil_barracks";

        public const string AgParcel = "card_ag_parcel";
        public const string AgSeed = "card_ag_seed";
        public const string AgWheat = "card_ag_wheat";
        public const string AgBarley = "card_ag_barley";
        public const string AgSluice = "card_ag_sluice";
        public const string AgOxen = "card_ag_oxen";
        public const string AgGranary = "card_ag_granary";
        public const string AgBarn = "card_ag_barn";

        public const string ConGranary = "card_con_granary";
        public const string ConFoundry = "card_con_foundry";
        public const string ConTemple = "card_con_temple";
        public const string ConPalace = "card_con_palace";
        public const string ConMarket = "card_con_market";
        public const string ConHousing = "card_con_housing";
        public const string ConTomb = "card_con_tomb";
        public const string ConScaffold = "card_con_scaffold";

        public const string PopCourt = "card_pop_court";
        public const string PopTax = "card_pop_tax";
        public const string PopPeasant = "card_pop_peasant";
        public const string PopArtisan = "card_pop_artisan";
        public const string PopHousing = "card_pop_housing";
        public const string PopScribe = "card_pop_scribe";
        public const string PopPapyrus = "card_pop_papyrus";
        public const string PopMetallurgy = "card_pop_metallurgy";
        public const string PopSheep = "card_pop_sheep";

        public const string TrdWheat = "card_trd_wheat";
        public const string TrdCopper = "card_trd_copper";
        public const string TrdVoyage = "card_trd_voyage";
        public const string TrdCaravan = "card_trd_caravan";
        public const string TrdFleet = "card_trd_fleet";
        public const string TrdSkiff = "card_trd_skiff";
        public const string TrdBazaar = "card_trd_bazaar";
        public const string TrdDock = "card_trd_dock";

        public const string ChrChronicle = "card_chr_chronicle";
        public const string ChrFlood = "card_chr_flood";
        public const string ChrCrisis = "card_chr_crisis";
        public const string ChrDecree = "card_chr_decree";

        public static Sprite GetPortrait(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var sprite = Resources.Load<Sprite>($"CardPortraits/{key}");
            if (sprite != null)
            {
                _cache[key] = sprite;
            }
            return sprite;
        }

        public static void ClearCache()
        {
            _cache.Clear();
        }
    }
}
