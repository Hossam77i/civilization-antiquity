using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.World;

namespace Game.Simulation.Economy
{
    /// <summary>
    /// Represents an autonomous economic firm, workshop consortium, merchant house, or foreign enterprise.
    /// Operates under strict physical input-output conservation: requires physical inputs, pays real wages,
    /// and faces authentic insolvency/bankruptcy when liabilities exceed liquidity.
    /// </summary>
    public sealed class EconomicFirm
    {
        public uint FirmId { get; init; }
        public uint KingdomId { get; set; }
        public uint SettlementId { get; set; }
        public string Name { get; set; }
        public FirmType FirmType { get; set; }

        public bool IsForeignOwned { get; set; }
        public uint HomeKingdomId { get; set; }

        public CommodityType InputCommodity { get; set; }
        public CommodityType OutputCommodity { get; set; }

        public int WorkforceCount { get; set; }
        public float CapitalStockDeben { get; set; }
        public float TreasuryCashDeben { get; set; }
        public float DebtBalanceDeben { get; set; }

        public float ProductivityFactor { get; set; }   // 1.0 = baseline
        public float MonthlyCapacityUnits { get; set; }
        public float MonthlyOutputProduced { get; set; }
        public float MonthlyInputConsumed { get; set; }

        public float MonthlyRevenueDeben { get; set; }
        public float MonthlyOperatingCostDeben { get; set; }
        public float NetProfitDeben => MonthlyRevenueDeben - MonthlyOperatingCostDeben;

        public bool IsSolvent { get; set; }
        public bool IsBankrupt { get; set; }
        public int ConsecutiveLossMonths { get; set; }

        public EconomicFirm(
            uint firmId,
            uint kingdomId,
            uint settlementId,
            string name,
            FirmType type,
            CommodityType input,
            CommodityType output,
            int workforce,
            float initialCapitalDeben)
        {
            FirmId = firmId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            Name = name;
            FirmType = type;
            InputCommodity = input;
            OutputCommodity = output;

            WorkforceCount = Math.Max(5, workforce);
            CapitalStockDeben = Math.Max(10f, initialCapitalDeben);
            TreasuryCashDeben = initialCapitalDeben * 0.40f;
            DebtBalanceDeben = 0f;

            ProductivityFactor = 1.0f;
            MonthlyCapacityUnits = WorkforceCount * 1.5f;
            MonthlyOutputProduced = 0f;
            MonthlyInputConsumed = 0f;
            MonthlyRevenueDeben = 0f;
            MonthlyOperatingCostDeben = 0f;

            IsSolvent = true;
            IsBankrupt = false;
            ConsecutiveLossMonths = 0;
            IsForeignOwned = false;
            HomeKingdomId = kingdomId;
        }

