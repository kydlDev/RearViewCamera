// ModSettings.cs - All settings in one place (user rule, every mod): * PLAYER CONFIG (BepInEx entries below,

using System.Collections;
using System.Reflection;
using BepInEx.Configuration;
using KydlCore.Common;
using RearViewCamera.Core;
using RearViewCamera.Logic;
using UnityEngine;

namespace RearViewCamera;

/// <summary>
///     All settings in one place (user rule, every mod):
///     * PLAYER CONFIG (BepInEx entries below, bound once from Plugin.Awake): only what a player should change. Clear
///     descriptions, ranges, drop-downs (enums). Descriptions never mention older versions, old names or old values.
///     (D-016)
///     * DEV-ONLY values (Tunable fields below): fixed values chosen by the user, NOT in the player's file. The user's
///     KydlTools mod (F7) finds every static Tunable here by itself and lets the user change it in game - nothing to
///     register. When the user settles a value in game, it becomes the new fixed value / default here.
/// </summary>
internal static class ModSettings
{
    // --- dev-only fixed values (Tunables): not in the config file, KydlTools changes them for testing
    // ----------------------------------- Starting values picked by Claude-Agent-1 (render 1:1 for the small view); the
    // user settles them in game. Near / far clip, HDR, rendering path, depth textures, culling are copied from the game
    // camera (T-008, user: "settings only"), so they are no Tunables.
    public static readonly Tunable<float> SmallRenderScale = new("Rendering", "SmallRenderScale", 1f, 0.25f, 1f,
        "Render-texture size of the small camera as a fraction of its on-screen size (1 = one rendered pixel per " +
        "screen pixel).");

    public static readonly Tunable<int> FullScreenMaxHeight = new("Rendering", "FullScreenMaxHeight",
        FullScreenSize.DefaultMaxHeight, 360, 2160,
        "Highest render height of the full-screen view, pixels (user: 1080p, upscaled to the display); never above " +
        "the screen height.");

    public static readonly Tunable<float> LiftClearance = new("Camera", "LiftClearance", 0.5f, 0f, 2f,
        "R7: how far above an animal's back the rear camera goes when the animal is between player and camera, " +
        "metres.");

    public static readonly Tunable<float> LiftMax = new("Camera", "LiftMax", 3f, 0.5f, 6f,
        "R7: highest the rear camera is lifted over an animal, metres.");

    public static readonly Tunable<float> LiftLookAhead = new("Camera", "LiftLookAhead", 8f, 2f, 30f,
        "R7: the lifted camera tilts down to aim at eye height this far behind the player, metres.");

    public static readonly Tunable<float> LiftSpeed = new("Camera", "LiftSpeed", 4f, 0.5f, 20f,
        "R7: how fast the camera moves up / down when an animal comes or goes, metres per second.");

    public static readonly Tunable<float> LiftProbeRadius = new("Camera", "LiftProbeRadius", 0.3f, 0.05f, 1f,
        "R7: radius of the check for animals between the eyes and the camera, metres.");

    public static readonly Tunable<float> MinimapGap = new("Layout", "MinimapGap", 10f, 0f, 60f,
        "Space between the bottom of the minimap and the small camera, screen pixels.");

    public static readonly Tunable<float> ScreenMargin = new("Layout", "ScreenMargin", 20f, 0f, 100f,
        "Distance of the small camera to the top / right screen edge when the minimap is hidden or not found, screen " +
        "pixels.");

    public static readonly Tunable<float> BorderWidth = new("Layout", "BorderWidth", 2f, 0f, 8f,
        "Gold-brown frame around the small camera, screen pixels (0 = no frame).");

    public static readonly Tunable<float> NoticeSeconds = new("Layout", "NoticeSeconds", 5f, 1f, 15f,
        "How long the note on the left stays when a rear-view key does nothing (user: 5 s), seconds.");

    public static readonly Tunable<int> FakeError = new("Debug", "FakeError", 0, 0, 1,
        "Test of the error safety net (R4): 1 = while the rear view is shown, throw a fake error every 2 s (each one " +
        "steps down: no colour grading, plain camera, off for the session). Set back to 0 afterwards.");

