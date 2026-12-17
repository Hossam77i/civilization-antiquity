using System;
using System.Collections.Generic;

namespace Game.Simulation.Government
{
    /// <summary>
    /// Budget allocation structure managing the distribution of sovereign treasury resources.
    /// Enforces opportunity costs: higher military spending directly starves infrastructure and education.
    /// </summary>
    public sealed class GovernmentBudget
    {
        public float AdministrationShare { get; set; } = 0.20f;
        public float MilitaryShare { get; set; } = 0.35f;
        public float InfrastructureShare { get; set; } = 0.20f;
        public float EducationShare { get; set; } = 0.10f;
        public float ResearchShare { get; set; } = 0.05f;
        public float EmergencyReliefShare { get; set; } = 0.10f;

        // Last monthly expenditure metrics in Silver Deben
        public float LastAdministrationExpended { get; set; }
        public float LastMilitaryExpended { get; set; }
        public float LastInfrastructureExpended { get; set; }
        public float LastEducationExpended { get; set; }
        public float LastResearchExpended { get; set; }
        public float LastEmergencyReliefExpended { get; set; }

        public float TotalLastExpended =>
            LastAdministrationExpended +
            LastMilitaryExpended +
            LastInfrastructureExpended +
            LastEducationExpended +
            LastResearchExpended +
            LastEmergencyReliefExpended;

        public void NormalizeShares()
        {
            float total = AdministrationShare + MilitaryShare + InfrastructureShare + EducationShare + ResearchShare + EmergencyReliefShare;
            if (total <= 0f)
            {
                AdministrationShare = 0.20f;
                MilitaryShare = 0.35f;
                InfrastructureShare = 0.20f;
                EducationShare = 0.10f;
                ResearchShare = 0.05f;
                EmergencyReliefShare = 0.10f;
                return;
            }

            AdministrationShare /= total;
            MilitaryShare /= total;
            InfrastructureShare /= total;
            EducationShare /= total;
            ResearchShare /= total;
            EmergencyReliefShare /= total;
        }

        public float GetShare(BudgetExpenditureCategory category) => category switch
        {
            BudgetExpenditureCategory.CivilAdministration => AdministrationShare,
            BudgetExpenditureCategory.MilitaryDefense => MilitaryShare,
            BudgetExpenditureCategory.InfrastructureAndPublicWorks => InfrastructureShare,
            BudgetExpenditureCategory.EducationAndScribalTraining => EducationShare,
            BudgetExpenditureCategory.ResearchAndKnowledge => ResearchShare,
            BudgetExpenditureCategory.EmergencyGrainRelief => EmergencyReliefShare,
            _ => 0f
        };
    }

    /// <summary>
    /// Active royal decree or statutory policy modifying physical and economic simulation parameters.
    /// Data-driven; avoids arcade flat-bonus modifiers.
    /// </summary>
    public sealed class ActivePolicy
    {
        public PolicyType Type { get; init; }
        public string Identifier { get; init; }
        public string DisplayName { get; init; }
        public float TaxRateMultiplier { get; set; } = 1.0f;
        public float CorveeLaborDraftRatio { get; set; } = 0.0f; // Fraction of agricultural labor drafted during slack seasons
        public float TariffMultiplier { get; set; } = 1.0f;
        public float MilitarySpendingMultiplier { get; set; } = 1.0f;
        public float ReliefGrainThresholdTons { get; set; } = 0.0f;
        public bool IsActive { get; set; } = true;

        public ActivePolicy(PolicyType type, string identifier, string displayName)
        {
            Type = type;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            DisplayName = displayName ?? identifier;
        }
    }
}
