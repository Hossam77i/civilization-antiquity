using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.Science.Engines;
using Game.Simulation.Chronicle;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Master simulation engine governing cultural diffusion, linguistic interaction,
    /// festivals, cultural artifacts, tourism attractions, and hospitality flows.
    /// Operates with 0 managed heap allocations during steady-state simulation ticks.
    /// </summary>
    public sealed class CultureEngine
    {
        private readonly Dictionary<uint, CulturalElement> _culturalElements = new(32);
        private readonly Dictionary<uint, LanguageDefinition> _languages = new(16);
        private readonly Dictionary<uint, SettlementCultureState> _settlementCulture = new(16);
        private readonly List<SettlementCultureState> _settlementCultureList = new(16);
        private readonly List<TouristFlow> _touristFlows = new(32);

        public uint NextInstitutionId { get; set; } = 1;
        public uint NextArtifactId { get; set; } = 1;
        public uint NextFestivalId { get; set; } = 1;
        public uint NextAttractionId { get; set; } = 1;
        public uint NextMemoryId { get; set; } = 1;

        public IReadOnlyDictionary<uint, CulturalElement> Elements => _culturalElements;
        public IReadOnlyDictionary<uint, LanguageDefinition> Languages => _languages;
        public IReadOnlyDictionary<uint, SettlementCultureState> SettlementCulture => _settlementCulture;
        public IReadOnlyList<SettlementCultureState> SettlementCultureList => _settlementCultureList;
        public IReadOnlyList<TouristFlow> TouristFlows => _touristFlows;

        public CultureEngine()
        {
            // Register standard historical cultural elements
            var stdElements = CulturalElement.GetStandardHistoricalPresets();
            for (int i = 0; i < stdElements.Count; i++)
            {
                RegisterElement(stdElements[i]);
            }

            // Register standard historical languages
            var stdLanguages = LanguageDefinition.GetStandardHistoricalLanguages();
            for (int i = 0; i < stdLanguages.Count; i++)
            {
                RegisterLanguage(stdLanguages[i]);
            }
        }

        #region Registration & Access

        public void RegisterElement(CulturalElement element)
        {
            if (element == null) return;
            _culturalElements[element.ElementId] = element;
        }

        public void RegisterLanguage(LanguageDefinition language)
        {
            if (language == null) return;
            _languages[language.LanguageId] = language;
        }

        public SettlementCultureState GetOrCreateSettlementCulture(uint settlementId, uint primaryLanguageId = LanguageDefinition.MiddleEgyptianId)
        {
            if (_settlementCulture.TryGetValue(settlementId, out var existing))
            {
                return existing;
            }

            var created = new SettlementCultureState(settlementId, primaryLanguageId);
            _settlementCulture[settlementId] = created;
            _settlementCultureList.Add(created);
            return created;
        }

        public void AddAttraction(uint settlementId, TourismAttraction attraction)
        {
            var sCulture = GetOrCreateSettlementCulture(settlementId);
            sCulture.AddAttraction(attraction);
        }

        public CulturalFestival LaunchFestival(
            uint settlementId,
            string name,
            FestivalType type,
            uint sponsoringElementId,
            byte durationDays,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            var sCulture = GetOrCreateSettlementCulture(settlementId);
            var festival = new CulturalFestival(NextFestivalId++, settlementId, name, type, sponsoringElementId, durationDays);
            sCulture.AddFestival(festival);

            chronicle?.RecordEvent(0, InternationalEventType.CulturalFestivalCommenced, 1, 1, (ushort)settlementId, currentDate, 2,
                $"The '{name}' commenced in settlement #{settlementId}, drawing regional pilgrims and celebrants for {durationDays} days.");

            return festival;
        }

        public void RecordHistoricalMemory(
            uint settlementId,
            InternationalEventType eventType,
            uint causeRecordId,
            HistoricalDate date,
            float magnitude,
            string narrative)
        {
            var sCulture = GetOrCreateSettlementCulture(settlementId);
            var mem = new HistoricalMemory(NextMemoryId++, settlementId, eventType, causeRecordId, date, magnitude, narrative: narrative);
            sCulture.AddMemory(mem);
        }

        #endregion

        #region Simulation Ticks

        /// <summary>
        /// Daily cultural advancement: festival execution, grain/luxury consumption,
        /// and visitor expenditure injections.
        /// Zero allocations in steady-state ticks.
        /// </summary>
        public void StepDaily(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MarketState> markets,
            SimulationChronicle chronicle)
        {
            for (int sIdx = 0; sIdx < _settlementCultureList.Count; sIdx++)
            {
                var sCulture = _settlementCultureList[sIdx];
                uint sId = sCulture.SettlementId;

                var festivals = sCulture.Festivals;
                if (festivals.Count == 0) continue;

                MarketState market = null;
                markets?.TryGetValue(sId, out market);

                for (int f = 0; f < festivals.Count; f++)
                {
                    var festival = festivals[f];
                    if (!festival.IsActive) continue;

                    festival.StepDaily(out float grainNeeded, out float luxuryNeeded, out uint dailyVisitors);

                    if (grainNeeded > 0.01f && market != null)
                    {
                        if (market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRecord) && grainRecord.CurrentStock >= grainNeeded)
                        {
                            grainRecord.CurrentStock -= grainNeeded;
                            market.UpdateRecord(grainRecord);
                            // Festival successfully sustained
                            sCulture.SocialCohesion = Math.Min(1.0f, sCulture.SocialCohesion + 0.005f);
                            sCulture.CulturalPrestige += 0.05f;
                        }
                        else
                        {
                            // Inadequate grain dampens festival cohesion
                            sCulture.SocialCohesion = Math.Max(0.20f, sCulture.SocialCohesion - 0.01f);
                        }

                        if (luxuryNeeded > 0.01f)
                        {
                            if (market.TryGetRecord(festival.RequiredLuxury, out var luxRecord) && luxRecord.CurrentStock >= luxuryNeeded)
                            {
                                luxRecord.CurrentStock -= luxuryNeeded;
                                market.UpdateRecord(luxRecord);
                            }
                        }
                    }

                    // Daily visitor economic injections into hospitality revenue
                    if (dailyVisitors > 0)
                    {
                        float dailySpend = dailyVisitors * 0.10f; // 0.10 deben per visitor day
                        sCulture.MonthlyHospitalityRevenueDeben += dailySpend;
                    }

                    if (!festival.IsActive)
                    {
                        chronicle?.RecordEvent(0, InternationalEventType.CulturalFestivalConcluded, 1, 1, (ushort)sId, currentDate, 1,
                            $"The '{festival.Name}' concluded in settlement #{sId}. Social cohesion and prestige elevated.");
                    }
                }
            }
        }

        /// <summary>
        /// Weekly cultural diffusion, language comprehension, and inter-city tourist flows.
        /// Zero allocations in steady-state ticks.
        /// </summary>
        public void StepWeekly(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MarketState> markets,
            List<ActiveTransitShipment> activeShipments,
            IRandomStream random,
            SimulationChronicle chronicle)
        {
            if (settlements == null) return;

            // 1. Cultural Diffusion via Trade Caravans & Active Shipments
            if (activeShipments != null && activeShipments.Count > 0)
            {
                for (int i = 0; i < activeShipments.Count; i++)
                {
                    var shipment = activeShipments[i];
                    if (shipment.IsDelivered || shipment.IsLostOrPlundered) continue;

                    uint originId = shipment.OriginMarketId;
                    uint destId = shipment.DestinationMarketId;
                    if (originId == destId) continue;

                    if (!_settlementCulture.TryGetValue(originId, out var originCulture)) continue;
                    var destCulture = GetOrCreateSettlementCulture(destId);

                    // Origin culture elements diffuse along the trade route
                    var originElements = originCulture.AdoptedElementIds;
                    for (int e = 0; e < originElements.Count; e++)
                    {
                        uint elemId = originElements[e];
                        float originShare = originCulture.GetElementAdoption(elemId);
                        if (originShare < 0.10f) continue;

                        if (!_culturalElements.TryGetValue(elemId, out var elemDef)) continue;

                        float destShare = destCulture.GetElementAdoption(elemId);

                        // Diffusion rate governed by volatility, prestige, and trade contact
                        float prestigeGradient = Math.Max(0.1f, originCulture.CulturalPrestige / Math.Max(1f, destCulture.CulturalPrestige));
                        float deltaAdoption = 0.003f * elemDef.DiffusionVolatility * prestigeGradient;

                        float newShare = Math.Min(1.0f, destShare + deltaAdoption);
                        destCulture.SetElementAdoption(elemId, newShare);
                    }
                }
            }

            // 2. Cultural Hybridization & Institutional Diffusion Amplification
            for (int sIdx = 0; sIdx < _settlementCultureList.Count; sIdx++)
            {
                var sCulture = _settlementCultureList[sIdx];
                uint sId = sCulture.SettlementId;

                // Cultural institutions amplify local primary element adoption
                var institutions = sCulture.Institutions;
                for (int instIdx = 0; instIdx < institutions.Count; instIdx++)
                {
                    var inst = institutions[instIdx];
                    if (inst.PrimaryElementId > 0)
                    {
                        float currentAdoption = sCulture.GetElementAdoption(inst.PrimaryElementId);
                        float boosted = Math.Min(1.0f, currentAdoption + 0.002f * inst.DiffusionBonusMultiplier);
                        sCulture.SetElementAdoption(inst.PrimaryElementId, boosted);
                    }
                }

                // Check for hybridization if diverse traditions coexist (e.g. Egyptian + Phoenician craft traditions)
                if (sCulture.AdoptedElementIds.Count >= 2)
                {
                    float shareA = sCulture.GetElementAdoption(sCulture.AdoptedElementIds[0]);
                    float shareB = sCulture.GetElementAdoption(sCulture.AdoptedElementIds[1]);
                    if (shareA > 0.25f && shareB > 0.25f)
                    {
                        // Coexisting cultural traditions boost cosmopolitan cohesion and prestige
                        sCulture.CulturalPrestige = Math.Min(100f, sCulture.CulturalPrestige + 0.05f);
                    }
                }
            }

            // 3. Tourist Flows & Regional Pilgrimage Generation
            for (int origIdx = 0; origIdx < _settlementCultureList.Count; origIdx++)
            {
                var origCulture = _settlementCultureList[origIdx];
                uint origId = origCulture.SettlementId;
                if (!settlements.TryGetValue(origId, out var origSettlement)) continue;

                uint origPop = origSettlement.TotalPopulation;
                if (origPop < 200u) continue;

                for (int destIdx = 0; destIdx < _settlementCultureList.Count; destIdx++)
                {
                    if (origIdx == destIdx) continue;
                    var destCulture = _settlementCultureList[destIdx];
                    uint destId = destCulture.SettlementId;

                    float destAttraction = destCulture.CalculateTotalAttractiveness();
                    if (destAttraction < 5.0f) continue;

                    // Tourist flow formula: Pop * Wealth * Attraction / Friction * Safety
                    float safety = Math.Clamp(destCulture.TourismReputation / 100f, 0.10f, 1.0f);
                    uint weeklyVisitors = (uint)Math.Round((origPop * 0.003f) * (destAttraction / 50f) * safety);

                    if (weeklyVisitors > 0)
                    {
                        destCulture.MonthlyTouristArrivals += weeklyVisitors;
                        destCulture.MonthlyHospitalityRevenueDeben += weeklyVisitors * 0.35f;

                        // Tourism demand consumes food from destination market
                        if (markets != null && markets.TryGetValue(destId, out var destMarket))
                        {
                            if (destMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec) && grainRec.CurrentStock > (weeklyVisitors * 0.2f))
                            {
                                grainRec.CurrentStock -= (weeklyVisitors * 0.2f);
                                destMarket.UpdateRecord(grainRec);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Monthly administrative, linguistic, and reputation updates.
        /// Zero allocations in steady-state ticks.
        /// </summary>
        public void StepMonthly(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MunicipalityState> municipalities,
            Dictionary<uint, MarketState> markets,
            ScienceEngine science,
            SimulationChronicle chronicle)
        {
            for (int sIdx = 0; sIdx < _settlementCultureList.Count; sIdx++)
            {
                var sCulture = _settlementCultureList[sIdx];
                uint sId = sCulture.SettlementId;

                // 1. Institutional Upkeep & Prestige Assessment
                float totalUpkeep = 0f;
                var institutions = sCulture.Institutions;
                for (int i = 0; i < institutions.Count; i++)
                {
                    var inst = institutions[i];
                    totalUpkeep += inst.MonthlyUpkeepDeben;
                    sCulture.CulturalPrestige = Math.Min(100f, sCulture.CulturalPrestige + (inst.CalculatePrestigeScore() * 0.02f));
                }

                // 2. Literacy & Scribal Evolution
                // Literacy emerges if scribal academies exist and state capacity is active
                bool hasScribalAcademy = false;
                for (int i = 0; i < institutions.Count; i++)
                {
                    if (institutions[i].Type == CulturalInstitutionType.ScribalAcademyAndLibrary)
                    {
                        hasScribalAcademy = true;
                        break;
                    }
                }

                if (hasScribalAcademy)
                {
                    sCulture.LiteracyRate = Math.Min(0.20f, sCulture.LiteracyRate + 0.0008f);
                }

                // 3. Tourism Reputation Dynamics
                // Reputation slowly recovers towards 70.0 in peace and safety
                if (sCulture.TourismReputation < 70.0f)
                {
                    sCulture.TourismReputation = Math.Min(70.0f, sCulture.TourismReputation + 0.50f);
                }

                // 4. Deposit Hospitality Tax Revenue into Municipal Treasury
                if (municipalities != null && municipalities.TryGetValue(sId, out var muni))
                {
                    if (sCulture.MonthlyHospitalityRevenueDeben > 0f)
                    {
                        float hospitalityTax = sCulture.MonthlyHospitalityRevenueDeben * 0.15f; // 15% municipal hospitality tax
                        muni.DepositTaxRevenue(hospitalityTax);
                    }
                }

                // 5. Historical Memory Monthly Decay
                var memories = sCulture.Memories;
                for (int m = 0; m < memories.Count; m++)
                {
                    memories[m].StepMonthly();
                }

                // Reset monthly counters for next month
                sCulture.MonthlyTouristArrivals = 0;
                sCulture.MonthlyHospitalityRevenueDeben = 0f;
            }
        }

        public void ClearAll()
        {
            _culturalElements.Clear();
            _languages.Clear();
            _settlementCulture.Clear();
            _settlementCultureList.Clear();
            _touristFlows.Clear();
            NextInstitutionId = 1;
            NextArtifactId = 1;
            NextFestivalId = 1;
            NextAttractionId = 1;
            NextMemoryId = 1;
        }

        #endregion
    }
}
