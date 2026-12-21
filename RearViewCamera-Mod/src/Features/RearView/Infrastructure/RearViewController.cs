// RearViewController.cs - The game side of the rear view: reads the keys (ZInput) and the text-entry block every fra

using System;
using KydlCore.Common;
using KydlCore.Ui;
using RearViewCamera.Core;
using RearViewCamera.Game;
using RearViewCamera.Logic;
using RearViewCamera.Rendering;
using RearViewCamera.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace RearViewCamera;

/// <summary>
///     The game side of the rear view: reads the keys (ZInput) and the text-entry block every frame, asks
///     <see cref="RearViewKeyLogic" /> what to show, places the small window under the minimap
///     (<see cref="SmallCameraLayout" />), keeps the renderer's texture at the needed size and renders in LateUpdate
///     (after the player and camera moved). Nothing exists until the rear view is first
///     shown;
///     hiding it frees camera and texture again.
/// </summary>
internal static class RearViewController
{
    private const float FakeErrorSeconds = 2f;
    private static readonly RearViewKeyLogic Logic = new(s => ModLog.Verbose(s));
    private static readonly RearViewRenderer Renderer = new();
    private static readonly RearViewInputBlocker Blocker = new();
    private static RearViewHudView _hud;
    private static BlockReason _lastBlock = BlockReason.None;
    private static string _lastOffReason = "";
    private static string _lastScreen = "";
    private static float _nextDiagnostic;
    private static bool _disabledForSession;
    private static bool _wasPaused;
    private static float _nextFakeError;

    /// The keys really used this session (InGameTests).
    internal static KeyBindings KeyUse { get; } = new();

    /// What is shown now (InGameTests, diagnostics).
    internal static RearViewMode Shown { get; private set; } = RearViewMode.Off;

    /// The last small-window rectangle in screen pixels.
    internal static HudRect LastRect => SmallWindowPlacer.LastRect;

