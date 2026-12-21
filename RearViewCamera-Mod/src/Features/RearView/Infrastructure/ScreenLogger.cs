// ScreenLogger.cs - Logs when the open screen (inventory, map, ...) changes

using KydlCore.Common;
using RearViewCamera.Core;

namespace RearViewCamera;

/// <summary>Writes one debug line whenever the screen that hides or limits the rear view changes.</summary>
internal static class ScreenLogger
{
    private static string _lastScreen = "";

    /// Logs when the open screen changes.
    internal static void Log(string hiding, bool mapOpen)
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
            RuleLog.Every("ScreenLogger.Log", RuleLog.HotSeconds,
                $"ScreenLogger.Log: screen '{screen}' (hiding={hiding ?? "none"}, map={mapOpen})");
        }
    }
}
