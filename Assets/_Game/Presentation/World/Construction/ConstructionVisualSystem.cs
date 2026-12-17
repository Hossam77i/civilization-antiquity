using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Presentation.Map;
using Game.Simulation.Monuments;
using Game.Simulation.World;

namespace Game.Presentation.World.Construction
{
    /// <summary>
    /// Pure C# presentation system translating monumental projects, structural progress stages,
    /// construction labor camps, and stone transit logistics into visual construction descriptors.
    /// </summary>
    public sealed class ConstructionVisualSystem
    {
        private readonly Dictionary<uint, ConstructionSiteVisualData> _sites = new(16);

        public Dictionary<uint, ConstructionSiteVisualData> Sites => _sites;

        public bool TryGetSite(uint projectId, out ConstructionSiteVisualData site)
        {
            return _sites.TryGetValue(projectId, out site);
        }

        public void UpdateFromSimulation(SimulationWorld world)
        {
            if (world?.Monuments == null) return;

            var projs = world.Monuments.Projects;
            for (int i = 0; i < projs.Count; i++)
            {
                var p = projs[i];
                if (!_sites.TryGetValue(p.ProjectId, out var site))
                {
                    var basePos = MapCoordinateConverter.GetHistoricalSettlementPosition(p.SettlementId);
                    // Position monument construction site on the desert edge plateau near city
                    site = new ConstructionSiteVisualData
                    {
                        ProjectId = p.ProjectId,
                        SettlementId = p.SettlementId,
                        Name = p.Name,
                        Category = p.Category,
                        SitePosition = basePos
                    };

                    // Add material transit route from Nile quarry
                    site.InboundMaterialRoutes.Add(new MaterialTransitCorridorData
                    {
                        SourceQuarryName = "Tura / Gebel el-Silsila Limestone Quarry",
                        SourcePosition = new MapPoint2D(basePos.X - 80f, basePos.Y - 50f),
                        DestinationPosition = site.SitePosition,
                        MaterialType = CommodityType.LimestoneFlux,
                        MonthlyDeliveryTons = 250f
                    });

                    _sites[p.ProjectId] = site;
                }

                site.CompletionPercentage = p.TotalProgress * 100f;

                // Map completion percentage to physical visual stage
                if (p.CurrentPhase >= MonumentProjectPhase.CompletedActive || p.TotalProgress >= 1.0f)
                {
                    site.VisualStage = ProjectVisualStage.DedicatedCompletedMonument;
                    site.CampActivity = ConstructionCampActivityLevel.DormantUnfunded;
                    site.MudbrickRampsCount = 0; // Ramps dismantled upon dedication
                    site.AssignedCorvéeWorkers = 0;
                }
                else if (p.CurrentPhase == MonumentProjectPhase.Suspended || p.CurrentPhase == MonumentProjectPhase.Abandoned)
                {
                    site.CampActivity = ConstructionCampActivityLevel.MothballedStalled;
                }
                else
                {
                    int workers = p.TotalAssignedWorkers;
                    site.CampActivity = workers > 100
                        ? ConstructionCampActivityLevel.IntenseCorvéeMobilization
                        : ConstructionCampActivityLevel.ModerateLabor;

                    site.AssignedCorvéeWorkers = workers;
                    site.MudbrickRampsCount = Math.Max(1, (int)(p.TotalProgress * 4f));
                    site.StoneStockpileTons = p.DeliveredMaterials.TryGetValue(CommodityType.LimestoneFlux, out var lime) ? lime : 100f;

                    site.VisualStage = p.TotalProgress switch
                    {
                        < 0.10f => ProjectVisualStage.SiteSurveyAndClearing,
                        < 0.25f => ProjectVisualStage.FoundationExcavation,
                        < 0.65f => ProjectVisualStage.RampedScaffoldingCore,
                        < 0.90f => ProjectVisualStage.RisingSuperstructure,
                        _ => ProjectVisualStage.CasingAndPolishing
                    };
                }
            }
        }
    }
}
