using System;
using System.Collections.Generic;

namespace Game.Runtime
{
    public enum ProductionLogLevel : byte
    {
        Debug = 0,
        Info = 1,
        Warning = 2,
        Error = 3,
        Critical = 4
    }

    public sealed class ProductionLogEntry
    {
        public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
        public ProductionLogLevel Level { get; init; }
        public string Category { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public string ContextData { get; init; } = string.Empty;
    }

    /// <summary>
    /// Production logging and crash reporting policy.
    /// Suppresses console noise in release builds while capturing an in-memory ring buffer
    /// of diagnostic breadcrumbs for post-mortem analysis.
    /// Invariant: Zero sensitive player data, zero PII, zero blocking I/O on main thread.
    /// </summary>
    public sealed class ProductionLoggingPolicy
    {
        private readonly List<ProductionLogEntry> _breadcrumbs;
        private readonly int _maxBreadcrumbs;
        private readonly object _lock = new();

        public ProductionLogLevel MinimumConsoleLogLevel { get; set; } = ProductionLogLevel.Warning;
        public bool CaptureBreadcrumbs { get; set; } = true;

        public event Action<ProductionLogEntry> OnCriticalErrorCaptured;

        public ProductionLoggingPolicy(int maxBreadcrumbs = 1000)
        {
            _maxBreadcrumbs = Math.Max(1, maxBreadcrumbs);
            _breadcrumbs = new List<ProductionLogEntry>(_maxBreadcrumbs);
        }

        public IReadOnlyList<ProductionLogEntry> Breadcrumbs
        {
            get
            {
                lock (_lock)
                {
                    return _breadcrumbs.ToArray();
                }
            }
        }

        public int BreadcrumbCount
        {
            get
            {
                lock (_lock)
                {
                    return _breadcrumbs.Count;
                }
            }
        }

        public void Log(ProductionLogLevel level, string category, string message, string context = "")
        {
            if (CaptureBreadcrumbs)
            {
                var entry = new ProductionLogEntry
                {
                    TimestampUtc = DateTime.UtcNow,
                    Level = level,
                    Category = category ?? "General",
                    Message = message ?? string.Empty,
                    ContextData = context ?? string.Empty
                };

                lock (_lock)
                {
                    if (_breadcrumbs.Count >= _maxBreadcrumbs)
                    {
                        _breadcrumbs.RemoveAt(0);
                    }
                    _breadcrumbs.Add(entry);
                }

                if (level >= ProductionLogLevel.Error)
                {
                    OnCriticalErrorCaptured?.Invoke(entry);
                }
            }
        }

        public bool ShouldEmitToConsole(ProductionLogLevel level)
        {
            return level >= MinimumConsoleLogLevel;
        }

        public void Clear()
        {
            lock (_lock)
            {
                _breadcrumbs.Clear();
            }
        }
    }
}
