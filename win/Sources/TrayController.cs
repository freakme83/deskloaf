using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DeskLoafWin
{
    public sealed class TrayController : IDisposable
    {
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private readonly NotifyIcon notifyIcon;
        private readonly ContextMenuStrip menu;
        private readonly Icon trayIcon;
        private readonly IntPtr trayIconHandle;
        private readonly PetSession session;
        private readonly PetPreferences preferences;
        private readonly string characterId;
        private readonly string exePath;
        private readonly Action<Action> applyChange;
        private readonly Action quitAction;
        private readonly UiStrings strings;

        private readonly ToolStripMenuItem autonomousItem;
        private readonly ToolStripMenuItem pauseItem;
        private readonly ToolStripMenuItem visibilityItem;
        private readonly ToolStripMenuItem demoItem;
        private readonly ToolStripMenuItem startupItem;
        private readonly ToolStripMenuItem groundMenu;
        private readonly List<AnimationEntry> animationItems = new List<AnimationEntry>();
        private readonly List<LevelEntry> activityItems = new List<LevelEntry>();
        private readonly List<SizeEntry> sizeItems = new List<SizeEntry>();
        private readonly List<GroundEntry> groundItems = new List<GroundEntry>();

        private struct AnimationEntry
        {
            public readonly ToolStripMenuItem Item;
            public readonly ActivityKind Activity;
            public AnimationEntry(ToolStripMenuItem item, ActivityKind activity) { Item = item; Activity = activity; }
        }

        private struct LevelEntry
        {
            public readonly ToolStripMenuItem Item;
            public readonly ActivityLevel Level;
            public LevelEntry(ToolStripMenuItem item, ActivityLevel level) { Item = item; Level = level; }
        }

        private struct SizeEntry
        {
            public readonly ToolStripMenuItem Item;
            public readonly int Size;
            public SizeEntry(ToolStripMenuItem item, int size) { Item = item; Size = size; }
        }

        private struct GroundEntry
        {
            public readonly ToolStripMenuItem Item;
            public readonly int Delta;
            public GroundEntry(ToolStripMenuItem item, int delta) { Item = item; Delta = delta; }
        }

        public TrayController(
            SpriteLibrary library,
            PetSession session,
            PetPreferences preferences,
            string characterId,
            string tooltip,
            Action<Action> applyChange,
            Action quitAction,
            UiStrings strings)
        {
            this.session = session;
            this.preferences = preferences;
            this.characterId = characterId;
            this.exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            this.applyChange = applyChange;
            this.quitAction = quitAction;
            this.strings = strings ?? UiStrings.Resolve(null, CultureInfo.CurrentUICulture);

            trayIcon = BuildTrayIcon(library, out trayIconHandle);

            menu = new ContextMenuStrip();
            menu.Opening += OnMenuOpening;

            autonomousItem = new ToolStripMenuItem(this.strings.AutonomousMode, null, OnToggleAutonomous);
            menu.Items.Add(autonomousItem);

            pauseItem = new ToolStripMenuItem(this.strings.Pause, null, OnTogglePause);
            menu.Items.Add(pauseItem);

            visibilityItem = new ToolStripMenuItem(this.strings.HidePet, null, OnToggleVisibility);
            menu.Items.Add(visibilityItem);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem animSubmenu = new ToolStripMenuItem(this.strings.Animation);
            AddSupportedAnimation(animSubmenu, this.strings.AnimSeated, ActivityKind.Seated);
            AddSupportedAnimation(animSubmenu, this.strings.AnimLoaf, ActivityKind.Loaf);
            AddSupportedAnimation(animSubmenu, this.strings.AnimWalkLeft, ActivityKind.WalkLeft);
            AddSupportedAnimation(animSubmenu, this.strings.AnimWalkRight, ActivityKind.WalkRight);
            AddSupportedAnimation(animSubmenu, this.strings.AnimSleep, ActivityKind.Sleep);
            AddSupportedAnimation(animSubmenu, this.strings.AnimStretch, ActivityKind.Stretch);
            AddSupportedAnimation(animSubmenu, this.strings.AnimYawn, ActivityKind.Yawn);
            menu.Items.Add(animSubmenu);

            demoItem = new ToolStripMenuItem(this.strings.DemoMode, null, OnToggleDemo);
            menu.Items.Add(demoItem);

            ToolStripMenuItem levelSubmenu = new ToolStripMenuItem(this.strings.ActivityLevel);
            AddLevelItem(levelSubmenu, this.strings.LevelCalm, ActivityLevel.Calm);
            AddLevelItem(levelSubmenu, this.strings.LevelNormal, ActivityLevel.Normal);
            AddLevelItem(levelSubmenu, this.strings.LevelActive, ActivityLevel.Active);
            menu.Items.Add(levelSubmenu);

            ToolStripMenuItem sizeSubmenu = new ToolStripMenuItem(this.strings.Size);
            for (int i = 0; i < PetPreferences.Sizes.Length; i++)
            {
                int sz = PetPreferences.Sizes[i];
                ToolStripMenuItem item = new ToolStripMenuItem(string.Format("{0} px", sz));
                int captured = sz;
                item.Click += delegate { applyChange(delegate { preferences.Height = captured; }); };
                sizeItems.Add(new SizeEntry(item, sz));
                sizeSubmenu.DropDownItems.Add(item);
            }
            menu.Items.Add(sizeSubmenu);

            groundMenu = new ToolStripMenuItem(this.strings.GroundOffset);
            AddGroundItem(groundMenu, this.strings.GroundRaise, 1);
            AddGroundItem(groundMenu, this.strings.GroundLower, -1);
            AddGroundItem(groundMenu, this.strings.GroundReset, 0);
            menu.Items.Add(groundMenu);

            menu.Items.Add(new ToolStripSeparator());
            startupItem = new ToolStripMenuItem(this.strings.StartWithWindows, null, OnToggleStartup);
            menu.Items.Add(startupItem);
            menu.Items.Add(new ToolStripMenuItem(this.strings.Quit, null, OnQuit));

            notifyIcon = new NotifyIcon();
            notifyIcon.Text = string.IsNullOrEmpty(tooltip) ? "DeskLoaf" : (tooltip.Length > 63 ? tooltip.Substring(0, 63) : tooltip);
            notifyIcon.Icon = trayIcon;
            notifyIcon.ContextMenuStrip = menu;
            notifyIcon.MouseUp += OnNotifyIconMouseUp;
            notifyIcon.Visible = true;
        }

        private void AddSupportedAnimation(ToolStripMenuItem parent, string title, ActivityKind activity)
        {
            if (!session.Player.Supports(activity))
            {
                return;
            }
            ToolStripMenuItem item = new ToolStripMenuItem(title);
            ActivityKind captured = activity;
            item.Click += delegate { applyChange(delegate { session.Select(captured); }); };
            animationItems.Add(new AnimationEntry(item, activity));
            parent.DropDownItems.Add(item);
        }

        private void AddLevelItem(ToolStripMenuItem parent, string title, ActivityLevel level)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(title);
            ActivityLevel captured = level;
            item.Click += delegate
            {
                applyChange(delegate
                {
                    preferences.Level = captured;
                    session.SetLevel(captured);
                });
            };
            activityItems.Add(new LevelEntry(item, level));
            parent.DropDownItems.Add(item);
        }

        private void AddGroundItem(ToolStripMenuItem parent, string title, int delta)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(title);
            int captured = delta;
            item.Click += delegate
            {
                applyChange(delegate
                {
                    preferences.GroundOffset = captured == 0
                        ? PetPreferences.DefaultGroundOffset
                        : preferences.GroundOffset + captured;
                });
            };
            groundItems.Add(new GroundEntry(item, delta));
            parent.DropDownItems.Add(item);
        }

        private void OnMenuOpening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            for (int i = 0; i < animationItems.Count; i++)
            {
                animationItems[i].Item.Checked = session.ManualActivity.HasValue && session.ManualActivity.Value == animationItems[i].Activity;
            }
            for (int i = 0; i < sizeItems.Count; i++)
            {
                sizeItems[i].Item.Checked = sizeItems[i].Size == preferences.Height;
            }
            for (int i = 0; i < activityItems.Count; i++)
            {
                activityItems[i].Item.Checked = activityItems[i].Level == session.Level;
            }
            int offset = preferences.GroundOffset;
            groundMenu.Text = strings.FormatGroundOffset(offset);
            for (int i = 0; i < groundItems.Count; i++)
            {
                int delta = groundItems[i].Delta;
                if (delta == 0)
                {
                    groundItems[i].Item.Enabled = offset != 0;
                }
                else
                {
                    int target = offset + delta;
                    groundItems[i].Item.Enabled = target >= PetPreferences.MinGroundOffset && target <= PetPreferences.MaxGroundOffset;
                }
            }
            autonomousItem.Checked = session.Autonomous;
            pauseItem.Text = session.Paused ? strings.Resume : strings.Pause;
            visibilityItem.Text = session.Hidden ? strings.ShowPet : strings.HidePet;
            demoItem.Checked = session.Player.IsDemo;
            startupItem.Checked = StartupManager.IsEnabled(characterId, exePath);
        }

        private void OnNotifyIconMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                System.Reflection.MethodInfo mi = typeof(NotifyIcon).GetMethod("ShowContextMenu", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (mi != null)
                {
                    mi.Invoke(notifyIcon, null);
                }
                else
                {
                    menu.Show(Cursor.Position);
                }
            }
        }

        private void OnToggleAutonomous(object sender, EventArgs e)
        {
            applyChange(delegate
            {
                bool next = !session.Autonomous;
                preferences.Autonomous = next;
                session.SetAutonomous(next);
            });
        }

        private void OnTogglePause(object sender, EventArgs e)
        {
            applyChange(delegate { session.Paused = !session.Paused; });
        }

        private void OnToggleVisibility(object sender, EventArgs e)
        {
            applyChange(delegate
            {
                session.Hidden = !session.Hidden;
                preferences.Hidden = session.Hidden;
            });
        }

        private void OnToggleDemo(object sender, EventArgs e)
        {
            applyChange(delegate { session.ToggleDemo(); });
        }

        private void OnToggleStartup(object sender, EventArgs e)
        {
            bool next = !StartupManager.IsEnabled(characterId, exePath);
            StartupManager.SetEnabled(characterId, exePath, next);
        }

        private void OnQuit(object sender, EventArgs e)
        {
            quitAction();
        }

        private static Icon BuildTrayIcon(SpriteLibrary library, out IntPtr iconHandle)
        {
            SpriteClip seated = library.Clips["seated-idle"];
            int frameIdx = library.SeatedIdle != null ? library.SeatedIdle.Neutral : 0;
            BitmapSource src = seated.Frames[frameIdx].Image;
            if (src.Format != PixelFormats.Bgra32)
            {
                FormatConvertedBitmap converted = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0.0);
                converted.Freeze();
                src = converted;
            }

            int w = src.PixelWidth;
            int h = src.PixelHeight;
            int stride = w * 4;
            byte[] pixels = new byte[h * stride];
            src.CopyPixels(pixels, stride, 0);

            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int rowOffset = y * stride;
                for (int x = 0; x < w; x++)
                {
                    if (pixels[rowOffset + x * 4 + 3] > 16)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                minX = 0; minY = 0; maxX = w - 1; maxY = h - 1;
            }

            int cropW = maxX - minX + 1;
            int cropH = maxY - minY + 1;

            using (Bitmap sourceBmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                BitmapData data = sourceBmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                try
                {
                    Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
                }
                finally
                {
                    sourceBmp.UnlockBits(data);
                }

                using (Bitmap iconBmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(iconBmp))
                {
                    g.Clear(System.Drawing.Color.Transparent);
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;

                    double scale = Math.Min(28.0 / cropW, 28.0 / cropH);
                    int drawW = Math.Max(1, (int)Math.Round(cropW * scale));
                    int drawH = Math.Max(1, (int)Math.Round(cropH * scale));
                    int destX = (32 - drawW) / 2;
                    int destY = (32 - drawH) / 2;

                    g.DrawImage(sourceBmp, new Rectangle(destX, destY, drawW, drawH), new Rectangle(minX, minY, cropW, cropH), GraphicsUnit.Pixel);
                    iconHandle = iconBmp.GetHicon();
                    return (Icon)Icon.FromHandle(iconHandle).Clone();
                }
            }
        }

        public void Dispose()
        {
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
            menu.Dispose();
            trayIcon.Dispose();
            if (trayIconHandle != IntPtr.Zero)
            {
                DestroyIcon(trayIconHandle);
            }
        }
    }
}
