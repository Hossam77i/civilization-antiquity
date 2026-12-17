using System;
using System.Collections.Generic;

namespace Game.Gameplay.MerchantSlice
{
    public enum MerchantCommodity
    {
        Grain = 0,
        Copper = 1,
        Timber = 2
    }

    public enum MerchantMissionStep
    {
        SpeakToMerchant = 0,
        BuyGoods = 1,
        LoadCart = 2,
        DriveToHarbor = 3,
        TransferToBoat = 4,
        BoardBoat = 5,
        SailToDestination = 6,
        DockAndUnload = 7,
        SellCargo = 8,
        Completed = 9
    }

    public enum TransportMode
    {
        OnFoot = 0,
        DrivingCart = 1,
        SailingBoat = 2
    }

    public readonly struct MerchantCommodityInfo
    {
        public readonly MerchantCommodity Commodity;
        public readonly string DisplayName;
        public readonly int WeightPerUnit;
        public readonly int ThebesBuyPriceDeben;
        public readonly int MemphisSellPriceDeben;

        public MerchantCommodityInfo(
            MerchantCommodity commodity,
            string displayName,
            int weightPerUnit,
            int thebesBuyPriceDeben,
            int memphisSellPriceDeben)
        {
            Commodity = commodity;
            DisplayName = displayName;
            WeightPerUnit = weightPerUnit;
            ThebesBuyPriceDeben = thebesBuyPriceDeben;
            MemphisSellPriceDeben = memphisSellPriceDeben;
        }
    }

    public sealed class CargoInventory
    {
        private readonly Dictionary<MerchantCommodity, int> _quantities = new Dictionary<MerchantCommodity, int>
        {
            { MerchantCommodity.Grain, 0 },
            { MerchantCommodity.Copper, 0 },
            { MerchantCommodity.Timber, 0 }
        };

        public int MaxCapacityUnits { get; }

        public CargoInventory(int maxCapacityUnits)
        {
            if (maxCapacityUnits < 0) throw new ArgumentOutOfRangeException(nameof(maxCapacityUnits));
            MaxCapacityUnits = maxCapacityUnits;
        }

        public int GetQuantity(MerchantCommodity commodity)
        {
            return _quantities.TryGetValue(commodity, out int q) ? q : 0;
        }

        public int UsedCapacityUnits
        {
            get
            {
                int total = 0;
                foreach (var kvp in _quantities)
                {
                    total += kvp.Value * MerchantCatalog.GetInfo(kvp.Key).WeightPerUnit;
                }
                return total;
            }
        }

        public int RemainingCapacityUnits => Math.Max(0, MaxCapacityUnits - UsedCapacityUnits);

        public int TotalItemCount
        {
            get
            {
                int total = 0;
                foreach (var kvp in _quantities)
                {
                    total += kvp.Value;
                }
                return total;
            }
        }

        public bool CanFit(MerchantCommodity commodity, int quantity)
        {
            if (quantity <= 0) return false;
            int weight = MerchantCatalog.GetInfo(commodity).WeightPerUnit;
            long added = (long)quantity * weight;
            return UsedCapacityUnits + added <= MaxCapacityUnits;
        }

        public bool TryAdd(MerchantCommodity commodity, int quantity)
        {
            if (!CanFit(commodity, quantity)) return false;
            _quantities[commodity] = GetQuantity(commodity) + quantity;
            return true;
        }

        public bool TryRemove(MerchantCommodity commodity, int quantity)
        {
            if (quantity <= 0) return false;
            int cur = GetQuantity(commodity);
            if (cur < quantity) return false;
            _quantities[commodity] = cur - quantity;
            return true;
        }

        public void Clear()
        {
            _quantities[MerchantCommodity.Grain] = 0;
            _quantities[MerchantCommodity.Copper] = 0;
            _quantities[MerchantCommodity.Timber] = 0;
        }

        public string FormatCompactSummary()
        {
            return $"G:{GetQuantity(MerchantCommodity.Grain)} T:{GetQuantity(MerchantCommodity.Timber)} C:{GetQuantity(MerchantCommodity.Copper)}";
        }
    }

    public static class MerchantCatalog
    {
        private static readonly MerchantCommodityInfo[] Infos =
        {
            new MerchantCommodityInfo(MerchantCommodity.Grain, "Emmer Grain", 1, 12, 22),
            new MerchantCommodityInfo(MerchantCommodity.Copper, "Copper Ingots", 2, 30, 54),
            new MerchantCommodityInfo(MerchantCommodity.Timber, "Cedar Timber", 2, 20, 38)
        };

        public static IReadOnlyList<MerchantCommodityInfo> All => Infos;

