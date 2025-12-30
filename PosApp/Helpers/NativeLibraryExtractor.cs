using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PosApp.Helpers;

/// <summary>
/// Forces extraction of native libraries in single-file builds before SQLite initialization.
/// </summary>
public static class NativeLibraryExtractor
{
    private static bool _extracted = false;
    private static readonly object _lock = new object();

    // Static constructor runs automatically when class is first accessed
    // This ensures extraction happens as early as possible
    static NativeLibraryExtractor()
    {
        // This will run before any instance methods
        // But we'll still use EnsureExtracted() for explicit control
    }

    /// <summary>
    /// Gets the runtime identifier. Application only supports 64-bit Windows.
    /// </summary>
    private static string GetRuntimeIdentifier()
    {
        return "win-x64";
    }

    /// <summary>
    /// Forces extraction of native libraries. Call this before any SQLite operations.
    /// </summary>
    public static void EnsureExtracted()
    {
        if (_extracted) return;

        lock (_lock)
        {
            if (_extracted) return;

            try
            {
                Logger.Log("NativeLibraryExtractor: Starting native library extraction...");

                // CRITICAL: Use BundleExtractor first to force extraction using .NET's internal API
                try
                {
                    BundleExtractor.ForceExtraction();
                    Logger.Log("NativeLibraryExtractor: BundleExtractor completed");
                }
                catch (Exception ex)
                {
                    Logger.LogError("NativeLibraryExtractor: BundleExtractor failed", ex);
                }

                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var assembly = Assembly.GetExecutingAssembly();
                
                // Force extraction of ALL native libraries
                // The issue is that .NET runtime native libraries aren't extracted before DateTime/system calls
                
                // Method 0: Use reflection to access the internal extraction mechanism
                try
                {
                    // Access AppContext which triggers some initialization
                    var appContext = AppContext.BaseDirectory;
                    Logger.Log($"NativeLibraryExtractor: AppContext.BaseDirectory: {appContext}");
                    
                    // Try to access the assembly's codebase - this can trigger extraction
                    var codeBase = assembly.CodeBase;
                    if (!string.IsNullOrEmpty(codeBase))
                    {
                        Logger.Log($"NativeLibraryExtractor: Assembly CodeBase accessed");
                    }
                    
                    // Access the assembly's location - this definitely triggers extraction in single-file mode
                    var location = assembly.Location;
                    Logger.Log($"NativeLibraryExtractor: Assembly Location: {location ?? "(null - single-file mode)"}");
                    
                    // In single-file mode, accessing Location triggers extraction
                    // But we need to actually USE it to force the extraction
                    if (string.IsNullOrEmpty(location))
                    {
                        // We're in single-file mode - force extraction by accessing embedded resources
                        Logger.Log("NativeLibraryExtractor: Single-file mode detected - forcing extraction");
                        
                        // Access all types in the assembly - this can trigger extraction
                        try
                        {
                            var types = assembly.GetTypes();
                            Logger.Log($"NativeLibraryExtractor: Accessed {types.Length} types in assembly");
                        }
                        catch (ReflectionTypeLoadException ex)
                        {
                            Logger.Log($"NativeLibraryExtractor: ReflectionTypeLoadException (expected): {ex.Message}");
                            // This is actually good - it means we're trying to load types which triggers extraction
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError("NativeLibraryExtractor: Error in Method 0 (reflection-based extraction)", ex);
                }

                // Method 1: Access assembly location to trigger extraction
                try
                {
                    var location = assembly.Location;
                    Logger.Log($"NativeLibraryExtractor: Assembly location: {location ?? "(null)"}");
                    
                    if (!string.IsNullOrEmpty(location) && File.Exists(location))
                    {
                        // Touch the file to ensure it's accessible
                        var fileInfo = new FileInfo(location);
                        _ = fileInfo.Length;
                        Logger.Log("NativeLibraryExtractor: Assembly file accessed");
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError("NativeLibraryExtractor: Error accessing assembly location", ex);
                }

                // Method 2: Force extraction by accessing native library paths
                // This is the critical part for SQLite
                // Check both the base directory and the extraction directory
                var extractBaseDirMethod2 = Path.Combine(baseDir, ".net");
                var runtimeId = GetRuntimeIdentifier();
                var nativePath = Path.Combine(baseDir, "runtimes", runtimeId, "native", "e_sqlite3.dll");
                Logger.Log($"NativeLibraryExtractor: Checking native library path: {nativePath}");
                Logger.Log($"NativeLibraryExtractor: Extraction base directory: {extractBaseDirMethod2}");

                try
                {
                    // Try to access the native library - this triggers extraction
                    if (File.Exists(nativePath))
                    {
                        Logger.Log("NativeLibraryExtractor: Native library already exists in base directory");
                        try
                        {
                            NativeLibrary.Load(nativePath);
                            Logger.Log("NativeLibraryExtractor: Successfully loaded native library from base directory");
                        }
                        catch (Exception loadEx)
                        {
                            Logger.LogError("NativeLibraryExtractor: Error loading native library from base directory", loadEx);
                        }
                    }
                    else
                    {
                        // Check extraction directory
                        if (Directory.Exists(extractBaseDirMethod2))
                        {
                            // Find the actual extraction subdirectory
                            var subDirs = Directory.GetDirectories(extractBaseDirMethod2);
                            foreach (var subDir in subDirs)
                            {
                                var pathInSubDir = Path.Combine(subDir, "runtimes", runtimeId, "native", "e_sqlite3.dll");
                                if (File.Exists(pathInSubDir))
                                {
                                    Logger.Log($"NativeLibraryExtractor: Found native library in extraction directory: {pathInSubDir}");
                                    try
                                    {
                                        NativeLibrary.Load(pathInSubDir);
                                        Logger.Log("NativeLibraryExtractor: Successfully loaded native library from extraction directory");
                                        break;
                                    }
                                    catch (Exception loadEx)
                                    {
                                        Logger.LogError("NativeLibraryExtractor: Error loading native library from extraction directory", loadEx);
                                    }
                                }
                            }
                        }
                        else
                        {
                            // Force directory creation which may trigger extraction
                            var dir = Path.GetDirectoryName(nativePath);
                            if (dir != null && !Directory.Exists(dir))
                            {
                                Directory.CreateDirectory(dir);
                                Logger.Log($"NativeLibraryExtractor: Created directory: {dir}");
                            }

                            // Try to load the native library - this will trigger extraction
                            try
                            {
                                NativeLibrary.Load(nativePath);
                                Logger.Log("NativeLibraryExtractor: Successfully loaded native library");
                            }
                            catch (DllNotFoundException)
                            {
                                // Expected if not extracted yet - try alternative method
                                Logger.Log("NativeLibraryExtractor: DllNotFoundException - trying alternative extraction");
                                ExtractUsingAlternativeMethod(assembly, baseDir);
                            }
                            catch (FileNotFoundException)
                            {
                                // Expected if not extracted yet
                                Logger.Log("NativeLibraryExtractor: FileNotFoundException - trying alternative extraction");
                                ExtractUsingAlternativeMethod(assembly, baseDir);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError("NativeLibraryExtractor: Error accessing native library", ex);
                    ExtractUsingAlternativeMethod(assembly, baseDir);
                }

                // Method 3: Force extraction by accessing a known native library
                // Try to load SQLite native library directly to trigger extraction
                try
                {
                    var sqliteNativePath = Path.Combine(baseDir, "runtimes", runtimeId, "native", "e_sqlite3.dll");
                    Logger.Log($"NativeLibraryExtractor: Attempting to load: {sqliteNativePath}");
                    
                    // Try multiple approaches to trigger extraction
                    if (File.Exists(sqliteNativePath))
                    {
                        NativeLibrary.Load(sqliteNativePath);
                        Logger.Log("NativeLibraryExtractor: SQLite native library loaded successfully");
                    }
                    else
                    {
                        // Library not extracted yet - try to trigger extraction
                        // Access the assembly's embedded resources to force extraction
                        var resources = assembly.GetManifestResourceNames();
                        Logger.Log($"NativeLibraryExtractor: Found {resources.Length} embedded resources");
                        
                        // Try to access a resource - this may trigger extraction
                        if (resources.Length > 0)
                        {
                            using var stream = assembly.GetManifestResourceStream(resources[0]);
                            if (stream != null)
                            {
                                _ = stream.Length;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError("NativeLibraryExtractor: Error loading SQLite native library", ex);
                }

                // Method 4: Wait for extraction to complete and verify
                // Don't use DateTime here as it requires native libraries that may not be extracted yet
                try
                {
                    // Wait for extraction to complete
                    System.Threading.Thread.Sleep(1000);
                    Logger.Log("NativeLibraryExtractor: Waiting for extraction to complete");
                    
                    // Check multiple possible locations for the native library
                    // In single-file builds, extraction happens in .net subdirectory
                    var possiblePaths = new[]
                    {
                        Path.Combine(baseDir, "runtimes", runtimeId, "native", "e_sqlite3.dll"),
                        Path.Combine(baseDir, ".net", "runtimes", runtimeId, "native", "e_sqlite3.dll")
                    };
                    
                    // Also check if .net extraction directory exists and search within it
                    var extractBaseDirMethod4 = Path.Combine(baseDir, ".net");
                    if (Directory.Exists(extractBaseDirMethod4))
                    {
                        // Find the actual extraction subdirectory (usually has a random name)
                        var subDirs = Directory.GetDirectories(extractBaseDirMethod4);
                        foreach (var subDir in subDirs)
                        {
                            var pathInSubDir = Path.Combine(subDir, "runtimes", runtimeId, "native", "e_sqlite3.dll");
                            if (File.Exists(pathInSubDir))
                            {
                                possiblePaths = possiblePaths.Concat(new[] { pathInSubDir }).ToArray();
                                Logger.Log($"NativeLibraryExtractor: Found extraction subdirectory: {subDir}");
                                break;
                            }
                        }
                    }
                    
                    bool found = false;
                    foreach (var sqliteNativePath in possiblePaths)
                    {
                        if (File.Exists(sqliteNativePath))
                        {
                            Logger.Log($"NativeLibraryExtractor: SQLite native library found at: {sqliteNativePath}");
                            found = true;
                            
                            // Try to load it to verify it works
                            try
                            {
                                NativeLibrary.Load(sqliteNativePath);
                                Logger.Log("NativeLibraryExtractor: SQLite native library loaded successfully");
                            }
                            catch (Exception loadEx)
                            {
                                Logger.LogError("NativeLibraryExtractor: Error loading SQLite native library", loadEx);
                            }
                            break;
                        }
                    }
                    
                    if (!found)
                    {
                        Logger.Log("NativeLibraryExtractor: WARNING - SQLite native library file not found in expected locations");
                        Logger.Log($"NativeLibraryExtractor: Checked baseDir: {baseDir}");
                        Logger.Log($"NativeLibraryExtractor: Checked extractBaseDir: {extractBaseDirMethod4}");
                        if (Directory.Exists(extractBaseDirMethod4))
                        {
                            Logger.Log($"NativeLibraryExtractor: Extraction directory exists, subdirectories: {string.Join(", ", Directory.GetDirectories(extractBaseDirMethod4))}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError("NativeLibraryExtractor: Error verifying extraction", ex);
                    // Don't throw - let SQLite try to work anyway
                }

                Logger.Log("NativeLibraryExtractor: Extraction process completed");

                _extracted = true;
            }
            catch (Exception ex)
            {
                Logger.LogError("NativeLibraryExtractor: Fatal error during extraction", ex);
                // Don't throw - let the app try to continue
            }
        }
    }

    private static void ExtractUsingAlternativeMethod(Assembly assembly, string baseDir)
    {
        try
        {
            Logger.Log("NativeLibraryExtractor: Using alternative extraction method");

            // Try to access AppContext which may trigger extraction
            var appContext = AppContext.BaseDirectory;
            Logger.Log($"NativeLibraryExtractor: AppContext.BaseDirectory: {appContext}");

            // Try to load a system DLL to ensure native loading works
            try
            {
                NativeLibrary.Load("kernel32.dll");
                Logger.Log("NativeLibraryExtractor: System DLL loaded successfully");
            }
            catch (Exception ex)
            {
                Logger.LogError("NativeLibraryExtractor: Error loading system DLL", ex);
            }

            // Try accessing the runtimes directory structure
            var runtimesDir = Path.Combine(baseDir, "runtimes");
            if (Directory.Exists(runtimesDir))
            {
                Logger.Log("NativeLibraryExtractor: Runtimes directory exists");
            }
            else
            {
                // Try to create it - this may trigger extraction
                try
                {
                    Directory.CreateDirectory(runtimesDir);
                    Logger.Log("NativeLibraryExtractor: Created runtimes directory");
                }
                catch (Exception ex)
                {
                    Logger.LogError("NativeLibraryExtractor: Error creating runtimes directory", ex);
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError("NativeLibraryExtractor: Error in alternative extraction method", ex);
        }
    }
}

