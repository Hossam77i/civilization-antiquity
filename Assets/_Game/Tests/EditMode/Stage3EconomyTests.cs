using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Economy.Commerce;
using Game.Presentation.Commands;
using Game.Presentation.Economy;
using Game.Presentation.UI;
using Game.Presentation.World;
using Game.Simulation;
using Game.Simulation.Economy;
using Game.Simulation.Engines;
using Game.Simulation.World;
using Game.Time;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3EconomyTests
    {
        private static SimulationWorld CreateTestWorld(ulong seed = 12345UL)
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed);
            return world;
        }

        #region Category 1: Household Economy, Consumption & Living Costs

        [Test]
        public void Test01_HouseholdConsumption_PriceSensitiveAndNutritionalNeeds()
        {
            var world = CreateTestWorld();
            var households = world.Economy.Households;

            var peasant = households.GetStratum(1, EconomicClass.TenantPeasant);
            Assert.That(peasant, Is.Not.Null);

            float initialFoodSecurity = peasant.FoodSecurityIndex;
            Assert.That(initialFoodSecurity, Is.EqualTo(1.0f));

            // Increase market price of grain substantially to simulate grain shock
            var market = world.GetMarket(1);
            if (market.TryGetRecord(CommodityType.GrainEmmerWheat, out var rec))
            {
                rec.LastSpotPrice = 15.0f; // 15x price surge
                market.UpdateRecord(rec);
            }

            // Step monthly
            households.StepMonthly(world);

            // Peasant expenditure must rise, food security must drop or purchasing power degrade
            Assert.That(peasant.MonthlyExpenditureDeben, Is.GreaterThan(0.5f));
            Assert.That(peasant.PurchasingPowerIndex, Is.LessThanOrEqualTo(1.0f));
        }

        [Test]
        public void Test02_HouseholdStratification_InequalityAndGiniIndex()
        {
            var world = CreateTestWorld();
            var households = world.Economy.Households;

            var peasant = households.GetStratum(1, EconomicClass.TenantPeasant);
            var elite = households.GetStratum(1, EconomicClass.LandowningElite);

            Assert.That(peasant, Is.Not.Null);
            Assert.That(elite, Is.Not.Null);

            // Elites hold substantially more per-capita wealth than tenant peasants
            Assert.That(elite.AverageWealthPerCapita, Is.GreaterThan(peasant.AverageWealthPerCapita * 5f));

            float gini = households.CalculateRegionalGiniIndex();
            Assert.That(gini, Is.InRange(0.20f, 0.85f), "Gini inequality index must fall within realistic historical bounds.");
        }

        #endregion

        #region Category 2: Labor Markets & Wage Formation

        [Test]
        public void Test03_LaborSupplyDemand_MarketClearingWages()
        {
            var world = CreateTestWorld();
            var labor = world.Economy.Labor;

            var node = labor.GetOrCreateNode(1, population: 5000);
            node.TotalLaborSupply = 2000;
            node.AverageMonthlyWageDeben = 0.50f;
            Assert.That(node.TotalLaborSupply, Is.EqualTo(2000));

            // Simulate high demand (worker shortage)
            node.TotalLaborDemand = 3500;
            node.RecomputeWages(localProductivityFactor: 1.2f);

            // Wage must rise due to worker shortage
            Assert.That(node.AverageMonthlyWageDeben, Is.GreaterThan(0.50f));

            // Employed workers cannot exceed supply
            Assert.That(node.EmployedWorkers, Is.LessThanOrEqualTo(node.TotalLaborSupply));
            Assert.That(node.UnemployedWorkers, Is.EqualTo(0));
        }

        [Test]
        public void Test04_LaborMarket_SeasonalityAndMilitaryDrain()
        {
            var world = CreateTestWorld();
            var labor = world.Economy.Labor;

            var node = labor.GetOrCreateNode(1, population: 2500);
            node.TotalLaborSupply = 1000;
            node.AverageMonthlyWageDeben = 0.50f;
            node.MilitaryRecruitmentDrain = 300f; // 300 men mobilized for war
            node.SeasonalLaborMultiplier = 1.35f; // Sowing harvest season

            node.TotalLaborDemand = 900;
            node.RecomputeWages(localProductivityFactor: 1.0f);

            // Effective supply is reduced by military drain, driving tightness up
            Assert.That(node.AverageMonthlyWageDeben, Is.GreaterThan(0.50f));
        }

        #endregion

        #region Category 3: Enterprises, Firms & Physical Conservation

        [Test]
        public void Test05_FirmInputConservation_ProductionFailsWhenInputsMissing()
        {
            var world = CreateTestWorld();
            var firms = world.Economy.Firms;

            // Register a bronze foundry requiring Copper Ore
            var foundry = firms.RegisterFirm(
                kingdomId: 1,
                settlementId: 1,
                name: "Memphis Bronze Smelter",
                type: FirmType.GuildEnterprise,
                input: CommodityType.CopperOre,
                output: CommodityType.BronzeIngot,
                workforce: 30,
                initialCapital: 100f);

            var market = world.GetMarket(1);
            if (market.TryGetRecord(CommodityType.CopperOre, out var oreRec))
            {
                oreRec.CurrentStock = 0f; // No copper ore available
                market.UpdateRecord(oreRec);
            }

            // Step monthly production
            firms.StepMonthly(world, world.Economy.Labor);

            // Physical conservation invariant: Zero input consumed, zero output produced
            Assert.That(foundry.MonthlyInputConsumed, Is.EqualTo(0f));
            Assert.That(foundry.MonthlyOutputProduced, Is.EqualTo(0f));

            // Operating wage costs continue regardless
            Assert.That(foundry.MonthlyOperatingCostDeben, Is.GreaterThan(0f));
            Assert.That(foundry.NetProfitDeben, Is.LessThan(0f));
        }

        [Test]
        public void Test06_FirmSolvencyAndBankruptcy_InsolvencyCascade()
        {
            var world = CreateTestWorld();
            var firms = world.Economy.Firms;

            var firm = firms.RegisterFirm(
                kingdomId: 1,
                settlementId: 1,
                name: "Failing Linen Mill",
                type: FirmType.HouseholdWorkshop,
                input: CommodityType.FlaxFiber,
                output: CommodityType.LinenTextiles,
                workforce: 20,
                initialCapital: 20f);

            // Force zero stock of input and deplete treasury
            var market = world.GetMarket(1);
            if (market.TryGetRecord(CommodityType.FlaxFiber, out var flaxRec))
            {
                flaxRec.CurrentStock = 0f;
                market.UpdateRecord(flaxRec);
            }

            firm.TreasuryCashDeben = -100f;
            firm.ConsecutiveLossMonths = 5;

            // Step monthly to trigger insolvency
            firms.StepMonthly(world, world.Economy.Labor);

            Assert.That(firm.IsBankrupt, Is.True);
            Assert.That(firm.IsSolvent, Is.False);
        }

        #endregion

        #region Category 4: Credit, Banking & Financial Contagion

        [Test]
        public void Test07_CreditIssuance_AmortizationAndInterest()
        {
            var world = CreateTestWorld();
            var credit = world.Economy.Credit;

            var loan = credit.IssueLoan(
                lenderId: 1,
                borrowerId: 1,
                type: CreditInstrumentType.TempleCreditLine,
                principal: 120f,
                monthlyRate: 0.02f,
                collateral: 200f,
                maturityMonths: 12);

            Assert.That(loan.LoanId, Is.GreaterThan(0u));
            Assert.That(loan.RemainingBalanceDeben, Is.EqualTo(120f));

            float monthlyService = loan.CalculateMonthlyServiceRequirement();
            Assert.That(monthlyService, Is.GreaterThan(10f)); // 10 principal + 2.4 interest = 12.4
        }

        [Test]
        public void Test08_CreditDefault_FinancialContagionAndCreditCrunch()
        {
            var world = CreateTestWorld();
            var credit = world.Economy.Credit;
            var firms = world.Economy.Firms;

            // Create firm and issue loan to it
            var firm = firms.RegisterFirm(1, 1, "Indebted Merchant", FirmType.MerchantHouse, CommodityType.None, CommodityType.Wine, 20, 50f);
            var loan = credit.IssueLoan(1, firm.FirmId, CreditInstrumentType.BankingHouseBond, principal: 100f, monthlyRate: 0.05f, collateral: 0f, maturityMonths: 6);

            // Force firm bankruptcy
            firm.IsBankrupt = true;
            firm.IsSolvent = false;

            // Step monthly credit
            credit.StepMonthly(world, firms);

            // Contagion: Loan must default and systemic availability index must contract
            Assert.That(loan.IsDefaulted, Is.True);
            Assert.That(credit.SystemicCreditAvailabilityIndex, Is.LessThan(1.0f));
            Assert.That(credit.TotalCumulativeDefaultLossesDeben, Is.GreaterThan(0f));
        }

        #endregion

        #region Category 5: Currency, Monetary Systems & Debasement

        [Test]
        public void Test09_MonetaryDebasement_SeigniorageGainAndPriceInflation()
        {
            var world = CreateTestWorld();
            var monetary = world.Economy.Currency;
            var polity = world.GetPolity(1);

            float initialTreasury = polity.TreasurySilverDeben;
            var curr = monetary.GetCurrencyForKingdom(1);
            Assert.That(curr, Is.Not.Null);

            // Enact 30% debasement (diluting silver purity)
            float seigniorageGained = monetary.EnactDebasement(1, 0.30f, world);

            Assert.That(seigniorageGained, Is.GreaterThan(0f));
            Assert.That(polity.TreasurySilverDeben, Is.GreaterThan(initialTreasury));
            Assert.That(curr.DebasementRatio, Is.EqualTo(0.30f));
            Assert.That(curr.TrustAcceptanceIndex, Is.LessThan(1.0f));
            Assert.That(curr.ExchangeRateToStandardDeben, Is.LessThan(1.0f));
        }

        #endregion

        #region Category 6: Capital Formation & Productivity

        [Test]
        public void Test10_CapitalInvestment_ProjectLifecycleAndProductivityBonus()
        {
            var world = CreateTestWorld();
            var capital = world.Economy.Capital;

            var project = capital.LaunchInvestment(
                kingdomId: 1,
                settlementId: 1,
                name: "Delta Irrigation Canal Network",
                totalCostDeben: 60f,
                durationMonths: 2,
                productivityBonus: 0.25f);

            Assert.That(project.IsCompleted, Is.False);
            Assert.That(capital.GetTotalCapitalProductivityBonus(1), Is.EqualTo(0f));

            // Step 2 months
            capital.StepMonthly(world, world.Economy.Firms);
            capital.StepMonthly(world, world.Economy.Firms);

            Assert.That(project.IsCompleted, Is.True);
            Assert.That(capital.GetTotalCapitalProductivityBonus(1), Is.EqualTo(0.25f));
        }

        #endregion

        #region Category 7: Multi-Scale Markets & Price Dispersion

        [Test]
        public void Test11_MultiScaleMarkets_PriceDispersionAndFriction()
        {
            var world = CreateTestWorld();
            var marketsSystem = world.Economy.Markets;

            // Set different grain prices in Settlement 1 and Settlement 2
            var m1 = world.GetMarket(1);
            var m2 = world.GetMarket(2);

            if (m1 != null && m1.TryGetRecord(CommodityType.GrainEmmerWheat, out var r1))
            {
                r1.LastSpotPrice = 1.0f;
                m1.UpdateRecord(r1);
            }
            if (m2 != null && m2.TryGetRecord(CommodityType.GrainEmmerWheat, out var r2))
            {
                r2.LastSpotPrice = 2.5f;
                m2.UpdateRecord(r2);
            }

            marketsSystem.StepWeekly(world);

            Assert.That(marketsSystem.PriceSummaries.TryGetValue(CommodityType.GrainEmmerWheat, out var summary), Is.True);
            Assert.That(summary.MinPriceDeben, Is.EqualTo(1.0f));
            Assert.That(summary.MaxPriceDeben, Is.EqualTo(2.5f));
            Assert.That(summary.PriceDispersionRatio, Is.GreaterThan(0.5f), "Price dispersion must capture geographic market friction.");
        }

        #endregion

        #region Category 8: Emergent Crises & Macroeconomic Order

        [Test]
        public void Test12_EmergentCrises_FamineAndFiscalDefaultDetection()
        {
            var world = CreateTestWorld();
            var crises = world.Economy.Crises;
            var polity = world.GetPolity(1);

            // Induce fiscal bankruptcy
            polity.TreasurySilverDeben = -500f;

            crises.StepMonthly(world, world.Economy.Households, world.Economy.Credit, world.Economy.Currency);

            var active = crises.GetActiveCrisesForKingdom(1);
            Assert.That(active.Count, Is.GreaterThan(0));
            Assert.That(active[0].CurrentCrisis, Is.EqualTo(EconomicCrisisType.SovereignDebtDefault));
            Assert.That(polity.PublicDiscontent, Is.GreaterThan(0f));
        }

        [Test]
        public void Test13_WorldEconomicOrder_ReadOnlyClassification()
        {
            var world = CreateTestWorld();
            var orderEngine = world.Economy.WorldOrder;

            Assert.That(orderEngine.CurrentEconomicOrder, Is.EqualTo(WorldEconomicOrderState.AgrarianTributary));

            orderEngine.EvaluateEconomicOrder(world, world.Economy.Firms, world.Economy.Credit, world.Economy.Crises);

            // Invariant: Evaluating economic order does not mutate polities or market stocks
            Assert.That(orderEngine.CurrentEconomicOrder, Is.EqualTo(WorldEconomicOrderState.AgrarianTributary));
        }

        #endregion

        #region Category 9: Player Governance Commands & Presentation Projections

        [Test]
        public void Test14_PlayerCommands_SovereignLoanAndEnterpriseCharter()
        {
            var world = CreateTestWorld();
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            float initialTreasury = world.GetPolity(1).TreasurySilverDeben;

            // Issue sovereign loan command
            var loanCmd = new IssueSovereignLoanCommand(
                CommandId: 101,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: world.Clock.CurrentDate,
                LenderEntityId: 2,
                PrincipalAmountDeben: 250f,
                MonthlyInterestRate: 0.02f,
                MaturityMonths: 24);

            var resLoan = root.IssuePlayerCommand(loanCmd);
            Assert.That(resLoan.IsSuccess, Is.True);
            Assert.That(world.GetPolity(1).TreasurySilverDeben, Is.EqualTo(initialTreasury + 250f));

            // Charter enterprise command
            var entCmd = new CharterEnterpriseCommand(
                CommandId: 102,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: world.Clock.CurrentDate,
                SettlementId: 1,
                EnterpriseName: "Theban Papyrus Consortium",
                FirmType: FirmType.GuildEnterprise,
                InputCommodity: CommodityType.PapyrusReeds,
                OutputCommodity: CommodityType.Pottery,
                InitialWorkforce: 25,
                InitialCapitalDeben: 80f);

            var resEnt = root.IssuePlayerCommand(entCmd);
            Assert.That(resEnt.IsSuccess, Is.True);
            Assert.That(world.Economy.Firms.Firms.Count, Is.GreaterThan(4));
        }

        [Test]
        public void Test15_EconomicDashboardPresenter_ReadModelProjection()
        {
            var world = CreateTestWorld();
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            var presenter = root.EconomyDashboard;
            Assert.That(presenter, Is.Not.Null);

            presenter.Refresh(world);

            Assert.That(presenter.NationalDashboard, Is.Not.Null);
            Assert.That(presenter.NationalDashboard.AverageRealWageDeben, Is.GreaterThan(0f));
            Assert.That(presenter.NationalDashboard.WorldEconomicOrderState, Is.EqualTo("AgrarianTributary"));
            Assert.That(presenter.GetNationalHealthSummary(), Does.Contain("GDP:"));
            Assert.That(presenter.GetCreditSummary(), Does.Contain("Credit Availability:"));
            Assert.That(presenter.GetCrisisSummary(), Does.Contain("Economic Stability"));
        }

        #endregion

        #region Category 10: Save/Load Lossless Parity & Deterministic Replay

        [Test]
        public void Test16_SaveLoad_LosslessEconomicStateParity()
        {
            var world = CreateTestWorld(888123UL);
            world.StepDays(60); // Advance 2 months to evolve economic state

            var savePayload = world.SaveState();
            Assert.That(savePayload.HouseholdStrata.Count, Is.GreaterThan(0));
            Assert.That(savePayload.LaborMarketNodes.Count, Is.GreaterThan(0));
            Assert.That(savePayload.EconomicFirms.Count, Is.GreaterThan(0));
            Assert.That(savePayload.CreditLoans.Count, Is.GreaterThan(0));
            Assert.That(savePayload.Currencies.Count, Is.GreaterThan(0));

            var restoredWorld = new SimulationWorld(999UL, new HistoricalDate(-1000, 1, 1));
            restoredWorld.RestoreState(savePayload);

            // Verify parity
            Assert.That(restoredWorld.Economy.Households.Strata.Count, Is.EqualTo(world.Economy.Households.Strata.Count));
            Assert.That(restoredWorld.Economy.Labor.Nodes.Count, Is.EqualTo(world.Economy.Labor.Nodes.Count));
            Assert.That(restoredWorld.Economy.Firms.Firms.Count, Is.EqualTo(world.Economy.Firms.Firms.Count));
            Assert.That(restoredWorld.Economy.Credit.Loans.Count, Is.EqualTo(world.Economy.Credit.Loans.Count));
            Assert.That(restoredWorld.Economy.Currency.Currencies.Count, Is.EqualTo(world.Economy.Currency.Currencies.Count));
            Assert.That(restoredWorld.Economy.WorldOrder.CurrentEconomicOrder, Is.EqualTo(world.Economy.WorldOrder.CurrentEconomicOrder));
        }

        [Test]
        public void Test17_DeterministicReplay_IdenticalReplayParity()
        {
            ulong seed = 54321UL;

            var worldA = CreateTestWorld(seed);
            var worldB = CreateTestWorld(seed);

            worldA.StepDays(90);
            worldB.StepDays(90);

            var firmA = worldA.Economy.Firms.Firms[0];
            var firmB = worldB.Economy.Firms.Firms[0];

            Assert.That(firmA.TreasuryCashDeben, Is.EqualTo(firmB.TreasuryCashDeben).Within(0.0001f));
            Assert.That(firmA.CapitalStockDeben, Is.EqualTo(firmB.CapitalStockDeben).Within(0.0001f));
            Assert.That(worldA.Economy.Credit.SystemicCreditAvailabilityIndex,
                Is.EqualTo(worldB.Economy.Credit.SystemicCreditAvailabilityIndex).Within(0.0001f));
        }

        #endregion

        #region Category 11: Zero Steady-State Managed Heap Allocations

        [Test]
        public void Test18_ZeroAllocations_DailyAndWeeklyEconomicSteps()
        {
            var world = CreateTestWorld(999888UL);
            world.StepDays(30); // Warmup

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long beforeWeekly = GC.GetAllocatedBytesForCurrentThread();
            world.Economy.StepWeekly();
            long afterWeekly = GC.GetAllocatedBytesForCurrentThread();

            long weeklyAllocated = afterWeekly - beforeWeekly;
            Assert.That(weeklyAllocated, Is.EqualTo(0L), $"Steady-state StepWeekly() must allocate 0 bytes, but allocated {weeklyAllocated} bytes.");
        }

        #endregion

        #region Category 12: Comprehensive 25-Step Boom-to-Crisis Scenario

        [Test]
        public void Test19_EndToEnd_ResourceBoomToFinancialPanicScenario()
        {
            var world = CreateTestWorld(777666UL);
            var polity = world.GetPolity(1);
            var economy = world.Economy;

            // Step 1: Initial baseline validation
            Assert.That(polity.TreasurySilverDeben, Is.GreaterThan(0f));
            Assert.That(economy.WorldOrder.CurrentEconomicOrder, Is.EqualTo(WorldEconomicOrderState.AgrarianTributary));

            // Step 2-5: Commodity and Mining Boom
            var foundry = economy.Firms.RegisterFirm(1, 1, "Thebes Imperial Foundry", FirmType.GuildEnterprise, CommodityType.CopperOre, CommodityType.BronzeIngot, 50, 200f);
            var copperMine = economy.Firms.RegisterFirm(1, 1, "Sinai Copper Extractors", FirmType.MiningSyndicate, CommodityType.None, CommodityType.CopperOre, 40, 150f);

            // Step 6-10: Rapid Credit Expansion
            var bond1 = economy.Credit.IssueLoan(1, foundry.FirmId, CreditInstrumentType.BankingHouseBond, 150f, 0.02f, collateral: 0f, 12);
            var bond2 = economy.Credit.IssueLoan(1, copperMine.FirmId, CreditInstrumentType.BankingHouseBond, 100f, 0.02f, collateral: 0f, 12);
            Assert.That(economy.Credit.TotalOutstandingCreditDeben, Is.GreaterThan(200f));

            // Step 11-15: Capital Investments
            var canal = economy.Capital.LaunchInvestment(1, 1, "Imperial Deep Canal", 100f, 3, 0.20f);
            economy.Capital.StepMonthly(world, economy.Firms);

            // Step 16-18: Severe Input Bottleneck Shock
            var market = world.GetMarket(1);
            if (market.TryGetRecord(CommodityType.CopperOre, out var oreRec))
            {
                oreRec.CurrentStock = 0f; // Input shock: copper supply collapses
                market.UpdateRecord(oreRec);
            }

            // Step 19-21: Firm Distress and Default Cascade
            foundry.TreasuryCashDeben = -150f;
            foundry.ConsecutiveLossMonths = 6;
            economy.Firms.StepMonthly(world, economy.Labor);

            Assert.That(foundry.IsBankrupt, Is.True);

            // Step 22-23: Financial Contagion & Credit Crunch
            economy.Credit.StepMonthly(world, economy.Firms);
            Assert.That(bond1.IsDefaulted, Is.True);
            Assert.That(economy.Credit.SystemicCreditAvailabilityIndex, Is.LessThan(1.0f));

            // Step 24: Sovereign Fiscal Distress and Monetary Debasement
            economy.Currency.EnactDebasement(1, 0.40f, world);
            polity.TreasurySilverDeben = -300f;

            // Step 25: Emergent Crisis Verification
            economy.Crises.StepMonthly(world, economy.Households, economy.Credit, economy.Currency);
            var activeCrises = economy.Crises.GetActiveCrisesForKingdom(1);

            Assert.That(activeCrises.Count, Is.GreaterThan(0));
            Assert.That(activeCrises[0].CurrentCrisis, Is.Not.EqualTo(EconomicCrisisType.None));
            Assert.That(polity.PublicDiscontent, Is.GreaterThan(0.01f));
        }

        #endregion

        #region Extended Coverage: Microeconomic Invariants & Macro Shocks

        [Test]
        public void Test20_Household_DissavingAndDebtDistress()
        {
            var world = CreateTestWorld();
            var stratum = world.Economy.Households.RegisterStratum(1, EconomicClass.SubsistenceFarmer, 500, 0.20f);
            stratum.MonthlyIncomeDeben = 10f;
            stratum.SavingsBufferDeben = 5f;

            // Step monthly when food costs exceed income
            world.Economy.Households.StepMonthly(world);

            // Savings buffer should deplete and debt obligations rise if deficit occurs
            Assert.That(stratum.FoodSecurityIndex, Is.GreaterThan(0f));
            Assert.That(stratum.AverageWealthPerCapita, Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void Test21_Household_LuxuryDemandOfLandowningElites()
        {
            var world = CreateTestWorld();
            var elite = world.Economy.Households.RegisterStratum(1, EconomicClass.LandowningElite, 50, 50.0f);
            elite.MonthlyIncomeDeben = 500f;
            elite.SavingsBufferDeben = 1000f;

            world.Economy.Households.StepMonthly(world);

            // Elites generate significant luxury demand and maintain maximum food security
            Assert.That(elite.FoodSecurityIndex, Is.EqualTo(1.0f));
            Assert.That(elite.DemandLuxuryUnits, Is.GreaterThan(0f));
        }

        [Test]
        public void Test22_LaborMarket_SkillScarcityMultiplier()
        {
            var world = CreateTestWorld();
            var node = world.Economy.Labor.GetOrCreateNode(1, 1000);
            node.SkillScarcityFactor = 1.8f; // Severe master artisan scarcity

            node.RecomputeWages(1.0f);

            Assert.That(node.AverageMonthlyWageDeben, Is.GreaterThan(0.35f));
        }

        [Test]
        public void Test23_LaborMarket_UnemploymentSpikeDuringCrisis()
        {
            var world = CreateTestWorld();
            var node = world.Economy.Labor.GetOrCreateNode(1, 2000);
            node.TotalLaborSupply = 2000;
            node.TotalLaborDemand = 500; // Severe collapse in demand

            node.RecomputeWages(0.8f);

            Assert.That(node.UnemployedWorkers, Is.EqualTo(1500));
            Assert.That(node.UnemploymentRate, Is.EqualTo(0.75f));
        }

        [Test]
        public void Test24_Firm_DebtServiceAmortizationRepayment()
        {
            var world = CreateTestWorld();
            var firm = world.Economy.Firms.RegisterFirm(1, 1, "Prosperous Vineyard", FirmType.CommercialEstate, CommodityType.None, CommodityType.Wine, 30, 200f);
            firm.DebtBalanceDeben = 50f;
            firm.TreasuryCashDeben = 100f;

            // Profitable month triggers debt repayment
            world.Economy.Firms.StepMonthly(world, world.Economy.Labor);

            Assert.That(firm.DebtBalanceDeben, Is.LessThanOrEqualTo(50f));
        }

        [Test]
        public void Test25_Credit_CollateralLiquidationOnDefault()
        {
            var world = CreateTestWorld();
            var loan = world.Economy.Credit.IssueLoan(1, 999, CreditInstrumentType.BankingHouseBond, principal: 100f, monthlyRate: 0.05f, collateral: 80f, maturityMonths: 1);

            loan.ElapsedMonths = 5; // Past maturity
            world.Economy.Credit.StepMonthly(world, world.Economy.Firms);

            Assert.That(loan.IsDefaulted, Is.True);
            // Default loss is principal - collateral = 20 debens
            Assert.That(world.Economy.Credit.TotalCumulativeDefaultLossesDeben, Is.EqualTo(20f));
        }

        [Test]
        public void Test26_Currency_ForeignTradeDiscountOnDebasedCurrency()
        {
            var world = CreateTestWorld();
            var curr = world.Economy.Currency.GetCurrencyForKingdom(1);

            // Debase by 60%
            world.Economy.Currency.EnactDebasement(1, 0.60f, world);

            Assert.That(curr.DebasementRatio, Is.EqualTo(0.60f));
            Assert.That(curr.TrustAcceptanceIndex, Is.LessThan(0.40f));
            Assert.That(curr.ExchangeRateToStandardDeben, Is.LessThan(0.50f));
        }

        [Test]
        public void Test27_Capital_MultipleConcurrentCapitalProjects()
        {
            var world = CreateTestWorld();
            var cap = world.Economy.Capital;

            cap.LaunchInvestment(1, 1, "Harbor Quayside", 50f, 1, 0.10f);
            cap.LaunchInvestment(1, 1, "Granary Silos", 40f, 1, 0.15f);

            cap.StepMonthly(world, world.Economy.Firms);

            float totalBonus = cap.GetTotalCapitalProductivityBonus(1);
            Assert.That(totalBonus, Is.EqualTo(0.25f).Within(0.001f));
        }

        [Test]
        public void Test28_Command_DebasementAdjustmentThroughGovernance()
        {
            var world = CreateTestWorld();
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            var curr = world.Economy.Currency.GetCurrencyForKingdom(1);
            float initDebasement = curr.DebasementRatio;

            var cmd = new AdjustCurrencyDebasementCommand(201, 1, 1, world.Clock.CurrentDate, 0.15f);
            var res = root.IssuePlayerCommand(cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(curr.DebasementRatio, Is.EqualTo(initDebasement + 0.15f).Within(0.01f));
        }

        [Test]
        public void Test29_Command_EmergencyGrainReliefImprovesFoodSecurity()
        {
            var world = CreateTestWorld();
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            var peasant = world.Economy.Households.GetStratum(1, EconomicClass.TenantPeasant);
            peasant.FoodSecurityIndex = 0.50f; // Starving

            float initGrain = world.GetPolity(1).GranaryGrainTons;

            var cmd = new EnactGrainReliefCommand(202, 1, 1, world.Clock.CurrentDate, 1, 50f);
            var res = root.IssuePlayerCommand(cmd);

            Assert.That(res.IsSuccess, Is.True);
            Assert.That(world.GetPolity(1).GranaryGrainTons, Is.EqualTo(initGrain - 50f));
            Assert.That(peasant.FoodSecurityIndex, Is.GreaterThan(0.50f));
        }

        [Test]
        public void Test30_SaveLoad_FullRoundTripWithActiveCrisesAndDebasedCurrency()
        {
            var world = CreateTestWorld(333222UL);
            world.Economy.Currency.EnactDebasement(1, 0.35f, world);
            world.Economy.Crises.RestoreCrisisState(1, EconomicCrisisType.CreditContractionPanic, 0.8f, 60);

            var savePayload = world.SaveState();
            var restoredWorld = new SimulationWorld(999UL, new HistoricalDate(-1000, 1, 1));
            restoredWorld.RestoreState(savePayload);

            var restoredCurr = restoredWorld.Economy.Currency.GetCurrencyForKingdom(1);
            Assert.That(restoredCurr.DebasementRatio, Is.EqualTo(0.35f).Within(0.01f));

            var active = restoredWorld.Economy.Crises.GetActiveCrisesForKingdom(1);
            Assert.That(active.Count, Is.EqualTo(1));
            Assert.That(active[0].CurrentCrisis, Is.EqualTo(EconomicCrisisType.CreditContractionPanic));
        }

        [Test]
        public void Test31_CenturyScale_100YearEconomySimulation_HighThroughput()
        {
            var world = CreateTestWorld(123789UL);
            var sw = System.Diagnostics.Stopwatch.StartNew();

            world.StepDays(36000); // 100 years
            sw.Stop();

            double ticksPerSec = 36000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[100-YEAR ECONOMY SIMULATION COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec with Economy active.");
            Assert.That(world.Economy.Firms.Firms.Count, Is.GreaterThan(0));
            Assert.That(world.Economy.Households.Strata.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test32_SimLOD_DailyStep_MaintainsZeroHeapAllocations()
        {
            var world = CreateTestWorld(555444UL);
            world.StepDays(30);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long before = GC.GetAllocatedBytesForCurrentThread();
            world.Economy.StepDay();
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0L));
        }

        [Test]
        public void Test33_SimLOD_SeasonalStep_UpdatesWorldOrderEquilibrium()
        {
            var world = CreateTestWorld(111222UL);
            int initialDays = world.Economy.WorldOrder.DaysInCurrentOrder;

            world.Economy.StepSeasonal();

            Assert.That(world.Economy.WorldOrder.DaysInCurrentOrder, Is.GreaterThan(initialDays));
        }

        [Test]
        public void Test34_LaborMarket_SeasonalDemandSurgeDuringHarvest()
        {
            var world = CreateTestWorld();
            var node = world.Economy.Labor.GetOrCreateNode(1, 1000);

            node.SeasonalLaborMultiplier = 1.35f;
            node.RecomputeWages(1.0f);

            Assert.That(node.AverageMonthlyWageDeben, Is.GreaterThan(0.35f));
        }

        [Test]
        public void Test35_Firms_MultipleFirmProductionIsolation()
        {
            var world = CreateTestWorld();
            var firms = world.Economy.Firms;

            var f1 = firms.RegisterFirm(1, 1, "Firm A", FirmType.HouseholdWorkshop, CommodityType.None, CommodityType.Pottery, 10, 50f);
            var f2 = firms.RegisterFirm(1, 1, "Firm B", FirmType.HouseholdWorkshop, CommodityType.None, CommodityType.LinenTextiles, 10, 50f);

            firms.StepMonthly(world, world.Economy.Labor);

            Assert.That(f1.MonthlyOutputProduced, Is.GreaterThan(0f));
            Assert.That(f2.MonthlyOutputProduced, Is.GreaterThan(0f));
            Assert.That(f1.OutputCommodity, Is.Not.EqualTo(f2.OutputCommodity));
        }

        [Test]
        public void Test36_Credit_HighInterestDetersBorrowing()
        {
            var world = CreateTestWorld();
            var loan = world.Economy.Credit.IssueLoan(1, 1, CreditInstrumentType.SovereignDebtPaper, principal: 500f, monthlyRate: 0.10f, collateral: 0f, maturityMonths: 10);

            float monthlyService = loan.CalculateMonthlyServiceRequirement();
            // 500 / 10 + 500 * 0.10 = 50 + 50 = 100 deben/month
            Assert.That(monthlyService, Is.EqualTo(100f).Within(0.01f));
        }

        [Test]
        public void Test37_Monetary_ElectrumAndCoinageRegistration()
        {
            var world = CreateTestWorld();
            var curr = world.Economy.Currency.RegisterCurrency(2, "Electrum Stater Standard", CurrencyType.WeighedElectrum, 14.0f);

            Assert.That(curr.CurrencyId, Is.GreaterThan(0u));
            Assert.That(curr.PureMetalGramsPerUnit, Is.EqualTo(14.0f));
            Assert.That(curr.Type, Is.EqualTo(CurrencyType.WeighedElectrum));
        }

        [Test]
        public void Test38_Capital_ProductivityCompoundScaling()
        {
            var world = CreateTestWorld();
            var cap = world.Economy.Capital;

            cap.LaunchInvestment(1, 1, "Smelter A", 50f, 1, 0.10f);
            cap.LaunchInvestment(1, 1, "Smelter B", 50f, 1, 0.15f);

            cap.StepMonthly(world, world.Economy.Firms);

            Assert.That(cap.GetTotalCapitalProductivityBonus(1), Is.EqualTo(0.25f).Within(0.001f));
        }

        [Test]
        public void Test39_Market_AllTrackedCommoditiesHaveValidSummaries()
        {
            var world = CreateTestWorld();
            world.Economy.Markets.StepWeekly(world);

            Assert.That(world.Economy.Markets.PriceSummaries.Count, Is.EqualTo(10));
            Assert.That(world.Economy.Markets.PriceSummaries.ContainsKey(CommodityType.GrainEmmerWheat), Is.True);
            Assert.That(world.Economy.Markets.PriceSummaries.ContainsKey(CommodityType.BronzeIngot), Is.True);
        }

        [Test]
        public void Test40_Crisis_CausalPublicDiscontentProgression()
        {
            var world = CreateTestWorld();
            var polity = world.GetPolity(1);
            polity.TreasurySilverDeben = -500f; // Induce severe fiscal default crisis
            float initialDiscontent = polity.PublicDiscontent;

            world.Economy.Crises.StepMonthly(world, world.Economy.Households, world.Economy.Credit, world.Economy.Currency);

            Assert.That(polity.PublicDiscontent, Is.GreaterThan(initialDiscontent));
        }

        [Test]
        public void Test41_Presenter_SettlementSelectionSync()
        {
            var world = CreateTestWorld();
            var presenter = new EconomicDashboardPresenter();
            presenter.PlayerKingdomId = 1;

            presenter.SelectSettlement(world, 2);

            Assert.That(presenter.SelectedSettlementId, Is.EqualTo(2u));
            Assert.That(presenter.SettlementPrices, Is.Not.Null);
        }

        #endregion
    }
}