        public static MerchantCommodityInfo GetInfo(MerchantCommodity commodity)
        {
            return Infos[(int)commodity];
        }
    }

    public struct SaleSummary
    {
        public int GrainSold;
        public int TimberSold;
        public int CopperSold;
        public int GrossRevenueDeben;
        public int MissionBonusDeben;
        public int NetProfitDeben;
    }

    public sealed class MerchantTradeSession
    {
        public const int DefaultStartingMoney = 200;
        public const int PlayerCapacity = 16;
        public const int CartCapacity = 24;
        public const int BoatCapacity = 36;
        public const int MemphisDockCapacity = 48;
        public const int DefaultCompletionBonus = 50;

        private readonly HashSet<string> _committedTransactions = new HashSet<string>(StringComparer.Ordinal);

        public int StartingMoneyDeben { get; }
        public int MoneyDeben { get; private set; }
        public int TotalSpentDeben { get; private set; }
        public int TotalRevenueDeben { get; private set; }
        public int BonusEarnedDeben { get; private set; }

        public int PurchasedGrainTotal { get; private set; }
        public int PurchasedTimberTotal { get; private set; }
        public int PurchasedCopperTotal { get; private set; }

        public CargoInventory PlayerCargo { get; } = new CargoInventory(PlayerCapacity);
        public CargoInventory CartCargo { get; } = new CargoInventory(CartCapacity);
        public CargoInventory BoatCargo { get; } = new CargoInventory(BoatCapacity);
        public CargoInventory MemphisDockCargo { get; } = new CargoInventory(MemphisDockCapacity);

        public SaleSummary LastSaleSummary { get; private set; }

        public MerchantTradeSession(int startingMoney = DefaultStartingMoney)
        {
            StartingMoneyDeben = startingMoney;
            Reset();
        }

        public void Reset()
        {
            MoneyDeben = StartingMoneyDeben;
            TotalSpentDeben = 0;
            TotalRevenueDeben = 0;
            BonusEarnedDeben = 0;
            PurchasedGrainTotal = 0;
            PurchasedTimberTotal = 0;
            PurchasedCopperTotal = 0;
            PlayerCargo.Clear();
            CartCargo.Clear();
            BoatCargo.Clear();
            MemphisDockCargo.Clear();
            _committedTransactions.Clear();
            LastSaleSummary = default;
        }

        public bool HasTransaction(string transactionId)
        {
            return !string.IsNullOrEmpty(transactionId) && _committedTransactions.Contains(transactionId);
        }

        public bool TryBuy(MerchantCommodity commodity, int quantity, out string error, string transactionId = null)
        {
            error = string.Empty;
            if (!string.IsNullOrEmpty(transactionId) && _committedTransactions.Contains(transactionId))
            {
                error = "Duplicate transaction rejected.";
                return false;
            }
            if (quantity <= 0)
            {
                error = "Quantity must be positive.";
                return false;
            }

            var info = MerchantCatalog.GetInfo(commodity);
            long costLong = (long)info.ThebesBuyPriceDeben * quantity;
            if (costLong > MoneyDeben)
            {
                error = $"Insufficient Deben (need {costLong}d, have {MoneyDeben}d).";
                return false;
            }

            if (!PlayerCargo.CanFit(commodity, quantity))
            {
                error = $"Merchant satchel full ({PlayerCargo.UsedCapacityUnits}/{PlayerCargo.MaxCapacityUnits} cap). Load cart first!";
                return false;
            }

            if (!PlayerCargo.TryAdd(commodity, quantity))
            {
                error = "Failed to store cargo in satchel.";
                return false;
            }

            int cost = (int)costLong;
            MoneyDeben -= cost;
            TotalSpentDeben += cost;

            switch (commodity)
            {
                case MerchantCommodity.Grain: PurchasedGrainTotal += quantity; break;
                case MerchantCommodity.Timber: PurchasedTimberTotal += quantity; break;
                case MerchantCommodity.Copper: PurchasedCopperTotal += quantity; break;
            }

            if (!string.IsNullOrEmpty(transactionId))
            {
                _committedTransactions.Add(transactionId);
            }
            return true;
        }

        public bool TryTransfer(CargoInventory source, CargoInventory destination, MerchantCommodity commodity, int quantity, out string error)
        {
            error = string.Empty;
            if (source == null || destination == null || ReferenceEquals(source, destination))
            {
                error = "Invalid transfer containers.";
                return false;
            }
            if (quantity <= 0)
            {
                error = "Quantity must be positive.";
                return false;
            }
            if (source.GetQuantity(commodity) < quantity)
            {
                error = $"Not enough {MerchantCatalog.GetInfo(commodity).DisplayName} in source.";
                return false;
            }
            if (!destination.CanFit(commodity, quantity))
            {
                error = $"Destination capacity exceeded ({destination.UsedCapacityUnits}/{destination.MaxCapacityUnits}).";
                return false;
            }

            source.TryRemove(commodity, quantity);
            destination.TryAdd(commodity, quantity);
            return true;
        }

