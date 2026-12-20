// UiText.cs - Player-facing text of the mod, English only (user rule: no other languages)

using System.Collections.Generic;

namespace RearViewCamera.Ui;

/// <summary>
///     Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in
///     Plugin.Awake through KydlCore.Common.Loc) and the Unity preview (English). Every key starts with
///     "rearviewcamera_" so it never clashes with another mod.
/// </summary>
internal static class UiText
{
    internal static readonly Dictionary<string, string> En = new()
    {
        // the rear view has no menu (D-018) and no warning box (D-012); these are one-line game messages
        { "rearviewcamera_msg_stepdown", "Rear view: an error happened, now running with {0}." },
        {
            "rearviewcamera_msg_key_backup",
            "Rear view: {0} is also used by {1}. Using {2} this session - set a free key in the config ({3})."
        },
        {
            "rearviewcamera_msg_key_off",
            "Rear view: {0} is used by {1} and {2} is used by {3}. This rear view is off until you set a free key in " +
            "the config ({4})."
        },
        {
            "rearviewcamera_notice_session_off",
            "Rear view is switched off until you restart the game: it ran into repeated errors (details in the " +
            "BepInEx log)."
        },
        {
            "rearviewcamera_notice_key_off",
            "Rear view: {0} does nothing - it is used by {1}, and the backup key {2} is used by {3}. Set a free key " +
            "in the config ({4})."
        },
        {
            "rearviewcamera_msg_off",
            "Rear view: switched off for this session after repeated errors (see the BepInEx log)."
        }
    };


    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
