using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DeskLoafWin;

namespace DeskLoafTests
{
    public static class RuntimeChecks
    {
        private static int passed = 0;

        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length < 1)
            {
                Console.Error.WriteLine("Usage: DeskLoafTests.exe <path-to-yoko-runtime.json>");
                return 1;
            }

            string yokoRuntimePath = Path.GetFullPath(args[0]);
            try
            {
                TestYokoRuntime(yokoRuntimePath);
                TestMinimalThreeClipCharacter();
                TestIdleFidgets();
                TestInvalidInputsRejected();
                TestPlayerStateMachine(yokoRuntimePath);
                TestSessionSchedulingAndSuspend(yokoRuntimePath);
                TestOverlayLayoutAndPreferences(yokoRuntimePath);
                TestLocalizationAndHelpers();
                Console.WriteLine(string.Format("ALL TESTS PASSED ({0} checks)", passed));
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(string.Format("TEST FAILED: {0}\n{1}", ex.Message, ex.StackTrace));
                return 1;
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
            passed++;
        }

        private static void TestYokoRuntime(string yokoRuntimePath)
        {
            SpriteLibrary library = new SpriteLibrary(yokoRuntimePath);
            Assert(library.Clips.Count == 17, string.Format("Expected 17 Yoko clips, got {0}", library.Clips.Count));
            Assert(library.ReferenceHeight > 0.0, "Expected positive ReferenceHeight");
            Assert(library.SeatedIdle != null, "Expected Yoko seated idle blink config");

            BehaviorProfile profile = BehaviorProfile.LoadBeside(yokoRuntimePath);
            Assert(profile.LoafSeconds.HasValue, "Expected Yoko loafSeconds");
            Assert(profile.WalkSourcePixelsPerSecond == 180.0, "Expected Yoko walk speed 180");

            PetPlayer player = new PetPlayer(library, profile.WalkSourcePixelsPerSecond, 42UL);
            Assert(player.Capabilities.WalkTransitions, "Expected WalkTransitions");
            Assert(player.Capabilities.Sleep, "Expected Sleep");
            Assert(player.Capabilities.Loaf, "Expected Loaf");
            Assert(player.Capabilities.SleepLoaf, "Expected SleepLoaf");
            Assert(player.Capabilities.Stretch, "Expected Stretch");
            Assert(player.Capabilities.Yawn, "Expected Yawn");
        }

