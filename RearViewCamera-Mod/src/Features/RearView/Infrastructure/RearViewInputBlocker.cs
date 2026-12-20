// RearViewInputBlocker.cs - Finds out whether the keyboard belongs to a text-entry window, so typing an N or J never s

using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using KydlCore.Common;
using RearViewCamera.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RearViewCamera.Game;

/// <summary>Why the rear-view keys are ignored right now (D-012).</summary>
internal enum BlockReason
{
    None,
    Chat,
    Console,
    ConfigurationManager,
    TextField
}

/// <summary>
///     Finds out whether the keyboard belongs to a text-entry window, so typing an N or J never switches the rear view
///     (ported from the old RVC, D-012: no warning box). Chat and console through the game API; Configuration Manager
///     through reflection, because it is another mod that may or may not be installed; any focused uGUI / TextMeshPro
///     input field (signs, other mods' text boxes).
/// </summary>
internal sealed class RearViewInputBlocker
{
    private const BindingFlags InstanceAny = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private static readonly string[] ConfigWindowMembers =
        { "DisplayingWindow", "IsWindowFullscreen", "IsWindowVisible" };

    private object _configManager;
    private bool _configManagerResolved;
    private PropertyInfo _configWindowProperty;

    /// Expected outcome: returns the reason the keys are blocked now (None = free).
    internal BlockReason Current()
    {
        if (Chat.instance != null && Chat.instance.HasFocus())
        {
            BlockReason currentResult = BlockReason.Chat;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:40", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewInputBlocker.Current:40", RuleLog.HotSeconds,
                    $"RearViewInputBlocker.Current: returns {currentResult} (line 40)");
            }

