#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// Reserved to be used by the compiler for tracking metadata.
    /// This class should not be used by developers in source code.
    /// Enables C# 9.0 'init' and 'record' features on .NET Standard 2.1 in Unity.
    /// </summary>
    public static class IsExternalInit
    {
    }
}
#endif