        private static void TestMinimalThreeClipCharacter()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "deskloaf-test-min-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(tempDir, "sheets"));
            try
            {
                CreateSolidSheet(Path.Combine(tempDir, "sheets", "sheet.png"), 32, 32);
                string runtimeJson = "{\n" +
                    "  \"canvas_size\": [32, 32],\n" +
                    "  \"anchor\": [16, 30],\n" +
                    "  \"animations\": {\n" +
                    "    \"seated-idle\": { \"path\": \"sheets/sheet.png\", \"playback\": \"loop\", \"frames\": [ { \"rect\": [0,0,32,32], \"duration_ms\": 500 } ] },\n" +
                    "    \"walk-left\": { \"path\": \"sheets/sheet.png\", \"playback\": \"loop\", \"frames\": [ { \"rect\": [0,0,32,32], \"duration_ms\": 100 } ] },\n" +
                    "    \"walk-right\": { \"path\": \"sheets/sheet.png\", \"playback\": \"loop\", \"frames\": [ { \"rect\": [0,0,32,32], \"duration_ms\": 100 } ] }\n" +
                    "  }\n" +
                    "}\n";
                string runtimePath = Path.Combine(tempDir, "runtime.json");
                File.WriteAllText(runtimePath, runtimeJson);

                SpriteLibrary lib = new SpriteLibrary(runtimePath);
                BehaviorProfile prof = BehaviorProfile.LoadBeside(runtimePath);
                PetPlayer player = new PetPlayer(lib, prof.WalkSourcePixelsPerSecond, 7UL);

                Assert(!player.Capabilities.WalkTransitions, "Minimal char has no WalkTransitions");
                Assert(!player.Capabilities.Sleep, "Minimal char has no Sleep");
                Assert(!player.Capabilities.Loaf, "Minimal char has no Loaf");
                Assert(!player.Capabilities.SleepLoaf, "Minimal char has no SleepLoaf");
                Assert(!player.Capabilities.Stretch, "Minimal char has no Stretch");
                Assert(!player.Capabilities.Yawn, "Minimal char has no Yawn");

                player.SetStage(new DoubleRange(0.0, 500.0), 1.0, 100.0);
                player.Select(ActivityKind.WalkRight, 136.0, true);
                Assert(player.ClipId == "walk-right", "Minimal char walks directly without stand transition");
                player.Advance(0.5);
                Assert(player.IsSeated, "Minimal char returns directly to seated-idle after reaching destination");
                Assert(Math.Abs(player.X - 136.0) < 0.01, "Minimal char reached walk destination");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private static void TestIdleFidgets()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "deskloaf-test-fidgets-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(tempDir, "sheets"));
            try
            {
                CreateSolidSheet(Path.Combine(tempDir, "sheets", "sheet.png"), 96, 32);
                string runtimeJson = "{\n" +
                    "  \"canvas_size\": [32, 32],\n" +
                    "  \"anchor\": [16, 30],\n" +
                    "  \"animations\": {\n" +
                    "    \"seated-idle\": {\n" +
                    "      \"path\": \"sheets/sheet.png\", \"playback\": \"loop\",\n" +
                    "      \"frames\": [\n" +
                    "        { \"rect\": [0,0,32,32], \"duration_ms\": 200 },\n" +
                    "        { \"rect\": [32,0,64,32], \"duration_ms\": 100 },\n" +
                    "        { \"rect\": [64,0,96,32], \"duration_ms\": 100 }\n" +
                    "      ],\n" +
                    "      \"idle\": {\n" +
                    "        \"neutral_frame\": 1,\n" +
                    "        \"blink_frames\": [2, 1],\n" +
                    "        \"blink_interval_ms\": [150, 200],\n" +
                    "        \"fidgets\": [\n" +
                    "          { \"frames\": [2], \"weight\": 10 },\n" +
                    "          { \"frames\": [3], \"weight\": 10 }\n" +
                    "        ]\n" +
                    "      }\n" +
                    "    },\n" +
                    "    \"walk-left\": { \"path\": \"sheets/sheet.png\", \"playback\": \"loop\", \"frames\": [ { \"rect\": [0,0,32,32], \"duration_ms\": 100 } ] },\n" +
                    "    \"walk-right\": { \"path\": \"sheets/sheet.png\", \"playback\": \"loop\", \"frames\": [ { \"rect\": [0,0,32,32], \"duration_ms\": 100 } ] }\n" +
                    "  }\n" +
                    "}\n";
                string runtimePath = Path.Combine(tempDir, "runtime.json");
                File.WriteAllText(runtimePath, runtimeJson);

                SpriteLibrary lib = new SpriteLibrary(runtimePath);
                Assert(lib.SeatedIdle != null && lib.SeatedIdle.Fidgets.Length == 2, "Expected 2 seated idle fidgets");
                PetPlayer player = new PetPlayer(lib, 180.0, 55UL);
                System.Collections.Generic.HashSet<int> seenFrames = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < 60; i++)
                {
                    seenFrames.Add(player.FrameIndex);
                    player.Advance(0.05);
                }
                Assert(seenFrames.Contains(0), "Expected neutral frame 0");
                Assert(seenFrames.Contains(1), "Expected fidget frame 1");
                Assert(seenFrames.Contains(2), "Expected fidget frame 2");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private static void TestInvalidInputsRejected()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "deskloaf-test-err-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string badRuntime = "{\n" +
                    "  \"canvas_size\": [32, 32],\n" +
                    "  \"anchor\": [16, 30],\n" +
                    "  \"animations\": {\n" +
                    "    \"seated-idle\": { \"path\": \"../evil.png\", \"playback\": \"loop\", \"frames\": [ { \"rect\": [0,0,32,32], \"duration_ms\": 100 } ] }\n" +
                    "  }\n" +
                    "}\n";
                string runtimePath = Path.Combine(tempDir, "runtime.json");
                File.WriteAllText(runtimePath, badRuntime);

                bool threwTraversal = false;
                try
                {
                    new SpriteLibrary(runtimePath);
                }
                catch (InvalidDataException)
                {
                    threwTraversal = true;
                }
                Assert(threwTraversal, "Expected path traversal sheet path to be rejected");

                string badBehavior = "{\n" +
                    "  \"seatedSeconds\": [20, 90],\n" +
                    "  \"sleepSeconds\": [60, 300],\n" +
                    "  \"stretchAfterWakeChance\": 1.5,\n" +
                    "  \"yawnCooldownSeconds\": 240,\n" +
                    "  \"walkCycles\": [3, 12],\n" +
                    "  \"walkSourcePixelsPerSecond\": 180,\n" +
                    "  \"walkWeight\": 50,\n" +
                    "  \"sleepWeight\": 40,\n" +
                    "  \"yawnWeight\": 10\n" +
                    "}\n";
                File.WriteAllText(Path.Combine(tempDir, "behavior.json"), badBehavior);

                bool threwBehavior = false;
                try
                {
                    BehaviorProfile.LoadBeside(runtimePath);
                }
                catch (InvalidDataException)
                {
                    threwBehavior = true;
                }
                Assert(threwBehavior, "Expected invalid stretchAfterWakeChance to be rejected");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private static void TestPlayerStateMachine(string yokoRuntimePath)
        {
            SpriteLibrary library = new SpriteLibrary(yokoRuntimePath);
            BehaviorProfile profile = BehaviorProfile.LoadBeside(yokoRuntimePath);
            PetPlayer player = new PetPlayer(library, profile.WalkSourcePixelsPerSecond, 99UL);
            player.SetStage(new DoubleRange(0.0, 1000.0), 0.5, 500.0);

            // Walk transition: stand -> walk -> sit -> seated
            player.Select(ActivityKind.WalkRight, 560.0, true);
            Assert(player.ClipId == "stand-right", string.Format("Expected stand-right, got {0}", player.ClipId));
            StepUntilClip(player, "walk-right", 5.0);
            Assert(player.ClipId == "walk-right", "Expected walk-right after stand-right");
            StepUntilClip(player, "sit-right", 10.0);
            Assert(player.ClipId == "sit-right", "Expected sit-right after reaching destination");
            StepUntilClip(player, "seated-idle", 5.0);
            Assert(player.IsSeated, "Expected seated after sit-right");

            // Loaf -> sleep -> loaf -> seated
            player.Select(ActivityKind.Loaf, null, true);
            Assert(player.ClipId == "seated-to-loaf", "Expected seated-to-loaf");
            StepUntilClip(player, "loaf-idle", 5.0);
            Assert(player.IsLoafing, "Expected loaf-idle");

            player.Select(ActivityKind.Sleep, null, true);
            StepUntilClip(player, "loaf-to-sleep", 5.0);
            StepUntilClip(player, "sleeping-idle", 5.0);
            Assert(player.IsSleeping, "Expected sleeping-idle");

            player.Select(ActivityKind.Loaf, null, true);
            StepUntilClip(player, "sleep-to-loaf", 5.0);
            StepUntilClip(player, "loaf-idle", 5.0);

            player.Select(ActivityKind.Seated, null, true);
            StepUntilClip(player, "loaf-to-seated", 5.0);
            StepUntilClip(player, "seated-idle", 5.0);

            // Expressions
            player.Select(ActivityKind.Yawn, null, true);
            Assert(player.ClipId == "yawn", "Expected yawn");
            StepUntilClip(player, "seated-idle", 5.0);

            player.Select(ActivityKind.Stretch, null, true);
            Assert(player.ClipId == "stretch", "Expected stretch");
            StepUntilClip(player, "seated-idle", 5.0);

            // Demo cycle check
            player.ToggleDemo(true);
            Assert(player.IsDemo, "Expected demo active");
            for (int i = 0; i < 60; i++)
            {
                player.Advance(0.5);
            }
            player.ToggleDemo(true);
            Assert(!player.IsDemo, "Expected demo stopped");
        }

        private static void TestSessionSchedulingAndSuspend(string yokoRuntimePath)
        {
            SpriteLibrary library = new SpriteLibrary(yokoRuntimePath);
            BehaviorProfile profile = BehaviorProfile.LoadBeside(yokoRuntimePath);
            PetPlayer player = new PetPlayer(library, profile.WalkSourcePixelsPerSecond, 12345UL);
            player.SetStage(new DoubleRange(50.0, 1200.0), 0.5, 600.0);
            BehaviorScheduler scheduler = new BehaviorScheduler(profile, player.Capabilities, 12345UL);
            PetSession session = new PetSession(player, scheduler, true, ActivityLevel.Active);

            for (int i = 0; i < 2400; i++)
            {
                session.Advance(0.5);
            }
            Assert(Math.Abs(session.ActiveTime - 1200.0) < 0.01, "Expected 1200s active time");

            // Pause freezes time and state
            session.Paused = true;
            double frozenX = player.X;
            double frozenTime = session.ActiveTime;
            session.Advance(10.0);
            Assert(session.ActiveTime == frozenTime, "Paused session must not advance ActiveTime");
            Assert(player.X == frozenX, "Paused session must not move pet");
            Assert(!session.NextUpdate.HasValue, "Paused session NextUpdate must be null");
            session.Paused = false;
            Assert(session.NextUpdate.HasValue, "Resumed session NextUpdate must exist");

            // Manual pose hold check (90s)
            session.Select(ActivityKind.Sleep);
            for (int i = 0; i < 40; i++)
            {
                session.Advance(0.5);
            }
            Assert(player.IsSleeping, "Manual sleep should be active");
            session.Advance(95.0);
            Assert(session.ManualActivity == null, "Manual sleep should clear after 90s hold");

            // PlaybackClock suspension guard
            Assert(PlaybackClock.Elapsed(10.0, 10.2, 0.1) > 0.19, "Normal elapsed passes");
            Assert(PlaybackClock.Elapsed(10.0, 20.0, 0.1) == 0.0, "Large sleep gap must return 0");
            Assert(PlaybackClock.Elapsed(10.0, 9.5, 0.1) == 0.0, "Negative elapsed must return 0");
        }

        private static void TestOverlayLayoutAndPreferences(string yokoRuntimePath)
        {
            SpriteLibrary library = new SpriteLibrary(yokoRuntimePath);
            Rect workArea = new Rect(0.0, 0.0, 1920.0, 1032.0);
            OverlayLayout layout0 = new OverlayLayout(library, 96, workArea, 1.25, 0);
            Rect frame0 = layout0.FrameAt(500.0);

            double expectedGround = workArea.Bottom;
            double actualGround = frame0.Top + layout0.AnchorY;
            Assert(Math.Abs(actualGround - expectedGround) <= (1.0 / 1.25), "Anchor must align with taskbar top");

            OverlayLayout layoutUp = new OverlayLayout(library, 96, workArea, 1.25, 8);
            Rect frameUp = layoutUp.FrameAt(500.0);
            Assert(frameUp.Top < frame0.Top, "Positive groundOffset must raise pet upward");

            OverlayLayout layout150 = new OverlayLayout(library, 96, workArea, 1.5, 0);
            Rect frame150 = layout150.FrameAt(500.333);
            double scaledX = frame150.Left * 1.5;
            Assert(Math.Abs(scaledX - Math.Round(scaledX)) < 1e-6, "Frame coordinates must snap to backing pixels");

            // Preferences persistence
            string prefPath = Path.Combine(Path.GetTempPath(), "deskloaf-pref-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                PetPreferences prefs = new PetPreferences(prefPath, true);
                Assert(prefs.Height == 96, "Default height 96");
                prefs.Height = 128;
                prefs.GroundOffset = 100; // clamps to 32
                prefs.Level = ActivityLevel.Calm;
                prefs.Autonomous = false;

                PetPreferences reloaded = new PetPreferences(prefPath, true);
                Assert(reloaded.Height == 128, "Persisted height 128");
                Assert(reloaded.GroundOffset == 32, "Clamped persisted groundOffset 32");
                Assert(reloaded.Level == ActivityLevel.Calm, "Persisted activity level Calm");
                Assert(!reloaded.Autonomous, "Persisted autonomous false");

                reloaded.Height = 256;
                PetPreferences reloadedLarge = new PetPreferences(prefPath, true);
                Assert(reloadedLarge.Height == 256, "Persisted height 256");
            }
            finally
            {
                if (File.Exists(prefPath))
                {
                    File.Delete(prefPath);
                }
            }
        }

        private static void TestLocalizationAndHelpers()
        {
            UiStrings en = UiStrings.Resolve(null, new CultureInfo("en-US"));
            Assert(!en.IsTurkish, "en-US must resolve to English");
            Assert(en.AutonomousMode == "Autonomous Mode", "EN AutonomousMode");
            Assert(en.Quit == "Quit DeskLoaf", "EN Quit");
            Assert(en.FormatGroundOffset(0) == "Ground Offset", "EN GroundOffset 0");
            Assert(en.FormatGroundOffset(4) == "Ground Offset (+4 px)", "EN GroundOffset +4");
            Assert(en.FormatGroundOffset(-2) == "Ground Offset (-2 px)", "EN GroundOffset -2");

            UiStrings tr = UiStrings.Resolve(null, new CultureInfo("tr-TR"));
            Assert(tr.IsTurkish, "tr-TR must resolve to Turkish");
            Assert(tr.AutonomousMode == "Otonom Mod", "TR AutonomousMode");
            Assert(tr.StartWithWindows == "Windows ile Ba\u015flat", "TR StartWithWindows");
            Assert(tr.Quit == "\u00c7\u0131k\u0131\u015f", "TR Quit");
            Assert(tr.FormatGroundOffset(3) == "Zemin Ofseti (+3 px)", "TR GroundOffset +3");

            UiStrings fallback = UiStrings.Resolve(null, new CultureInfo("de-DE"));
            Assert(!fallback.IsTurkish, "Non-Turkish culture must fall back to English");

            Assert(!UiStrings.Resolve("en", new CultureInfo("tr-TR")).IsTurkish, "--lang en must override tr-TR");
            Assert(UiStrings.Resolve("tr", new CultureInfo("en-US")).IsTurkish, "--lang tr must override en-US");

            Assert(UiStrings.ResolveTooltip("Custom Cat", "DeskLoaf", "my-cat") == "Custom Cat", "Display name takes precedence");
            Assert(UiStrings.ResolveTooltip(null, "Milo", "milo") == "Milo", "Custom exe name used when DeskLoaf not used");
            Assert(UiStrings.ResolveTooltip(null, "DeskLoaf", "yoko") == "DeskLoaf (yoko)", "Default tooltip falls back to characterId");

            Assert(StartupManager.ValueName("my-cat") == "DeskLoaf-my-cat", "Startup value name format");
            string cmd = StartupManager.BuildCommand(@"C:\Pets\DeskLoaf.exe", "yoko");
            Assert(cmd.IndexOf("--character-id yoko", StringComparison.Ordinal) >= 0, "Startup command includes character id");
        }

        private static void StepUntilClip(PetPlayer player, string targetClip, double maxSeconds)
        {
            double elapsed = 0.0;
            while (elapsed < maxSeconds && player.ClipId != targetClip)
            {
                player.Advance(0.05);
                elapsed += 0.05;
            }
        }

        private static void CreateSolidSheet(string path, int width, int height)
        {
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            // Fill center 16x16 with opaque pixels, keep outer border transparent
            for (int y = 8; y < 24 && y < height; y++)
            {
                for (int x = 8; x < 24 && x < width; x++)
                {
                    int idx = y * stride + x * 4;
                    pixels[idx] = 255;
                    pixels[idx + 1] = 200;
                    pixels[idx + 2] = 150;
                    pixels[idx + 3] = 255;
                }
            }
            BitmapSource bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                PngBitmapEncoder encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bmp));
                encoder.Save(fs);
            }
        }
    }
}
