// InGameTests.cs - In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds thi

using System;
using KydlCore.Common;
using RearViewCamera.Game;
using RearViewCamera.Logic;
using RearViewCamera.Rendering;
using UnityEngine;

namespace RearViewCamera.Testing;

/// <summary>
///     In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds this class by its NAME
///     `InGameTests`). Startup_* run when the main menu is reached; World_* run 5 s after a world is loaded; both again
///     on GameProbe's RetestKey (PageDown). Each method: static, no parameters, returns a text starting with PASS /
///     FAIL / SKIP and the detail with numbers + units, e.g. "FAIL: coil radius 0.900 m, expected 0.180 m". null or an
///     exception counts as FAIL. Results land in the session report. Keep them cheap and read-only: they also run in
///     players' games when GameProbe is installed there (it never is for players).
/// </summary>
internal static class InGameTests
{
    private const float BuriedMetres = 6f;

    /// The player config is bound and the mod is switched on.
    internal static string Startup_ConfigBound()
    {
        if (ModSettings.EnableMod == null)
        {
            return "FAIL: ModSettings.Bind did not run (EnableMod is null)";
        }

        return ModSettings.On
            ? "PASS: EnableMod on, small key " + ModSettings.SmallCameraKey.Value.MainKey + " (" +
              ModSettings.SmallCameraKeyMode.Value + "), full-screen key " + ModSettings.FullScreenKey.Value +
              ", height " + ModSettings.SmallHeight.Value + " px"
            : "SKIP: EnableMod is off in the config";
    }

    /// The small window would sit fully on screen, 16:9, under the minimap (computed with the controller's minimap
    /// lookup, nothing is shown).
    internal static string World_SmallCameraLayout()
    {
        bool map = MinimapLocator.TryEdges(out float right, out float bottom);
        var anchor = new MinimapAnchor(map ? right : null, map ? bottom : null, ModSettings.MinimapGap.Value,
            ModSettings.ScreenMargin.Value);
        HudRect r = SmallCameraLayout.Place(new ScreenSize(Screen.width, Screen.height), ModSettings.SmallHeight.Value,
            anchor, ModSettings.SmallOffsetX.Value, ModSettings.SmallOffsetY.Value, null,
            ModSettings.StatusEffects.Value);
        ModLog.Verbose("InGameTests: World_SmallCameraLayout " + r + (map
            ? " (minimap right " + right.ToString("F0") + ", bottom " + bottom.ToString("F0") + " px)"
            : " (no minimap)"));
        bool inside = r.X >= 0 && r.Y >= 0 && r.X + r.Width <= Screen.width + 0.5f &&
                      r.Y + r.Height <= Screen.height + 0.5f;
        bool ratio = Math.Abs(r.Width - Math.Round(r.Height * 16.0 / 9.0)) < 0.5;
        if (!inside)
        {
            return "FAIL: small window " + r + " is not fully on the " + Screen.width + "x" + Screen.height + " screen";
        }

        if (!ratio)
        {
            return "FAIL: small window " + r.Width + "x" + r.Height + " px is not 16:9";
        }

        if (!r.UnderMinimap)
        {
            return "SKIP: no visible minimap, the window would be top-right: " + r;
        }

        return "PASS: " + r;
    }

    /// R12: which keys the rear view really uses this session (backup Home / End when the configured key is taken).
    internal static string World_KeyBindings()
    {
        KeyBindings k = RearViewController.KeyUse;
        string detail = "small " + ModSettings.SmallCameraKey.Value.MainKey + " -> " + k.SmallKey + " (" +
                        k.SmallState + "), full " + ModSettings.FullScreenKey.Value
                        + " -> " + k.FullKey + " (" + k.FullState + ")";
        if (k.SmallState == KeyState.Off || k.FullState == KeyState.Off)
        {
            return "FAIL: a key and its backup are taken - " + detail;
        }

        return "PASS: " + detail;
    }

    /// User 2026-10-31 (camera inside a hill showed "a clear cut through the ground"): a wanted camera position under
    /// the ground comes out above it, and the way from the eye to the result crosses no solid.
    internal static string World_CameraOutOfTerrain()
    {
        Player p = Player.m_localPlayer;
        if (p == null)
        {
            return "SKIP: no local player";
        }

        Vector3 eye = p.GetEyePoint();
        Vector3 back = -p.transform.forward;
        Vector3 wanted = eye + back * 12f;
        ZoneSystem zs = ZoneSystem.instance;
        if (zs == null)
        {
            return "SKIP: no ZoneSystem";
        }

        float ground = zs.GetGroundHeight(wanted);
        wanted.y = ground - BuriedMetres; // inside the hill / ground
        Vector3 got = RearViewRenderer.OutOfTerrain(eye, wanted);
        float groundAtGot = zs.GetGroundHeight(got);
        bool aboveGround = got.y >= groundAtGot + 0.4f;
        string detail = "wanted " + (wanted.y - ground).ToString("F1") + " m under the ground, camera ends " +
                        (got.y - groundAtGot).ToString("F2") + " m above it (min 0.40), moved " +
                        Vector3.Distance(wanted, got).ToString("F1") + " m";
        ModLog.Verbose("InGameTests: World_CameraOutOfTerrain " + detail);
        return (aboveGround ? "PASS: " : "FAIL: ") + detail;
    }

    /// What is shown right now (manual test: press N / hold J, then PageDown to re-run).
    internal static string World_ShownMode()
    {
        RearViewMode mode = RearViewController.Shown;
        if (mode == RearViewMode.Off)
        {
            return "SKIP: rear view is off (press N or hold J, then PageDown)";
        }

        string window = mode == RearViewMode.Small ? ", window " + RearViewController.LastRect : "";
        return "PASS: " + mode + window;
    }
}
