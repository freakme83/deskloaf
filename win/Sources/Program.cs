using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace DeskLoafWin
{
    public static class Program
    {
        private const int ATTACH_PARENT_PROCESS = -1;
        private const int STD_OUTPUT_HANDLE = -11;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [STAThread]
        public static int Main(string[] args)
        {
            string runtimePath = null;
            string validatePath = null;
            string characterId = null;
            string langOverride = null;
            string displayName = null;
            bool smokeTest = false;
            bool enableStartup = false;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (arg == "--validate-character" && i + 1 < args.Length)
                {
                    validatePath = args[++i];
                }
                else if (arg == "--runtime" && i + 1 < args.Length)
                {
                    runtimePath = args[++i];
                }
                else if (arg == "--character-id" && i + 1 < args.Length)
                {
                    characterId = args[++i];
                }
                else if (arg == "--lang" && i + 1 < args.Length)
                {
                    langOverride = args[++i];
                }
                else if (arg == "--display-name" && i + 1 < args.Length)
                {
                    displayName = args[++i];
                }
                else if (arg == "--smoke-test")
                {
                    smokeTest = true;
                }
                else if (arg == "--enable-startup")
                {
                    enableStartup = true;
                }
            }

            if (validatePath != null)
            {
                EnsureConsoleAttached();
                return RunValidateCharacter(validatePath);
            }

            if (string.IsNullOrEmpty(runtimePath))
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                runtimePath = Path.Combine(Path.Combine(exeDir, "runtime"), "runtime.json");
            }
            if (string.IsNullOrEmpty(characterId))
            {
                characterId = DeriveCharacterId(runtimePath);
            }

            if (smokeTest)
            {
                EnsureConsoleAttached();
            }

            if (!smokeTest && enableStartup)
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                StartupManager.SetEnabled(characterId, exePath, true);
            }

            UiStrings uiStrings = UiStrings.Resolve(langOverride, CultureInfo.CurrentUICulture);
            Mutex singleInstanceMutex = null;
            try
            {
                if (!smokeTest)
                {
                    bool createdNew;
                    singleInstanceMutex = new Mutex(true, "Local\\DeskLoaf_" + characterId, out createdNew);
                    if (!createdNew)
                    {
                        return 0;
                    }
                }

                SpriteLibrary library = new SpriteLibrary(runtimePath);
                PetPreferences preferences = new PetPreferences(characterId);
                BehaviorProfile profile = BehaviorProfile.LoadBeside(runtimePath);
                PetPlayer player = new PetPlayer(library, profile.WalkSourcePixelsPerSecond);
                PetSession session = new PetSession(
                    player,
                    new BehaviorScheduler(profile, player.Capabilities),
                    preferences.Autonomous,
                    preferences.Level);

                DeskLoafAppRunner runner = new DeskLoafAppRunner(library, session, preferences, characterId, displayName, uiStrings, smokeTest);
                return runner.Run();
            }
            catch (Exception ex)
            {
                if (smokeTest)
                {
                    Console.Error.WriteLine(string.Format("Smoke test failed: {0}", ex.Message));
                }
                else
                {
                    MessageBox.Show(ex.Message, uiStrings.LoadErrorTitle, MessageBoxButton.OK, MessageBoxImage.Error);
                }
                return 1;
            }
            finally
            {
                if (singleInstanceMutex != null)
                {
                    singleInstanceMutex.Dispose();
                }
            }
        }

        private static int RunValidateCharacter(string runtimePath)
        {
            try
            {
                SpriteLibrary library = new SpriteLibrary(runtimePath);
                BehaviorProfile profile = BehaviorProfile.LoadBeside(runtimePath);
                PetPlayer player = new PetPlayer(library, profile.WalkSourcePixelsPerSecond, 1UL);
                Console.WriteLine("PASS: native character runtime loaded");
                return player != null ? 0 : 1;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(string.Format("Native character validation failed: {0}", ex.Message));
                return 1;
            }
        }

        private static string DeriveCharacterId(string runtimePath)
        {
            try
            {
                string exeName = Path.GetFileNameWithoutExtension(System.Reflection.Assembly.GetExecutingAssembly().Location);
                if (!string.IsNullOrEmpty(exeName) && !string.Equals(exeName, "DeskLoaf", StringComparison.OrdinalIgnoreCase))
                {
                    return exeName.ToLowerInvariant();
                }
                DirectoryInfo dir = new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(runtimePath)));
                if (dir != null && string.Equals(dir.Name, "runtime", StringComparison.OrdinalIgnoreCase) && dir.Parent != null)
                {
                    if (string.Equals(dir.Parent.Name, ".build", StringComparison.OrdinalIgnoreCase))
                    {
                        return "yoko";
                    }
                    return dir.Parent.Name;
                }
                return dir != null ? dir.Name : "yoko";
            }
            catch
            {
                return "yoko";
            }
        }

        private static void EnsureConsoleAttached()
        {
            try
            {
                if (GetStdHandle(STD_OUTPUT_HANDLE) == IntPtr.Zero)
                {
                    AttachConsole(ATTACH_PARENT_PROCESS);
                }
            }
            catch
            {
                // Ignore when no parent console exists.
            }
        }
    }

    internal sealed class DeskLoafAppRunner
    {
        private readonly SpriteLibrary library;
        private readonly PetSession session;
        private readonly PetPreferences preferences;
        private readonly string characterId;
        private readonly string displayName;
        private readonly UiStrings uiStrings;
        private readonly bool smokeTest;
        private readonly Stopwatch clock = Stopwatch.StartNew();

        private Application app;
        private PetOverlay overlay;
        private TrayController tray;
        private OverlayLayout layout;
        private DispatcherTimer timer;
        private DispatcherTimer smokeTimer;
        private double scheduledDelay;
        private double previousTick;
        private double lastLayoutCheck;
        private bool systemSleeping;
        private bool hasInitialPlacement;

        public DeskLoafAppRunner(
            SpriteLibrary library,
            PetSession session,
            PetPreferences preferences,
            string characterId,
            string displayName,
            UiStrings uiStrings,
            bool smokeTest)
        {
            this.library = library;
            this.session = session;
            this.preferences = preferences;
            this.characterId = characterId;
            this.displayName = displayName;
            this.uiStrings = uiStrings;
            this.smokeTest = smokeTest;
            if (!smokeTest)
            {
                session.Hidden = preferences.Hidden;
            }
        }

        public int Run()
        {
            app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Startup += OnStartup;
            app.Exit += OnExit;
            return app.Run();
        }

        private void OnStartup(object sender, StartupEventArgs e)
        {
            overlay = new PetOverlay();
            string exeBaseName = Path.GetFileNameWithoutExtension(System.Reflection.Assembly.GetExecutingAssembly().Location);
            string tooltip = UiStrings.ResolveTooltip(displayName, exeBaseName, characterId);
            tray = new TrayController(
                library,
                session,
                preferences,
                characterId,
                tooltip,
                ApplyChange,
                Quit,
                uiStrings);

            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            UpdateLayout();
            Schedule();

            if (smokeTest)
            {
                smokeTimer = new DispatcherTimer(DispatcherPriority.Normal);
                smokeTimer.Interval = TimeSpan.FromMilliseconds(600);
                smokeTimer.Tick += OnSmokeTick;
                smokeTimer.Start();
            }
        }

        private void OnExit(object sender, ExitEventArgs e)
        {
            if (timer != null)
            {
                timer.Stop();
                timer = null;
            }
            if (smokeTimer != null)
            {
                smokeTimer.Stop();
                smokeTimer = null;
            }
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            if (tray != null)
            {
                tray.Dispose();
                tray = null;
            }
            if (overlay != null)
            {
                overlay.Close();
                overlay = null;
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend)
            {
                systemSleeping = true;
                Schedule();
            }
            else if (e.Mode == PowerModes.Resume)
            {
                systemSleeping = false;
                UpdateLayout();
                Schedule();
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (app != null && app.Dispatcher != null)
            {
                app.Dispatcher.BeginInvoke(new Action(delegate
                {
                    UpdateLayout();
                    Schedule();
                }));
            }
        }

        private void OnSmokeTick(object sender, EventArgs e)
        {
            if (smokeTimer != null)
            {
                smokeTimer.Stop();
            }
            Rect workArea = SystemParameters.WorkArea;
            double backing = overlay != null ? overlay.BackingScale : 1.0;
            Console.WriteLine(string.Format(
                "SMOKE PASS: workArea=({0},{1},{2},{3}) backingScale={4} overlay=({5},{6},{7},{8}) clip={9} frame={10}",
                workArea.Left, workArea.Top, workArea.Width, workArea.Height,
                backing,
                overlay != null ? overlay.Left : 0,
                overlay != null ? overlay.Top : 0,
                overlay != null ? overlay.Width : 0,
                overlay != null ? overlay.Height : 0,
                session.Player.ClipId,
                session.Player.FrameIndex));
            Quit();
        }

        private void UpdateLayout()
        {
            lastLayoutCheck = clock.Elapsed.TotalSeconds;
            Rect workArea = SystemParameters.WorkArea;
            if (workArea.Width <= 0 || workArea.Height <= 0)
            {
                layout = null;
                if (overlay != null && overlay.IsVisible)
                {
                    overlay.Hide();
                }
                return;
            }

            double backingScale = overlay != null ? overlay.BackingScale : 1.0;
            int height = smokeTest ? 96 : preferences.Height;
            int offset = smokeTest ? 0 : preferences.GroundOffset;
            OverlayLayout nextLayout = new OverlayLayout(library, height, workArea, backingScale, offset);
            if (nextLayout.Equals(layout))
            {
                return;
            }

            layout = nextLayout;
            double? initialX = hasInitialPlacement ? (double?)null : (workArea.Left + workArea.Width * 0.5);
            session.Player.SetStage(layout.HorizontalRange, layout.Scale, initialX);
            hasInitialPlacement = true;
            Present();
        }

        private void Present()
        {
            if (layout == null || overlay == null || session.Hidden)
            {
                if (overlay != null && overlay.IsVisible)
                {
                    overlay.Hide();
                }
                return;
            }

            overlay.Present(session.Player, layout);
            if (!overlay.IsVisible)
            {
                overlay.Show();
                overlay.EnsureTopmost();
            }
        }

        private void AdvancePlayback()
        {
            if (timer == null || systemSleeping || layout == null)
            {
                return;
            }
            double now = clock.Elapsed.TotalSeconds;
            double elapsed = PlaybackClock.Elapsed(previousTick, now, scheduledDelay);
            session.Advance(elapsed);
            previousTick = now;
        }

        private void Schedule()
        {
            if (timer != null)
            {
                timer.Stop();
                timer = null;
            }
            if (layout == null || systemSleeping || !session.NextUpdate.HasValue)
            {
                return;
            }

            double delay = Math.Max(session.NextUpdate.Value, 0.001);
            previousTick = clock.Elapsed.TotalSeconds;
            scheduledDelay = delay;

            DispatcherTimer nextTimer = new DispatcherTimer(DispatcherPriority.Render);
            nextTimer.Interval = TimeSpan.FromSeconds(delay);
            nextTimer.Tick += OnTimerTick;
            timer = nextTimer;
            nextTimer.Start();
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            if (timer != null)
            {
                timer.Stop();
            }
            if (clock.Elapsed.TotalSeconds - lastLayoutCheck >= 1.0)
            {
                UpdateLayout();
            }
            AdvancePlayback();
            Present();
            Schedule();
        }

        private void ApplyChange(Action action)
        {
            AdvancePlayback();
            action();
            UpdateLayout();
            Present();
            Schedule();
        }

        private void Quit()
        {
            if (app != null)
            {
                app.Shutdown(0);
            }
        }
    }
}
