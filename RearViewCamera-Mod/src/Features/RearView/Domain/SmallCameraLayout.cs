// SmallCameraLayout.cs - Size and place of the small camera (D-006, D-010, D-017): 16:9, height 360..540 screen pix

using System;
using RearViewCamera.Core;

namespace RearViewCamera.Logic;

/// <summary>A rectangle in screen pixels, origin top-left (like UI Toolkit), plus how it was found.</summary>
internal struct HudRect
{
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
            bool abs = Math.Abs(X - o.X) < 0.5f && Math.Abs(Y - o.Y) < 0.5f && Math.Abs(Width - o.Width) < 0.5f &&
                       Math.Abs(Height - o.Height) < 0.5f;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("HudRect.SameAs:23", RuleLog.HotSeconds, $"HudRect.SameAs: returns {abs} (line 23)");
            }

            return abs;
        }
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
internal readonly struct ScreenSize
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
}

/// <summary>Where the minimap is (or that there is none) and the spacing around the small camera.</summary>
internal readonly struct MinimapAnchor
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

    /// Expected outcome: the height inside 360..540.
    internal static int ClampHeight(int height)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("SmallCameraLayout.ClampHeight", RuleLog.HotSeconds,
                $"SmallCameraLayout.ClampHeight(height={height})");
        }

        {
            int clampHeight = Math.Max(MinHeight, Math.Min(MaxHeight, height));
            if (RuleLog.IsOn())
            {
                RuleLog.Every("SmallCameraLayout.ClampHeight:74", RuleLog.HotSeconds,
                    $"SmallCameraLayout.ClampHeight: returns {clampHeight} (line 74)");
            }

            return clampHeight;
        }
    }

    /// 16:9 width for a (clamped) height, in whole pixels.
    internal static int WidthFor(int height)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SmallCameraLayout.WidthFor(height={height})");
        }

        {
            int widthFor = (int)Math.Round(ClampHeight(height) * 16.0 / 9.0);
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"SmallCameraLayout.WidthFor: returns {widthFor} (line 81)");
            }

            return widthFor;
        }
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
        float? mapRight = map.Right, mapBottom = map.Bottom;
        float gap = map.Gap, margin = map.Margin;
        int h = ClampHeight(height);
        int w = WidthFor(h);
        bool underMap = mapRight.HasValue && mapBottom.HasValue;
        float right = underMap ? mapRight.Value : screenWidth - margin;
        float top = underMap ? mapBottom.Value + gap : margin;
        bool underIcons = false;
        if (placement == StatusIconPlacement.Under && icons.HasValue && icons.Value.Width > 0f &&
            icons.Value.Height > 0f)
        {
            HudRect i = icons.Value;
            bool sameColumns = i.X < right + offsetX && i.Right > right - w + offsetX;
            if (sameColumns && i.Bottom + gap > top)
            {
                top = i.Bottom + gap;
                underIcons = true;
            }
        }

        float x = right - w + offsetX;
        float y = top + offsetY;
        float cx = Clamp(x, 0f, Math.Max(0f, screenWidth - w));
        float cy = Clamp(y, 0f, Math.Max(0f, screenHeight - h));
        return new HudRect
        {
            X = cx,
            Y = cy,
            Width = w,
            Height = h,
            UnderMinimap = underMap,
            UnderIcons = underIcons,
            Clamped = Math.Abs(cx - x) > 0.01f || Math.Abs(cy - y) > 0.01f
        };
    }

    private static float Clamp(float v, float min, float max)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"SmallCameraLayout.Clamp(v={v}, min={min}, max={max})");
        }

        // Stryker disable once Equality : a value exactly at the bound gives the same number from either branch
        {
            float clamp = v < min ? min : v > max ? max : v;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"SmallCameraLayout.Clamp: returns {clamp} (line 130)");
            }

            return clamp;
        }
    }
}