        public void ExecuteProductionCycle(
            SimulationWorld world,
            MarketState localMarket,
            float currentWageDeben,
            float inputPriceDeben,
            float outputPriceDeben)
        {
            if (IsBankrupt || !IsSolvent) return;

            // 1. Wage labor costs
            float wageBill = WorkforceCount * currentWageDeben;

            // 2. Physical input check: verify input availability in market or firm inventory
            float targetInput = MonthlyCapacityUnits * 0.80f;
            float actualInput = targetInput;

            if (InputCommodity != CommodityType.None && localMarket != null)
            {
                if (localMarket.TryGetRecord(InputCommodity, out var inRec))
                {
                    actualInput = Math.Min(targetInput, inRec.CurrentStock);
                    inRec.CurrentStock = Math.Max(0f, inRec.CurrentStock - actualInput);
                    localMarket.UpdateRecord(inRec);
                }
                else
                {
                    actualInput = 0f; // Input bottleneck: production fails
                }
            }

            MonthlyInputConsumed = actualInput;
            float inputCost = actualInput * inputPriceDeben;

            // 3. Maintenance and overhead
            float maintenanceCost = CapitalStockDeben * 0.02f;
            float debtServiceCost = DebtBalanceDeben * 0.05f; // 5% monthly interest/amortization

            MonthlyOperatingCostDeben = wageBill + inputCost + maintenanceCost + debtServiceCost;

            // 4. Physical output production
            float inputEfficiency = targetInput > 0f ? (actualInput / targetInput) : 1.0f;
            MonthlyOutputProduced = MonthlyCapacityUnits * ProductivityFactor * inputEfficiency;

            // Deposit produced output into local market inventory
            if (localMarket != null && OutputCommodity != CommodityType.None)
            {
                if (localMarket.TryGetRecord(OutputCommodity, out var outRec))
                {
                    outRec.CurrentStock += MonthlyOutputProduced;
                    localMarket.UpdateRecord(outRec);
                }
            }

            // 5. Revenue realization
            MonthlyRevenueDeben = MonthlyOutputProduced * outputPriceDeben;

            // 6. Cash flow update
            float netCashFlow = MonthlyRevenueDeben - MonthlyOperatingCostDeben;
            TreasuryCashDeben += netCashFlow;

            // 7. Solvency and bankruptcy check
            if (netCashFlow < 0)
            {
                ConsecutiveLossMonths++;
                if (TreasuryCashDeben < 0)
                {
                    // Illiquid: attempt borrowing or declare insolvency
                    if (ConsecutiveLossMonths >= 6 && TreasuryCashDeben < -CapitalStockDeben * 0.50f)
                    {
                        IsSolvent = false;
                        IsBankrupt = true;
                    }
                }
            }
            else
            {
                ConsecutiveLossMonths = 0;
                // Pay down debt if cash is healthy
                if (DebtBalanceDeben > 0 && TreasuryCashDeben > DebtBalanceDeben * 0.50f)
                {
                    float debtRepayment = Math.Min(DebtBalanceDeben, TreasuryCashDeben * 0.30f);
                    DebtBalanceDeben -= debtRepayment;
                    TreasuryCashDeben -= debtRepayment;
                }
            }
        }
    }

    public sealed class EnterpriseAndFirmSystem
    {
        private readonly List<EconomicFirm> _firms = new(64);
        private uint _nextFirmId = 1;

        public IReadOnlyList<EconomicFirm> Firms => _firms;

        public void Clear()
        {
            _firms.Clear();
            _nextFirmId = 1;
        }

        public EconomicFirm RegisterFirm(
            uint kingdomId,
            uint settlementId,
            string name,
            FirmType type,
            CommodityType input,
            CommodityType output,
            int workforce,
            float initialCapital)
        {
            var firm = new EconomicFirm(_nextFirmId++, kingdomId, settlementId, name, type, input, output, workforce, initialCapital);
            _firms.Add(firm);
            return firm;
        }

        public void RestoreFirm(EconomicFirm firm)
        {
            _firms.Add(firm);
            if (firm.FirmId >= _nextFirmId) _nextFirmId = firm.FirmId + 1;
        }

        public void StepMonthly(SimulationWorld world, LaborMarketSystem labor)
        {
            if (world == null) return;

            for (int i = 0; i < _firms.Count; i++)
            {
                var firm = _firms[i];
                if (firm.IsBankrupt) continue;

                var settlement = world.GetSettlement(firm.SettlementId);
                var market = world.GetMarket(settlement?.AssociatedMarketId ?? firm.SettlementId);

                float currentWage = 0.50f;
                if (labor != null && labor.Nodes.TryGetValue(firm.SettlementId, out var lNode))
                {
                    currentWage = lNode.AverageMonthlyWageDeben;
                }

                float inputPrice = 1.0f;
                float outputPrice = 1.0f;

                if (market != null)
                {
                    if (market.TryGetRecord(firm.InputCommodity, out var inRec))
                        inputPrice = inRec.LastSpotPrice;
                    if (market.TryGetRecord(firm.OutputCommodity, out var outRec))
                        outputPrice = outRec.LastSpotPrice;
                }

                firm.ExecuteProductionCycle(world, market, currentWage, inputPrice, outputPrice);

                // If firm went bankrupt this cycle, log to chronicle
                if (firm.IsBankrupt)
                {
                    world.Chronicle?.RecordEvent(
                        world.Clock.CurrentDate,
                        $"Economic failure: {firm.Name} in Settlement #{firm.SettlementId} declared bankruptcy after prolonged insolvencies.");
                }
            }
        }
    }
}