    public static readonly Tunable<float> DiagnosticSeconds = new("Debug", "DiagnosticSeconds", 3f, 1f, 30f,
        "How often the per-frame diagnostic line is written while the rear view is shown (debug log on), seconds.");

    // [General]
    internal static ConfigEntry<bool> EnableMod { get; private set; }

    // [Controls]
    internal static ConfigEntry<KeyboardShortcut> SmallCameraKey { get; private set; }
    internal static KyKey SmallKeyBind { get; private set; }
    internal static KyKey FullKeyBind { get; private set; }
    internal static ConfigEntry<SmallCameraMode> SmallCameraKeyMode { get; private set; }
    internal static ConfigEntry<KeyboardShortcut> FullScreenKey { get; private set; }

    /// Gamepad combos (KydlCore D-177): hold LT + LB and press a face button. "None" = off.
    internal static KyPadCombo SmallCameraPad { get; private set; }

    internal static KyPadCombo FullScreenPad { get; private set; }

    // [SmallCamera]
    internal static ConfigEntry<int> SmallHeight { get; private set; }
    internal static ConfigEntry<int> SmallOffsetX { get; private set; }
    internal static ConfigEntry<int> SmallOffsetY { get; private set; }

    internal static ConfigEntry<StatusIconPlacement> StatusEffects { get; private set; }

    // [Camera]
    internal static ConfigEntry<float> CameraDistance { get; private set; }
    internal static ConfigEntry<float> CameraHeight { get; private set; }
    internal static ConfigEntry<float> FieldOfView { get; private set; }
    internal static ConfigEntry<int> UpdateFps { get; private set; }

    internal static ConfigEntry<bool> MirrorImage { get; private set; }

    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// Is the mod switched on ([General] Enable Mod)? Off = inert: nothing shown, camera released.
    public static bool On => EnableMod == null || EnableMod.Value;

