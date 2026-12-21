// RearViewInputBlocker.cs - Finds out whether the keyboard belongs to a text-entry window, so typing an N or J never s

using System;
using System.Linq;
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
    private const BindingFlags InstanceAny = BindingFlags.Public | BindingFlags.Instance;

    private static readonly string[] ConfigWindowMembers =
        { "DisplayingWindow", "IsWindowFullscreen", "IsWindowVisible" };

    private object _configManager;
    private bool _configManagerResolved;
    private PropertyInfo _configWindowProperty;

    /// <summary>Expected outcome: returns the reason the keys are blocked now (None = free).</summary>
    internal BlockReason Current()
    {
        BlockReason reason;
        if (Chat.instance != null && Chat.instance.HasFocus())
        {
            reason = BlockReason.Chat;
        }
        else if (Console.IsVisible())
        {
            reason = BlockReason.Console;
        }
        else if (IsConfigManagerOpen())
        {
            reason = BlockReason.ConfigurationManager;
        }
        else
        {
            reason = IsTextFieldFocused() ? BlockReason.TextField : BlockReason.None;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("RearViewInputBlocker.Current", RuleLog.HotSeconds,
                $"RearViewInputBlocker.Current: returns {reason}");
        }

        return reason;
    }

    /// Keys that OPEN chat (Enter), the console (F5, /) or Configuration Manager (F2): on that frame the window does
    /// not report focus yet, so a binding on the same key would otherwise switch the rear view. Expected outcome:
    /// whether one went down this frame.
    internal static bool UiOpeningKeyPressed()
    {
        bool pressed = AnyKeyDown(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.F5, KeyCode.Slash, KeyCode.F2);
        if (RuleLog.IsOn())
        {
            ModLog.Every("RearViewInputBlocker.UiOpeningKeyPressed", RuleLog.HotSeconds,
                $"RearViewInputBlocker.UiOpeningKeyPressed: returns {pressed}");
        }

        return pressed;
    }

    private static bool AnyKeyDown(params KeyCode[] keys)
    {
        bool any = keys.Any(Input.GetKeyDown);
        if (RuleLog.IsOn())
        {
            ModLog.Every("RearViewInputBlocker.AnyKeyDown", RuleLog.HotSeconds,
                $"RearViewInputBlocker.AnyKeyDown: returns {any} of {keys.Length} key(s)");
        }

        return any;
    }

    private bool IsConfigManagerOpen()
    {
        ResolveConfigManager();
        bool open = false;
        if (_configManager != null && _configWindowProperty != null)
        {
            try
            {
                open = _configWindowProperty.GetValue(_configManager, null) is true;
            }
            catch (TargetInvocationException e)
            {
                ModLog.Warn("InputBlocker: reading " + _configManager.GetType().FullName + "." +
                            _configWindowProperty.Name + " failed, no longer checked: " + e.InnerException?.Message);
                _configWindowProperty = null;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("RearViewInputBlocker.IsConfigManagerOpen", RuleLog.HotSeconds,
                $"RearViewInputBlocker.IsConfigManagerOpen: returns {open}");
        }

        return open;
    }

    /// Once per session: the first loaded plugin whose type name contains "ConfigurationManager" and that has a bool
    /// window property.
    private void ResolveConfigManager()
    {
        if (_configManagerResolved)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("RearViewInputBlocker.ResolveConfigManager", RuleLog.HotSeconds,
                    $"RearViewInputBlocker.ResolveConfigManager: already resolved ({_configManager != null})");
            }

            return;
        }

        _configManagerResolved = true;
        foreach (PluginInfo info in Chainloader.PluginInfos.Values.Where(i => i != null && i.Instance != null))
        {
            Type type = info.Instance.GetType();
            string name = type.FullName ?? type.Name;
            if (name.IndexOf("ConfigurationManager", StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            if (TryBindWindowProperty(info, type, name))
            {
                ModLog.Verbose($"InputBlocker: Configuration Manager resolved from {name}");
                return;
            }
        }

        ModLog.Verbose("InputBlocker: no Configuration Manager loaded (" + Chainloader.PluginInfos.Count +
                       " plugins checked)");
    }

    private bool TryBindWindowProperty(PluginInfo info, Type type, string name)
    {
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
            return true;
        }

        ModLog.Verbose("InputBlocker: " + name + " looks like a configuration manager but has none of " +
                       string.Join("/", ConfigWindowMembers));
        return false;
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
        else
        {
            // no other case: the value set above stays
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("RearViewInputBlocker.IsTextFieldFocused", RuleLog.HotSeconds,
                $"RearViewInputBlocker.IsTextFieldFocused: returns {focused}");
        }

        return focused;
    }
}