    /// Every frame (Plugin.Update), behind the safety net (D-028 / D-039). Expected outcome: returns the mode shown
    /// after this frame.
    internal static RearViewMode Tick()
    {
        try
        {
            PanelLayer.KeepCoreWindowsOnTop();
            KeyNotice.Tick(_disabledForSession);
            if (!_disabledForSession)
            {
                TickInner();
            }
        }
        catch (Exception e) // last-resort net: any failure must not repeat every frame (R4)
        {
            ModLog.Verbose($"Controller: caught {e.GetType().FullName} in Update: {e.Message} - stepping down");
            StepDown("Update", e);
        }

        RearViewMode tick = Shown;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.Tick", RuleLog.HotSeconds,
                $"RearViewController.Tick: returns {tick} (disabled={_disabledForSession})");
        }

        return tick;
    }

    private static void TickInner()
    {
        if (ModSettings.FakeError.Value == 1 && Shown != RearViewMode.Off && Time.unscaledTime >= _nextFakeError)
        {
            _nextFakeError = Time.unscaledTime + FakeErrorSeconds;
            throw new InvalidOperationException(
                "FakeError test (KydlTools: RearViewCamera Debug.FakeError = 1) at quality " + Renderer.Quality);
        }

        string offReason = OffReason();
        RearViewMode wanted = RearViewMode.Off;
        if (offReason == null)
        {
            wanted = ReadKeysAndStep();
            _lastOffReason = "";
        }
        else
        {
            if (offReason != _lastOffReason)
            {
                ModLog.Verbose("Controller: rear view off - " + offReason);
                _lastOffReason = offReason;
            }

            // GameProbe B12: a bound key always gets a log line, also while the rear view cannot show (menu, chat, no
            // player, mod off).
            if (ModSettings.SmallKeyBind.Pressed() || ModSettings.FullKeyBind.Pressed())
            {
                ModLog.Info("Controller: rear-view key pressed while the rear view is off (" + offReason +
                            ") - nothing to show");
            }
        }

        Show(wanted);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.TickInner", RuleLog.HotSeconds,
                $"RearViewController.TickInner: shown {Shown} (wanted {wanted}, off reason {offReason ?? "none"})");
        }
    }

    /// Reads the keys and the screen state and asks the logic what to show. Expected outcome: the wanted mode.
    private static RearViewMode ReadKeysAndStep()
    {
        BlockReason block = Blocker.Current();
        if (block != _lastBlock)
        {
            ModLog.Verbose("Controller: key block " + _lastBlock + " -> " + block);
            _lastBlock = block;
        }

        KeyUse.CheckIfNeeded(); // once per session + after the player changes a key (R12)
        bool mapOpen = ScreenState.MapOpen();
        string hiding = ScreenState.HidingScreen(Player.m_localPlayer);
        LogScreen(hiding, mapOpen);
        var keys = new RearViewKeys
        {
            MapOpen = mapOpen,
            ScreenHidden = hiding != null,
            SmallHeld = KeyReader.Held(ModSettings.SmallKeyBind, KeyUse.SmallKey) || ModSettings.SmallCameraPad.Held(),
            SmallPressed = KeyReader.Pressed(ModSettings.SmallKeyBind, KeyUse.SmallKey) ||
                           ModSettings.SmallCameraPad.Down(),
            FullHeld = KeyReader.Held(ModSettings.FullKeyBind, KeyUse.FullKey) || ModSettings.FullScreenPad.Held(),
            Blocked = block != BlockReason.None,
            UiOpeningKey = RearViewInputBlocker.UiOpeningKeyPressed()
        };
        RearViewMode wanted = Logic.Step(keys, ModSettings.SmallCameraKeyMode.Value);
        if (keys.SmallPressed)
        {
            ModLog.Info("Controller: " + ModSettings.SmallCameraKey.Value.MainKey + " pressed (" +
                        ModSettings.SmallCameraKeyMode.Value + ") -> rear view " + wanted);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.ReadKeysAndStep", RuleLog.HotSeconds,
                $"RearViewController.ReadKeysAndStep: returns {wanted} (keys {keys}, block {block})");
        }

        return wanted;
    }

    /// Logs when the open screen changes.
    private static void LogScreen(string hiding, bool mapOpen)
    {
        string screen = hiding ?? (mapOpen ? "large map" : "");
        if (screen != _lastScreen)
        {
            string note = "";
            if (hiding != null)
            {
                note = " (rear view hidden, state kept)";
            }
            else if (mapOpen)
            {
                note = " (map: may only hide)";
            }
            else
            {
                // no other case: the value set above stays
            }

            ModLog.Verbose("Controller: screen '" + _lastScreen + "' -> '" + screen + "'" + note);
            _lastScreen = screen;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.LogScreen", RuleLog.HotSeconds,
                $"RearViewController.LogScreen: screen '{screen}' (hiding={hiding ?? "none"}, map={mapOpen})");
        }
    }

    /// Every frame after Update (Plugin.LateUpdate), behind the safety net. Expected outcome: returns whether a frame
    /// was rendered now.
    internal static bool LateTick()
    {
        bool result = false;
        if (!_disabledForSession)
        {
            try
            {
                result = LateTickInner();
            }
            catch (Exception e) // last-resort net, see Tick
            {
                ModLog.Verbose($"Controller: caught {e.GetType().FullName} in LateUpdate: {e.Message} - stepping down");
                StepDown("LateUpdate", e);
                result = _disabledForSession;
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.LateTick", RuleLog.HotSeconds,
                $"RearViewController.LateTick: returns {result} (disabled={_disabledForSession})");
        }

        return result;
    }

    /// One error = one step down (D-039): Full -> NoGrading -> Plain -> off for this session. The view is hidden and
    /// rebuilt at the lower level on the next frame; the player gets one line on screen per step.
    private static void StepDown(string where, Exception e)
    {
        if (_disabledForSession)
        {
            ModLog.Error("Controller: error in " + where + " after the rear view was switched off: " + e.Message);
            return;
        }

        ModLog.Error("Controller: error in " + where + " at quality " + Renderer.Quality + ": " + e);
        try
        {
            Show(RearViewMode.Off);
        }
        catch (Exception e2)
        {
            ModLog.Error("Controller: hiding after the error failed too: " + e2.Message);
        }

        string message = LowerQuality(where, e);
        if (MessageHud.instance != null)
        {
            MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, message);
        }
    }

    /// Lowers the render quality one level (or switches the rear view off). Expected outcome: the message for the
    /// player.
    private static string LowerQuality(string where, Exception e)
    {
        string message;
        if (Renderer.Quality == RenderQuality.Full)
        {
            Renderer.Quality = RenderQuality.NoGrading;
            message = Loc.T("rearviewcamera_msg_stepdown", "no colour grading");
        }
        else if (Renderer.Quality == RenderQuality.NoGrading)
        {
            Renderer.Quality = RenderQuality.Plain;
            message = Loc.T("rearviewcamera_msg_stepdown", "a plain camera");
        }
        else
        {
            _disabledForSession = true;
            message = Loc.T("rearviewcamera_msg_off");
            ModLog.Error(
                $"Controller: rear view switched off for this session (errors at every quality level; last " +
                $"at {where}: {e.GetType().FullName})");
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.LowerQuality", RuleLog.HotSeconds,
                $"RearViewController.LowerQuality: returns '{message}' (quality {Renderer.Quality})");
        }

        return message;
    }

    private static bool LateTickInner()
    {
        bool rendered = false;
        if (Shown != RearViewMode.Off) // never render what nobody sees (D-029)
        {
            bool paused = ScreenState.Paused();
            if (paused != _wasPaused)
            {
                ModLog.Verbose("Controller: game " + (paused
                    ? "paused - keeping the last frame, no new renders"
                    : "unpaused - rendering again"));
                _wasPaused = paused;
            }

            if (!paused)
            {
                rendered = Renderer.RenderIfDue();
                LogDiagnostic();
            }
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.LateTickInner", RuleLog.HotSeconds,
                $"RearViewController.LateTickInner: returns {rendered} (shown {Shown})");
        }

        return rendered;
    }

    /// One diagnostic line every DiagnosticSeconds while shown.
    private static void LogDiagnostic()
    {
        if (Time.unscaledTime >= _nextDiagnostic)
        {
            _nextDiagnostic = Time.unscaledTime + ModSettings.DiagnosticSeconds.Value;
            RenderTexture t = Renderer.Texture;
            ModLog.Verbose("Controller: " + Shown + ", texture " + (t != null ? t.width + "x" + t.height : "none") +
                           ", " + Renderer.Renders + " render(s), "
                           + (Shown == RearViewMode.Small ? "window " + SmallWindowPlacer.LastRect + ", " : "") +
                           "screen " +
                           Screen.width + "x" + Screen.height
                           + ", toggle " + (Logic.ToggleOn ? "on" : "off") + ", block " + _lastBlock +
                           ", animal lift " + Renderer.Lift.ToString("F2") + " m");
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.LogDiagnostic", RuleLog.HotSeconds,
                $"RearViewController.LogDiagnostic: next in {_nextDiagnostic - Time.unscaledTime:F1} s");
        }
    }

    /// Frees everything (Plugin.OnDestroy). Expected outcome: returns whether nothing is shown afterwards.
    internal static bool Shutdown()
    {
        Show(RearViewMode.Off);
        bool off = Shown == RearViewMode.Off && !Renderer.IsCreated;
        ModLog.Verbose($"Controller: shut down - shown={Shown}, renderer created={Renderer.IsCreated}");
        return off;
    }

    /// null = the rear view may be shown; otherwise why not.
    private static string OffReason()
    {
        Player p = Player.m_localPlayer;
        string reason = null;
        if (!ModSettings.On)
        {
            reason = "EnableMod is off";
        }
        else if (p == null)
        {
            reason = "no local player";
        }
        else if (p.IsDead())
        {
            reason = "player is dead";
        }
        else
        {
            // no other case: the value set above stays
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.OffReason", RuleLog.HotSeconds,
                $"RearViewController.OffReason: returns {reason ?? "null"} (mod on={ModSettings.On}, " +
                $"player={p != null})");
        }

        return reason;
    }

    private static void Show(RearViewMode mode)
    {
        if (mode == RearViewMode.Off)
        {
            if (Shown != RearViewMode.Off)
            {
                ModLog.Verbose("Controller: " + Shown + " -> Off");
            }

            if (_hud != null)
            {
                _hud.Hide();
            }

            Renderer.Release();
            Shown = RearViewMode.Off;
        }
        else if (!EnsureHud())
        {
            Shown = RearViewMode.Off;
        }
        else if (ShowVisible(mode))
        {
            Shown = mode;
        }
        else
        {
            // no other case: the value set above stays
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.Show", RuleLog.HotSeconds,
                $"RearViewController.Show: shown {Shown} (mode={mode})");
        }
    }

    /// Fits the render texture and shows the picture. Expected outcome: whether it is on screen (false while the
    /// renderer is not ready).
    private static bool ShowVisible(RearViewMode mode)
    {
        float toPanel = PanelLayer.UnitsPerPixel();
        bool mirror = ModSettings.MirrorImage.Value;
        bool shown = mode == RearViewMode.Small ? ShowSmall(toPanel, mirror) : ShowFullScreen(mode, mirror);
        if (shown && mode != Shown)
        {
            ModLog.Verbose("Controller: " + Shown + " -> " + mode + " (panel units per px " + toPanel.ToString("F3") +
                           ")");
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.ShowVisible", RuleLog.HotSeconds,
                $"RearViewController.ShowVisible: returns {shown} (mode={mode}, mirror={mirror})");
        }

        return shown;
    }

    private static bool ShowSmall(float toPanel, bool mirror)
    {
        HudRect r = SmallWindowPlacer.Place();
        float scale = ModSettings.SmallRenderScale.Value;
        bool ready = Renderer.Ensure(Mathf.RoundToInt(r.Width * scale), Mathf.RoundToInt(r.Height * scale));
        if (ready)
        {
            _hud.ShowSmall(Renderer.Texture, r.X * toPanel, r.Y * toPanel, r.Width * toPanel, r.Height * toPanel,
                ModSettings.BorderWidth.Value * toPanel, mirror);
        }
        else
        {
            _hud.Hide();
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.ShowSmall", RuleLog.HotSeconds,
                $"RearViewController.ShowSmall: returns {ready} (window {r})");
        }

        return ready;
    }

    private static bool ShowFullScreen(RearViewMode mode, bool mirror)
    {
        FullScreenSize.For(Screen.width, Screen.height, ModSettings.FullScreenMaxHeight.Value, out int fw,
            out int fh);
        if (mode != Shown)
        {
            ModLog.Check("Controller: full-screen render height", fh,
                Math.Min(Screen.height, ModSettings.FullScreenMaxHeight.Value), 0, "px");
        }

        bool ready = Renderer.Ensure(fw, fh);
        if (ready)
        {
            _hud.ShowFullScreen(Renderer.Texture, mirror);
        }
        else
        {
            _hud.Hide();
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.ShowFullScreen", RuleLog.HotSeconds,
                $"RearViewController.ShowFullScreen: returns {ready} (fw={fw}, fh={fh})");
        }

        return ready;
    }

    /// Expected outcome: whether the HUD element is on the shared panel.
    private static bool EnsureHud()
    {
        if (_hud == null || _hud.Element.panel == null)
        {
            AddHud();
        }

        bool ensureHud = _hud != null && _hud.Element.panel != null;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewController.EnsureHud", RuleLog.HotSeconds,
                $"RearViewController.EnsureHud: returns {ensureHud}");
        }

        return ensureHud;
    }

    private static void AddHud()
    {
        VisualElement root = UiKit.Root;
        if (root == null)
        {
            ModLog.Warn(
                $"Controller: UI Toolkit panel not available (root={root != null}), the rear view cannot be shown");
            return;
        }

        _hud = RearViewHudView.Build();
        root.Add(_hud.Element);
        ModLog.Verbose("Controller: HUD element added to the shared panel (root " + root.layout.width.ToString("F0") +
                       "x" + root.layout.height.ToString("F0") + " units)");
    }
}
