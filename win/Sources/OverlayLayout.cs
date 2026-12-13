using System;
using System.Windows;

namespace DeskLoafWin
{
    public sealed class OverlayLayout
    {
        public double Scale { get; private set; }
        public double CanvasWidth { get; private set; }
        public double CanvasHeight { get; private set; }
        public double AnchorX { get; private set; }
        public double AnchorY { get; private set; }
        public DoubleRange HorizontalRange { get; private set; }
        public double GroundY { get; private set; }
        public double BackingScale { get; private set; }

        public OverlayLayout(SpriteLibrary library, int height, Rect workArea, double backingScale, int groundOffset)
        {
            double safeBacking = backingScale > 0.0 ? backingScale : 1.0;
            Scale = height / library.ReferenceHeight;
            CanvasWidth = library.CanvasWidth * Scale;
            CanvasHeight = library.CanvasHeight * Scale;
            AnchorX = library.TopLeftAnchorX * Scale;
            AnchorY = library.TopLeftAnchorY * Scale;
            BackingScale = safeBacking;
            GroundY = workArea.Bottom - groundOffset;

            double left = workArea.Left + AnchorX;
            double right = workArea.Right - (CanvasWidth - AnchorX);
            if (left <= right)
            {
                HorizontalRange = new DoubleRange(left, right);
            }
            else
            {
                double mid = workArea.Left + workArea.Width * 0.5;
                HorizontalRange = new DoubleRange(mid, mid);
            }
        }

        public Rect FrameAt(double x)
        {
            return new Rect(
                Snap(x - AnchorX),
                Snap(GroundY - AnchorY),
                Snap(CanvasWidth),
                Snap(CanvasHeight));
        }

        private double Snap(double value)
        {
            return Math.Round(value * BackingScale, MidpointRounding.AwayFromZero) / BackingScale;
        }

        public bool Equals(OverlayLayout other)
        {
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            return Scale == other.Scale &&
                   CanvasWidth == other.CanvasWidth &&
                   CanvasHeight == other.CanvasHeight &&
                   AnchorX == other.AnchorX &&
                   AnchorY == other.AnchorY &&
                   HorizontalRange.Min == other.HorizontalRange.Min &&
                   HorizontalRange.Max == other.HorizontalRange.Max &&
                   GroundY == other.GroundY &&
                   BackingScale == other.BackingScale;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as OverlayLayout);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Scale.GetHashCode();
                hash = (hash * 397) ^ GroundY.GetHashCode();
                hash = (hash * 397) ^ BackingScale.GetHashCode();
                hash = (hash * 397) ^ HorizontalRange.Min.GetHashCode();
                hash = (hash * 397) ^ HorizontalRange.Max.GetHashCode();
                return hash;
            }
        }
    }
}