        public int TransferAll(CargoInventory source, CargoInventory destination, out string note)
        {
            int moved = 0;
            note = string.Empty;
            if (source == null || destination == null || ReferenceEquals(source, destination)) return 0;

            for (int i = 0; i < MerchantCatalog.All.Count; i++)
            {
                var c = MerchantCatalog.All[i].Commodity;
                int avail = source.GetQuantity(c);
                if (avail <= 0) continue;

                int weight = MerchantCatalog.All[i].WeightPerUnit;
                int canMove = Math.Min(avail, destination.RemainingCapacityUnits / Math.Max(1, weight));
                if (canMove > 0 && TryTransfer(source, destination, c, canMove, out _))
                {
                    moved += canMove;
                }
            }

            if (moved == 0 && source.TotalItemCount > 0)
            {
                note = "Destination vehicle capacity is full.";
            }
            return moved;
        }

        public bool TrySell(CargoInventory source, MerchantCommodity commodity, int quantity, out int revenueDeben, out string error, string transactionId = null)
        {
            revenueDeben = 0;
            error = string.Empty;
            if (!string.IsNullOrEmpty(transactionId) && _committedTransactions.Contains(transactionId))
            {
                error = "Duplicate sale transaction rejected.";
                return false;
            }
            if (source == null)
            {
                error = "No cargo inventory selected.";
                return false;
            }
            if (quantity <= 0)
            {
                error = "Quantity must be positive.";
                return false;
            }
            if (source.GetQuantity(commodity) < quantity)
            {
                error = $"You do not hold {quantity} units of {MerchantCatalog.GetInfo(commodity).DisplayName}.";
                return false;
            }

            var info = MerchantCatalog.GetInfo(commodity);
            source.TryRemove(commodity, quantity);
            revenueDeben = info.MemphisSellPriceDeben * quantity;
            MoneyDeben += revenueDeben;
            TotalRevenueDeben += revenueDeben;

            if (!string.IsNullOrEmpty(transactionId))
            {
                _committedTransactions.Add(transactionId);
            }
            return true;
        }

        public SaleSummary SellAllAtMemphis(bool includePlayerSatchel = true, string transactionId = null)
        {
            if (!string.IsNullOrEmpty(transactionId) && _committedTransactions.Contains(transactionId))
            {
                return default;
            }

            var summary = new SaleSummary();
            SellInventoryIntoSummary(MemphisDockCargo, ref summary);
            if (includePlayerSatchel)
            {
                SellInventoryIntoSummary(PlayerCargo, ref summary);
            }

            summary.NetProfitDeben = TotalRevenueDeben - TotalSpentDeben;
            if (summary.GrossRevenueDeben > 0)
            {
                LastSaleSummary = summary;
                if (!string.IsNullOrEmpty(transactionId))
                {
                    _committedTransactions.Add(transactionId);
                }
            }
            return summary;
        }

        public bool TryGrantMissionCompletionBonus(int bonusDeben = DefaultCompletionBonus, string transactionId = "mission_complete_bonus")
        {
            if (bonusDeben <= 0) return false;
            if (string.IsNullOrEmpty(transactionId)) transactionId = "mission_complete_bonus";
            if (_committedTransactions.Contains(transactionId)) return false;

            _committedTransactions.Add(transactionId);
            MoneyDeben += bonusDeben;
            BonusEarnedDeben += bonusDeben;
            var s = LastSaleSummary;
            s.MissionBonusDeben = BonusEarnedDeben;
            s.NetProfitDeben = TotalRevenueDeben + BonusEarnedDeben - TotalSpentDeben;
            LastSaleSummary = s;
            return true;
        }

        private void SellInventoryIntoSummary(CargoInventory inv, ref SaleSummary summary)
        {
            if (inv == null) return;
            for (int i = 0; i < MerchantCatalog.All.Count; i++)
            {
                var info = MerchantCatalog.All[i];
                int qty = inv.GetQuantity(info.Commodity);
                if (qty <= 0) continue;
                if (TrySell(inv, info.Commodity, qty, out int rev, out _))
                {
                    summary.GrossRevenueDeben += rev;
                    switch (info.Commodity)
                    {
                        case MerchantCommodity.Grain: summary.GrainSold += qty; break;
                        case MerchantCommodity.Timber: summary.TimberSold += qty; break;
                        case MerchantCommodity.Copper: summary.CopperSold += qty; break;
                    }
                }
            }
        }
    }

