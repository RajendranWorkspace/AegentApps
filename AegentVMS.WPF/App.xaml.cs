using System;
using System.Configuration;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using AegentDataLibrary.DataModels;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Windows;
using LibVLCSharp.Shared;

namespace AegentVMS.WPF
{
    public partial class App : Application
    {
        /// <summary>
        /// Single shared LibVLC instance for the whole process.
        /// Created once in OnStartup, disposed in OnExit.
        /// All views use App.VLC instead of creating their own new LibVLC().
        /// </summary>
        public static LibVLC? VLC { get; private set; }

        // ── Single-instance guard ───────────────────────────────────────────
        // Named mutex is process-wide (per user session) so a second launch of
        // the EXE can detect the first instance is already running.
        private const string SingleInstanceMutexName = "{A5C5B1B1-5557-4C6D-82D8-BF4C5B5EB71D}";
        private static Mutex? _singleInstanceMutex;

        protected override async void OnStartup(StartupEventArgs e)
        {
            // If another instance is already running, activate its window
            // instead of starting a second copy of the app.
            _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out bool createdNew);
            if (!createdNew)
            {
                BringExistingInstanceToFront();
                Shutdown();
                return;
            }

            base.OnStartup(e);

            // ── Splash screen — show immediately so the user sees feedback on exe click ──
            // The splash stays visible throughout the entire startup sequence and
            // is closed (on the UI thread) just before the login window appears.
            var splash = new SplashWindow();
            splash.Show();
            // Force the splash to render before we do anything expensive.
            splash.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);

            // ── Global exception handlers — prevent app crash ──────────────────

            // 1. WPF UI-thread exceptions (e.g. click handlers, dispatcher operations)
            DispatcherUnhandledException += (s, args) =>
            {
                Debug.WriteLine("UI exception: " + args.Exception);
                MessageBox.Show(
                    $"An unexpected error occurred:\n\n{args.Exception.Message}",
                    "AegentVMS Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                args.Handled = true; // prevent crash
            };

            // 2. Non-UI thread exceptions (VLC callbacks, background tasks)
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                var ex = args.ExceptionObject as Exception;
                string msg = ex?.ToString() ?? args.ExceptionObject?.ToString() ?? "Unknown error";
                Debug.WriteLine("Unhandled domain exception: " + msg);

                // Always write to crash log — this is the only record when IsTerminating==true
                try
                {
                    string logPath = System.IO.Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory, "Logs",
                        $"crash_{DateTime.Now:yyyyMMdd_HHmmss}.log");
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(logPath)!);
                    System.IO.File.WriteAllText(logPath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] IsTerminating={args.IsTerminating}\r\n{msg}");
                }
                catch { }

                // Show dialog only when the process is not already shutting down
                try
                {
                    if (!args.IsTerminating)
                    {
                        Dispatcher?.Invoke(() =>
                            MessageBox.Show(
                                $"Background error (non-fatal):\n\n{ex?.Message}",
                                "AegentVMS", MessageBoxButton.OK, MessageBoxImage.Warning));
                    }
                }
                catch { }
            };

            // 3. Unobserved Task exceptions (fire-and-forget async methods)
            TaskScheduler.UnobservedTaskException += (s, args) =>
            {
                Debug.WriteLine("Unobserved task exception: " + args.Exception?.Message);
                args.SetObserved(); // prevent crash
            };

            // ── LibVLC — initialise core and create ONE shared instance ──────────
            // This is the slow part of startup, so it runs on a background thread
            // while the splash screen keeps the UI responsive and visible.
            splash.SetStatus("Initializing video engine…");
            await Task.Run(() =>
            {
                try { Core.Initialize(); }
                catch (Exception ex)
                {
                    // Most common on freshly deployed machines: the libvlc native
                    // binaries (libvlc.dll / libvlccore.dll / plugins) were not copied
                    // next to the EXE (expected under libvlc\win-x64\).
                    LogStartupError("[VLC-Init] Core.Initialize() failed — libvlc native " +
                                    "binaries not found or not loadable (expected in " +
                                    @"'libvlc\win-x64' beside the EXE). " + ex);
                }
                try
                {
                    VLC = new LibVLC(
                            "--no-video-title-show",   // suppress overlay title on video
                            "--no-plugins-cache",      // prevents scanning for new plugins
                            "--no-stats",              // disables statistical gathering
                            "--no-snapshot-preview"    // speeds up player readiness

                    //                    "--no-video-title-show",
                    //"--no-osd",
                    //"--avcodec-hw=any",
                    //"--file-caching=200",
                    //"--clock-synchro=1",
                    //"--drop-late-frames",
                    //"--skip-frames"
                    );
                }
                catch (Exception ex)
                {
                    LogStartupError("[VLC-Init] new LibVLC() failed — live streaming will " +
                                    "not work on this machine. " + ex);
                }
            });

            if (VLC == null)
                LogStartupError("[VLC-Init] LibVLC instance is NULL after startup — the video " +
                                "engine did not initialize. Live streams cannot be played. " +
                                @"Verify the deployment contains libvlc\win-x64\libvlc.dll, " +
                                "libvlccore.dll and the plugins folder.");

            splash.SetStatus("Starting up…");
            var login = new LoginWindow();
            login.Show();
            splash.Close();
        }

        /// <summary>Startup-time file logger — the DB/BAL is not available yet, so this
        /// appends to the same Logs\ErrorLog.txt used by AegentBusinessAccess.LogError.</summary>
        private static void LogStartupError(string message)
        {
            try
            {
                string dir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(dir, "ErrorLog.txt"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}: {message}{Environment.NewLine}");
            }
            catch { }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try { VLC?.Dispose(); } catch { }
            try { _singleInstanceMutex?.ReleaseMutex(); } catch { }
            base.OnExit(e);
        }

        /// <summary>
        /// Finds the already-running instance of this EXE and brings its main
        /// window to the foreground (restoring it first if minimized).
        /// </summary>
        private static void BringExistingInstanceToFront()
        {
            try
            {
                var current = Process.GetCurrentProcess();
                var existing = Process.GetProcessesByName(current.ProcessName)
                                       .FirstOrDefault(p => p.Id != current.Id);
                if (existing == null) return;

                IntPtr hWnd = existing.MainWindowHandle;
                if (hWnd == IntPtr.Zero) return;

                if (NativeMethods.IsIconic(hWnd))
                    NativeMethods.ShowWindow(hWnd, NativeMethods.SW_RESTORE);

                NativeMethods.SetForegroundWindow(hWnd);
            }
            catch { }
        }
    }
}
