using System;

namespace Game.Presentation.Selection
{
    public enum SelectionEntityType : byte
    {
        None = 0,
        Settlement = 1,
        MilitaryFormation = 2,
        TradeRoute = 3,
        MonumentProject = 4,
        HistoricalSite = 5,
        Kingdom = 6,
        Fleet = 7,
        Infrastructure = 8,
        ResourceSite = 9,
        AgriculturalRegion = 10,
        CitizenWorker = 11,
        LivestockAnimal = 12,
        Building = 13
    }

    /// <summary>
    /// Coordinates entity selection across world map, camera, and UI inspectors.
    /// Zero allocations per selection change.
    /// </summary>
    public sealed class SelectionManager
    {
        public SelectionEntityType SelectedType { get; private set; } = SelectionEntityType.None;
        public uint SelectedId { get; private set; } = 0;
        public uint SelectedSecondaryId { get; private set; } = 0;
        public string SelectedCategoryTag { get; private set; } = string.Empty;
        public float SelectedWorldX { get; private set; }
        public float SelectedWorldZ { get; private set; }
        public bool HasWorldPoint { get; private set; }

        public bool HasSelection => SelectedType != SelectionEntityType.None && SelectedId > 0;

        public event Action<SelectionEntityType, uint> OnSelectionChanged;

        public void SetWorldPoint(float x, float z)
        {
            SelectedWorldX = x;
            SelectedWorldZ = z;
            HasWorldPoint = true;
        }

        public void Select(SelectionEntityType type, uint id, uint secondaryId = 0, string categoryTag = "")
        {
            if (SelectedType == type && SelectedId == id && SelectedSecondaryId == secondaryId && SelectedCategoryTag == (categoryTag ?? string.Empty)) return; // No change

            SelectedType = type;
            SelectedId = id;
            SelectedSecondaryId = secondaryId;
            SelectedCategoryTag = categoryTag ?? string.Empty;
            HasWorldPoint = false;
            OnSelectionChanged?.Invoke(SelectedType, SelectedId);
        }

        public void SelectSettlement(uint settlementId) => Select(SelectionEntityType.Settlement, settlementId);
        public void SelectFormation(uint formationId) => Select(SelectionEntityType.MilitaryFormation, formationId);
        public void SelectTradeRoute(uint routeId) => Select(SelectionEntityType.TradeRoute, routeId);
        public void SelectMonument(uint projectId) => Select(SelectionEntityType.MonumentProject, projectId);
        public void SelectHistoricalEvent(uint eventId) => Select(SelectionEntityType.HistoricalSite, eventId);
        public void SelectKingdom(uint kingdomId) => Select(SelectionEntityType.Kingdom, kingdomId);
        public void SelectFleet(uint fleetId) => Select(SelectionEntityType.Fleet, fleetId);
        public void SelectInfrastructure(uint infraId) => Select(SelectionEntityType.Infrastructure, infraId);
        public void SelectResourceSite(uint resourceId) => Select(SelectionEntityType.ResourceSite, resourceId);
        public void SelectAgriculturalRegion(uint parcelId) => Select(SelectionEntityType.AgriculturalRegion, parcelId);
        public void SelectCitizen(uint citizenId) => Select(SelectionEntityType.CitizenWorker, citizenId);
        public void SelectAnimal(uint animalId) => Select(SelectionEntityType.LivestockAnimal, animalId);
        public void SelectBuilding(uint buildingId) => Select(SelectionEntityType.Building, buildingId);

        public void ClearSelection()
        {
            if (!HasSelection) return;
            SelectedType = SelectionEntityType.None;
            SelectedId = 0;
            SelectedSecondaryId = 0;
            SelectedCategoryTag = string.Empty;
            HasWorldPoint = false;
            OnSelectionChanged?.Invoke(SelectionEntityType.None, 0);
        }
    }
}
