using RearViewCamera.Core;
using KydlCore.Common;
namespace RearViewCamera.Game;

/// <summary>
/// Which game screen is open right now, for the rear view (D-026 large map, D-036 hide-and-restore screens). Only reads static
/// game state; returns names so the controller can log what changed.
/// </summary>
internal static class ScreenState
{
    /// Single player paused (escape menu). On a server Esc does not pause, so this stays false there (D-029).
    internal static bool Paused()
    {
        { var returnedAt15 = global::Game.IsPaused(); if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.Paused:15", 2d)) ModLog.Every("ScreenState.Paused:15", 2d, $"ScreenState.Paused: returns {returnedAt15} (line 15)"); return returnedAt15; }   // global:: - this namespace is RearViewCamera.Game
    }

    /// The large map (not the minimap) is open.
    internal static bool MapOpen()
    {
        Minimap m = Minimap.instance;
        { var returnedAt23 = m != null && m.m_mode == Minimap.MapMode.Large; if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.MapOpen:23", 2d)) ModLog.Every("ScreenState.MapOpen:23", 2d, $"ScreenState.MapOpen: returns {returnedAt23} (line 23)"); return returnedAt23; }
    }

    /// Name of the open screen that hides the rear view (inventory incl. crafting / containers, escape menu, teleport, loading
    /// screen, HUD hidden with Ctrl+F3 - D-029), or null when none is open. Hidden = camera released, nothing rendered.
    internal static string HidingScreen(Player player)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen", 2d)) ModLog.Every("ScreenState.HidingScreen", 2d, $"ScreenState.HidingScreen(player={player})");
        if (Hud.IsUserHidden()) { if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:31", 2d)) ModLog.Every("ScreenState.HidingScreen:31", 2d, $"ScreenState.HidingScreen: returns \"HUD hidden\" (line 31) - inputs (player={player})"); return "HUD hidden"; }
        if (InventoryGui.IsVisible()) { if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:32", 2d)) ModLog.Every("ScreenState.HidingScreen:32", 2d, $"ScreenState.HidingScreen: returns \"inventory\" (line 32) - inputs (player={player})"); return "inventory"; }
        if (Menu.IsVisible()) { if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:33", 2d)) ModLog.Every("ScreenState.HidingScreen:33", 2d, $"ScreenState.HidingScreen: returns \"menu\" (line 33) - inputs (player={player})"); return "menu"; }
        if (player != null && player.IsTeleporting()) { if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:34", 2d)) ModLog.Every("ScreenState.HidingScreen:34", 2d, $"ScreenState.HidingScreen: returns \"teleport\" (line 34) - inputs (player={player})"); return "teleport"; }
        Hud hud = Hud.instance;
        if (hud != null && hud.m_loadingScreen != null && hud.m_loadingScreen.gameObject.activeInHierarchy && hud.m_loadingScreen.alpha > 0.01f)
            { if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:37", 2d)) ModLog.Every("ScreenState.HidingScreen:37", 2d, $"ScreenState.HidingScreen: returns \"loading screen\" (line 37) - inputs (player={player})"); return "loading screen"; }
        { if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:38", 2d)) ModLog.Every("ScreenState.HidingScreen:38", 2d, $"ScreenState.HidingScreen: returns null (line 38) - inputs (player={player})"); return null; }
    }
}
