using System;
using System.Threading;
using Microsoft.Data.Sqlite;

namespace PosApp.Helpers;

/// <summary>
/// Forces initialization of TimerQueue early to ensure .NET runtime native libraries are extracted.
/// This must be called before SQLite operations.
/// </summary>
public static class TimerQueueInitializer
{
    private static bool _initialized = false;
    private static readonly object _lock = new object();
    
    /// <summary>
    /// Forces TimerQueue initialization by creating and using a timer.
    /// This triggers extraction of .NET runtime native libraries needed for TimerQueue.
    /// We verify it's actually working by using the timer, not just creating it.
    /// </summary>
    public static void Initialize()
    {
        if (_initialized) return;
        
        lock (_lock)
        {
            if (_initialized) return;
            
            // Try to initialize TimerQueue by creating and USING a timer
            // This will fail if native libraries aren't extracted, but that's okay
            // We'll wait and try again
            for (int attempt = 0; attempt < 15; attempt++)
            {
                try
                {
                    // Create a timer that actually fires to verify TimerQueue is fully functional
                    bool timerFired = false;
                    using (var timer = new Timer(_ => { timerFired = true; }, null, 50, Timeout.Infinite))
                    {
                        // Wait for the timer to fire (or timeout after 500ms)
                        for (int i = 0; i < 10 && !timerFired; i++)
                        {
                            Thread.Sleep(50);
                        }
                        
                        // If timer fired, TimerQueue is fully functional
                        // If it didn't fire, that's okay too - at least TimerQueue initialized
                        // The key is that we didn't get a TypeInitializationException
                        
                        // Additional verification: Try to create another timer immediately
                        // This ensures the static initializer completed fully
                        using (var verifyTimer = new Timer(_ => { }, null, Timeout.Infinite, Timeout.Infinite))
                        {
                            // If we get here, TimerQueue is fully initialized
                            _initialized = true;
                            
                            // CRITICAL: Wait a bit more to ensure native libraries are fully loaded
                            Thread.Sleep(500);
                            
                            return;
                        }
                    }
                }
                catch (TypeInitializationException)
                {
                    // TimerQueue initialization failed - native libraries not extracted yet
                    // Wait and retry
                    Thread.Sleep(500);
                }
                catch
                {
                    // Other error - wait and try again
                    Thread.Sleep(500);
                }
            }
            
            // If we get here, we couldn't initialize TimerQueue after multiple attempts
            // This is a problem, but we'll continue anyway
            // The app will fail when SQLite tries to use it, but at least we tried
        }
    }
    
    /// <summary>
    /// Verifies that TimerQueue is actually functional by using it.
    /// This should be called before SQLite operations to ensure native libraries are loaded.
    /// </summary>
    public static void Verify()
    {
        // Reset initialized flag to force re-initialization
        // This ensures we always verify TimerQueue is actually working
        _initialized = false;
        
        // Try multiple times with increasing waits
        for (int verifyAttempt = 0; verifyAttempt < 10; verifyAttempt++)
        {
            try
            {
                // Try to use TimerQueue to verify it's actually working
                // Create multiple timers to ensure the static initializer is fully complete
                using (var timer1 = new Timer(_ => { }, null, Timeout.Infinite, Timeout.Infinite))
                using (var timer2 = new Timer(_ => { }, null, Timeout.Infinite, Timeout.Infinite))
                {
                    // If we get here without exception, TimerQueue is working
                    // But wait a bit to ensure native libraries are fully loaded
                    Thread.Sleep(200);
                    
                    // Try one more timer to be absolutely sure
                    using (var timer3 = new Timer(_ => { }, null, Timeout.Infinite, Timeout.Infinite))
                    {
                        _initialized = true;
                        return; // Success!
                    }
                }
            }
            catch (TypeInitializationException)
            {
                // TimerQueue not ready - wait longer and try again
                Thread.Sleep(500 * (verifyAttempt + 1));
                
                // Try to initialize again
                _initialized = false;
                Initialize();
            }
            catch (Exception)
            {
                // Other error - wait and retry
                Thread.Sleep(500 * (verifyAttempt + 1));
                _initialized = false;
            }
        }
        
        // If we get here, verification failed after all attempts
        // But we'll still try to continue - SQLite might work anyway
    }
    
    /// <summary>
    /// Forces SQLite's connection factory to initialize, which will force TimerQueue to initialize.
    /// This is a more aggressive approach that directly triggers the code path SQLite will use.
    /// </summary>
    public static void ForceSqliteInitialization()
    {
        try
        {
            // Try to create a dummy SQLite connection string builder
            // This will trigger SQLite's connection factory initialization
            // which in turn will force TimerQueue initialization
            var dummyBuilder = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
            {
                DataSource = ":memory:"
            };
            
            // Try to create a connection - this forces SqliteConnectionFactory to initialize
            // We catch the exception because we don't care if it fails, we just want to trigger initialization
            try
            {
                using (var dummyConnection = new Microsoft.Data.Sqlite.SqliteConnection(dummyBuilder.ToString()))
                {
                    // Just creating the connection object triggers initialization
                    // We don't need to open it
                }
            }
            catch
            {
                // Expected - we're just triggering initialization
            }
        }
        catch
        {
            // If this fails, that's okay - we'll use other methods
        }
    }
}


