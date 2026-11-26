using System.Text;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Rendering;
using RearViewCamera.Core;

namespace RearViewCamera.Rendering;

/// <summary>
/// T-008 investigation (user, 2026-10-25: "investigate first"): writes, once per session, everything that makes the game's picture
/// differ from the rear camera's - the game camera's settings and components, every other camera (sky cameras), fog, skybox and
/// quality settings - next to the rear camera's own settings. Info lines (not debug-only), so one session log answers it.
/// </summary>
internal static class CameraDiagnostics
{
    static bool _written;

    /// Expected outcome: returns whether the report has been written (once per session).
    internal static bool WriteOnce(Camera rear)
    {
        if (_written) { var returnedAt21 = _written; if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.WriteOnce:21", 2d)) ModLog.Every("CameraDiagnostics.WriteOnce:21", 2d, $"CameraDiagnostics.WriteOnce: returns {returnedAt21} (line 21)"); return returnedAt21; }
        Camera main = GameCamera.instance != null ? GameCamera.instance.GetComponent<Camera>() : Camera.main;
        if (main == null)
        {
            ModLog.Warn("CameraDiagnostics: no game camera found (GameCamera.instance " + (GameCamera.instance != null) + ", Camera.main null) - report not written");
            return _written;
        }
        ModLog.Info("CameraDiagnostics: game camera '" + Path(main.transform) + "' " + Describe(main));
        ModLog.Info("CameraDiagnostics: game camera components: " + Components(main.gameObject));
        ModLog.Info("CameraDiagnostics: game camera layer cull distances (non-zero): " + LayerCull(main));
        ModLog.Info("CameraDiagnostics: rear camera " + (rear != null ? Describe(rear) : "not made"));
        foreach (Camera c in Camera.allCameras)
        {
            if (c == main || c == rear) continue;
            ModLog.Info("CameraDiagnostics: other active camera '" + Path(c.transform) + "' " + Describe(c) + "; components: " + Components(c.gameObject));
        }
        var cams = Resources.FindObjectsOfTypeAll<Camera>();
        ModLog.Info("CameraDiagnostics: cameras loaded (incl. disabled): " + cams.Length + ", active: " + Camera.allCamerasCount);
        ModLog.Info("CameraDiagnostics: fog " + RenderSettings.fog + " " + RenderSettings.fogMode + ", density " + RenderSettings.fogDensity.ToString("F5")
            + ", start/end " + RenderSettings.fogStartDistance + "/" + RenderSettings.fogEndDistance + ", colour " + RenderSettings.fogColor
            + "; skybox " + (RenderSettings.skybox != null ? RenderSettings.skybox.name + " (" + RenderSettings.skybox.shader.name + ")" : "none")
            + "; ambient " + RenderSettings.ambientMode + " " + RenderSettings.ambientLight + "; sun " + (RenderSettings.sun != null ? RenderSettings.sun.name : "none"));
        ModLog.Info("CameraDiagnostics: quality '" + QualitySettings.names[QualitySettings.GetQualityLevel()] + "', lodBias " + QualitySettings.lodBias
            + ", maxLOD " + QualitySettings.maximumLODLevel + ", shadow distance " + QualitySettings.shadowDistance + " m, pixel lights " + QualitySettings.pixelLightCount
            + ", AA " + QualitySettings.antiAliasing + ", colour space " + QualitySettings.activeColorSpace + ", global max LOD " + Shader.globalMaximumLOD);
        ModLog.Info("CameraDiagnostics: grass ClutterSystem " + (ClutterSystem.instance != null ? "present on '" + ClutterSystem.instance.name + "' (enabled " + ClutterSystem.instance.enabled + ")" : "not found"));
        _written = true;
        { var returnedAt48 = _written; if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.WriteOnce:48", 2d)) ModLog.Every("CameraDiagnostics.WriteOnce:48", 2d, $"CameraDiagnostics.WriteOnce: returns {returnedAt48} (line 48)"); return returnedAt48; }
    }

    static string Describe(Camera c)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Describe", 2d)) ModLog.Every("CameraDiagnostics.Describe", 2d, $"CameraDiagnostics.Describe(c={c})");
        return "enabled " + c.enabled + ", depth " + c.depth + ", path " + c.renderingPath + " (actual " + c.actualRenderingPath + "), HDR " + c.allowHDR
            + ", MSAA " + c.allowMSAA + ", clear " + c.clearFlags + " " + c.backgroundColor + ", mask 0x" + c.cullingMask.ToString("X8")
            + ", near/far " + c.nearClipPlane + "/" + c.farClipPlane + " m, FOV " + c.fieldOfView.ToString("F1") + ", depth texture " + c.depthTextureMode
            + ", occlusion " + c.useOcclusionCulling + ", spherical cull " + c.layerCullSpherical + ", target " + (c.targetTexture != null ? c.targetTexture.name : "screen")
            + ", event mask 0x" + c.eventMask.ToString("X8") + ", opaque sort " + c.opaqueSortMode + ", command buffers " + CommandBuffers(c);
    }

    static string CommandBuffers(Camera c)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.CommandBuffers", 2d)) ModLog.Every("CameraDiagnostics.CommandBuffers", 2d, $"CameraDiagnostics.CommandBuffers(c={c})");
        var sb = new StringBuilder();
        foreach (CameraEvent e in System.Enum.GetValues(typeof(CameraEvent)))
        {
            CommandBuffer[] bufs = c.GetCommandBuffers(e);
            if (bufs.Length == 0) continue;
            sb.Append(e).Append(':');
            foreach (CommandBuffer b in bufs) sb.Append(' ').Append(b.name);
            sb.Append("; ");
        }
        { var returnedAt73 = sb.Length > 0 ? sb.ToString() : "none"; if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.CommandBuffers:73", 2d)) ModLog.Every("CameraDiagnostics.CommandBuffers:73", 2d, $"CameraDiagnostics.CommandBuffers: returns {returnedAt73} (line 73)"); return returnedAt73; }
    }

    static string Components(GameObject go)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Components", 2d)) ModLog.Every("CameraDiagnostics.Components", 2d, $"CameraDiagnostics.Components(go={go})");
        var sb = new StringBuilder();
        foreach (Component comp in go.GetComponents<Component>())
        {
            if (comp == null) { sb.Append("(missing script), "); continue; }
            sb.Append(comp.GetType().FullName);
            if (comp is Behaviour b) sb.Append(b.enabled ? "" : " [disabled]");
            sb.Append(", ");
        }
        { var returnedAt87 = sb.ToString().TrimEnd(',', ' '); if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Components:87", 2d)) ModLog.Every("CameraDiagnostics.Components:87", 2d, $"CameraDiagnostics.Components: returns {returnedAt87} (line 87)"); return returnedAt87; }
    }

    static string LayerCull(Camera c)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.LayerCull", 2d)) ModLog.Every("CameraDiagnostics.LayerCull", 2d, $"CameraDiagnostics.LayerCull(c={c})");
        var sb = new StringBuilder();
        float[] d = c.layerCullDistances;
        for (int i = 0; i < d.Length; i++)
            if (d[i] > 0f) sb.Append(LayerMask.LayerToName(i)).Append('(').Append(i).Append(")=").Append(d[i]).Append(' ');
        { var returnedAt97 = sb.Length > 0 ? sb.ToString() : "none"; if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.LayerCull:97", 2d)) ModLog.Every("CameraDiagnostics.LayerCull:97", 2d, $"CameraDiagnostics.LayerCull: returns {returnedAt97} (line 97)"); return returnedAt97; }
    }

    static string Path(Transform t)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Path", 2d)) ModLog.Every("CameraDiagnostics.Path", 2d, $"CameraDiagnostics.Path(t={t})");
        string p = t.name;
        for (Transform x = t.parent; x != null; x = x.parent) p = x.name + "/" + p;
        { var returnedAt105 = p; if (RuleLog.IsOn() && ModLog.IsDue("CameraDiagnostics.Path:105", 2d)) ModLog.Every("CameraDiagnostics.Path:105", 2d, $"CameraDiagnostics.Path: returns {returnedAt105} (line 105)"); return returnedAt105; }
    }
}
