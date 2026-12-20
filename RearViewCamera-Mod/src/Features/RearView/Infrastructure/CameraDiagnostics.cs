// CameraDiagnostics.cs - T-008 investigation (user, 2026-10-25: "investigate first"): writes, once per session, eve

using System;
using System.Text;
using KydlCore.Common;
using RearViewCamera.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace RearViewCamera.Rendering;

/// <summary>
///     T-008 investigation (user, 2026-10-25: "investigate first"): writes, once per session, everything that makes the
///     game's picture differ from the rear camera's - the game camera's settings and components, every other camera
///     (sky cameras), fog, skybox and quality settings - next to the rear camera's own settings. Info lines (not
///     debug-only), so one session log answers it.
/// </summary>
internal static class CameraDiagnostics
{
    private static bool _written;

    /// Expected outcome: returns whether the report has been written (once per session).
    internal static bool WriteOnce(Camera rear)
    {
        if (_written)
        {
            bool writeOnce = _written;
            if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.WriteOnce:21", RuleLog.HotSeconds))
            {
                ModLog.Every("CameraDiagnostics.WriteOnce:21", RuleLog.HotSeconds,
                    $"CameraDiagnostics.WriteOnce: returns {writeOnce} (line 21)");
            }

            return writeOnce;
        }

        Camera main = GameCamera.instance != null ? GameCamera.instance.GetComponent<Camera>() : Camera.main;
        if (main == null)
        {
            ModLog.Warn("CameraDiagnostics: no game camera found (GameCamera.instance " +
                        (GameCamera.instance != null) + ", Camera.main null) - report not written");
            return _written;
        }

        ModLog.Info("CameraDiagnostics: game camera '" + Path(main.transform) + "' " + Describe(main));
        ModLog.Info("CameraDiagnostics: game camera components: " + Components(main.gameObject));
        ModLog.Info("CameraDiagnostics: game camera layer cull distances (non-zero): " + LayerCull(main));
        ModLog.Info("CameraDiagnostics: rear camera " + (rear != null ? Describe(rear) : "not made"));
        foreach (Camera c in Camera.allCameras)
        {
            if (c == main || c == rear)
            {
                continue;
            }

            ModLog.Info("CameraDiagnostics: other active camera '" + Path(c.transform) + "' " + Describe(c) +
                        "; components: " + Components(c.gameObject));
        }

        Camera[] cams = Resources.FindObjectsOfTypeAll<Camera>();
        ModLog.Info("CameraDiagnostics: cameras loaded (incl. disabled): " + cams.Length + ", active: " +
                    Camera.allCamerasCount);
        ModLog.Info("CameraDiagnostics: fog " + RenderSettings.fog + " " + RenderSettings.fogMode + ", density " +
                    RenderSettings.fogDensity.ToString("F5")
                    + ", start/end " + RenderSettings.fogStartDistance + "/" + RenderSettings.fogEndDistance +
                    ", colour " + RenderSettings.fogColor
                    + "; skybox " + (RenderSettings.skybox != null
                        ? RenderSettings.skybox.name + " (" + RenderSettings.skybox.shader.name + ")"
                        : "none")
                    + "; ambient " + RenderSettings.ambientMode + " " + RenderSettings.ambientLight + "; sun " +
                    (RenderSettings.sun != null ? RenderSettings.sun.name : "none"));
        ModLog.Info("CameraDiagnostics: quality '" + QualitySettings.names[QualitySettings.GetQualityLevel()] +
                    "', lodBias " + QualitySettings.lodBias
                    + ", maxLOD " + QualitySettings.maximumLODLevel + ", shadow distance " +
                    QualitySettings.shadowDistance + " m, pixel lights " + QualitySettings.pixelLightCount
                    + ", AA " + QualitySettings.antiAliasing + ", colour space " + QualitySettings.activeColorSpace +
                    ", global max LOD " + Shader.globalMaximumLOD);
        ModLog.Info("CameraDiagnostics: grass ClutterSystem " + (ClutterSystem.instance != null
            ? "present on '" + ClutterSystem.instance.name + "' (enabled " + ClutterSystem.instance.enabled + ")"
            : "not found"));
        _written = true;
        {
            bool writeOnceResult = _written;
            if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.WriteOnce:48", RuleLog.HotSeconds))
            {
                ModLog.Every("CameraDiagnostics.WriteOnce:48", RuleLog.HotSeconds,
                    $"CameraDiagnostics.WriteOnce: returns {writeOnceResult} (line 48)");
            }

            return writeOnceResult;
        }
    }

    private static string Describe(Camera c)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Describe", RuleLog.HotSeconds))
        {
            ModLog.Every("CameraDiagnostics.Describe", RuleLog.HotSeconds, $"CameraDiagnostics.Describe(c={c})");
        }

