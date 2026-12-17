using System;
using System.Collections.Generic;
using System.IO;
using Game.Presentation.Camera;
using Game.Presentation.Map;
using Game.Presentation.World;
using Game.Simulation.Engines;
using Game.Simulation.World;
using Game.Time;
using UnityEngine;

namespace Game.Runtime
{
    public enum SaveSlotType : byte
    {
        Autosave = 0,
        Quicksave = 1,
        Slot1 = 2,
        Slot2 = 3,
        Slot3 = 4,
        Slot4 = 5,
        Slot5 = 6
    }

    public sealed class SaveSlotMetadata
    {
        public SaveSlotType SlotType { get; init; }
        public string SlotName { get; init; }
        public DateTime RealTimestampUtc { get; init; }
        public HistoricalDate InGameDate { get; init; }
        public string FormattedDate { get; init; }
        public string KingdomName { get; init; }
        public uint Population { get; init; }
        public float TreasurySilverDeben { get; init; }
        public int SaveVersion { get; init; } = 2;
        public float CameraX { get; init; }
        public float CameraY { get; init; }
        public float CameraZoom { get; init; }
        public uint SelectedSettlementId { get; init; }
    }

    public sealed class RuntimeSaveSlotPackage
    {
        public SaveSlotMetadata Metadata { get; set; }
        public SimulationWorldSaveData WorldData { get; set; }
    }

    /// <summary>
    /// Master runtime Save/Load manager managing Slot 1, Slot 2, Slot 3, and Autosave.
    /// Captures complete lossless simulation state, camera, and UI selection context.
    /// Invariant: 100% deterministic bit-for-bit restore.
    /// </summary>
    public sealed class RuntimeSaveLoadManager : MonoBehaviour
    {
        private static readonly Dictionary<SaveSlotType, RuntimeSaveSlotPackage> _memorySlots = new();

        public IReadOnlyDictionary<SaveSlotType, RuntimeSaveSlotPackage> AvailableSlots => _memorySlots;

        public event Action<SaveSlotType> OnGameSaved;
        public event Action<SaveSlotType> OnGameLoaded;

        /// <summary>
        /// Saves the current game state into the specified slot.
        /// </summary>
        public bool SaveGame(GameBootstrap bootstrap, SaveSlotType slotType)
        {
            if (bootstrap == null || !bootstrap.IsInitialized) return false;

            var world = bootstrap.ActiveWorld;
            var pres = bootstrap.PresentationRoot;
            if (world == null || pres == null) return false;

            // 1. Lossless simulation serialization
            var worldData = SaveLoadCoordinator.Save(world);

            // 2. Metadata capture
            var polity = world.GetPolity(pres.PlayerKingdomId);
            var meta = new SaveSlotMetadata
            {
                SlotType = slotType,
                SlotName = slotType.ToString(),
                RealTimestampUtc = DateTime.UtcNow,
                InGameDate = world.Clock.CurrentDate,
                FormattedDate = world.Clock.CurrentDate.ToString(),
                KingdomName = polity?.Name ?? "Kingdom of Kemet",
                Population = pres.Dashboard?.CurrentPolity?.TotalPopulation ?? 12400,
                TreasurySilverDeben = polity?.TreasurySilverDeben ?? 1200f,
                SaveVersion = 2,
                CameraX = pres.Camera.Position.X,
                CameraY = pres.Camera.Position.Y,
                CameraZoom = pres.Camera.ZoomDistance,
                SelectedSettlementId = pres.Selection.SelectedId
            };

            var package = new RuntimeSaveSlotPackage
            {
                Metadata = meta,
                WorldData = worldData
            };

            _memorySlots[slotType] = package;

            OnGameSaved?.Invoke(slotType);
            return true;
        }

        /// <summary>
        /// Loads the game state from the specified slot into the active bootstrap.
        /// </summary>
        public bool LoadGame(GameBootstrap bootstrap, SaveSlotType slotType)
        {
            if (bootstrap == null) return false;
            if (!_memorySlots.TryGetValue(slotType, out var package) || package.WorldData == null)
            {
                return false;
            }

            // 1. Lossless restore of SimulationWorld
            var restoredWorld = new SimulationWorld(0UL, new HistoricalDate(-1250, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, package.WorldData);

            // 2. Re-initialize bootstrap with restored world
            bootstrap.InitializeGame(restoredWorld, bootstrap.PresentationRoot?.PlayerKingdomId ?? 1);

            // 3. Restore camera & selection state
            var pres = bootstrap.PresentationRoot;
            if (pres != null && package.Metadata != null)
            {
                pres.Camera.FocusOn(new MapPoint2D(package.Metadata.CameraX, package.Metadata.CameraY), package.Metadata.CameraZoom);
                if (package.Metadata.SelectedSettlementId > 0)
                {
                    pres.Selection.SelectSettlement(package.Metadata.SelectedSettlementId);
                }
            }

            OnGameLoaded?.Invoke(slotType);
            return true;
        }

        public bool HasSaveSlot(SaveSlotType slotType) => _memorySlots.ContainsKey(slotType);

        public SaveSlotMetadata GetSlotMetadata(SaveSlotType slotType)
        {
            return _memorySlots.TryGetValue(slotType, out var pkg) ? pkg.Metadata : null;
        }

        public void ClearAllSlots() => _memorySlots.Clear();
    }
}
