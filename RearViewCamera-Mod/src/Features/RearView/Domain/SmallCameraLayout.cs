// SmallCameraLayout.cs - Size and place of the small camera (D-006, D-010, D-017): 16:9, height 360..540 screen pix

using System;
using RearViewCamera.Core;

namespace RearViewCamera.Logic;

/// <summary>A rectangle in screen pixels, origin top-left (like UI Toolkit), plus how it was found.</summary>
internal struct HudRect : IEquatable<HudRect>
{
    private const float SameTolerance = 0.5f;

    internal float X, Y, Width, Height;

    /// The wanted place did not fit on the screen and was pushed inside.
    internal bool Clamped;

    /// Placed under the minimap (false = minimap not found / hidden: top-right corner).
    internal bool UnderMinimap;

    /// Moved down below the status-effect icons (StatusIconPlacement.Under and icons in the way).
    internal bool UnderIcons;

    internal float Right => X + Width;
    internal float Bottom => Y + Height;

    internal bool SameAs(HudRect o)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudRect.SameAs", RuleLog.HotSeconds, $"HudRect.SameAs(o={o})");
        }

        {
            bool abs = Math.Abs(X - o.X) < SameTolerance && Math.Abs(Y - o.Y) < SameTolerance &&
                       Math.Abs(Width - o.Width) < SameTolerance && Math.Abs(Height - o.Height) < SameTolerance;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("HudRect.SameAs:23", RuleLog.HotSeconds, $"HudRect.SameAs: returns {abs} (line 23)");
            }

            return abs;
        }
    }

    /// Exact equality of every field (SameAs is the tolerant one).
    public bool Equals(HudRect other)
    {
        bool same = (X, Y, Width, Height, Clamped, UnderMinimap, UnderIcons).Equals(
            (other.X, other.Y, other.Width, other.Height, other.Clamped, other.UnderMinimap, other.UnderIcons));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudRect.Equals", RuleLog.HotSeconds, $"HudRect.Equals: returns {same} (other={other})");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is HudRect other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudRect.Equals(object)", RuleLog.HotSeconds, $"HudRect.Equals(object): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (X, Y, Width, Height, Clamped, UnderMinimap, UnderIcons).GetHashCode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudRect.GetHashCode", RuleLog.HotSeconds, $"HudRect.GetHashCode: returns {hash}");
        }

        return hash;
    }

    public override string ToString()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudRect.ToString", RuleLog.HotSeconds,
                $"HudRect.ToString() - {Width:F0}x{Height:F0} at ({X:F0}, {Y:F0})");
        }

        return Width.ToString("F0") + "x" + Height.ToString("F0") + " px at (" + X.ToString("F0") + ", " +
               Y.ToString("F0") + ")"
               + (UnderMinimap ? " under the minimap" : " top-right (no minimap)") +
               (UnderIcons ? ", below the status icons" : "") + (Clamped ? ", pushed inside the screen" : "");
    }
}

/// <summary>Screen size in pixels.</summary>
internal readonly struct ScreenSize : IEquatable<ScreenSize>
{
    internal ScreenSize(int width, int height)
    {
        Width = width;
        Height = height;
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ScreenSize.ScreenSize(width={width}, height={height})");
        }
    }

    internal int Width { get; }
    internal int Height { get; }

    public bool Equals(ScreenSize other)
    {
        bool same = Width == other.Width && Height == other.Height;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ScreenSize.Equals", RuleLog.HotSeconds, $"ScreenSize.Equals: returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is ScreenSize other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ScreenSize.Equals(object)", RuleLog.HotSeconds,
                $"ScreenSize.Equals(object): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (Width, Height).GetHashCode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ScreenSize.GetHashCode", RuleLog.HotSeconds, $"ScreenSize.GetHashCode: returns {hash}");
        }

        return hash;
    }
}

/// <summary>Where the minimap is (or that there is none) and the spacing around the small camera.</summary>
internal readonly struct MinimapAnchor : IEquatable<MinimapAnchor>
{
    /// <param name="right">Minimap right edge in px from the left, or null when there is no visible minimap.</param>
    /// <param name="bottom">Minimap bottom edge in px from the top, or null.</param>
    /// <param name="gap">Space between minimap and camera, px.</param>
    /// <param name="margin">Distance to the top / right screen edge when there is no minimap, px.</param>
    internal MinimapAnchor(float? right, float? bottom, float gap, float margin)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MinimapAnchor.MinimapAnchor", RuleLog.HotSeconds,
                $"MinimapAnchor.MinimapAnchor(right={right}, bottom={bottom}, gap={gap}, margin={margin})");
        }

        Right = right;
        Bottom = bottom;
        Gap = gap;
        Margin = margin;
    }

    internal float? Right { get; }
    internal float? Bottom { get; }
    internal float Gap { get; }
    internal float Margin { get; }

    public bool Equals(MinimapAnchor other)
    {
        bool same = (Right, Bottom, Gap, Margin).Equals((other.Right, other.Bottom, other.Gap, other.Margin));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MinimapAnchor.Equals", RuleLog.HotSeconds, $"MinimapAnchor.Equals: returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is MinimapAnchor other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MinimapAnchor.Equals(object)", RuleLog.HotSeconds,
                $"MinimapAnchor.Equals(object): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (Right, Bottom, Gap, Margin).GetHashCode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MinimapAnchor.GetHashCode", RuleLog.HotSeconds,
                $"MinimapAnchor.GetHashCode: returns {hash}");
        }

        return hash;
    }
}

