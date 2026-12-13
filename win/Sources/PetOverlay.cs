using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace DeskLoafWin
{
    public sealed class PetOverlay : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private readonly Image spriteImage;
        private string lastClip;
        private int lastFrame = -1;
        private Rect lastBounds = Rect.Empty;
        private IntPtr hwnd = IntPtr.Zero;

        public PetOverlay()
        {
            Title = "DeskLoaf Overlay";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            IsHitTestVisible = false;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            spriteImage = new Image();
            spriteImage.Stretch = Stretch.Fill;
            spriteImage.IsHitTestVisible = false;
            RenderOptions.SetBitmapScalingMode(spriteImage, BitmapScalingMode.NearestNeighbor);
            Content = spriteImage;

            WindowInteropHelper helper = new WindowInteropHelper(this);
            helper.EnsureHandle();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                ApplyClickThroughStyle(hwnd);
                EnsureTopmost();
            }
        }

        public double BackingScale
        {
            get
            {
                PresentationSource source = PresentationSource.FromVisual(this);
                if (source != null && source.CompositionTarget != null)
                {
                    double m11 = source.CompositionTarget.TransformToDevice.M11;
                    if (m11 > 0.0)
                    {
                        return m11;
                    }
                }
                return 1.0;
            }
        }

        public void EnsureTopmost()
        {
            if (hwnd != IntPtr.Zero)
            {
                SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
        }

        public void Present(PetPlayer player, OverlayLayout layout)
        {
            Rect target = layout.FrameAt(player.X);
            if (lastBounds != target)
            {
                Left = target.Left;
                Top = target.Top;
                Width = target.Width;
                Height = target.Height;
                lastBounds = target;
            }

            string clipId = player.ClipId;
            int frameIndex = player.FrameIndex;
            if (lastClip != clipId || lastFrame != frameIndex)
            {
                spriteImage.Source = player.Image;
                lastClip = clipId;
                lastFrame = frameIndex;
            }
        }

        private static void ApplyClickThroughStyle(IntPtr handle)
        {
            if (IntPtr.Size == 8)
            {
                long style = GetWindowLongPtr64(handle, GWL_EXSTYLE).ToInt64();
                style |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                SetWindowLongPtr64(handle, GWL_EXSTYLE, new IntPtr(style));
            }
            else
            {
                int style = GetWindowLong32(handle, GWL_EXSTYLE);
                style |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                SetWindowLong32(handle, GWL_EXSTYLE, style);
            }
        }
    }
}
