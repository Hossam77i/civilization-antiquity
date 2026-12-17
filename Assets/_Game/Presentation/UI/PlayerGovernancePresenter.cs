using System;
using System.Collections.Generic;
using Game.Presentation.Commands;
using Game.Simulation.Governance;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    /// <summary>
    /// Presenter for the Sovereign Governance and Court Statecraft view.
    /// Exposes royal decree authority, administrative reach, the royal advisor roster,
    /// delegated portfolios, and currently progressing active edicts.
    /// </summary>
    public sealed class PlayerGovernancePresenter
    {
        public uint PlayerKingdomId { get; set; } = 1;

        public RulerGovernanceProfile Ruler { get; private set; }
        public IReadOnlyList<GovernanceOfficial> Officials { get; private set; } = Array.Empty<GovernanceOfficial>();
        public IReadOnlyList<ActiveEdict> ActiveEdicts { get; private set; } = Array.Empty<ActiveEdict>();

        public event Action OnGovernanceUpdated;

        public void Refresh(SimulationWorld world)
        {
            if (world == null || world.Governance == null) return;

            Ruler = world.Governance.Ruler;
            Officials = world.Governance.Officials;
            ActiveEdicts = world.Governance.ActiveEdicts;

            OnGovernanceUpdated?.Invoke();
        }

        public string GetRulerTitleAndName()
        {
            if (Ruler == null) return "Unknown Sovereign";
            return $"{Ruler.Title}: {Ruler.RulerName}";
        }

        public string GetAuthoritySummary()
        {
            if (Ruler == null) return "0% Royal Authority";
            return $"Royal Decree Authority: {Ruler.RoyalDecreeAuthority * 100f:F0}% | Administrative Reach: {Ruler.AdministrativeReach * 100f:F0}%";
        }

        public string GetLegitimacySummary()
        {
            if (Ruler == null) return "0% Legitimacy";
            return $"Dynastic Legitimacy: {Ruler.DynasticLegitimacy * 100f:F0}% | Religious Prestige: {Ruler.ReligiousPrestige * 100f:F0}% | Military Loyalty: {Ruler.MilitaryLoyalty * 100f:F0}%";
        }

        public string GetOfficialSummary(GovernanceOfficial official)
        {
            if (official == null) return "Vacant Office";
            return $"{official.Name} ({official.Title}) — Portfolio: {official.AssignedPortfolio} | Competence: {official.Competence * 100f:F0}% | Loyalty: {official.Loyalty * 100f:F0}% | Integrity: {official.Integrity * 100f:F0}%";
        }

        public string GetActiveEdictSummary(ActiveEdict edict)
        {
            if (edict == null) return "None";
            return $"{edict.ActionName} — Progress: {edict.Progress01 * 100f:F0}% ({edict.ElapsedDays}/{edict.RequiredDays} days) | Implementation Quality: {edict.ImplementationQuality * 100f:F0}%";
        }

        public AppointGovernanceOfficialCommand CreateAppointCommand(uint officialId, GovernancePortfolioType portfolio, SimulationWorld world)
        {
            uint cmdId = (uint)DateTime.UtcNow.Ticks;
            return new AppointGovernanceOfficialCommand(
                cmdId,
                1,
                PlayerKingdomId,
                world.Clock.CurrentDate,
                officialId,
                portfolio
            );
        }

        public DismissGovernanceOfficialCommand CreateDismissCommand(uint officialId, SimulationWorld world)
        {
            uint cmdId = (uint)DateTime.UtcNow.Ticks;
            return new DismissGovernanceOfficialCommand(
                cmdId,
                1,
                PlayerKingdomId,
                world.Clock.CurrentDate,
                officialId
            );
        }
    }
}
