using KydlCore.Common;
using RearViewCamera.Logic;
using UnityEngine;
using RearViewCamera.Core;

namespace RearViewCamera.Game;

/// <summary>
/// Reads where the game (or another mod) has really put the status-effect icons, and the HUD canvas' draw order (D-027 / D-037):
/// no guessed pixel offsets - the icons' own RectTransforms are measured every frame, so mods that move or resize them are followed.
/// </summary>
internal sealed class HudProbe
{
    static readonly Vector3[] Corners = new Vector3[4];
    static readonly System.Collections.Generic.List<UnityEngine.UI.Graphic> Graphics = new System.Collections.Generic.List<UnityEngine.UI.Graphic>();

    Hud _hud;
    RectTransform _iconRoot;
    Canvas _canvas;

    /// Screen rectangle (pixels, top-left origin) around everything drawn for the visible status effects: the icon, its name above
    /// and its timer below (T-G006: measuring only the icon let the window cover the timer). Expected outcome: whether any is visible.
    internal bool TryStatusIcons(out HudRect rect)
    {
        rect = default(HudRect);
        if (!Resolve() || !_iconRoot.gameObject.activeInHierarchy) { var returnedAt27 = rect.Width > 0f; if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryStatusIcons:27", 2d)) ModLog.Every("HudProbe.TryStatusIcons:27", 2d, $"HudProbe.TryStatusIcons: returns {returnedAt27} (line 27)"); return returnedAt27; }
        Camera cam = CanvasCamera();
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        int count = 0;
        for (int i = 0; i < _iconRoot.childCount; i++)
        {
            var child = _iconRoot.GetChild(i) as RectTransform;
            if (child == null || !child.gameObject.activeInHierarchy) continue;
            child.GetComponentsInChildren(false, Graphics);    // icon image, name text, timer text (reused list: no allocation)
            foreach (UnityEngine.UI.Graphic g in Graphics)
            {
                if (!g.enabled || g.color.a <= 0.01f) continue;
                g.rectTransform.GetWorldCorners(Corners);       // 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right
                Vector2 tl = RectTransformUtility.WorldToScreenPoint(cam, Corners[1]);
                Vector2 br = RectTransformUtility.WorldToScreenPoint(cam, Corners[3]);
                minX = Mathf.Min(minX, tl.x); maxX = Mathf.Max(maxX, br.x);
                minY = Mathf.Min(minY, Screen.height - tl.y); maxY = Mathf.Max(maxY, Screen.height - br.y);
                count++;
            }
        }
        if (count == 0) { var returnedAt47 = count > 0; if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryStatusIcons:47", 2d)) ModLog.Every("HudProbe.TryStatusIcons:47", 2d, $"HudProbe.TryStatusIcons: returns {returnedAt47} (line 47)"); return returnedAt47; }
        rect = new HudRect { X = minX, Y = minY, Width = maxX - minX, Height = maxY - minY };
        { var returnedAt49 = rect.Width > 0f && rect.Height > 0f; if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryStatusIcons:49", 2d)) ModLog.Every("HudProbe.TryStatusIcons:49", 2d, $"HudProbe.TryStatusIcons: returns {returnedAt49} (line 49)"); return returnedAt49; }
    }

    /// The sorting order of the canvas the icons are on. Expected outcome: whether it is a Screen Space - Overlay canvas, the only
    /// kind a UI Toolkit panel can be sorted under (verified in Unity 6000.0.75f1, SortOrderProbe).
    internal bool TryHudCanvasOrder(out int order)
    {
        order = 0;
        if (!Resolve() || _canvas == null) { var returnedAt58 = _canvas != null; if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryHudCanvasOrder:58", 2d)) ModLog.Every("HudProbe.TryHudCanvasOrder:58", 2d, $"HudProbe.TryHudCanvasOrder: returns {returnedAt58} (line 58)"); return returnedAt58; }
        Canvas root = _canvas.rootCanvas;
        order = root.sortingOrder;
        { var returnedAt61 = root.renderMode == RenderMode.ScreenSpaceOverlay; if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.TryHudCanvasOrder:61", 2d)) ModLog.Every("HudProbe.TryHudCanvasOrder:61", 2d, $"HudProbe.TryHudCanvasOrder: returns {returnedAt61} (line 61)"); return returnedAt61; }
    }

    bool Resolve()
    {
        Hud hud = Hud.instance;
        if (hud == _hud && (_hud == null || _iconRoot != null)) { var returnedAt67 = _iconRoot != null; if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.Resolve:67", 2d)) ModLog.Every("HudProbe.Resolve:67", 2d, $"HudProbe.Resolve: returns {returnedAt67} (line 67)"); return returnedAt67; }
        _hud = hud;
        _iconRoot = hud != null ? hud.m_statusEffectListRoot as RectTransform : null;
        _canvas = _iconRoot != null ? _iconRoot.GetComponentInParent<Canvas>() : null;
        Canvas root = _canvas != null ? _canvas.rootCanvas : null;
        ModLog.Verbose("HudProbe: status icons root " + (_iconRoot != null ? _iconRoot.name + " (" + _iconRoot.childCount + " children)" : "not found")
            + ", canvas " + (root != null ? root.name + " " + root.renderMode + " order " + root.sortingOrder : "none"));
        { var returnedAt74 = _iconRoot != null; if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.Resolve:74", 2d)) ModLog.Every("HudProbe.Resolve:74", 2d, $"HudProbe.Resolve: returns {returnedAt74} (line 74)"); return returnedAt74; }
    }

    Camera CanvasCamera()
    {
        Canvas root = _canvas != null ? _canvas.rootCanvas : null;
        { var returnedAt81 = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null; if (RuleLog.IsOn() && ModLog.IsDue("HudProbe.CanvasCamera:81", 2d)) ModLog.Every("HudProbe.CanvasCamera:81", 2d, $"HudProbe.CanvasCamera: returns {returnedAt81} (line 81)"); return returnedAt81; }
    }
}
