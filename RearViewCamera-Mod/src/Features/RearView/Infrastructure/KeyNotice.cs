// KeyNotice.cs - The short note on the left when a rear-view key does nothing

using KydlCore.Common;
using KydlCore.Ui;
using RearViewCamera.Core;
using RearViewCamera.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace RearViewCamera;

/// <summary>
///     User 2026-10-26: a rear-view key that does nothing (switched off for the session, or key + backup taken) shows a
///     note on the left for NoticeSeconds; it hides itself afterwards. Only the player's own configured keys count, and
///     only in a world.
/// </summary>
internal static class KeyNotice
{
    private static RearViewNoticeView _notice;
    private static float _noticeUntil;

    /// Every frame. <paramref name="sessionDisabled" />
    /// = the rear view is switched off for this session.
    internal static void Tick(bool sessionDisabled)
    {
        if (_notice != null && _noticeUntil > 0f && Time.unscaledTime >= _noticeUntil)
        {
            _notice.Hide();
            _noticeUntil = 0f;
        }

        KeyCode pressed = Player.m_localPlayer != null && ModSettings.On ? PressedKey() : KeyCode.None;
        if (pressed != KeyCode.None)
        {
            string text = sessionDisabled
                ? Loc.T("rearviewcamera_notice_session_off")
                : RearViewController.KeyUse.NoticeFor(pressed);
            if (text != null)
            {
                Show(pressed, text);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyNotice.Tick", RuleLog.HotSeconds,
                $"KeyNotice.Tick: pressed={pressed}, session disabled={sessionDisabled}");
        }
    }

    /// The configured key that went down this frame (None = neither).
    private static KeyCode PressedKey()
    {
        KeyCode pressed = KeyCode.None;
        if (ModSettings.SmallKeyBind.Pressed())
        {
            pressed = ModSettings.SmallCameraKey.Value.MainKey;
        }
        else if (ModSettings.FullKeyBind.Pressed())
        {
            pressed = ModSettings.FullScreenKey.Value.MainKey;
        }
        else
        {
            // no other case: the value set above stays
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyNotice.PressedKey", RuleLog.HotSeconds, $"KeyNotice.PressedKey: returns {pressed}");
        }

        return pressed;
    }

    private static void Show(KeyCode pressed, string text)
    {
        if (_notice == null || _notice.Element.panel == null)
        {
            VisualElement root = UiKit.Root;
            if (root == null)
            {
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("KeyNotice.Show", RuleLog.HotSeconds,
                        $"KeyNotice.Show: no panel root yet (pressed={pressed})");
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
}