/// <summary>
///     Size and place of the small camera (D-006, D-010, D-017): 16:9, height 360..540 screen pixels, right edge on the
///     minimap's right edge, a gap below it (or below the status-effect icons, D-027), then the player's offsets;
///     always fully on screen. Pure logic: unit-tested.
/// </summary>
internal static class SmallCameraLayout
{
    internal const int MinHeight = 360;
    internal const int MaxHeight = 540;
    internal const int DefaultHeight = 450;

    private const double WideRatio = 16.0 / 9.0;
    private const float ClampTolerance = 0.01f;

    /// Expected outcome: the height inside 360..540.
    internal static int ClampHeight(int height)
    {
        int clampHeight = Math.Max(MinHeight, Math.Min(MaxHeight, height));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("SmallCameraLayout.ClampHeight", RuleLog.HotSeconds,
                $"SmallCameraLayout.ClampHeight: returns {clampHeight} (height={height})");
        }

        return clampHeight;
    }

    /// 16:9 width for a (clamped) height, in whole pixels.
    internal static int WidthFor(int height)
    {
        int widthFor = (int)Math.Round(ClampHeight(height) * WideRatio);
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SmallCameraLayout.WidthFor: returns {widthFor} (height={height})");
        }

        return widthFor;
    }

    /// <param name="screen">Screen size in px.</param>
    /// <param name="map">Minimap edges (or none) plus the gap and the screen margin.</param>
    /// <param name="icons">Screen rectangle of the visible status-effect icons, or null when none are showing.</param>
    /// <param name="placement">
    ///     Under: start below the icons when they overlap the window's columns; Behind / OnTop: ignore them.
    /// </param>
    internal static HudRect Place(ScreenSize screen, int height, MinimapAnchor map, float offsetX, float offsetY,
        HudRect? icons = null, StatusIconPlacement placement = StatusIconPlacement.OnTop)
    {
        int screenWidth = screen.Width, screenHeight = screen.Height;
        int h = ClampHeight(height);
        int w = WidthFor(h);
        bool underMap = map.Right.HasValue && map.Bottom.HasValue;
        float right = underMap ? map.Right.Value : screenWidth - map.Margin;
        float top = underMap ? map.Bottom.Value + map.Gap : map.Margin;
        bool underIcons = false;
        if (placement == StatusIconPlacement.Under && icons.HasValue)
        {
            underIcons = PushBelowIcons(icons.Value, right - w + offsetX, right + offsetX, map.Gap, ref top);
        }

        float x = right - w + offsetX;
        float y = top + offsetY;
        float cx = Clamp(x, 0f, Math.Max(0f, screenWidth - w));
        float cy = Clamp(y, 0f, Math.Max(0f, screenHeight - h));
        var placed = new HudRect
        {
            X = cx,
            Y = cy,
            Width = w,
            Height = h,
            UnderMinimap = underMap,
            UnderIcons = underIcons,
            Clamped = Math.Abs(cx - x) > ClampTolerance || Math.Abs(cy - y) > ClampTolerance
        };
        if (RuleLog.IsOn())
        {
            RuleLog.Every("SmallCameraLayout.Place", RuleLog.HotSeconds,
                $"SmallCameraLayout.Place: returns {placed} (screen={screenWidth}x{screenHeight}, height={height})");
        }

        return placed;
    }

    /// Moves `top` below the status icons when they overlap the window's columns. Expected outcome: whether it moved.
    private static bool PushBelowIcons(HudRect icons, float left, float right, float gap, ref float top)
    {
        bool moved = false;
        if (icons.Width > 0f && icons.Height > 0f)
        {
            bool sameColumns = icons.X < right && icons.Right > left;
            if (sameColumns && icons.Bottom + gap > top)
            {
                top = icons.Bottom + gap;
                moved = true;
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("SmallCameraLayout.PushBelowIcons", RuleLog.HotSeconds,
                $"SmallCameraLayout.PushBelowIcons: returns {moved} (top {top})");
        }

        return moved;
    }

    private static float Clamp(float v, float min, float max)
    {
        float clamp = Math.Min(max, Math.Max(min, v));
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SmallCameraLayout.Clamp: returns {clamp} (v={v}, min={min}, max={max})");
        }

        return clamp;
    }
}
