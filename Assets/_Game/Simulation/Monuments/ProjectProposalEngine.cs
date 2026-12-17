using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Diplomacy;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Politics;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Evaluates societal needs, political ambitions, religious piety, and military requirements
    /// to generate formal Great Project proposals. Projects do not appear from a magical button;
    /// they emerge causally from real civilizational conditions.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class ProjectProposalEngine
    {
        public MonumentProject ProposeProject(
            uint projectId,
            string name,
            MonumentCategory category,
            string specificType,
            uint kingdomId,
            uint settlementId,
            ushort territoryId,
            ProjectSponsorType sponsorType,
            HistoricalDate currentDate,
            float complexity = 3.0f,
            EngineeringDiscipline requiredEngineering = EngineeringDiscipline.StructuralMasonry,
            float budgetDeben = 1000f,
            float maintenanceDeben = 15f,
            SimulationChronicle chronicle = null)
        {
            var project = new MonumentProject(
                projectId,
                name,
                category,
                specificType,
                kingdomId,
                settlementId,
                territoryId,
                sponsorType,
                currentDate,
                complexity,
                requiredEngineering,
                budgetDeben,
                maintenanceDeben);

            // Configure archetype material requirements
            switch (category)
            {
                case MonumentCategory.Religious:
                    project.AddMaterialRequirement(CommodityType.LimestoneFlux, 500f * complexity);
                    project.AddMaterialRequirement(CommodityType.CedarTimber, 100f * complexity);
                    project.AddMaterialRequirement(CommodityType.CopperOre, 40f * complexity);
                    break;

                case MonumentCategory.RoyalPolitical:
                    project.AddMaterialRequirement(CommodityType.LimestoneFlux, 400f * complexity);
                    project.AddMaterialRequirement(CommodityType.CedarTimber, 150f * complexity);
                    project.AddMaterialRequirement(CommodityType.BronzeIngot, 30f * complexity);
                    break;

                case MonumentCategory.Military:
                    project.AddMaterialRequirement(CommodityType.LimestoneFlux, 800f * complexity);
                    project.AddMaterialRequirement(CommodityType.CedarTimber, 80f * complexity);
                    project.AddMaterialRequirement(CommodityType.BronzeWeapons, 20f * complexity);
                    break;

                case MonumentCategory.Hydraulic:
                    project.AddMaterialRequirement(CommodityType.LimestoneFlux, 300f * complexity);
                    project.AddMaterialRequirement(CommodityType.CedarTimber, 50f * complexity);
                    break;

                case MonumentCategory.Transportation:
                case MonumentCategory.Commercial:
                    project.AddMaterialRequirement(CommodityType.CedarTimber, 250f * complexity);
                    project.AddMaterialRequirement(CommodityType.LimestoneFlux, 350f * complexity);
                    project.AddMaterialRequirement(CommodityType.BronzeIngot, 20f * complexity);
                    break;

                default:
                    project.AddMaterialRequirement(CommodityType.LimestoneFlux, 200f * complexity);
                    project.AddMaterialRequirement(CommodityType.CedarTimber, 80f * complexity);
                    break;
            }

            // Record founding historical layer
            project.AddHistoricalLayer(new HistoricalLayerRecord(
                1,
                currentDate,
                kingdomId,
                $"Project proposed by {sponsorType}: {name}",
                qualityContribution: 0.10f,
                significanceContribution: 10f));

            chronicle?.RecordEvent(
                0,
                InternationalEventType.ProjectProposed,
                kingdomId,
                settlementId,
                territoryId,
                currentDate,
                1,
                $"{sponsorType} proposed great project: {name} ({specificType})");

            return project;
        }

        public bool EvaluateSpontaneousProposal(
            PolityState polity,
            PolityPoliticalState politics,
            DiplomacyEngine diplomacy,
            HistoricalDate currentDate,
            out MonumentCategory suggestedCategory,
            out string suggestedType)
        {
            suggestedCategory = MonumentCategory.Religious;
            suggestedType = "Grand Temple Sanctuary";

            if (polity == null) return false;

            // Military threat -> Fortification
            if (diplomacy != null)
            {
                for (int i = 0; i < diplomacy.Relationships.Count; i++)
                {
                    var r = diplomacy.Relationships[i];
                    if ((r.ActorIdA == polity.KingdomId || r.ActorIdB == polity.KingdomId) && (r.AtWar || r.Hostility > 0.65f))
                    {
                        suggestedCategory = MonumentCategory.Military;
                        suggestedType = "Frontier Bastion Fortress";
                        return true;
                    }
                }
            }

            // Priesthood faction leverage -> Temple
            if (politics != null)
            {
                var templeGroup = politics.GetSocialGroup(SocialGroupType.PriesthoodClergy);
                if (templeGroup != null && templeGroup.Satisfaction > 0.60f)
                {
                    suggestedCategory = MonumentCategory.Religious;
                    suggestedType = "Monumental Cult Precinct";
                    return true;
                }

                var merchantGroup = politics.GetSocialGroup(SocialGroupType.MercantileTraders);
                if (merchantGroup != null && merchantGroup.Satisfaction > 0.60f)
                {
                    suggestedCategory = MonumentCategory.Commercial;
                    suggestedType = "Central Empyrion Market";
                    return true;
                }
            }

            // High treasury -> Royal Monument
            if (polity.TreasurySilverDeben > 8000f)
            {
                suggestedCategory = MonumentCategory.RoyalPolitical;
                suggestedType = "Pharaonic Palatial Residence";
                return true;
            }

            return false;
        }
    }
}
