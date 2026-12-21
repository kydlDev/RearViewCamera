// MinimapLocator.cs - Where the game's small minimap is on screen

using KydlCore.Common;
using RearViewCamera.Core;
using UnityEngine;

namespace RearViewCamera;

/// <summary>Finds the small minimap's right and bottom edge in screen pixels (D-026).</summary>
internal static class MinimapLocator
{
    private const int CornerCount = 4;
    private static readonly Vector3[] Corners = new Vector3[CornerCount];
    private static Minimap _map;
    private static RectTransform _mapRect;
    private static Canvas _mapCanvas;

    /// The small minimap's right and bottom edge in screen pixels from the top-left. Expected outcome: whether a
    /// visible minimap was found.
    internal static bool TryEdges(out float right, out float bottom)
    {
        right = 0f;
        bottom = 0f;
        Resolve(Minimap.instance);
        bool found = _mapRect != null && _mapRect.gameObject.activeInHierarchy && ReadEdges(out right, out bottom);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MinimapLocator.TryEdges", RuleLog.HotSeconds,
                $"MinimapLocator.TryEdges: returns {found} (right {right}, bottom {bottom})");
        }

        return found;
    }

    /// The bottom-right corner of the minimap rectangle on screen. Expected outcome: whether it is on screen.
    private static bool ReadEdges(out float right, out float bottom)
    {
        Camera cam = null;
        if (_mapCanvas != null && _mapCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            cam = _mapCanvas.worldCamera;
        }

        _mapRect.GetWorldCorners(Corners); // 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right
        Vector2 br = RectTransformUtility.WorldToScreenPoint(cam, Corners[3]);
        right = br.x;
        bottom = Screen.height - br.y;
        bool onScreen = right > 0f && bottom > 0f;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("MinimapLocator.ReadEdges", RuleLog.HotSeconds,
                $"MinimapLocator.ReadEdges: returns {onScreen} (right {right}, bottom {bottom})");
        }

        return onScreen;
    }

    /// Looks the minimap's rectangle up again only when Minimap.instance changes.
    private static void Resolve(Minimap map)
    {
        if (map != _map)
        {
            _map = map;
            _mapRect = map != null ? FindRect(map) : null;
            _mapCanvas = _mapRect != null ? _mapRect.GetComponentInParent<Canvas>() : null;
            if (map != null)
            {
                ModLog.Verbose("Controller: minimap " + (_mapRect != null ? _mapRect.name : "rect not found") +
                               ", canvas " +
                               (_mapCanvas != null ? _mapCanvas.name + " " + _mapCanvas.renderMode : "none"));
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MinimapLocator.Resolve", RuleLog.HotSeconds,
                $"MinimapLocator.Resolve: map={map}, rect={_mapRect}");
        }
    }

    /// The rectangle of the small minimap, null when the game has none.
    private static RectTransform FindRect(Minimap map)
    {
        RectTransform rect = null;
        if (map.m_mapImageSmall != null)
        {
            rect = map.m_mapImageSmall.rectTransform;
        }
        else if (map.m_smallRoot != null)
        {
            rect = map.m_smallRoot.transform as RectTransform;
        }
        else
        {
            // the game has no small minimap: no rectangle
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("MinimapLocator.FindRect", RuleLog.HotSeconds,
                $"MinimapLocator.FindRect: returns {rect}");
        }

        return rect;
    }
}
