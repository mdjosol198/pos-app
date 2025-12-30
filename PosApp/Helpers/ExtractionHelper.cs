using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PosApp.Helpers;

/// <summary>
/// Helper to force extraction of ALL native libraries including .NET runtime libraries.
/// Forces extraction of native libraries for single-file builds.
/// NOTE: This class does NOT use Logger or DateTime to avoid circular dependencies.
/// </summary>
public static class ExtractionHelper
{
    private static bool _extracted = false;
    private static readonly object _lock = new object();
    
    /// <summary>
    /// Forces extraction of all native libraries by accessing the assembly in a way that triggers extraction.
    /// This must be called before any system calls (DateTime, etc.) or SQLite operations.
    /// This method does NOT use Logger or DateTime to avoid requiring native libraries that aren't extracted yet.
    /// </summary>
    public static void ForceExtraction()
    {
        if (_extracted) return;
        
        lock (_lock)
        {
            if (_extracted) return;
            
            try
            {
                // CRITICAL: Use BundleExtractor first to force extraction using .NET's internal API
                try
                {
                    BundleExtractor.ForceExtraction();
                }
                catch { }

                var assembly = Assembly.GetExecutingAssembly();
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                
                // Set extraction base directory - this is critical
                var extractBase = Path.Combine(baseDir, ".net");
                Environment.SetEnvironmentVariable("DOTNET_BUNDLE_EXTRACT_BASE_DIR", extractBase);
                
                // Method 1: Access assembly location - this triggers extraction in single-file mode
                try
                {
                    var location = assembly.Location;
                    // In single-file mode, location is empty, which triggers extraction
                    if (string.IsNullOrEmpty(location))
                    {
                        // We're in single-file mode - force extraction
                        // Access the entry assembly
                        var entryAssembly = Assembly.GetEntryAssembly() ?? assembly;
                        
                        // Try to get types - this forces loading and extraction
                        try
                        {
                            _ = entryAssembly.GetExportedTypes();
                        }
                        catch (ReflectionTypeLoadException)
                        {
                            // Expected - extraction is being triggered
                        }
                    }
                }
                catch { }
                
                // Method 2: Access embedded resources - this definitely triggers extraction
                try
                {
                    var resources = assembly.GetManifestResourceNames();
                    if (resources.Length > 0)
                    {
                        // Access the first resource to trigger extraction
                        using var stream = assembly.GetManifestResourceStream(resources[0]);
                        if (stream != null)
                        {
                            // Just reading triggers extraction
                            var buffer = new byte[1];
                            stream.Read(buffer, 0, 1);
                        }
                    }
                }
                catch { }
                
                // Method 3: Try to load a system DLL to ensure native loading infrastructure works
                try
                {
                    NativeLibrary.Load("kernel32.dll");
                }
                catch { }
                
            // Method 4: Force TimerQueue initialization to trigger .NET runtime native library extraction
            // This is CRITICAL - TimerQueue requires .NET runtime native libraries
            // We need to initialize it BEFORE SQLite tries to use it
            try
            {
                // Create and dispose a timer to force TimerQueue static initialization
                // This triggers extraction of .NET runtime native libraries
                using (var timer = new System.Threading.Timer(_ => { }, null, System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite))
                {
                    // Timer created - TimerQueue should now be initialized
                }
            }
            catch
            {
                // TimerQueue initialization failed - native libraries not extracted yet
                // We'll wait and try again
            }
            
            // Method 5: Wait for extraction to complete
            // Give the extraction process time to finish
            // Use multiple short sleeps instead of one long one
            for (int i = 0; i < 20; i++)
            {
                System.Threading.Thread.Sleep(100);
                
                // Check if extraction directory was created
                if (Directory.Exists(extractBase))
                {
                    // Extraction has started - try TimerQueue again
                    try
                    {
                        using (var timer = new System.Threading.Timer(_ => { }, null, System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite))
                        {
                            // If this works, TimerQueue is initialized and native libraries are extracted
                        }
                        break; // Success - extraction complete
                    }
                    catch
                    {
                        // Still not ready - continue waiting
                    }
                }
            }
            
            // Additional wait to ensure extraction completes
            System.Threading.Thread.Sleep(1000);
            
            // Final attempt to initialize TimerQueue
            try
            {
                using (var timer = new System.Threading.Timer(_ => { }, null, System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite))
                {
                    // TimerQueue should be initialized now
                }
            }
            catch
            {
                // TimerQueue still failing - but we've done our best
            }
                
                _extracted = true;
            }
            catch
            {
                // If extraction fails, we'll try to continue anyway
                // Don't set _extracted to true so we can try again
            }
        }
    }
}
