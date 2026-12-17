using System;
using Game.Gameplay.MerchantSlice;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class MerchantVerticalSliceTests
    {
        [Test]
        public void FullMission_PurchaseLoadDriveTransferSailUnloadSell_CompletesWithExactProfit()
        {
            var session = new MerchantTradeSession();
            var mission = new MerchantMissionState();

            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.SpeakToMerchant));
            Assert.That(session.MoneyDeben, Is.EqualTo(200));

            mission.MarkSpokeToThebesMerchant(session);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.BuyGoods));

            // Buy 3 Grain (3*12=36d, weight 3) and 3 Timber (3*20=60d, weight 6) and 1 Copper (30d, weight 2) => 126d, weight 11/16
            Assert.That(session.TryBuy(MerchantCommodity.Grain, 3, out string err1, "tx_buy_g1"), Is.True, err1);
            Assert.That(session.TryBuy(MerchantCommodity.Timber, 3, out string err2, "tx_buy_t1"), Is.True, err2);
            Assert.That(session.TryBuy(MerchantCommodity.Copper, 1, out string err3, "tx_buy_c1"), Is.True, err3);
            Assert.That(session.MoneyDeben, Is.EqualTo(74));
            Assert.That(session.PlayerCargo.UsedCapacityUnits, Is.EqualTo(11));

            mission.Evaluate(session, TransportMode.OnFoot, false, false, false);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.LoadCart));

            // Load cart completely
            int movedToCart = session.TransferAll(session.PlayerCargo, session.CartCargo, out _);
            Assert.That(movedToCart, Is.EqualTo(7));
            Assert.That(session.PlayerCargo.TotalItemCount, Is.EqualTo(0));
            Assert.That(session.CartCargo.UsedCapacityUnits, Is.EqualTo(11));

            mission.Evaluate(session, TransportMode.OnFoot, false, false, false);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.DriveToHarbor));

            // Drive cart to harbor
            mission.Evaluate(session, TransportMode.DrivingCart, cartNearHarbor: true, boatNearMemphisDock: false, playerAtMemphis: false);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.TransferToBoat));

            // Exit cart and transfer to boat
            int movedToBoat = session.TransferAll(session.CartCargo, session.BoatCargo, out _);
            Assert.That(movedToBoat, Is.EqualTo(7));
            Assert.That(session.CartCargo.TotalItemCount, Is.EqualTo(0));
            Assert.That(session.BoatCargo.UsedCapacityUnits, Is.EqualTo(11));

            mission.Evaluate(session, TransportMode.OnFoot, cartNearHarbor: true, boatNearMemphisDock: false, playerAtMemphis: false);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.BoardBoat));

            // Board boat and sail
            mission.Evaluate(session, TransportMode.SailingBoat, cartNearHarbor: true, boatNearMemphisDock: false, playerAtMemphis: false);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.SailToDestination));

            // Reach Memphis waters
            mission.Evaluate(session, TransportMode.SailingBoat, cartNearHarbor: false, boatNearMemphisDock: true, playerAtMemphis: true);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.DockAndUnload));

            // Exit boat and unload at Memphis pier
            int unloaded = session.TransferAll(session.BoatCargo, session.MemphisDockCargo, out _);
            Assert.That(unloaded, Is.EqualTo(7));
            Assert.That(session.BoatCargo.TotalItemCount, Is.EqualTo(0));
            mission.MarkUnloadedAtMemphis(session);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.SellCargo));

            // Sell all at Memphis: 3*22 + 3*38 + 1*54 = 66 + 114 + 54 = 234 Deben gross; +50 mission bonus
            var sale = session.SellAllAtMemphis(includePlayerSatchel: true, transactionId: "tx_memphis_sale_1");
            Assert.That(sale.GrainSold, Is.EqualTo(3));
            Assert.That(sale.TimberSold, Is.EqualTo(3));
            Assert.That(sale.CopperSold, Is.EqualTo(1));
            Assert.That(sale.GrossRevenueDeben, Is.EqualTo(234));

            mission.Evaluate(session, TransportMode.OnFoot, cartNearHarbor: false, boatNearMemphisDock: true, playerAtMemphis: true);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.Completed));
            Assert.That(session.BonusEarnedDeben, Is.EqualTo(50));
            Assert.That(session.MoneyDeben, Is.EqualTo(74 + 234 + 50)); // 358 Deben
            Assert.That(session.LastSaleSummary.NetProfitDeben, Is.EqualTo(234 + 50 - 126)); // +158 profit

            // Repeated evaluation or bonus attempt cannot duplicate money
            mission.Evaluate(session, TransportMode.OnFoot, false, true, true);
            Assert.That(session.TryGrantMissionCompletionBonus(), Is.False);
            Assert.That(session.MoneyDeben, Is.EqualTo(358));
        }

        [Test]
        public void TradeSession_PreventsNegativeOverbudgetOverflowAndDuplicateTransactions()
        {
            var session = new MerchantTradeSession(startingMoney: 100);

            Assert.That(session.TryBuy(MerchantCommodity.Grain, 0, out _), Is.False);
            Assert.That(session.TryBuy(MerchantCommodity.Grain, -3, out _), Is.False);
            Assert.That(session.TryBuy(MerchantCommodity.Copper, 4, out _), Is.False); // 120 > 100

            // Satchel capacity is 16: buying 9 Grain costs 108 (>100), so buy 8 Grain = 96d -> OK
            Assert.That(session.TryBuy(MerchantCommodity.Grain, 8, out _, "dup_tx"), Is.True);
            Assert.That(session.MoneyDeben, Is.EqualTo(4));
            // Duplicate tx rejected even if money granted
            Assert.That(session.TryBuy(MerchantCommodity.Grain, 1, out _, "dup_tx"), Is.False);

            // Cannot sell what is not owned
            Assert.That(session.TrySell(session.MemphisDockCargo, MerchantCommodity.Grain, 1, out _, out _), Is.False);
            Assert.That(session.TrySell(session.PlayerCargo, MerchantCommodity.Timber, 1, out _, out _), Is.False);
            Assert.That(session.TrySell(session.PlayerCargo, MerchantCommodity.Grain, -1, out _, out _), Is.False);
        }

        [Test]
        public void VehicleCapacities_EnforceLimitsWithoutDuplication()
        {
            var session = new MerchantTradeSession(startingMoney: 2000);

            // Fill player satchel (cap 16 -> 16 Grain), load to cart (cap 24 -> 16 used, 8 left)
            Assert.That(session.TryBuy(MerchantCommodity.Grain, 16, out _), Is.True);
            Assert.That(session.TryBuy(MerchantCommodity.Grain, 1, out _), Is.False); // Player full

            Assert.That(session.TransferAll(session.PlayerCargo, session.CartCargo, out _), Is.EqualTo(16));
            Assert.That(session.PlayerCargo.UsedCapacityUnits, Is.EqualTo(0));
            Assert.That(session.CartCargo.UsedCapacityUnits, Is.EqualTo(16));

            // Buy 6 Timber (weight 12): fits in satchel (12/16), only 4 Timber (weight 8) fits into remaining Cart capacity (8/24)
            Assert.That(session.TryBuy(MerchantCommodity.Timber, 6, out _), Is.True);
            int secondMoved = session.TransferAll(session.PlayerCargo, session.CartCargo, out _);
            Assert.That(secondMoved, Is.EqualTo(4));
            Assert.That(session.CartCargo.UsedCapacityUnits, Is.EqualTo(24));
            Assert.That(session.PlayerCargo.GetQuantity(MerchantCommodity.Timber), Is.EqualTo(2));

            // Exceeding Cart cap via TryTransfer is blocked cleanly
            Assert.That(session.TryTransfer(session.PlayerCargo, session.CartCargo, MerchantCommodity.Timber, 1, out _), Is.False);
        }

        [Test]
        public void Reset_RestoresCleanStateForReplay()
        {
            var session = new MerchantTradeSession();
            var mission = new MerchantMissionState();

            mission.MarkSpokeToThebesMerchant(session);
            session.TryBuy(MerchantCommodity.Grain, 2, out _, "r1");
            session.TryGrantMissionCompletionBonus();

            session.Reset();
            mission.Reset();

            Assert.That(session.MoneyDeben, Is.EqualTo(MerchantTradeSession.DefaultStartingMoney));
            Assert.That(session.PlayerCargo.TotalItemCount, Is.EqualTo(0));
            Assert.That(session.HasTransaction("r1"), Is.False);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.SpeakToMerchant));
            Assert.That(mission.ArrivalNotified, Is.False);
            Assert.That(session.TryBuy(MerchantCommodity.Grain, 2, out _, "r1"), Is.True);
        }

        [Test]
        public void MemphisArrivalEvaluator_DetectsForgivingZoneAcrossAnglesAndRejectsDistantPositions()
        {
            // Inside forgiving 28m x 36m Memphis harbor trigger box centered at (55, 265)
            Assert.That(MerchantDockArrivalEvaluator.IsInsideArrivalZone(44f, 250f), Is.True);
            Assert.That(MerchantDockArrivalEvaluator.IsInsideArrivalZone(55f, 265f), Is.True);
            Assert.That(MerchantDockArrivalEvaluator.IsInsideArrivalZone(67f, 279f), Is.True);
            Assert.That(MerchantDockArrivalEvaluator.IsInsideArrivalZone(48.5f, 248f), Is.True);

            // Far away (Thebes harbor, mid-river, or north past pier) must not trigger
            Assert.That(MerchantDockArrivalEvaluator.IsInsideArrivalZone(48.5f, 120f), Is.False);
            Assert.That(MerchantDockArrivalEvaluator.IsInsideArrivalZone(55f, 210f), Is.False);
            Assert.That(MerchantDockArrivalEvaluator.IsInsideArrivalZone(55f, 290f), Is.False);
            Assert.That(MerchantDockArrivalEvaluator.IsInsideArrivalZone(82f, 265f), Is.False);

            // Approach radius triggers outside the dock zone before entering
            Assert.That(MerchantDockArrivalEvaluator.IsApproachingZone(55f, 225f), Is.True);
            Assert.That(MerchantDockArrivalEvaluator.IsApproachingZone(55f, 265f), Is.False);
            Assert.That(MerchantDockArrivalEvaluator.IsApproachingZone(55f, 160f), Is.False);
        }

        [Test]
        public void MemphisArrival_TriggersExactlyOnceAndSupportsRepeatedVehicleToggles()
        {
            var session = new MerchantTradeSession();
            var mission = new MerchantMissionState();

            mission.MarkSpokeToThebesMerchant(session);
            Assert.That(session.TryBuy(MerchantCommodity.Grain, 2, out _), Is.True);
            Assert.That(session.TryBuy(MerchantCommodity.Timber, 2, out _), Is.True);
            Assert.That(session.TransferAll(session.PlayerCargo, session.CartCargo, out _), Is.EqualTo(4));

            // Repeated Cart mount/dismount before reaching harbor preserves cargo & mission state
            mission.Evaluate(session, TransportMode.DrivingCart, false, false, false);
            mission.Evaluate(session, TransportMode.OnFoot, false, false, false);
            mission.Evaluate(session, TransportMode.DrivingCart, false, false, false);
            mission.Evaluate(session, TransportMode.DrivingCart, cartNearHarbor: true, false, false);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.TransferToBoat));

            // Cannot prematurely trigger arrival without boarding/cargo at boat
            Assert.That(mission.TryTriggerMemphisArrival(session), Is.False);

            Assert.That(session.TransferAll(session.CartCargo, session.BoatCargo, out _), Is.EqualTo(4));
            // Repeated Boat mount/dismount at dock preserves cargo
            mission.Evaluate(session, TransportMode.SailingBoat, true, false, false);
            mission.Evaluate(session, TransportMode.OnFoot, true, false, false);
            mission.Evaluate(session, TransportMode.SailingBoat, true, false, false);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.SailToDestination));

            // Arrival fires exact-once -> transitions straight to DockAndUnload
            Assert.That(mission.TryTriggerMemphisArrival(session), Is.True);
            Assert.That(mission.ArrivalNotified, Is.True);
            Assert.That(mission.ReachedMemphisWaters, Is.True);
            Assert.That(mission.CurrentStep, Is.EqualTo(MerchantMissionStep.DockAndUnload));
            Assert.That(mission.TryTriggerMemphisArrival(session), Is.False);
            Assert.That(session.MoneyDeben, Is.EqualTo(200 - (2 * 12 + 2 * 20)));

            // Reset clears arrival lock
            mission.Reset();
            Assert.That(mission.ArrivalNotified, Is.False);
            Assert.That(mission.ReachedMemphisWaters, Is.False);
        }
    }
}
