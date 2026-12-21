// SmallWindowPlacer.cs - Where the small rear-view window goes on screen

using KydlCore.Common;
using RearViewCamera.Core;
using RearViewCamera.Game;
using RearViewCamera.Logic;
using UnityEngine;

namespace RearViewCamera;

/// <summary>
///     Places the small window under the minimap (<see cref="SmallCameraLayout" />) and logs when it moves (D-026 /
///     D-027 / D-037).
/// </summary>
internal static class SmallWindowPlacer
{
    private const double SmallWidthTolerance = 0.5;
    private const float WideRatio = 16f / 9f;
    private static readonly HudProbe Probe = new();
    private static HudRect _last;

    /// The last small-window rectangle in screen pixels.
    internal static HudRect LastRect => _last;

    internal static HudRect Place()
    {
        // D-026 / T-G006: the large map hides the minimap; keep the window where it was instead of jumping to the
        // corner fallback
        HudRect placed = _last;
        if (!(ScreenState.MapOpen() && _last.UnderMinimap))
        {
            bool found = MinimapLocator.TryEdges(out float right, out float bottom);
            StatusIconPlacement placement = ModSettings.StatusEffects.Value;
            bool icons = Probe.TryStatusIcons(out HudRect iconRect);
            PanelLayer.Apply(placement, Probe);
            var anchor = new MinimapAnchor(found ? right : null, found ? bottom : null, ModSettings.MinimapGap.Value,
                ModSettings.ScreenMargin.Value);
            placed = SmallCameraLayout.Place(new ScreenSize(Screen.width, Screen.height),
                ModSettings.SmallHeight.Value, anchor, ModSettings.SmallOffsetX.Value, ModSettings.SmallOffsetY.Value,
                icons ? iconRect : null, placement);
            if (!placed.SameAs(_last))
            {
                LogWindow(placed, found, right, bottom, icons, iconRect, placement);
                _last = placed;
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("SmallWindowPlacer.Place", RuleLog.HotSeconds,
                $"SmallWindowPlacer.Place: returns {placed}");
        }

        return placed;
    }

    /// The small window moved: logs where it is now and why.
    private static void LogWindow(HudRect r, bool found, float right, float bottom, bool icons, HudRect iconRect,
        StatusIconPlacement placement)
    {
        string minimap = found
            ? " (minimap right " + right.ToString("F0") + " px, bottom " + bottom.ToString("F0") + " px)"
            : "";
        string iconText = icons
            ? iconRect.Width.ToString("F0") + "x" + iconRect.Height.ToString("F0") + " px at (" +
              iconRect.X.ToString("F0") + ", " + iconRect.Y.ToString("F0") + ")"
            : "none";
        ModLog.Verbose("Controller: small window " + _last + " -> " + r + minimap + ", status icons " + iconText +
                       ", placement " + placement);
        ModLog.Check("Controller: small window width", r.Width,
            Mathf.Round(SmallCameraLayout.ClampHeight(ModSettings.SmallHeight.Value) * WideRatio),
            SmallWidthTolerance, "px");
    }
}
