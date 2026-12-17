using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Research;
using Game.Simulation.Resources;

namespace Game.Content
{
    public sealed record HistoricalTechnologyDefinition(
        ushort TechId,
        string Name,
        ResearchDomain Domain,
        int RequiredArtisans,
        float ResearchCost,
        string HistoricalDescription,
        ushort PrerequisiteTechId = 0,
        ushort PrerequisiteTechId2 = 0);

    public sealed record HistoricalWorkshopDefinition(
        ushort WorkshopTypeId,
        string Name,
        ushort CraftDefinitionId,
        CommodityType PrimaryInput,
        CommodityType OutputProduct,
        float DailyInputRate,
        float DailyOutputRate,
        int MaxCraftsmen);

    public sealed record HistoricalResourceDepositDefinition(
        uint DepositId,
        string Name,
        CommodityType ProducedCommodity,
        ResourceTier Tier,
        bool IsRenewable,
        float TotalReserves,
        uint SettlementId,
        float Accessibility);

    public sealed record HistoricalInstitutionDefinition(
        uint InstitutionId,
        string Name,
        string Description,
        int SeatCapacity,
        float InitialStabilityBonus);
}
