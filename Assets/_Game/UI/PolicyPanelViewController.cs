using System;
using Game.Presentation.Commands;
using Game.Presentation.World;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Interactive controller for the Sovereign Policy & Royal Decrees Panel.
    /// Dispatches concrete commands through the authoritative CommandProcessor:
    /// UI -> Command -> Validation -> Simulation -> State Change -> Read Model -> UI Update.
    /// </summary>
    public sealed class PolicyPanelViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public bool IsVisible { get; private set; }
        public float TaxRate { get; private set; } = 0.20f;
        public string LastPolicyResult { get; private set; } = "";

        public event Action OnPanelUpdated;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
        }

        public void Show()
        {
            IsVisible = true;
            Refresh();
        }

        public void Hide()
        {
            IsVisible = false;
            OnPanelUpdated?.Invoke();
        }

        public void Toggle()
        {
            if (IsVisible) Hide();
            else Show();
        }

        public void Refresh()
        {
            if (!IsVisible || _presentation == null) return;
            OnPanelUpdated?.Invoke();
        }

        // --- Concrete Policy Commands ---

        public CommandResult SetTaxRate(float newRate)
        {
            if (_presentation == null) return CommandResult.Failed(0, CommandStatus.InvalidTarget, "Presentation not initialized.");

            uint kingdomId = _presentation.PlayerKingdomId;
            var currentDate = _presentation.AuthoritativeWorld.Clock.CurrentDate;
            uint settlementId = _presentation.Selection.SelectedType == Game.Presentation.Selection.SelectionEntityType.Settlement
                ? _presentation.Selection.SelectedId : 1;

            var cmd = new SetTaxPolicyCommand(
                CommandId: 101,
                PlayerId: kingdomId,
                KingdomId: kingdomId,
                IssuedDate: currentDate,
                SettlementId: settlementId,
                NewTaxRate: newRate);

            TaxRate = newRate;
            var res = _presentation.IssuePlayerCommand(cmd);
            LastPolicyResult = res.IsSuccess ? $"Tax rate adjusted to {newRate * 100f:F0}%." : $"Failed: {res.Message}";
            if (res.IsSuccess) _presentation.Campaign.Tutorial.NotifyDecreeEnacted("SetTaxRate");
            Refresh();
            return res;
        }

        public CommandResult EnactEmergencyGrainRelease(float releaseTons)
        {
            if (_presentation == null) return CommandResult.Failed(0, CommandStatus.InvalidTarget, "Presentation not initialized.");

            uint kingdomId = _presentation.PlayerKingdomId;
            var currentDate = _presentation.AuthoritativeWorld.Clock.CurrentDate;
            uint settlementId = _presentation.Selection.SelectedType == Game.Presentation.Selection.SelectionEntityType.Settlement
                ? _presentation.Selection.SelectedId : 1;

            var cmd = new EmergencyGrainReleaseCommand(
                CommandId: 102,
                PlayerId: kingdomId,
                KingdomId: kingdomId,
                IssuedDate: currentDate,
                SettlementId: settlementId,
                ReleaseGrainTons: releaseTons);

            var res = _presentation.IssuePlayerCommand(cmd);
            LastPolicyResult = res.IsSuccess ? $"Emergency grain release of {releaseTons:F1} tons dispatched." : $"Failed: {res.Message}";
            if (res.IsSuccess) _presentation.Campaign.Tutorial.NotifyDecreeEnacted("EmergencyGrainRelease");
            Refresh();
            return res;
        }

        public CommandResult AuthorizeCanalDredging(float budgetSilver)
        {
            if (_presentation == null) return CommandResult.Failed(0, CommandStatus.InvalidTarget, "Presentation not initialized.");

            uint kingdomId = _presentation.PlayerKingdomId;
            var currentDate = _presentation.AuthoritativeWorld.Clock.CurrentDate;
            uint settlementId = _presentation.Selection.SelectedType == Game.Presentation.Selection.SelectionEntityType.Settlement
                ? _presentation.Selection.SelectedId : 1;

            var cmd = new AuthorizeIrrigationCanalCommand(
                CommandId: 103,
                PlayerId: kingdomId,
                KingdomId: kingdomId,
                IssuedDate: currentDate,
                SettlementId: settlementId,
                BudgetSilverDeben: budgetSilver);

            var res = _presentation.IssuePlayerCommand(cmd);
            LastPolicyResult = res.IsSuccess ? $"Irrigation canal expansion (budget: {budgetSilver:F0} Silver) authorized." : $"Failed: {res.Message}";
            if (res.IsSuccess) _presentation.Campaign.Tutorial.NotifyDecreeEnacted("AuthorizeCanalDredging");
            Refresh();
            return res;
        }
    }
}
