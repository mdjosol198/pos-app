using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace PosApp.Helpers;

/// <summary>
/// Module initializer that runs before any other code to force native library extraction.
/// Forces extraction of native libraries for single-file builds.
/// </summary>
public static class ModuleInitializer
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        // Disabled - not needed for non-single-file builds
        // .NET handles native libraries automatically when not using PublishSingleFile=true
        // This was causing 4.5+ seconds of blocking on startup
    }
}

