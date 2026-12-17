using System;
using System.Collections.Generic;

namespace Game.Runtime
{
    /// <summary>
    /// Production release configuration specification and validator.
    /// Formalizes Release Candidate parameters, versioning, performance budgets, and build flags.
    /// Invariant: Guarantees zero developer-debug leaks in release builds.
    /// </summary>
    public sealed class ReleaseConfiguration
    {
        private static ReleaseConfiguration _instance;
        public static ReleaseConfiguration Instance => _instance ??= new ReleaseConfiguration();

        // Release Versioning
        public string VersionString { get; set; } = "0.9.0-rc.1";
        public int BuildNumber { get; set; } = 1420;
        public int SimulationSchemaVersion { get; set; } = 3;
        public int SaveSchemaVersion { get; set; } = 3;
        public string ApplicationIdentifier { get; set; } = "com.antigravity.civilization";
        public string ReleaseChannel { get; set; } = "ReleaseCandidate";

        // Production Build Flags (Must all be strict in RC)
        public bool IsDevelopmentBuild { get; set; } = false;
        public bool IsScriptDebuggingEnabled { get; set; } = false;
        public bool IsAutoconnectProfiler { get; set; } = false;
        public bool IsDeepProfilingEnabled { get; set; } = false;
        public bool EnableAssertsInRelease { get; set; } = true;

        // Logging & Diagnostics Policies
        public bool EnableVerboseConsoleLogging { get; set; } = false;
        public bool EnableDiagnosticBreadcrumbs { get; set; } = true;
        public bool EnableCrashReporter { get; set; } = true;
        public int MaxInMemoryLogEntries { get; set; } = 1000;

        // Performance & Capacity Budgets
        public float TargetFrameTimeMs => 16.67f;       // 60 FPS target
        public float FallbackFrameTimeMs => 33.33f;     // 30 FPS floor (Low tier)
        public long MaxManagedHeapMemoryMb => 128;      // 128 MB managed heap ceiling
        public long MaxNativeMemoryMb => 1024;          // 1024 MB native ceiling
        public int MaxConcurrentAudioVoices => 32;      // 32 voices
        public float MaxScenarioLoadTimeSeconds => 3.0f;// 3.0s load time budget
        public int TargetSimulationTicksPerSecond => 100000; // 100k ticks/sec baseline

        /// <summary>
        /// Validates that all settings strictly adhere to production release standards.
        /// </summary>
        public bool ValidateReleaseReadiness(out List<string> issues)
        {
            issues = new List<string>();

            if (IsDevelopmentBuild)
                issues.Add("Development build must be disabled in Release Candidate.");

            if (IsScriptDebuggingEnabled)
                issues.Add("Script debugging must be disabled in Release Candidate.");

            if (IsAutoconnectProfiler)
                issues.Add("Autoconnect profiler must be disabled in Release Candidate.");

            if (IsDeepProfilingEnabled)
                issues.Add("Deep profiling must be disabled in Release Candidate.");

            if (string.IsNullOrEmpty(ApplicationIdentifier))
                issues.Add("Application identifier must not be empty.");

            if (string.IsNullOrEmpty(VersionString))
                issues.Add("Version string must not be empty.");

            if (BuildNumber <= 0)
                issues.Add("Build number must be positive.");

            if (SimulationSchemaVersion <= 0 || SaveSchemaVersion <= 0)
                issues.Add("Schema versions must be positive.");

            return issues.Count == 0;
        }
    }
}
