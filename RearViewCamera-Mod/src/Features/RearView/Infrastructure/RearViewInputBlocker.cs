using System;
using System.Reflection;
using BepInEx.Bootstrap;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RearViewCamera.Core;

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
/// Finds out whether the keyboard belongs to a text-entry window, so typing an N or J never switches the rear view (ported from the
/// old RVC, D-012: no warning box). Chat and console through the game API; Configuration Manager through reflection, because it is
/// another mod that may or may not be installed; any focused uGUI / TextMeshPro input field (signs, other mods' text boxes).
/// </summary>
internal sealed class RearViewInputBlocker
{
    const BindingFlags InstanceAny = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly string[] ConfigWindowMembers = { "DisplayingWindow", "IsWindowFullscreen", "IsWindowVisible" };

    object _configManager;
    PropertyInfo _configWindowProperty;
    bool _configManagerResolved;

    /// Expected outcome: returns the reason the keys are blocked now (None = free).
    internal BlockReason Current()
    {
        if (Chat.instance != null && Chat.instance.HasFocus()) { var returnedAt40 = BlockReason.Chat; if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:40", 2d)) ModLog.Every("RearViewInputBlocker.Current:40", 2d, $"RearViewInputBlocker.Current: returns {returnedAt40} (line 40)"); return returnedAt40; }
        if (global::Console.IsVisible()) { var returnedAt41 = BlockReason.Console; if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:41", 2d)) ModLog.Every("RearViewInputBlocker.Current:41", 2d, $"RearViewInputBlocker.Current: returns {returnedAt41} (line 41)"); return returnedAt41; }
        if (IsConfigManagerOpen()) { var returnedAt42 = BlockReason.ConfigurationManager; if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:42", 2d)) ModLog.Every("RearViewInputBlocker.Current:42", 2d, $"RearViewInputBlocker.Current: returns {returnedAt42} (line 42)"); return returnedAt42; }
        if (IsTextFieldFocused()) { var returnedAt43 = BlockReason.TextField; if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:43", 2d)) ModLog.Every("RearViewInputBlocker.Current:43", 2d, $"RearViewInputBlocker.Current: returns {returnedAt43} (line 43)"); return returnedAt43; }
        { var returnedAt44 = BlockReason.None; if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.Current:44", 2d)) ModLog.Every("RearViewInputBlocker.Current:44", 2d, $"RearViewInputBlocker.Current: returns {returnedAt44} (line 44)"); return returnedAt44; }
    }

    /// Keys that OPEN chat (Enter), the console (F5, /) or Configuration Manager (F2): on that frame the window does not report
    /// focus yet, so a binding on the same key would otherwise switch the rear view. Expected outcome: whether one went down this frame.
    internal static bool UiOpeningKeyPressed()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.UiOpeningKeyPressed", 2d)) ModLog.Every("RearViewInputBlocker.UiOpeningKeyPressed", 2d, $"RearViewInputBlocker.UiOpeningKeyPressed() - enter={Input.GetKeyDown(KeyCode.Return)}, F2={Input.GetKeyDown(KeyCode.F2)}");
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.F5)
            || Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.F2);
    }

    bool IsConfigManagerOpen()
    {
        ResolveConfigManager();
        if (_configManager == null || _configWindowProperty == null) { var returnedAt59 = _configManager != null && _configWindowProperty != null; if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.IsConfigManagerOpen:59", 2d)) ModLog.Every("RearViewInputBlocker.IsConfigManagerOpen:59", 2d, $"RearViewInputBlocker.IsConfigManagerOpen: returns {returnedAt59} (line 59)"); return returnedAt59; }
        try
        {
            object value = _configWindowProperty.GetValue(_configManager, null);
            { var returnedAt63 = value is bool open && open; if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.IsConfigManagerOpen:63", 2d)) ModLog.Every("RearViewInputBlocker.IsConfigManagerOpen:63", 2d, $"RearViewInputBlocker.IsConfigManagerOpen: returns {returnedAt63} (line 63)"); return returnedAt63; }
        }
        catch (TargetInvocationException e)
        {
            ModLog.Warn("InputBlocker: reading " + _configManager.GetType().FullName + "." + _configWindowProperty.Name + " failed, no longer checked: " + e.InnerException?.Message);
            _configWindowProperty = null;
            { var returnedAt69 = _configWindowProperty != null; if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.IsConfigManagerOpen:69", 2d)) ModLog.Every("RearViewInputBlocker.IsConfigManagerOpen:69", 2d, $"RearViewInputBlocker.IsConfigManagerOpen: returns {returnedAt69} (line 69)"); return returnedAt69; }
        }
    }

    /// Once per session: the first loaded plugin whose type name contains "ConfigurationManager" and that has a bool window property.
    void ResolveConfigManager()
    {
        if (_configManagerResolved) { if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.ResolveConfigManager:76", 2d)) ModLog.Every("RearViewInputBlocker.ResolveConfigManager:76", 2d, $"RearViewInputBlocker.ResolveConfigManager: returns (line 76) - when _configManagerResolved: _configManagerResolved={(_configManagerResolved)}"); return; }
        _configManagerResolved = true;
        foreach (var info in Chainloader.PluginInfos.Values)
        {
            if (info == null || info.Instance == null) continue;
            Type type = info.Instance.GetType();
            string name = type.FullName ?? type.Name;
            if (name.IndexOf("ConfigurationManager", StringComparison.OrdinalIgnoreCase) < 0) continue;
            foreach (string member in ConfigWindowMembers)
            {
                PropertyInfo p = type.GetProperty(member, InstanceAny);
                if (p == null || p.PropertyType != typeof(bool) || p.GetIndexParameters().Length != 0) continue;
                _configManager = info.Instance;
                _configWindowProperty = p;
                ModLog.Verbose("InputBlocker: Configuration Manager found (" + name + "." + member + ", plugin " + info.Metadata.GUID + ")");
                return;
            }
            ModLog.Verbose("InputBlocker: " + name + " looks like a configuration manager but has none of " + string.Join("/", ConfigWindowMembers));
        }
        ModLog.Verbose("InputBlocker: no Configuration Manager loaded (" + Chainloader.PluginInfos.Count + " plugins checked)");
    }

    static bool IsTextFieldFocused()
    {
        EventSystem es = EventSystem.current;
        GameObject selected = es != null ? es.currentSelectedGameObject : null;
        bool focused = false;
        if (selected != null && selected.TryGetComponent(out InputField field)) focused = field.isFocused;
        else if (selected != null && selected.TryGetComponent(out TMPro.TMP_InputField tmp)) focused = tmp.isFocused;
        { var returnedAt106 = focused; if (RuleLog.IsOn() && ModLog.IsDue("RearViewInputBlocker.IsTextFieldFocused:106", 2d)) ModLog.Every("RearViewInputBlocker.IsTextFieldFocused:106", 2d, $"RearViewInputBlocker.IsTextFieldFocused: returns {returnedAt106} (line 106)"); return returnedAt106; }
    }
}
