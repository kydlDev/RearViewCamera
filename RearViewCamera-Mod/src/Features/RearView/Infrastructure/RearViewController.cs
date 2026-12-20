// RearViewController.cs - The game side of the rear view: reads the keys (ZInput) and the text-entry block every fra

using System;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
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
    private const int PanelOrderAboveHud = 500; // UiKit's own default: over every game canvas
    private const float FakeErrorSeconds = 2f;
    private static readonly RearViewKeyLogic Logic = new(s => ModLog.Verbose(s));
    private static readonly RearViewRenderer Renderer = new();
    private static readonly RearViewInputBlocker Blocker = new();
    private static readonly HudProbe Probe = new();
    private static int _panelOrder = PanelOrderAboveHud;
    private static bool _behindWarned;
    private static readonly Vector3[] Corners = new Vector3[4];

    private static RearViewHudView _hud;
    private static BlockReason _lastBlock = BlockReason.None;
    private static HudRect _lastRect;
    private static string _lastOffReason = "";
    private static string _lastScreen = "";
    private static float _nextDiagnostic;

    private static Minimap _map;
    private static RectTransform _mapRect;
    private static Canvas _mapCanvas;

    private static bool _disabledForSession;
    private static bool _wasPaused;
    private static float _nextFakeError;
    private static RearViewNoticeView _notice;
    private static float _noticeUntil;

    private static bool _coreOpenLast;

    /// The keys really used this session (InGameTests).
    internal static KeyBindings KeyUse { get; } = new();

    /// What is shown now (InGameTests, diagnostics).
    internal static RearViewMode Shown { get; private set; } = RearViewMode.Off;

    /// The last small-window rectangle in screen pixels.
    internal static HudRect LastRect => _lastRect;

    /// Every frame (Plugin.Update), behind the safety net (D-028 / D-039). Expected outcome: returns the mode shown
    /// after this frame.
    internal static RearViewMode Tick()
    {
        try
        {
            KeepCoreWindowsOnTop();
            TickNotice();
            if (_disabledForSession)
            {
                RearViewMode tick = Shown;
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.Tick:65", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewController.Tick:65", RuleLog.HotSeconds,
                        $"RearViewController.Tick: returns {tick} (line 65)");
                }

                return tick;
            }

            {
                RearViewMode tickInner = TickInner();
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.Tick:66", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewController.Tick:66", RuleLog.HotSeconds,
                        $"RearViewController.Tick: returns {tickInner} (line 66)");
                }

                return tickInner;
            }
        }
        catch (Exception e) // last-resort net: any failure must not repeat every frame (R4)
        {
            StepDown("Update", e);
            {
                RearViewMode tickResult = Shown;
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.Tick:71", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewController.Tick:71", RuleLog.HotSeconds,
                        $"RearViewController.Tick: returns {tickResult} (line 71)");
                }

                return tickResult;
            }
        }
    }

    /// User 2026-10-26: a rear-view key that does nothing (switched off for the session, or key + backup taken) shows a
    /// note on the left for NoticeSeconds; it hides itself afterwards. Only the player's own configured keys count, and
    /// only in a world.
    private static void TickNotice()
    {
        if (_notice != null && _noticeUntil > 0f && Time.unscaledTime >= _noticeUntil)
        {
            _notice.Hide();
            _noticeUntil = 0f;
        }

        if (Player.m_localPlayer == null || !ModSettings.On)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.TickNotice:84", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.TickNotice:84", RuleLog.HotSeconds,
                    $"RearViewController.TickNotice: returns (line 84) - when Player.m_localPlayer == null || " +
                    $"!ModSettings.On: Player.m_localPlayer={Player.m_localPlayer}, " +
                    $"ModSettings.On={ModSettings.On}");
            }

            return;
        }

        KeyCode small = ModSettings.SmallCameraKey.Value.MainKey, full = ModSettings.FullScreenKey.Value.MainKey;
        KeyCode pressed = ModSettings.SmallKeyBind.Pressed() ? small :
            ModSettings.FullKeyBind.Pressed() ? full : KeyCode.None;
        if (pressed == KeyCode.None)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.TickNotice:87", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.TickNotice:87", RuleLog.HotSeconds,
                    $"RearViewController.TickNotice: returns (line 87) - when pressed == KeyCode.None: " +
                    $"pressed={pressed}, KeyCode.None={KeyCode.None}");
            }

            return;
        }

        string text = _disabledForSession ? Loc.T("rearviewcamera_notice_session_off") : KeyUse.NoticeFor(pressed);
        if (text == null)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.TickNotice:89", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.TickNotice:89", RuleLog.HotSeconds,
                    $"RearViewController.TickNotice: returns (line 89) - when text == null: text={text}");
            }

            return;
        }

        if (_notice == null || _notice.Element.panel == null)
        {
            VisualElement root = UiKit.Root;
            if (root == null)
            {
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.TickNotice:93", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewController.TickNotice:93", RuleLog.HotSeconds,
                        $"RearViewController.TickNotice: returns (line 93) - when root == null: root={root}");
                }

                return;
            }

            _notice = RearViewNoticeView.Build();
            root.Add(_notice.Element);
        }

        _notice.Show(text);
        _noticeUntil = Time.unscaledTime + ModSettings.NoticeSeconds.Value;
        ModLog.Info("Controller: " + pressed + " pressed but does nothing - note shown for " +
                    ModSettings.NoticeSeconds.Value + " s: " + text);
    }

    private static RearViewMode TickInner()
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
            BlockReason block = Blocker.Current();
            if (block != _lastBlock)
            {
                ModLog.Verbose("Controller: key block " + _lastBlock + " -> " + block);
                _lastBlock = block;
            }

            KeyUse.CheckIfNeeded(); // once per session + after the player changes a key (R12)
            bool mapOpen = ScreenState.MapOpen();
            string hiding = ScreenState.HidingScreen(Player.m_localPlayer);
            string screen = hiding ?? (mapOpen ? "large map" : "");
            if (screen != _lastScreen)
            {
                ModLog.Verbose("Controller: screen '" + _lastScreen + "' -> '" + screen + "'" + (hiding != null
                    ? " (rear view hidden, state kept)"
                    : mapOpen
                        ? " (map: may only hide)"
                        : ""));
                _lastScreen = screen;
            }

            var keys = new RearViewKeys
            {
                MapOpen = mapOpen,
                ScreenHidden = hiding != null,
                SmallHeld = Held(ModSettings.SmallKeyBind, KeyUse.SmallKey) || ModSettings.SmallCameraPad.Held(),
                SmallPressed = Pressed(ModSettings.SmallKeyBind, KeyUse.SmallKey) || ModSettings.SmallCameraPad.Down(),
                FullHeld = Held(ModSettings.FullKeyBind, KeyUse.FullKey) || ModSettings.FullScreenPad.Held(),
                Blocked = block != BlockReason.None,
                UiOpeningKey = RearViewInputBlocker.UiOpeningKeyPressed()
            };
            wanted = Logic.Step(keys, ModSettings.SmallCameraKeyMode.Value);
            if (keys.SmallPressed)
            {
                ModLog.Info("Controller: " + ModSettings.SmallCameraKey.Value.MainKey + " pressed (" +
                            ModSettings.SmallCameraKeyMode.Value + ") -> rear view " + wanted);
            }

            _lastOffReason = "";
        }
        else if (offReason != _lastOffReason)
        {
            ModLog.Verbose("Controller: rear view off - " + offReason);
            _lastOffReason = offReason;
        }

        // GameProbe B12: a bound key always gets a log line, also while the rear view cannot show (menu, chat, no
        // player, mod off).
        if (offReason != null && (ModSettings.SmallKeyBind.Pressed() || ModSettings.FullKeyBind.Pressed()))
        {
            ModLog.Info("Controller: rear-view key pressed while the rear view is off (" + offReason +
                        ") - nothing to show");
        }

        Show(wanted);
        {
            RearViewMode tickInner = Shown;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.TickInner:152", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.TickInner:152", RuleLog.HotSeconds,
                    $"RearViewController.TickInner: returns {tickInner} (line 152)");
            }

            return tickInner;
        }
    }

    /// Every frame after Update (Plugin.LateUpdate), behind the safety net. Expected outcome: returns whether a frame
    /// was rendered now.
    internal static bool LateTick()
    {
        if (_disabledForSession)
        {
            bool lateTick = !_disabledForSession;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.LateTick:159", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.LateTick:159", RuleLog.HotSeconds,
                    $"RearViewController.LateTick: returns {lateTick} (line 159)");
            }

            return lateTick;
        }

        try
        {
            {
                bool lateTickInner = LateTickInner();
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.LateTick:162", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewController.LateTick:162", RuleLog.HotSeconds,
                        $"RearViewController.LateTick: returns {lateTickInner} (line 162)");
                }

                return lateTickInner;
            }
        }
        catch (Exception e) // last-resort net, see Tick
        {
            StepDown("LateUpdate", e);
            {
                bool lateTickResult = _disabledForSession;
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.LateTick:167", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewController.LateTick:167", RuleLog.HotSeconds,
                        $"RearViewController.LateTick: returns {lateTickResult} (line 167)");
                }

                return lateTickResult;
            }
        }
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

        if (MessageHud.instance != null)
        {
            MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, message);
        }
    }

    private static bool LateTickInner()
    {
        if (Shown == RearViewMode.Off)
        {
            bool lateTickInner = Shown != RearViewMode.Off;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.LateTickInner:192", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.LateTickInner:192", RuleLog.HotSeconds,
                    $"RearViewController.LateTickInner: returns {lateTickInner} (line 192)");
            }

            return lateTickInner;
        } // never render what nobody sees (D-029)

        bool paused = ScreenState.Paused();
        if (paused != _wasPaused)
        {
            ModLog.Verbose("Controller: game " +
                           (paused ? "paused - keeping the last frame, no new renders" : "unpaused - rendering again"));
            _wasPaused = paused;
        }

        if (paused)
        {
            bool lateTickInnerResult = !paused;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.LateTickInner:199", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.LateTickInner:199", RuleLog.HotSeconds,
                    $"RearViewController.LateTickInner: returns {lateTickInnerResult} (line 199)");
            }

            return lateTickInnerResult;
        }

        bool rendered = Renderer.RenderIfDue();
        if (Time.unscaledTime >= _nextDiagnostic)
        {
            _nextDiagnostic = Time.unscaledTime + ModSettings.DiagnosticSeconds.Value;
            RenderTexture t = Renderer.Texture;
            ModLog.Verbose("Controller: " + Shown + ", texture " + (t != null ? t.width + "x" + t.height : "none") +
                           ", " + Renderer.Renders + " render(s), "
                           + (Shown == RearViewMode.Small ? "window " + _lastRect + ", " : "") + "screen " +
                           Screen.width + "x" + Screen.height
                           + ", toggle " + (Logic.ToggleOn ? "on" : "off") + ", block " + _lastBlock +
                           ", animal lift " + Renderer.Lift.ToString("F2") + " m");
        }

        {
            bool lateTickInnerValue = rendered;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.LateTickInner:209", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.LateTickInner:209", RuleLog.HotSeconds,
                    $"RearViewController.LateTickInner: returns {lateTickInnerValue} (line 209)");
            }

            return lateTickInnerValue;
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
        if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.OffReason", RuleLog.HotSeconds))
        {
            ModLog.Every("RearViewController.OffReason", RuleLog.HotSeconds,
                $"RearViewController.OffReason() - mod on={ModSettings.On}, player={Player.m_localPlayer != null}");
        }

        if (!ModSettings.On)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.OffReason:224", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.OffReason:224", RuleLog.HotSeconds,
                    $"RearViewController.OffReason: returns \"EnableMod is off\" (line 224) - on={ModSettings.On}");
            }

            return "EnableMod is off";
        }

        Player p = Player.m_localPlayer;
        if (p == null)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.OffReason:226", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.OffReason:226", RuleLog.HotSeconds,
                    $"RearViewController.OffReason: returns \"no local player\" (line 226) - player={p != null}");
            }

            return "no local player";
        }

        if (p.IsDead())
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.OffReason:227", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.OffReason:227", RuleLog.HotSeconds,
                    $"RearViewController.OffReason: returns \"player is dead\" (line 227) - dead={p.IsDead()}");
            }

            return "player is dead";
        }

        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.OffReason:228", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.OffReason:228", RuleLog.HotSeconds,
                    $"RearViewController.OffReason: returns null (line 228) - may show (player '{p.GetPlayerName()}')");
            }

            return null;
        }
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
            {
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.Show:239", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewController.Show:239", RuleLog.HotSeconds,
                        $"RearViewController.Show: returns (line 239) - inputs (mode={mode})");
                }

                return;
            }
        }

        if (!EnsureHud())
        {
            Shown = RearViewMode.Off;
            {
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.Show:241", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewController.Show:241", RuleLog.HotSeconds,
                        $"RearViewController.Show: returns (line 241) - inputs (mode={mode})");
                }

                return;
            }
        }

        float toPanel = PanelUnitsPerPixel();
        bool mirror = ModSettings.MirrorImage.Value;
        if (mode == RearViewMode.Small)
        {
            HudRect r = PlaceSmall();
            float scale = ModSettings.SmallRenderScale.Value;
            if (!Renderer.Ensure(Mathf.RoundToInt(r.Width * scale), Mathf.RoundToInt(r.Height * scale)))
            {
                _hud.Hide();
                {
                    if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.Show:249", RuleLog.HotSeconds))
                    {
                        ModLog.Every("RearViewController.Show:249", RuleLog.HotSeconds,
                            $"RearViewController.Show: returns (line 249) - inputs (mode={mode})");
                    }

                    return;
                }
            }

            _hud.ShowSmall(Renderer.Texture, r.X * toPanel, r.Y * toPanel, r.Width * toPanel, r.Height * toPanel,
                ModSettings.BorderWidth.Value * toPanel, mirror);
        }
        else
        {
            FullScreenSize.For(Screen.width, Screen.height, ModSettings.FullScreenMaxHeight.Value, out int fw,
                out int fh);
            if (mode != Shown)
            {
                ModLog.Check("Controller: full-screen render height", fh,
                    Math.Min(Screen.height, ModSettings.FullScreenMaxHeight.Value), 0, "px");
            }

            if (!Renderer.Ensure(fw, fh))
            {
                _hud.Hide();
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.Show:renderer", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewController.Show:renderer", RuleLog.HotSeconds,
                        $"RearViewController.Show: returns (renderer not ready, fw={fw}, fh={fh})");
                }

                return;
            }

            _hud.ShowFullScreen(Renderer.Texture, mirror);
        }

        if (mode != Shown)
        {
            ModLog.Verbose("Controller: " + Shown + " -> " + mode + " (panel units per px " + toPanel.ToString("F3") +
                           ")");
        }

        Shown = mode;
    }

    /// Expected outcome: whether the HUD element is on the shared panel.
    private static bool EnsureHud()
    {
        if (_hud == null || _hud.Element.panel == null)
        {
            AddHud();
        }

        {
            bool ensureHud = _hud != null && _hud.Element.panel != null;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.EnsureHud:269", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.EnsureHud:269", RuleLog.HotSeconds,
                    $"RearViewController.EnsureHud: returns {ensureHud} (line 269)");
            }

            return ensureHud;
        }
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

    /// The Kydl panel scales with the screen height from 1920x1080 (UiKit): config sizes are screen pixels (D-010), so
    /// convert.
    private static float PanelUnitsPerPixel()
    {
        float rootHeight = UiKit.Root != null ? UiKit.Root.layout.height : 0f;
        if (rootHeight > 1f && !float.IsNaN(rootHeight))
        {
            float panelUnitsPerPixel = rootHeight / Screen.height;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.PanelUnitsPerPixel:290", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.PanelUnitsPerPixel:290", RuleLog.HotSeconds,
                    $"RearViewController.PanelUnitsPerPixel: returns {panelUnitsPerPixel} (line 290)");
            }

            return panelUnitsPerPixel;
        }

        {
            float panelUnitsPerPixelResult = 1080f / Mathf.Max(1, Screen.height);
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.PanelUnitsPerPixel:291", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.PanelUnitsPerPixel:291", RuleLog.HotSeconds,
                    $"RearViewController.PanelUnitsPerPixel: returns {panelUnitsPerPixelResult} (line 291)");
            }

            return panelUnitsPerPixelResult;
        }
    }

    private static HudRect PlaceSmall()
    {
        // D-026 / T-G006: the large map hides the minimap; keep the window where it was instead of jumping to the
        // corner fallback
        if (ScreenState.MapOpen() && _lastRect.UnderMinimap)
        {
            HudRect placeSmall = _lastRect;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.PlaceSmall:297", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.PlaceSmall:297", RuleLog.HotSeconds,
                    $"RearViewController.PlaceSmall: returns {placeSmall} (line 297)");
            }

            return placeSmall;
        }

        bool found = TryMinimapEdges(out float right, out float bottom);
        StatusIconPlacement placement = ModSettings.StatusEffects.Value;
        bool icons = Probe.TryStatusIcons(out HudRect iconRect);
        ApplyLayer(placement);
        var anchor = new MinimapAnchor(found ? right : null, found ? bottom : null, ModSettings.MinimapGap.Value,
            ModSettings.ScreenMargin.Value);
        HudRect r = SmallCameraLayout.Place(new ScreenSize(Screen.width, Screen.height), ModSettings.SmallHeight.Value,
            anchor,
            ModSettings.SmallOffsetX.Value, ModSettings.SmallOffsetY.Value, icons ? iconRect : null, placement);
        if (!r.SameAs(_lastRect))
        {
            ModLog.Verbose("Controller: small window " + _lastRect + " -> " + r +
                           (found
                               ? " (minimap right " + right.ToString("F0") + " px, bottom " + bottom.ToString("F0") +
                                 " px)"
                               : "")
                           + ", status icons " +
                           (icons
                               ? iconRect.Width.ToString("F0") + "x" + iconRect.Height.ToString("F0") + " px at (" +
                                 iconRect.X.ToString("F0") + ", " + iconRect.Y.ToString("F0") + ")"
                               : "none") + ", placement " + placement);
            ModLog.Check("Controller: small window width", r.Width,
                Mathf.Round(SmallCameraLayout.ClampHeight(ModSettings.SmallHeight.Value) * 16f / 9f), 0.5, "px");
            _lastRect = r;
        }

        {
            HudRect placeSmallResult = r;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.PlaceSmall:312", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.PlaceSmall:312", RuleLog.HotSeconds,
                    $"RearViewController.PlaceSmall: returns {placeSmallResult} (line 312)");
            }

            return placeSmallResult;
        }
    }

    /// 2.0.0: the panel is KydlCore's ONE panel, shared with the KY hub and every mod window. While one of them is open
    /// the panel must stay over the HUD (a hub under the status icons would be unusable); the "Behind" order comes back
    /// when they are closed. Expected outcome: true = a Core window is open.
    private static bool CoreWindowOpen()
    {
        bool coreWindowOpen = KyUi.AnyOpen || KyHub.IsOpen;
        if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.CoreWindowOpen", RuleLog.HotSeconds))
        {
            ModLog.Every("RearViewController.CoreWindowOpen", RuleLog.HotSeconds,
                $"RearViewController.CoreWindowOpen: returns {coreWindowOpen} (ui={KyUi.AnyOpen}, hub={KyHub.IsOpen})");
        }

        return coreWindowOpen;
    }

    /// Called every frame (also while the rear view is off): puts the panel over the HUD the moment a Core window
    /// opens.
    private static void KeepCoreWindowsOnTop()
    {
        bool open = CoreWindowOpen();
        if (open == _coreOpenLast)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.KeepCoreWindowsOnTop:325", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.KeepCoreWindowsOnTop:325", RuleLog.HotSeconds,
                    $"RearViewController.KeepCoreWindowsOnTop: returns (line 325) - when open == _coreOpenLast: " +
                    $"open={open}, _coreOpenLast={_coreOpenLast}");
            }

            return;
        }

        _coreOpenLast = open;
        if (open && UiKit.Settings != null && _panelOrder != PanelOrderAboveHud)
        {
            ModLog.Verbose("Controller: a KydlCore window opened - panel sorting order " + _panelOrder + " -> " +
                           PanelOrderAboveHud);
            UiKit.Settings.sortingOrder = PanelOrderAboveHud;
            _panelOrder = PanelOrderAboveHud;
        }
    }

    /// Behind (D-037): the Kydl panel is sorted just under the HUD canvas so the status icons draw over the picture (UI
    /// Toolkit panels and Screen Space - Overlay canvases share one sorting order, SortOrderProbe). Under / OnTop: over
    /// every game canvas.
    private static void ApplyLayer(StatusIconPlacement placement)
    {
        int wanted = PanelOrderAboveHud;
        if (placement == StatusIconPlacement.Behind && !CoreWindowOpen())
        {
            if (Probe.TryHudCanvasOrder(out int hudOrder))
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
        }

        if (wanted == _panelOrder || UiKit.Settings == null)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.ApplyLayer:349", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.ApplyLayer:349", RuleLog.HotSeconds,
                    $"RearViewController.ApplyLayer: returns (line 349) - inputs (placement={placement})");
            }

            return;
        }

        ModLog.Verbose("Controller: panel sorting order " + _panelOrder + " -> " + wanted + " (StatusEffects " +
                       placement + ")");
        UiKit.Settings.sortingOrder = wanted;
        _panelOrder = wanted;
    }

    /// The small minimap's right and bottom edge in screen pixels from the top-left. Expected outcome: whether a
    /// visible minimap was found.
    internal static bool TryMinimapEdges(out float right, out float bottom)
    {
        right = 0f;
        bottom = 0f;
        Minimap map = Minimap.instance;
        if (map != _map)
        {
            _map = map;
            _mapRect = null;
            _mapCanvas = null;
            if (map != null)
            {
                _mapRect = map.m_mapImageSmall != null ? map.m_mapImageSmall.rectTransform :
                    map.m_smallRoot != null ? map.m_smallRoot.transform as RectTransform : null;
                _mapCanvas = _mapRect != null ? _mapRect.GetComponentInParent<Canvas>() : null;
                ModLog.Verbose("Controller: minimap " + (_mapRect != null ? _mapRect.name : "rect not found") +
                               ", canvas " +
                               (_mapCanvas != null ? _mapCanvas.name + " " + _mapCanvas.renderMode : "none"));
            }
        }

        if (_mapRect == null || !_mapRect.gameObject.activeInHierarchy)
        {
            bool tryMinimapEdges = _mapRect != null && _mapRect.gameObject.activeInHierarchy;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.TryMinimapEdges:372", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.TryMinimapEdges:372", RuleLog.HotSeconds,
                    $"RearViewController.TryMinimapEdges: returns {tryMinimapEdges} (line 372)");
            }

            return tryMinimapEdges;
        }

        Camera cam = _mapCanvas != null && _mapCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? _mapCanvas.worldCamera
            : null;
        _mapRect.GetWorldCorners(Corners); // 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right
        Vector2 br = RectTransformUtility.WorldToScreenPoint(cam, Corners[3]);
        right = br.x;
        bottom = Screen.height - br.y;
        {
            bool tryMinimapEdgesResult = right > 0f && bottom > 0f;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.TryMinimapEdges:378", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewController.TryMinimapEdges:378", RuleLog.HotSeconds,
                    $"RearViewController.TryMinimapEdges: returns {tryMinimapEdgesResult} (line 378)");
            }

            return tryMinimapEdgesResult;
        }
    }

    // The configured key is read through KydlCore's KyKey; a backup key (the configured one was taken) through ZInput.
    private static bool Held(KyKey bind, KeyCode active)
    {
        bool heldResult = active == bind.Setting.Value.MainKey ? bind.Held() : KeyHeld(active);
        if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.Held", RuleLog.HotSeconds))
        {
            ModLog.Every("RearViewController.Held", RuleLog.HotSeconds,
                $"RearViewController.Held: returns {heldResult} (active={active})");
        }

        return heldResult;
    }

    private static bool Pressed(KyKey bind, KeyCode active)
    {
        bool pressedResult = active == bind.Setting.Value.MainKey ? bind.Pressed() : KeyPressed(active);
        if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.Pressed", RuleLog.HotSeconds))
        {
            ModLog.Every("RearViewController.Pressed", RuleLog.HotSeconds,
                $"RearViewController.Pressed: returns {pressedResult} (active={active})");
        }

        return pressedResult;
    }

    private static bool KeyHeld(KeyCode key)
    {
        bool keyHeld = key != KeyCode.None && ZInput.GetKey(key);
        if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.KeyHeld", RuleLog.HotSeconds))
        {
            ModLog.Every("RearViewController.KeyHeld", RuleLog.HotSeconds,
                $"RearViewController.KeyHeld: returns {keyHeld} (key={key})");
        }

        return keyHeld;
    }

    private static bool KeyPressed(KeyCode key)
    {
        bool keyPressed = key != KeyCode.None && ZInput.GetKeyDown(key);
        if (RuleLog.IsOn() && ModLog.IsDue("RearViewController.KeyPressed", RuleLog.HotSeconds))
        {
            ModLog.Every("RearViewController.KeyPressed", RuleLog.HotSeconds,
                $"RearViewController.KeyPressed: returns {keyPressed} (key={key})");
        }

        return keyPressed;
    }
}
