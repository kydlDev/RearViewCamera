// ScreenState.cs - Which game screen is open right now, for the rear view (D-026 large map, D-036 hide-and-re

using KydlCore.Common;
using RearViewCamera.Core;

namespace RearViewCamera.Game;

/// <summary>
///     Which game screen is open right now, for the rear view (D-026 large map, D-036 hide-and-restore screens). Only
///     reads static game state; returns names so the controller can log what changed.
/// </summary>
internal static class ScreenState
{
    /// Single player paused (escape menu). On a server Esc does not pause, so this stays false there (D-029).
    internal static bool Paused()
    {
        {
            bool pausedResult = global::Game.IsPaused();
            if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.Paused:15", RuleLog.HotSeconds))
            {
                ModLog.Every("ScreenState.Paused:15", RuleLog.HotSeconds,
                    $"ScreenState.Paused: returns {pausedResult} (line 15)");
            }

            return pausedResult;
        } // global:: - this namespace is RearViewCamera.Game
    }

    /// The large map (not the minimap) is open.
    internal static bool MapOpen()
    {
        Minimap m = Minimap.instance;
        {
            bool mapOpen = m != null && m.m_mode == Minimap.MapMode.Large;
            if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.MapOpen:23", RuleLog.HotSeconds))
            {
                ModLog.Every("ScreenState.MapOpen:23", RuleLog.HotSeconds,
                    $"ScreenState.MapOpen: returns {mapOpen} (line 23)");
            }

            return mapOpen;
        }
    }

    /// Name of the open screen that hides the rear view (inventory incl. crafting / containers, escape menu, teleport,
    /// loading screen, HUD hidden with Ctrl+F3 - D-029), or null when none is open. Hidden = camera released, nothing
    /// rendered.
    internal static string HidingScreen(Player player)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen", RuleLog.HotSeconds))
        {
            ModLog.Every("ScreenState.HidingScreen", RuleLog.HotSeconds, $"ScreenState.HidingScreen(player={player})");
        }

        if (Hud.IsUserHidden())
        {
            if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:31", RuleLog.HotSeconds))
            {
                ModLog.Every("ScreenState.HidingScreen:31", RuleLog.HotSeconds,
                    $"ScreenState.HidingScreen: returns \"HUD hidden\" (line 31) - inputs (player={player})");
            }

            return "HUD hidden";
        }

        if (InventoryGui.IsVisible())
        {
            if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:32", RuleLog.HotSeconds))
            {
                ModLog.Every("ScreenState.HidingScreen:32", RuleLog.HotSeconds,
                    $"ScreenState.HidingScreen: returns \"inventory\" (line 32) - inputs (player={player})");
            }

            return "inventory";
        }

        if (Menu.IsVisible())
        {
            if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:33", RuleLog.HotSeconds))
            {
                ModLog.Every("ScreenState.HidingScreen:33", RuleLog.HotSeconds,
                    $"ScreenState.HidingScreen: returns \"menu\" (line 33) - inputs (player={player})");
            }

            return "menu";
        }

        if (player != null && player.IsTeleporting())
        {
            if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:34", RuleLog.HotSeconds))
            {
                ModLog.Every("ScreenState.HidingScreen:34", RuleLog.HotSeconds,
                    $"ScreenState.HidingScreen: returns \"teleport\" (line 34) - inputs (player={player})");
            }

            return "teleport";
        }

        Hud hud = Hud.instance;
        if (hud != null && hud.m_loadingScreen != null && hud.m_loadingScreen.gameObject.activeInHierarchy &&
            hud.m_loadingScreen.alpha > 0.01f)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:37", RuleLog.HotSeconds))
            {
                ModLog.Every("ScreenState.HidingScreen:37", RuleLog.HotSeconds,
                    $"ScreenState.HidingScreen: returns \"loading screen\" (line 37) - inputs (player={player})");
            }

            return "loading screen";
        }

        {
            if (RuleLog.IsOn() && ModLog.IsDue("ScreenState.HidingScreen:38", RuleLog.HotSeconds))
            {
                ModLog.Every("ScreenState.HidingScreen:38", RuleLog.HotSeconds,
                    $"ScreenState.HidingScreen: returns null (line 38) - inputs (player={player})");
            }

            return null;
        }
    }
}
