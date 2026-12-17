using System;
using System.Collections.Generic;
using Game.Presentation.Society;
using Game.Simulation.Society;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    /// <summary>
    /// UI Presenter for the Society, Demographics, and Human Development Dashboard.
    /// Exposes read-only projections to UI elements.
    /// </summary>
    public sealed class SocietyDashboardPresenter
    {
        private readonly SocietyProjectionEngine _projectionEngine = new();
        private NationalSocietyProjection _currentProjection;
        private SocialCausalExplanation _currentExplanation;

        public NationalSocietyProjection CurrentProjection => _currentProjection;
        public SocialCausalExplanation CurrentExplanation => _currentExplanation;

        public void Refresh(SimulationWorld world, uint kingdomId)
        {
            if (world == null) return;
            _currentProjection = _projectionEngine.ProjectNationalSociety(world, kingdomId);
            _currentExplanation = _projectionEngine.ExplainPopulationTrend(world, kingdomId);
        }

        public string GetDemographicSummaryText()
        {
            if (_currentProjection == null) return "No demographic data available.";

            return $"Total Population: {_currentProjection.TotalPopulation:N0} | " +
                   $"Working Age: {_currentProjection.WorkingAgePopulation:N0} | " +
                   $"Dependency Ratio: {_currentProjection.DependencyRatio:P1} | " +
                   $"Life Expectancy (e0): {_currentProjection.LifeExpectancyYears:F1} yrs | " +
                   $"CBR: {_currentProjection.CrudeBirthRatePer1000:F1}‰ | " +
                   $"CMR: {_currentProjection.CrudeMortalityRatePer1000:F1}‰";
        }

        public string GetHumanDevelopmentSummaryText()
        {
            if (_currentProjection == null) return "No human development data available.";

            return $"Human Capital: {_currentProjection.HumanCapitalRating:P1} | " +
                   $"Multidimensional Poverty: {_currentProjection.MultidimensionalPovertyIndex:P1} | " +
                   $"Social Trust: {_currentProjection.GeneralizedSocialTrust:P1} | " +
                   $"Crime Rate: {_currentProjection.CrimeRateIndex:P1} | " +
                   $"Active Movements: {_currentProjection.ActiveMovementsCount} | " +
                   $"Active Reforms: {_currentProjection.ActiveReformsCount}";
        }
    }
}
