// PanelLayer.cs - Where the shared Kydl panel sits against the game's HUD canvas

using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Ui;
using RearViewCamera.Core;
using RearViewCamera.Game;
using RearViewCamera.Logic;
using UnityEngine;

namespace RearViewCamera;

/// <summary>
///     The Kydl panel is KydlCore's ONE panel, shared with the KY hub and every mod window. This keeps it over the HUD
///     while one of them is open, puts it just under the HUD canvas for StatusEffects = Behind (D-037), and converts
///     config pixels to panel units.
/// </summary>
internal static class PanelLayer
{
    private const int PanelOrderAboveHud = 500; // UiKit's own default: over every game canvas
    private const float MinRootHeight = 1f;
    private const float ReferenceHeight = 1080f;
    private static int _panelOrder = PanelOrderAboveHud;
    private static bool _behindWarned;
    private static bool _coreOpenLast;

    /// 2.0.0: a KydlCore window (hub, mod window) is open. Expected outcome: true = a Core window is open.
    internal static bool CoreWindowOpen()
    {
        bool coreWindowOpen = KyUi.AnyOpen || KyHub.IsOpen;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PanelLayer.CoreWindowOpen", RuleLog.HotSeconds,
                $"PanelLayer.CoreWindowOpen: returns {coreWindowOpen} (ui={KyUi.AnyOpen}, hub={KyHub.IsOpen})");
        }

        return coreWindowOpen;
    }

    /// Called every frame (also while the rear view is off): puts the panel over the HUD the moment a Core window
    /// opens.
    internal static void KeepCoreWindowsOnTop()
    {
        bool open = CoreWindowOpen();
        if (open != _coreOpenLast)
        {
            _coreOpenLast = open;
            if (open && UiKit.Settings != null && _panelOrder != PanelOrderAboveHud)
            {
                ModLog.Verbose("Controller: a KydlCore window opened - panel sorting order " + _panelOrder + " -> " +
                               PanelOrderAboveHud);
                UiKit.Settings.sortingOrder = PanelOrderAboveHud;
                _panelOrder = PanelOrderAboveHud;
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("PanelLayer.KeepCoreWindowsOnTop", RuleLog.HotSeconds,
                $"PanelLayer.KeepCoreWindowsOnTop: open={open}, order {_panelOrder}");
        }
    }

    /// Behind (D-037): the Kydl panel is sorted just under the HUD canvas so the status icons draw over the picture (UI
    /// Toolkit panels and Screen Space - Overlay canvases share one sorting order, SortOrderProbe). Under / OnTop: over
    /// every game canvas.
    internal static void Apply(StatusIconPlacement placement, HudProbe probe)
    {
        int wanted = PanelOrderAboveHud;
        if (placement == StatusIconPlacement.Behind && !CoreWindowOpen())
        {
            if (probe.TryHudCanvasOrder(out int hudOrder))
            {
                wanted = hudOrder - 1;
            }
            else if (!_behindWarned)
            {
                ModLog.Warn(
                    $"Controller: StatusEffects = Behind needs the game's HUD on a Screen Space - Overlay canvas; it " +
                    $"is not (placement {placement}), so the camera stays on top");
                _behindWarned = true;
            }
            else
            {
                // no other case: the value set above stays
            }
        }

        if (wanted != _panelOrder && UiKit.Settings != null)
        {
            ModLog.Verbose("Controller: panel sorting order " + _panelOrder + " -> " + wanted + " (StatusEffects " +
                           placement + ")");
            UiKit.Settings.sortingOrder = wanted;
            _panelOrder = wanted;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("PanelLayer.Apply", RuleLog.HotSeconds,
                $"PanelLayer.Apply: order {_panelOrder} (wanted {wanted}, placement {placement})");
        }
    }

    /// The Kydl panel scales with the screen height from 1920x1080 (UiKit): config sizes are screen pixels (D-010), so
    /// convert.
    internal static float UnitsPerPixel()
    {
        float rootHeight = UiKit.Root != null ? UiKit.Root.layout.height : 0f;
        float unitsPerPixel = rootHeight > MinRootHeight && !float.IsNaN(rootHeight)
            ? rootHeight / Screen.height
            : ReferenceHeight / Mathf.Max(1, Screen.height);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PanelLayer.UnitsPerPixel", RuleLog.HotSeconds,
                $"PanelLayer.UnitsPerPixel: returns {unitsPerPixel} (root height {rootHeight})");
        }

        return unitsPerPixel;
    }
}