    public static class MerchantDockArrivalEvaluator
    {
        public const float MemphisZoneCenterX = 55f;
        public const float MemphisZoneCenterZ = 265f;
        public const float DefaultHalfExtentX = 14f;
        public const float DefaultHalfExtentZ = 18f;
        public const float DefaultApproachRadius = 52f;

        public static bool IsInsideArrivalZone(
            float x,
            float z,
            float centerX = MemphisZoneCenterX,
            float centerZ = MemphisZoneCenterZ,
            float halfExtentX = DefaultHalfExtentX,
            float halfExtentZ = DefaultHalfExtentZ)
        {
            return Math.Abs(x - centerX) <= halfExtentX &&
                   Math.Abs(z - centerZ) <= halfExtentZ;
        }

        public static bool IsApproachingZone(
            float x,
            float z,
            float centerX = MemphisZoneCenterX,
            float centerZ = MemphisZoneCenterZ,
            float approachRadius = DefaultApproachRadius,
            float halfExtentX = DefaultHalfExtentX,
            float halfExtentZ = DefaultHalfExtentZ)
        {
            if (IsInsideArrivalZone(x, z, centerX, centerZ, halfExtentX, halfExtentZ))
            {
                return false;
            }
            float dx = x - centerX;
            float dz = z - centerZ;
            return (dx * dx + dz * dz) <= (approachRadius * approachRadius);
        }
    }

    public sealed class MerchantMissionState
    {
        public const int RequiredMinGrain = 2;
        public const int RequiredMinTimber = 2;

        public MerchantMissionStep CurrentStep { get; private set; } = MerchantMissionStep.SpeakToMerchant;
        public bool SpokeToThebesMerchant { get; private set; }
        public bool DroveCartToHarbor { get; private set; }
        public bool BoardedBoatOnce { get; private set; }
        public bool ReachedMemphisWaters { get; private set; }
        public bool ArrivalNotified { get; private set; }
        public bool UnloadedAtMemphis { get; private set; }
        public bool CompletionRecorded { get; private set; }

        public void Reset()
        {
            CurrentStep = MerchantMissionStep.SpeakToMerchant;
            SpokeToThebesMerchant = false;
            DroveCartToHarbor = false;
            BoardedBoatOnce = false;
            ReachedMemphisWaters = false;
            ArrivalNotified = false;
            UnloadedAtMemphis = false;
            CompletionRecorded = false;
        }

        public bool TryTriggerMemphisArrival(MerchantTradeSession session)
        {
            if (session == null || ArrivalNotified || CurrentStep == MerchantMissionStep.Completed)
            {
                return false;
            }
            if (!BoardedBoatOnce && session.BoatCargo.TotalItemCount == 0)
            {
                return false;
            }

            ArrivalNotified = true;
            ReachedMemphisWaters = true;
            Evaluate(session, TransportMode.SailingBoat, cartNearHarbor: true, boatNearMemphisDock: true, playerAtMemphis: false);
            return true;
        }

        public void MarkSpokeToThebesMerchant(MerchantTradeSession session)
        {
            SpokeToThebesMerchant = true;
            Evaluate(session, TransportMode.OnFoot, false, false, false);
        }

        public void MarkUnloadedAtMemphis(MerchantTradeSession session)
        {
            UnloadedAtMemphis = true;
            Evaluate(session, TransportMode.OnFoot, true, true, true);
        }

