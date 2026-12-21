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
    private const int CornerCount = 4;
    private const float MinAlpha = 0.01f;
    private static readonly Vector3[] Corners = new Vector3[CornerCount];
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
        bool found = false;
        if (Resolve() && _iconRoot.gameObject.activeInHierarchy)
        {
            Camera cam = CanvasCamera();
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            int count = 0;
            for (int i = 0; i < _iconRoot.childCount; i++)
            {
                if (_iconRoot.GetChild(i) is RectTransform child && child.gameObject.activeInHierarchy)
                {
                    count += Extend(child, cam, ref minX, ref minY, ref maxX, ref maxY);
                }
            }

            if (count > 0)
            {
                rect = new HudRect { X = minX, Y = minY, Width = maxX - minX, Height = maxY - minY };
                found = rect.Width > 0f && rect.Height > 0f;
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudProbe.TryStatusIcons", RuleLog.HotSeconds,
                $"HudProbe.TryStatusIcons: returns {found} (width {rect.Width}, height {rect.Height})");
        }

        return found;
    }

    /// Grows the bounds by every visible graphic under one status effect. Returns how many it counted.
    private static int Extend(RectTransform child, Camera cam, ref float minX, ref float minY, ref float maxX,
        ref float maxY)
    {
        int count = 0;
        // icon image, name text, timer text (reused list: no allocation)
        child.GetComponentsInChildren(false, Graphics);
        foreach (Graphic g in Graphics)
        {
            if (!g.enabled || g.color.a <= MinAlpha)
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

        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudProbe.Extend", RuleLog.HotSeconds,
                $"HudProbe.Extend: returns {count} for {child.name} (bounds {minX},{minY} - {maxX},{maxY})");
        }

        return count;
    }

    /// The sorting order of the canvas the icons are on. Expected outcome: whether it is a Screen Space - Overlay
    /// canvas, the only kind a UI Toolkit panel can be sorted under (verified in Unity 6000.0.75f1, SortOrderProbe).
    internal bool TryHudCanvasOrder(out int order)
    {
        order = 0;
        bool overlay = false;
        if (Resolve() && _canvas != null)
        {
            Canvas root = _canvas.rootCanvas;
            order = root.sortingOrder;
            overlay = root.renderMode == RenderMode.ScreenSpaceOverlay;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudProbe.TryHudCanvasOrder", RuleLog.HotSeconds,
                $"HudProbe.TryHudCanvasOrder: returns {overlay} (order {order})");
        }

        return overlay;
    }

    private bool Resolve()
    {
        Hud hud = Hud.instance;
        if (hud != _hud || (_hud != null && _iconRoot == null))
        {
            _hud = hud;
            _iconRoot = hud != null ? hud.m_statusEffectListRoot : null;
            _canvas = _iconRoot != null ? _iconRoot.GetComponentInParent<Canvas>() : null;
            Canvas root = _canvas != null ? _canvas.rootCanvas : null;
            ModLog.Verbose("HudProbe: status icons root " + (_iconRoot != null
                                                              ? _iconRoot.name + " (" + _iconRoot.childCount +
                                                                " children)"
                                                              : "not found")
                                                          + ", canvas " +
                                                          (root != null
                                                              ? root.name + " " + root.renderMode + " order " +
                                                                root.sortingOrder
                                                              : "none"));
        }

        bool resolved = _iconRoot != null;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudProbe.Resolve", RuleLog.HotSeconds, $"HudProbe.Resolve: returns {resolved}");
        }

        return resolved;
    }

    private Camera CanvasCamera()
    {
        Canvas root = _canvas != null ? _canvas.rootCanvas : null;
        Camera canvasCamera = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay
            ? root.worldCamera
            : null;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("HudProbe.CanvasCamera", RuleLog.HotSeconds,
                $"HudProbe.CanvasCamera: returns {canvasCamera}");
        }

        return canvasCamera;
    }
}
