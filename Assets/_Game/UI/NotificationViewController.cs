using System;
using System.Collections.Generic;
using Game.Presentation.Notifications;
using Game.Presentation.World;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Interactive controller for the in-game notification toasts and alerts.
    /// Generated from actual simulation events (famine, plague, construction, diplomacy, war).
    /// </summary>
    public sealed class NotificationViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public IReadOnlyList<GameNotification> ActiveNotifications => _presentation?.Notifications?.Notifications ?? Array.Empty<GameNotification>();

        public event Action OnNotificationsChanged;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _presentation.Notifications.OnNotificationPushed += _ => Refresh();
        }

        public void Refresh()
        {
            OnNotificationsChanged?.Invoke();
        }

        public void DismissAll()
        {
            _presentation?.Notifications?.Clear();
            Refresh();
        }
    }
}
