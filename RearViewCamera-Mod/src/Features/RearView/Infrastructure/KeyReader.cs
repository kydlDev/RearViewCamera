// KeyReader.cs - Reads one rear-view key: through KyKey, or through ZInput for a backup key

using KydlCore.Common;
using RearViewCamera.Core;
using UnityEngine;

namespace RearViewCamera;

/// <summary>
///     The configured key is read through KydlCore's KyKey; a backup key (the configured one was taken) through ZInput.
/// </summary>
internal static class KeyReader
{
    /// Expected outcome: whether the key in use is held this frame.
    internal static bool Held(KyKey bind, KeyCode active)
    {
        bool held = active == bind.Setting.Value.MainKey ? bind.Held() : KeyHeld(active);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyReader.Held", RuleLog.HotSeconds, $"KeyReader.Held: returns {held} (active={active})");
        }

        return held;
    }

    /// Expected outcome: whether the key in use went down this frame.
    internal static bool Pressed(KyKey bind, KeyCode active)
    {
        bool pressed = active == bind.Setting.Value.MainKey ? bind.Pressed() : KeyPressed(active);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyReader.Pressed", RuleLog.HotSeconds,
                $"KeyReader.Pressed: returns {pressed} (active={active})");
        }

        return pressed;
    }

    private static bool KeyHeld(KeyCode key)
    {
        bool keyHeld = key != KeyCode.None && ZInput.GetKey(key);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyReader.KeyHeld", RuleLog.HotSeconds,
                $"KeyReader.KeyHeld: returns {keyHeld} (key={key})");
        }

        return keyHeld;
    }

    private static bool KeyPressed(KeyCode key)
    {
        bool keyPressed = key != KeyCode.None && ZInput.GetKeyDown(key);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyReader.KeyPressed", RuleLog.HotSeconds,
                $"KeyReader.KeyPressed: returns {keyPressed} (key={key})");
        }

        return keyPressed;
    }
}
