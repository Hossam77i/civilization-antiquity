using System;

namespace Game.Presentation.Mobile
{
    public enum AndroidTargetArchitecture : byte
    {
        ARM64 = 0,
        ARMv7 = 1,
        Universal = 2
    }

    /// <summary>
    /// Authoritative Android build and IL2CPP compilation settings validation profile.
    /// Encapsulates production mobile deployment parameters for Google Play / Android 8.0+.
    /// </summary>
    public sealed class AndroidBuildConfiguration
    {
        public string PackageName { get; set; } = "com.civilization.antiquity";
        public string VersionCode { get; set; } = "100";
        public string VersionName { get; set; } = "4.6.0";

        public AndroidTargetArchitecture TargetArchitecture { get; set; } = AndroidTargetArchitecture.ARM64;
        public bool UseIL2CPP { get; set; } = true;
        public string TextureCompressionStrategy { get; set; } = "ASTC_6x6_RGB";
        public int MinimumSdkVersion { get; set; } = 26; // Android 8.0 Oreo
        public int TargetSdkVersion { get; set; } = 34;  // Android 14

        public bool EnableManagedStripping { get; set; } = true;
        public string ManagedStrippingLevel { get; set; } = "Medium";
        public bool EnableOptimizedFramePacing { get; set; } = true;

        public bool ValidateBuildSettings(out string failureReason)
        {
            if (TargetArchitecture != AndroidTargetArchitecture.ARM64 && TargetArchitecture != AndroidTargetArchitecture.Universal)
            {
                failureReason = "Mobile production standard requires 64-bit ARM64 architecture.";
                return false;
            }

            if (!UseIL2CPP)
            {
                failureReason = "Production release builds must compile via IL2CPP ahead-of-time compiler.";
                return false;
            }

            if (MinimumSdkVersion < 26)
            {
                failureReason = "Minimum SDK version must be at least API 26 (Android 8.0+).";
                return false;
            }

            if (!TextureCompressionStrategy.StartsWith("ASTC"))
            {
                failureReason = "Mobile texture compression strategy must utilize modern ASTC compression.";
                return false;
            }

            failureReason = string.Empty;
            return true;
        }
    }
}