    /// The value the player had in an entry that moved (still in the file as an orphan before DropRemoved deletes it):
    /// the first of the given (section, key, section, key, ...) pairs that holds a bool; true when there is none.
    private static bool Old(ConfigFile c, params string[] sectionAndKey)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Old(c={c})");
        }

        // OrphanedEntries is not a public member of every BepInEx 5 build (ConfigTools.DropRemoved reaches it the same
        // way)
        PropertyInfo orphans = typeof(ConfigFile).GetProperty("OrphanedEntries",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
        for (int i = 0; dict != null && i + 1 < sectionAndKey.Length; i += 2)
        {
            var def = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            bool b;
            if (dict.Contains(def) && bool.TryParse((dict[def] as string ?? "").Trim(), out b))
            {
                {
                    bool oldResult = b;
                    if (RuleLog.IsOn())
                    {
                        ModLog.Verbose($"ModSettings.Old: returns {oldResult} (line 86)");
                    }

                    return oldResult;
                }
            }
        }

        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ModSettings.Old: returns true (line 90) - inputs (c={c})");
            }

            return true;
        }
    }

    /// Expected outcome: every player entry is bound (returns that check).
    public static bool Bind(ConfigFile c)
    {
        string[]
            savedLines =
                ConfigTools.Capture(c); // before the first Bind: every Bind saves the file with what BepInEx parsed

        EnableMod = c.Bind("General", "Enable Mod", Old(c, "General", "Enable mod", "General", "EnableAll"),
            ConfigOrder.First("Switches the whole mod on / off while playing. Off: no rear view is shown."));

        SmallKeyBind = KyKey.Bind(c, "Controls", "SmallCameraKey", new KeyboardShortcut(KeyCode.N),
            "Key for the small rear-view camera under the minimap. None = no small camera.").Context("playing");
        SmallCameraKey = SmallKeyBind.Setting;
        SmallCameraKeyMode = c.Bind("Controls", "SmallCameraKeyMode", SmallCameraMode.Toggle,
            "Toggle: press the key to show the small camera, press again to hide it. Hold: the small camera shows " +
            "only while the key is held.");
        FullKeyBind = KyKey.Bind(c, "Controls", "FullScreenKey", new KeyboardShortcut(KeyCode.J),
                "Hold this key to see behind you on the whole screen. Your character keeps facing forward. None = no " +
                "full-screen view.")
            .Context("playing");
        FullScreenKey = FullKeyBind.Setting;

        SmallCameraPad = KyPadCombo.Bind(c, "Controls", "SmallCameraPad", "JoyLTrigger+JoyLBumper+JoyButtonX",
            "Gamepad combo for the small rear-view camera (same as SmallCameraKey, follows SmallCameraKeyMode)");
        FullScreenPad = KyPadCombo.Bind(c, "Controls", "FullScreenPad", "JoyLTrigger+JoyLBumper+JoyButtonB",
            "Gamepad combo, hold it to see behind you on the whole screen (same as FullScreenKey)");

        SmallHeight = c.Bind("SmallCamera", "Height", SmallCameraLayout.DefaultHeight, new ConfigDescription(
            "Height of the small camera in screen pixels; the width follows at 16:9 (450 = 800x450).",
            new AcceptableValueRange<int>(SmallCameraLayout.MinHeight, SmallCameraLayout.MaxHeight)));
        SmallOffsetX = c.Bind("SmallCamera", "OffsetX", 0, new ConfigDescription(
            "Moves the small camera sideways from its place under the minimap, screen pixels (negative = left, " +
            "positive = right). It always stays on screen.",
            new AcceptableValueRange<int>(-1500, 1500)));
        SmallOffsetY = c.Bind("SmallCamera", "OffsetY", 0, new ConfigDescription(
            "Moves the small camera up or down from its place under the minimap, screen pixels (negative = up, " +
            "positive = down). It always stays on screen.",
            new AcceptableValueRange<int>(-1000, 1000)));

        StatusEffects = c.Bind("SmallCamera", "StatusEffects", StatusIconPlacement.Under,
            "How the small camera treats the status-effect icons under the minimap. Under: it moves down below the " +
            "icons that are showing. "
            + "Behind: it stays in place and the icons are drawn over the camera picture. OnTop: it stays in place " +
            "and covers the icons.");
        CameraDistance = c.Bind("Camera", "DistanceBehind", 0.65f, new ConfigDescription(
            "How far behind your eyes the rear camera sits, metres.", new AcceptableValueRange<float>(0.05f, 3f)));
        CameraHeight = c.Bind("Camera", "HeightOffset", 0f, new ConfigDescription(
            "Raises (positive) or lowers (negative) the rear camera from eye height, metres.",
            new AcceptableValueRange<float>(-1f, 1f)));
        FieldOfView = c.Bind("Camera", "FieldOfView", 75f, new ConfigDescription(
            "Vertical field of view of the rear camera, degrees.", new AcceptableValueRange<float>(40f, 110f)));
        UpdateFps = c.Bind("Camera", "UpdateFPS", 15, new ConfigDescription(
            "How many times per second the rear view is redrawn. Higher = smoother, costs more performance.",
            new AcceptableValueRange<int>(5, 60)));
        MirrorImage = c.Bind("Camera", "MirrorImage", false,
            "Flips the rear view left-right, like a car mirror.");

        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");

        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        EnableMod.SettingChanged += (s, e) => ModLog.Info("Config: Enable Mod = " + EnableMod.Value +
                                                          (EnableMod.Value
                                                              ? ", the mod is on"
                                                              : ", the mod is inert (no rear view)"));
        ModLog.Verbose("Config: bound (Enable Mod " + EnableMod.Value + ", small key " + SmallCameraKey.Value.MainKey +
                       " " + SmallCameraKeyMode.Value
                       + ", full-screen key " + FullScreenKey.Value + ", height " + SmallHeight.Value + " px, offset " +
                       SmallOffsetX.Value + "/" + SmallOffsetY.Value
                       + " px, distance " + CameraDistance.Value + " m, height offset " + CameraHeight.Value +
                       " m, FOV " + FieldOfView.Value + " deg, "
                       + UpdateFps.Value + " fps, mirror " + MirrorImage.Value + ", debug log " + DebugLog.Value + ")");
        return EnableMod != null && SmallCameraKey != null && SmallCameraKeyMode != null && FullScreenKey != null &&
               SmallHeight != null
               && SmallOffsetX != null && SmallOffsetY != null && StatusEffects != null && CameraDistance != null &&
               CameraHeight != null && FieldOfView != null
               && UpdateFps != null && MirrorImage != null && DebugLog != null;
    }
}
