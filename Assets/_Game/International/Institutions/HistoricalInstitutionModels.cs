using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.International.Institutions
{
    /// <summary>
    /// Generic simulation-level institution category.
    /// Free of specific cultural or modern terminology.
    /// </summary>
    public enum GenericInstitutionType : byte
    {
        IntelligenceService = 0,
        CounterintelligenceBureau = 1,
        ScoutAndReconnaissanceCorps = 2,
        DiplomaticMissionCorps = 3,
        ResearchAcademy = 4,
        TradeConsortiumOffice = 5
    }

    /// <summary>
    /// Generic simulation-level personnel classification.
    /// Replaces hardcoded modern concepts (e.g. "CIA Agent") with era-agnostic roles.
    /// </summary>
    public enum GenericPersonnelRole : byte
    {
        Agent = 0,
        Informer = 1,
        Scout = 2,
        Courier = 3,
        Investigator = 4,
        Analyst = 5,
        DiplomaticEnvoy = 6,
        MilitaryObserver = 7
    }

    /// <summary>
    /// Historical definition that maps a generic simulation institution to an era, culture, and government.
    /// Example: Generic 'IntelligenceService' maps to Bronze Age Nile 'Wpt-nswt (Royal Eyes and Ears)'.
    /// </summary>
    public sealed class HistoricalInstitutionDefinition
    {
        public ushort DefinitionId { get; init; }
        public string HistoricalName { get; init; }
        public GenericInstitutionType GenericType { get; init; }
        public int EarliestAstronomicalYear { get; init; }
        public int LatestAstronomicalYear { get; init; }
        public string PermittedRegionIdentifier { get; init; } // e.g. "region.nile_valley", or "*" for any
        public string RequiredGovernmentType { get; init; }    // e.g. "PharaonicAutocracy", or "*" for any
        public IReadOnlyList<GenericPersonnelRole> SupportedRoles { get; init; }

        public HistoricalInstitutionDefinition(
            ushort id,
            string name,
            GenericInstitutionType genericType,
            int earliestYear,
            int latestYear,
            string region,
            string govType,
            IReadOnlyList<GenericPersonnelRole> supportedRoles)
        {
            DefinitionId = id;
            HistoricalName = name ?? throw new ArgumentNullException(nameof(name));
            GenericType = genericType;
            EarliestAstronomicalYear = earliestYear;
            LatestAstronomicalYear = latestYear;
            PermittedRegionIdentifier = region ?? "*";
            RequiredGovernmentType = govType ?? "*";
            SupportedRoles = supportedRoles ?? Array.Empty<GenericPersonnelRole>();
        }
    }

    /// <summary>
    /// Historical validity engine ensuring that institutions, doctrines, and roles
    /// can only be established when temporal, geographical, and political prerequisites are satisfied.
    /// </summary>
    public static class HistoricalValidityChecker
    {
        public static bool IsInstitutionValid(
            HistoricalInstitutionDefinition def,
            HistoricalDate currentDate,
            string currentRegion,
            string currentGovernment,
            out string rejectionReason)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));

            if (currentDate.Year < def.EarliestAstronomicalYear)
            {
                rejectionReason = $"Historical date {currentDate.ToEraString()} precedes earliest valid era for {def.HistoricalName}.";
                return false;
            }

            if (currentDate.Year > def.LatestAstronomicalYear)
            {
                rejectionReason = $"Historical date {currentDate.ToEraString()} exceeds latest valid era for {def.HistoricalName}.";
                return false;
            }

            if (def.PermittedRegionIdentifier != "*" && def.PermittedRegionIdentifier != currentRegion)
            {
                rejectionReason = $"Region '{currentRegion}' is incompatible with {def.HistoricalName} (Requires '{def.PermittedRegionIdentifier}').";
                return false;
            }

            if (def.RequiredGovernmentType != "*" && def.RequiredGovernmentType != currentGovernment)
            {
                rejectionReason = $"Government '{currentGovernment}' lacks political prerequisites for {def.HistoricalName}.";
                return false;
            }

            rejectionReason = null;
            return true;
        }
    }
}
