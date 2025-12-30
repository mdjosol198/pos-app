using System;
using System.IO;
using System.Windows;
using PosApp.Helpers;

namespace PosApp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        var appStartTime = System.Diagnostics.Stopwatch.StartNew();
        WriteInitialLog();
        var afterLog = appStartTime.ElapsedMilliseconds;
        
        try
        {
            // Set up global exception handlers
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            
            var beforeBaseOnStartup = appStartTime.ElapsedMilliseconds;
            base.OnStartup(e);
            var afterBaseOnStartup = appStartTime.ElapsedMilliseconds;
            
            Logger.Log($"App startup timing - Log: {afterLog}ms, base.OnStartup: {afterBaseOnStartup - beforeBaseOnStartup}ms, Total: {appStartTime.ElapsedMilliseconds}ms");
        }
        catch (Exception ex)
        {
            Logger.LogError("Fatal error during application startup", ex);
            
            var errorMsg = $"Fatal error starting application:\n\n{ex.Message}\n\n" +
                          $"Full error details have been written to:\n{Logger.GetLogPath()}\n\n" +
                          "Please check the log file for more information.";
            
            try
            {
                MessageBox.Show(errorMsg, "POS Application - Fatal Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch
            {
                // If MessageBox fails, at least we tried
            }
            
            Shutdown(1);
        }
    }

    private static void WriteInitialLog()
    {
        // Use async logger - don't block startup
        Logger.Log("Application process started");
    }

    private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        Logger.LogError("Unhandled exception in UI thread", e.Exception);
        
        var errorMsg = $"An unhandled error occurred:\n\n{e.Exception.Message}\n\n" +
                      $"Full error details have been written to:\n{Logger.GetLogPath()}";
        
        MessageBox.Show(errorMsg, "POS Application - Error",
            MessageBoxButton.OK, MessageBoxImage.Error);
        
        e.Handled = true; // Prevent application crash
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            Logger.LogError("Unhandled exception in application domain", ex);
        }
        else
        {
            Logger.LogError("Unhandled exception (non-Exception object)", null);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Logger.Log($"Application exiting with code: {e.ApplicationExitCode}");
        base.OnExit(e);
    }
}