            return currentResult;
        }

        if (Console.IsVisible())
        {
            BlockReason currentValue = BlockReason.Console;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:41", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewInputBlocker.Current:41", RuleLog.HotSeconds,
                    $"RearViewInputBlocker.Current: returns {currentValue} (line 41)");
            }

            return currentValue;
        }

        if (IsConfigManagerOpen())
        {
            BlockReason current2 = BlockReason.ConfigurationManager;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:42", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewInputBlocker.Current:42", RuleLog.HotSeconds,
                    $"RearViewInputBlocker.Current: returns {current2} (line 42)");
            }

            return current2;
        }

        if (IsTextFieldFocused())
        {
            BlockReason current3 = BlockReason.TextField;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:43", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewInputBlocker.Current:43", RuleLog.HotSeconds,
                    $"RearViewInputBlocker.Current: returns {current3} (line 43)");
            }

            return current3;
        }

        {
            BlockReason current4 = BlockReason.None;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:44", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewInputBlocker.Current:44", RuleLog.HotSeconds,
                    $"RearViewInputBlocker.Current: returns {current4} (line 44)");
            }

            return current4;
        }
    }

    /// Keys that OPEN chat (Enter), the console (F5, /) or Configuration Manager (F2): on that frame the window does
    /// not report focus yet, so a binding on the same key would otherwise switch the rear view. Expected outcome:
    /// whether one went down this frame.
    internal static bool UiOpeningKeyPressed()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.UiOpeningKeyPressed", RuleLog.HotSeconds))
        {
            ModLog.Every("RearViewInputBlocker.UiOpeningKeyPressed", RuleLog.HotSeconds,
                $"RearViewInputBlocker.UiOpeningKeyPressed() - enter={Input.GetKeyDown(KeyCode.Return)}, " +
                $"F2={Input.GetKeyDown(KeyCode.F2)}");
        }

        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.F5)
               || Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.F2);
    }

    private bool IsConfigManagerOpen()
    {
        ResolveConfigManager();
        if (_configManager == null || _configWindowProperty == null)
        {
            bool isConfigManagerOpen = _configManager != null && _configWindowProperty != null;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.IsConfigManagerOpen:59", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewInputBlocker.IsConfigManagerOpen:59", RuleLog.HotSeconds,
                    $"RearViewInputBlocker.IsConfigManagerOpen: returns {isConfigManagerOpen} (line 59)");
            }

            return isConfigManagerOpen;
        }

        try
        {
            object value = _configWindowProperty.GetValue(_configManager, null);
            {
                bool isConfigManagerOpenResult = value is bool open && open;
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.IsConfigManagerOpen:63", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewInputBlocker.IsConfigManagerOpen:63", RuleLog.HotSeconds,
                        $"RearViewInputBlocker.IsConfigManagerOpen: returns {isConfigManagerOpenResult} (line 63)");
                }

                return isConfigManagerOpenResult;
            }
        }
        catch (TargetInvocationException e)
        {
            ModLog.Warn("InputBlocker: reading " + _configManager.GetType().FullName + "." +
                        _configWindowProperty.Name + " failed, no longer checked: " + e.InnerException?.Message);
            _configWindowProperty = null;
            {
                bool isConfigManagerOpenValue = _configWindowProperty != null;
                if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.IsConfigManagerOpen:69", RuleLog.HotSeconds))
                {
                    ModLog.Every("RearViewInputBlocker.IsConfigManagerOpen:69", RuleLog.HotSeconds,
                        $"RearViewInputBlocker.IsConfigManagerOpen: returns {isConfigManagerOpenValue} (line 69)");
                }

                return isConfigManagerOpenValue;
            }
        }
    }

    /// Once per session: the first loaded plugin whose type name contains "ConfigurationManager" and that has a bool
    /// window property.
    private void ResolveConfigManager()
    {
        if (_configManagerResolved)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.ResolveConfigManager:76", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewInputBlocker.ResolveConfigManager:76", RuleLog.HotSeconds,
                    $"RearViewInputBlocker.ResolveConfigManager: returns (line 76) - when _configManagerResolved: " +
                    $"_configManagerResolved={_configManagerResolved}");
            }

            return;
        }

        _configManagerResolved = true;
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            if (info == null || info.Instance == null)
            {
                continue;
            }

            Type type = info.Instance.GetType();
            string name = type.FullName ?? type.Name;
            if (name.IndexOf("ConfigurationManager", StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            foreach (string member in ConfigWindowMembers)
            {
                PropertyInfo p = type.GetProperty(member, InstanceAny);
                if (p == null || p.PropertyType != typeof(bool) || p.GetIndexParameters().Length != 0)
                {
                    continue;
                }

                _configManager = info.Instance;
                _configWindowProperty = p;
                ModLog.Verbose("InputBlocker: Configuration Manager found (" + name + "." + member + ", plugin " +
                               info.Metadata.GUID + ")");
                return;
            }

            ModLog.Verbose("InputBlocker: " + name + " looks like a configuration manager but has none of " +
                           string.Join("/", ConfigWindowMembers));
        }

        ModLog.Verbose("InputBlocker: no Configuration Manager loaded (" + Chainloader.PluginInfos.Count +
                       " plugins checked)");
    }

    private static bool IsTextFieldFocused()
    {
        EventSystem es = EventSystem.current;
        GameObject selected = es != null ? es.currentSelectedGameObject : null;
        bool focused = false;
        if (selected != null && selected.TryGetComponent(out InputField field))
        {
            focused = field.isFocused;
        }
        else if (selected != null && selected.TryGetComponent(out TMP_InputField tmp))
        {
            focused = tmp.isFocused;
        }

        {
            bool isTextFieldFocused = focused;
            if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.IsTextFieldFocused:106", RuleLog.HotSeconds))
            {
                ModLog.Every("RearViewInputBlocker.IsTextFieldFocused:106", RuleLog.HotSeconds,
                    $"RearViewInputBlocker.IsTextFieldFocused: returns {isTextFieldFocused} (line 106)");
            }

            return isTextFieldFocused;
        }
    }
}
