using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Time;

namespace Game.Presentation.Notifications
{
    public enum NotificationSeverity : byte
    {
        Informational = 0,
        Important = 1,
        Critical = 2,
        Tier1_Minor = 0,
        Tier2_Significant = 1,
        Tier3_Major = 2
    }

    public sealed class GameNotification
    {
        public uint NotificationId { get; init; }
        public NotificationSeverity Severity { get; init; }
        public string Title { get; init; }
        public string Message { get; init; }
        public HistoricalDate Date { get; init; }
        public uint SourceEntityId { get; init; }
        public int AggregatedCount { get; set; } = 1;
        public bool IsRead { get; set; } = false;
    }

    /// <summary>
    /// Aggregates and prioritizes game notifications from the simulation.
    /// Prevents notification spam through temporal and categorical aggregation.
    /// </summary>
    public sealed class NotificationManager
    {
        private readonly List<GameNotification> _notifications = new(64);
        private uint _nextNotificationId = 1;

        public IReadOnlyList<GameNotification> Notifications => _notifications;
        public IReadOnlyList<GameNotification> ActiveNotifications => _notifications;

        public void ClearAll()
        {
            _notifications.Clear();
        }

        public void DismissNotification(uint notificationId)
        {
            for (int i = 0; i < _notifications.Count; i++)
            {
                if (_notifications[i].NotificationId == notificationId)
                {
                    _notifications.RemoveAt(i);
                    break;
                }
            }
        }

        public GameNotification PushNotification(string title, string message, NotificationSeverity severity = NotificationSeverity.Informational)
        {
            var notif = new GameNotification
            {
                NotificationId = _nextNotificationId++,
                Severity = severity,
                Title = title,
                Message = message,
                Date = new HistoricalDate(1, 1, 1),
                SourceEntityId = 0,
                AggregatedCount = 1,
                IsRead = false
            };
            _notifications.Add(notif);
            OnNotificationPushed?.Invoke(notif);
            return notif;
        }
        public int UnreadCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _notifications.Count; i++)
                {
                    if (!_notifications[i].IsRead) c++;
                }
                return c;
            }
        }

        public event Action<GameNotification> OnNotificationPushed;

        public void PushNotification(
            NotificationSeverity severity,
            string title,
            string message,
            HistoricalDate date,
            uint sourceEntityId = 0)
        {
            // Check for aggregation with recent identical title (e.g. routine trade notifications)
            if (severity == NotificationSeverity.Informational && _notifications.Count > 0)
            {
                var latest = _notifications[_notifications.Count - 1];
                if (latest.Title == title && latest.Date.Equals(date))
                {
                    latest.AggregatedCount++;
                    return;
                }
            }

            var notif = new GameNotification
            {
                NotificationId = _nextNotificationId++,
                Severity = severity,
                Title = title,
                Message = message,
                Date = date,
                SourceEntityId = sourceEntityId,
                AggregatedCount = 1,
                IsRead = false
            };

            // Enforce bounded list (max 100 notifications)
            if (_notifications.Count >= 100)
            {
                _notifications.RemoveAt(0);
            }

            _notifications.Add(notif);
            OnNotificationPushed?.Invoke(notif);
        }

        public void PushFromChronicleRecord(InternationalChronicleRecord record)
        {
            if (record.RecordId == 0) return;

            NotificationSeverity severity = record.SeverityTier switch
            {
                >= 4 => NotificationSeverity.Critical,
                >= 2 => NotificationSeverity.Important,
                _ => NotificationSeverity.Informational
            };

            string title = record.EventType switch
            {
                InternationalEventType.FamineErupted => "CRITICAL: Famine Erupted!",
                InternationalEventType.EpidemicOutbreak => "CRITICAL: Epidemic Declared!",
                InternationalEventType.CivilWarErupted => "CRITICAL: Dynastic Civil War!",
                InternationalEventType.EmergentWonderRecognized => "MONUMENT: Wonder Recognized!",
                InternationalEventType.GoldenAgeDawned => "EPOCH: Golden Age Dawned!",
                InternationalEventType.DarkAgeBegan => "CRISIS: Dark Age Begun!",
                InternationalEventType.MassMigrationSettled => "DEMOGRAPHICS: Migrants Settled",
                _ => record.EventType.ToString()
            };

            PushNotification(severity, title, record.NarrativeSummary, record.OccurrenceDate, record.InitiatorKingdomId);
        }

        public void MarkAllAsRead()
        {
            for (int i = 0; i < _notifications.Count; i++)
            {
                _notifications[i].IsRead = true;
            }
        }

        public void Clear()
        {
            _notifications.Clear();
        }
    }
}