        return "enabled " + c.enabled + ", depth " + c.depth + ", path " + c.renderingPath + " (actual " +
               c.actualRenderingPath + "), HDR " + c.allowHDR
               + ", MSAA " + c.allowMSAA + ", clear " + c.clearFlags + " " + c.backgroundColor + ", mask 0x" +
               c.cullingMask.ToString("X8")
               + ", near/far " + c.nearClipPlane + "/" + c.farClipPlane + " m, FOV " + c.fieldOfView.ToString("F1") +
               ", depth texture " + c.depthTextureMode
               + ", occlusion " + c.useOcclusionCulling + ", spherical cull " + c.layerCullSpherical + ", target " +
               (c.targetTexture != null ? c.targetTexture.name : "screen")
               + ", event mask 0x" + c.eventMask.ToString("X8") + ", opaque sort " + c.opaqueSortMode +
               ", command buffers " + CommandBuffers(c);
    }

    private static string CommandBuffers(Camera c)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.CommandBuffers", RuleLog.HotSeconds))
        {
            ModLog.Every("CameraDiagnostics.CommandBuffers", RuleLog.HotSeconds,
                $"CameraDiagnostics.CommandBuffers(c={c})");
        }

        var sb = new StringBuilder();
        foreach (CameraEvent e in Enum.GetValues(typeof(CameraEvent)))
        {
            CommandBuffer[] bufs = c.GetCommandBuffers(e);
            if (bufs.Length == 0)
            {
                continue;
            }

            sb.Append(e).Append(':');
            foreach (CommandBuffer b in bufs)
            {
                sb.Append(' ').Append(b.name);
            }

            sb.Append("; ");
        }

        {
            string commandBuffers = sb.Length > 0 ? sb.ToString() : "none";
            if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.CommandBuffers:73", RuleLog.HotSeconds))
            {
                ModLog.Every("CameraDiagnostics.CommandBuffers:73", RuleLog.HotSeconds,
                    $"CameraDiagnostics.CommandBuffers: returns {commandBuffers} (line 73)");
            }

            return commandBuffers;
        }
    }

    private static string Components(GameObject go)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Components", RuleLog.HotSeconds))
        {
            ModLog.Every("CameraDiagnostics.Components", RuleLog.HotSeconds, $"CameraDiagnostics.Components(go={go})");
        }

        var sb = new StringBuilder();
        foreach (Component comp in go.GetComponents<Component>())
        {
            if (comp == null)
            {
                sb.Append("(missing script), ");
                continue;
            }

            sb.Append(comp.GetType().FullName);
            if (comp is Behaviour b)
            {
                sb.Append(b.enabled ? "" : " [disabled]");
            }

            sb.Append(", ");
        }

        {
            string toString = sb.ToString().TrimEnd(',', ' ');
            if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Components:87", RuleLog.HotSeconds))
            {
                ModLog.Every("CameraDiagnostics.Components:87", RuleLog.HotSeconds,
                    $"CameraDiagnostics.Components: returns {toString} (line 87)");
            }

            return toString;
        }
    }

    private static string LayerCull(Camera c)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.LayerCull", RuleLog.HotSeconds))
        {
            ModLog.Every("CameraDiagnostics.LayerCull", RuleLog.HotSeconds, $"CameraDiagnostics.LayerCull(c={c})");
        }

        var sb = new StringBuilder();
        float[] d = c.layerCullDistances;
        for (int i = 0; i < d.Length; i++)
        {
            if (d[i] > 0f)
            {
                sb.Append(LayerMask.LayerToName(i)).Append('(').Append(i).Append(")=").Append(d[i]).Append(' ');
            }
        }

        {
            string layerCull = sb.Length > 0 ? sb.ToString() : "none";
            if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.LayerCull:97", RuleLog.HotSeconds))
            {
                ModLog.Every("CameraDiagnostics.LayerCull:97", RuleLog.HotSeconds,
                    $"CameraDiagnostics.LayerCull: returns {layerCull} (line 97)");
            }

            return layerCull;
        }
    }

    private static string Path(Transform t)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Path", RuleLog.HotSeconds))
        {
            ModLog.Every("CameraDiagnostics.Path", RuleLog.HotSeconds, $"CameraDiagnostics.Path(t={t})");
        }

        string p = t.name;
        for (Transform x = t.parent; x != null; x = x.parent)
        {
            p = x.name + "/" + p;
        }

        {
            string pathResult = p;
            if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Path:105", RuleLog.HotSeconds))
            {
                ModLog.Every("CameraDiagnostics.Path:105", RuleLog.HotSeconds,
                    $"CameraDiagnostics.Path: returns {pathResult} (line 105)");
            }

            return pathResult;
        }
    }
}
