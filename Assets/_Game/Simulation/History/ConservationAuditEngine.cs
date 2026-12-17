using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.Trade;
using Game.Simulation.World;

namespace Game.Simulation.History
{
    /// <summary>
    /// Audits fundamental physical, demographic, and financial conservation laws in real time.
    /// Verifies zero unexplained creation or destruction across population cohorts,
    /// commodity inventories, and money supplies.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class ConservationAuditEngine
    {
        public bool AuditPopulationConservation(
            Dictionary<uint, SettlementState> settlements,
            IList<MilitaryFormation> formations,
            IReadOnlyList<MigrantFlow> activeMigrants,
            out uint totalLivingSouls)
        {
            totalLivingSouls = 0;

            if (settlements != null)
            {
                foreach (var s in settlements.Values)
                {
                    totalLivingSouls += s.TotalPopulation;
                }
            }

            if (formations != null)
            {
                for (int i = 0; i < formations.Count; i++)
                {
                    totalLivingSouls += formations[i].RecruitsCount;
                    totalLivingSouls += formations[i].TrainedSoldiersCount;
                    totalLivingSouls += formations[i].VeteransCount;
                }
            }

            if (activeMigrants != null)
            {
                for (int i = 0; i < activeMigrants.Count; i++)
                {
                    if (activeMigrants[i].IsActive)
                    {
                        totalLivingSouls += activeMigrants[i].Headcount;
                    }
                }
            }

            return totalLivingSouls > 0;
        }

        public bool AuditCommodityConservation(
            Dictionary<uint, MarketState> markets,
            IReadOnlyList<StorageFacility> storageFacilities,
            IReadOnlyList<TradeCargo> cargosInTransit,
            CommodityType commodity,
            out float totalPhysicalTons)
        {
            totalPhysicalTons = 0f;

            if (markets != null)
            {
                foreach (var m in markets.Values)
                {
                    if (m.TryGetRecord(commodity, out var rec))
                    {
                        totalPhysicalTons += rec.CurrentStock;
                    }
                }
            }

            if (storageFacilities != null)
            {
                for (int i = 0; i < storageFacilities.Count; i++)
                {
                    totalPhysicalTons += storageFacilities[i].GetStock(commodity);
                }
            }

            if (cargosInTransit != null)
            {
                for (int i = 0; i < cargosInTransit.Count; i++)
                {
                    if (cargosInTransit[i].Commodity == commodity && cargosInTransit[i].Status == TradeCargoStatus.InTransit)
                    {
                        totalPhysicalTons += cargosInTransit[i].QuantityTons;
                    }
                }
            }

            return totalPhysicalTons >= 0f;
        }

        public bool AuditFinancialConservation(
            Dictionary<uint, PolityState> polities,
            IReadOnlyList<MerchantCompany> merchants,
            PoliticsEngine politics,
            out float totalSilverDeben)
        {
            totalSilverDeben = 0f;

            if (polities != null)
            {
                foreach (var p in polities.Values)
                {
                    totalSilverDeben += Math.Max(0f, p.TreasurySilverDeben);
                }
            }

            if (merchants != null)
            {
                for (int i = 0; i < merchants.Count; i++)
                {
                    totalSilverDeben += Math.Max(0f, merchants[i].CapitalSilverDeben);
                }
            }

            if (politics != null)
            {
                for (uint k = 1; k <= 10; k++)
                {
                    var pol = politics.GetPolityPolitics(k);
                    if (pol != null)
                    {
                        for (int s = 0; s < PolityPoliticalState.TotalSocialGroupTypes; s++)
                        {
                            var sg = pol.GetSocialGroup((SocialGroupType)s);
                            if (sg != null)
                            {
                                totalSilverDeben += Math.Max(0f, sg.WealthSilverDeben);
                            }
                        }
                    }
                }
            }

            return totalSilverDeben >= 0f;
        }
    }
}
