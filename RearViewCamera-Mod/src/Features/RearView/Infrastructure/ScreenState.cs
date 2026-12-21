// ScreenState.cs - Which game screen is open right now, for the rear view (D-026 large map, D-036 hide-and-re

using RearViewCamera.Core;

namespace RearViewCamera.Game;

/// <summary>
///     Which game screen is open right now, for the rear view (D-026 large map, D-036 hide-and-restore screens). Only
///     reads static game state; returns names so the controller can log what changed.
/// </summary>
internal static class ScreenState
{
    private const float LoadingAlphaVisible = 0.01f;

    /// Single player paused (escape menu). On a server Esc does not pause, so this stays false there (D-029).
    internal static bool Paused()
    {
        bool paused = global::Game.IsPaused(); // global:: - this namespace is RearViewCamera.Game
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ScreenState.Paused", RuleLog.HotSeconds, $"ScreenState.Paused: returns {paused}");
        }

        return paused;
    }

    /// The large map (not the minimap) is open.
    internal static bool MapOpen()
    {
        Minimap m = Minimap.instance;
        bool mapOpen = m != null && m.m_mode == Minimap.MapMode.Large;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ScreenState.MapOpen", RuleLog.HotSeconds, $"ScreenState.MapOpen: returns {mapOpen}");
        }

        return mapOpen;
    }

    /// Name of the open screen that hides the rear view (inventory incl. crafting / containers, escape menu, teleport,
    /// loading screen, HUD hidden with Ctrl+F3 - D-029), or null when none is open. Hidden = camera released, nothing
    /// rendered.
    internal static string HidingScreen(Player player)
    {
        string screen = null;
        if (Hud.IsUserHidden())
        {
            screen = "HUD hidden";
        }
        else if (InventoryGui.IsVisible())
        {
            screen = "inventory";
        }
        else if (Menu.IsVisible())
        {
            screen = "menu";
        }
        else if (player != null && player.IsTeleporting())
        {
            screen = "teleport";
        }
        else if (LoadingScreenShown(Hud.instance))
        {
            screen = "loading screen";
        }
        else
        {
            // no other case: the value set above stays
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("ScreenState.HidingScreen", RuleLog.HotSeconds,
                $"ScreenState.HidingScreen: returns {screen ?? "null"} (player={player})");
        }

        return screen;
    }

    private static bool LoadingScreenShown(Hud hud)
    {
        bool shown = hud != null && hud.m_loadingScreen != null && hud.m_loadingScreen.gameObject.activeInHierarchy &&
                     hud.m_loadingScreen.alpha > LoadingAlphaVisible;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ScreenState.LoadingScreenShown", RuleLog.HotSeconds,
                $"ScreenState.LoadingScreenShown: returns {shown}");
        }

        return shown;
    }
}
