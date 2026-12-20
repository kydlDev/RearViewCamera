// HudProbe.cs - Reads where the game (or another mod) has really put the status-effect icons, and the HUD

using System.Collections.Generic;
using KydlCore.Common;
using RearViewCamera.Core;
using RearViewCamera.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace RearViewCamera.Game;

/// <summary>
///     Reads where the game (or another mod) has really put the status-effect icons, and the HUD canvas' draw order
///     (D-027 / D-037): no guessed pixel offsets - the icons' own RectTransforms are measured every frame, so mods that
///     move or resize them are followed.
/// </summary>
internal sealed class HudProbe
{
    private static readonly Vector3[] Corners = new Vector3[4];
    private static readonly List<Graphic> Graphics = new();
    private Canvas _canvas;

    private Hud _hud;
    private RectTransform _iconRoot;

    /// Screen rectangle (pixels, top-left origin) around everything drawn for the visible status effects: the icon, its
    /// name above and its timer below (T-G006: measuring only the icon let the window cover the timer). Expected
    /// outcome: whether any is visible.
    internal bool TryStatusIcons(out HudRect rect)
    {
        rect = default;
        if (!Resolve() || !_iconRoot.gameObject.activeInHierarchy)
        {
            bool tryStatusIcons = rect.Width > 0f;
            if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryStatusIcons:27", RuleLog.HotSeconds))
            {
                ModLog.Every("HudProbe.TryStatusIcons:27", RuleLog.HotSeconds,
                    $"HudProbe.TryStatusIcons: returns {tryStatusIcons} (line 27)");
            }

            return tryStatusIcons;
        }

        Camera cam = CanvasCamera();
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        int count = 0;
        for (int i = 0; i < _iconRoot.childCount; i++)
        {
            var child = _iconRoot.GetChild(i) as RectTransform;
            if (child == null || !child.gameObject.activeInHierarchy)
            {
                continue;
            }

            child.GetComponentsInChildren(false,
                Graphics); // icon image, name text, timer text (reused list: no allocation)
            foreach (Graphic g in Graphics)
            {
                if (!g.enabled || g.color.a <= 0.01f)
                {
                    continue;
                }

                g.rectTransform.GetWorldCorners(Corners); // 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right
                Vector2 tl = RectTransformUtility.WorldToScreenPoint(cam, Corners[1]);
                Vector2 br = RectTransformUtility.WorldToScreenPoint(cam, Corners[3]);
                minX = Mathf.Min(minX, tl.x);
                maxX = Mathf.Max(maxX, br.x);
                minY = Mathf.Min(minY, Screen.height - tl.y);
                maxY = Mathf.Max(maxY, Screen.height - br.y);
                count++;
            }
        }

        if (count == 0)
        {
            bool tryStatusIconsResult = count > 0;
            if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryStatusIcons:47", RuleLog.HotSeconds))
            {
                ModLog.Every("HudProbe.TryStatusIcons:47", RuleLog.HotSeconds,
                    $"HudProbe.TryStatusIcons: returns {tryStatusIconsResult} (line 47)");
            }

            return tryStatusIconsResult;
        }

        rect = new HudRect { X = minX, Y = minY, Width = maxX - minX, Height = maxY - minY };
        {
            bool tryStatusIconsValue = rect.Width > 0f && rect.Height > 0f;
            if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryStatusIcons:49", RuleLog.HotSeconds))
            {
                ModLog.Every("HudProbe.TryStatusIcons:49", RuleLog.HotSeconds,
                    $"HudProbe.TryStatusIcons: returns {tryStatusIconsValue} (line 49)");
            }

            return tryStatusIconsValue;
        }
    }

    /// The sorting order of the canvas the icons are on. Expected outcome: whether it is a Screen Space - Overlay
    /// canvas, the only kind a UI Toolkit panel can be sorted under (verified in Unity 6000.0.75f1, SortOrderProbe).
    internal bool TryHudCanvasOrder(out int order)
    {
        order = 0;
        if (!Resolve() || _canvas == null)
        {
            bool tryHudCanvasOrder = _canvas != null;
            if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryHudCanvasOrder:58", RuleLog.HotSeconds))
            {
                ModLog.Every("HudProbe.TryHudCanvasOrder:58", RuleLog.HotSeconds,
                    $"HudProbe.TryHudCanvasOrder: returns {tryHudCanvasOrder} (line 58)");
            }

            return tryHudCanvasOrder;
        }

        Canvas root = _canvas.rootCanvas;
        order = root.sortingOrder;
        {
            bool tryHudCanvasOrderResult = root.renderMode == RenderMode.ScreenSpaceOverlay;
            if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryHudCanvasOrder:61", RuleLog.HotSeconds))
            {
                ModLog.Every("HudProbe.TryHudCanvasOrder:61", RuleLog.HotSeconds,
                    $"HudProbe.TryHudCanvasOrder: returns {tryHudCanvasOrderResult} (line 61)");
            }

            return tryHudCanvasOrderResult;
        }
    }

    private bool Resolve()
    {
        Hud hud = Hud.instance;
        if (hud == _hud && (_hud == null || _iconRoot != null))
        {
            bool resolve = _iconRoot != null;
            if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.Resolve:67", RuleLog.HotSeconds))
            {
                ModLog.Every("HudProbe.Resolve:67", RuleLog.HotSeconds,
                    $"HudProbe.Resolve: returns {resolve} (line 67)");
            }

            return resolve;
        }

        _hud = hud;
        _iconRoot = hud != null ? hud.m_statusEffectListRoot : null;
        _canvas = _iconRoot != null ? _iconRoot.GetComponentInParent<Canvas>() : null;
        Canvas root = _canvas != null ? _canvas.rootCanvas : null;
        ModLog.Verbose("HudProbe: status icons root " + (_iconRoot != null
                                                          ? _iconRoot.name + " (" + _iconRoot.childCount + " children)"
                                                          : "not found")
                                                      + ", canvas " +
                                                      (root != null
                                                          ? root.name + " " + root.renderMode + " order " +
                                                            root.sortingOrder
                                                          : "none"));
        {
            bool resolveResult = _iconRoot != null;
            if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.Resolve:74", RuleLog.HotSeconds))
            {
                ModLog.Every("HudProbe.Resolve:74", RuleLog.HotSeconds,
                    $"HudProbe.Resolve: returns {resolveResult} (line 74)");
            }

            return resolveResult;
        }
    }

    private Camera CanvasCamera()
    {
        Canvas root = _canvas != null ? _canvas.rootCanvas : null;
        {
            Camera canvasCamera = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay
                ? root.worldCamera
                : null;
            if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.CanvasCamera:81", RuleLog.HotSeconds))
            {
                ModLog.Every("HudProbe.CanvasCamera:81", RuleLog.HotSeconds,
                    $"HudProbe.CanvasCamera: returns {canvasCamera} (line 81)");
            }

            return canvasCamera;
        }
    }
}