        public void Evaluate(
            MerchantTradeSession session,
            TransportMode activeMode,
            bool cartNearHarbor,
            bool boatNearMemphisDock,
            bool playerAtMemphis)
        {
            if (session == null) return;
            if (CurrentStep == MerchantMissionStep.Completed) return;

            bool hasEnoughPurchased =
                session.PurchasedGrainTotal >= RequiredMinGrain &&
                session.PurchasedTimberTotal >= RequiredMinTimber;

            if (activeMode == TransportMode.DrivingCart && cartNearHarbor && session.CartCargo.TotalItemCount > 0)
            {
                DroveCartToHarbor = true;
            }
            if (activeMode == TransportMode.SailingBoat)
            {
                BoardedBoatOnce = true;
            }
            if (boatNearMemphisDock)
            {
                ReachedMemphisWaters = true;
            }
            if (ReachedMemphisWaters &&
                session.MemphisDockCargo.TotalItemCount > 0 &&
                session.BoatCargo.TotalItemCount == 0)
            {
                UnloadedAtMemphis = true;
            }

            // Completion check: sold cargo at Memphis after unloading
            if (UnloadedAtMemphis &&
                session.TotalRevenueDeben > 0 &&
                session.MemphisDockCargo.TotalItemCount == 0 &&
                session.BoatCargo.TotalItemCount == 0 &&
                session.CartCargo.TotalItemCount == 0 &&
                session.PlayerCargo.TotalItemCount == 0)
            {
                CurrentStep = MerchantMissionStep.Completed;
                if (!CompletionRecorded)
                {
                    CompletionRecorded = true;
                    session.TryGrantMissionCompletionBonus();
                }
                return;
            }

            if (UnloadedAtMemphis || (ReachedMemphisWaters && session.MemphisDockCargo.TotalItemCount > 0))
            {
                CurrentStep = MerchantMissionStep.SellCargo;
                return;
            }

            if (ReachedMemphisWaters && (session.BoatCargo.TotalItemCount > 0 || activeMode == TransportMode.SailingBoat))
            {
                CurrentStep = MerchantMissionStep.DockAndUnload;
                return;
            }

            if (BoardedBoatOnce && session.BoatCargo.TotalItemCount > 0)
            {
                CurrentStep = MerchantMissionStep.SailToDestination;
                return;
            }

            if (session.BoatCargo.TotalItemCount > 0)
            {
                CurrentStep = MerchantMissionStep.BoardBoat;
                return;
            }

            if (DroveCartToHarbor && session.CartCargo.TotalItemCount > 0)
            {
                CurrentStep = MerchantMissionStep.TransferToBoat;
                return;
            }

            if (hasEnoughPurchased && session.CartCargo.TotalItemCount > 0 && session.PlayerCargo.TotalItemCount == 0)
            {
                CurrentStep = MerchantMissionStep.DriveToHarbor;
                return;
            }

            if (hasEnoughPurchased)
            {
                CurrentStep = MerchantMissionStep.LoadCart;
                return;
            }

            if (SpokeToThebesMerchant)
            {
                CurrentStep = MerchantMissionStep.BuyGoods;
                return;
            }

            CurrentStep = MerchantMissionStep.SpeakToMerchant;
        }

        public string GetObjectiveTitle()
        {
            return CurrentStep switch
            {
                MerchantMissionStep.SpeakToMerchant => "1. Speak to the Thebes Merchant",
                MerchantMissionStep.BuyGoods => "2. Buy Grain (>=2) and Timber (>=2)",
                MerchantMissionStep.LoadCart => "3. Load Goods onto the Ox-Cart",
                MerchantMissionStep.DriveToHarbor => "4. Drive the Cart East to Thebes Harbor",
                MerchantMissionStep.TransferToBoat => "5. Transfer Cart Cargo to the Nile Boat",
                MerchantMissionStep.BoardBoat => "6. Board the Nile Cargo Boat",
                MerchantMissionStep.SailToDestination => "7. Sail North up the Nile to Memphis Dock",
                MerchantMissionStep.DockAndUnload => "8. Exit Boat & Unload Cargo at Memphis Pier",
                MerchantMissionStep.SellCargo => "9. Speak to the Memphis Buyer & Sell Cargo",
                MerchantMissionStep.Completed => "Mission Complete — Profit Secured!",
                _ => "Merchant's Journey"
            };
        }

        public string GetObjectiveHint()
        {
            return CurrentStep switch
            {
                MerchantMissionStep.SpeakToMerchant => "Walk to the Market stall [Gold Marker] and press Interact (E).",
                MerchantMissionStep.BuyGoods => "Purchase at least 2 Emmer Grain & 2 Cedar Timber in the Trade menu.",
                MerchantMissionStep.LoadCart => "Walk to the Ox-Cart beside the road, Load Cargo, then Enter (E).",
                MerchantMissionStep.DriveToHarbor => "Follow the paved stone road east to the river harbor pier.",
                MerchantMissionStep.TransferToBoat => "Exit the cart at the pier and interact with Harbor Dock Cargo Transfer.",
                MerchantMissionStep.BoardBoat => "Walk onto the wooden dock beside the Felucca and press Board (E).",
                MerchantMissionStep.SailToDestination => "Steer north along the Nile channel toward the Memphis Temple banners.",
                MerchantMissionStep.DockAndUnload => "Approach the Memphis northern pier, Exit Boat (E), and Unload Cargo.",
                MerchantMissionStep.SellCargo => "Speak to the Memphis Buyer at the dock market to sell all cargo.",
                MerchantMissionStep.Completed => "Well done, Nomarch Trader! You may replay or keep roaming.",
                _ => ""
            };
        }
    }
}
