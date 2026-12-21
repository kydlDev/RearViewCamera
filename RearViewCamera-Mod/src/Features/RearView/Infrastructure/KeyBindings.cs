// KeyBindings.cs - R12 / D-035 / D-038: the keys the rear view really uses this session

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Common;
using RearViewCamera.Core;
using RearViewCamera.Logic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RearViewCamera.Game;

/// <summary>
///     R12 / D-035 / D-038: the keys the rear view really uses this session. Once per game session (when the player
///     first exists) and again whenever the player changes a rear-view key, every key bound by the game (ZInput) and by
///     every other loaded mod's config is collected; a configured key that is taken is replaced by the fixed backup key
///     (Home = small camera, End = full screen) for the session, with a message on screen; if the backup is taken too,
///     that rear view stays off until the player picks a free key.
/// </summary>
internal sealed class KeyBindings
{
    private const KeyCode SmallBackup = KeyCode.Home;
    private const KeyCode FullBackup = KeyCode.End;
    private const string OtherKeyOwner = "RearViewCamera's other key";

    private static readonly FieldInfo ButtonsField = AccessTools.Field(typeof(ZInput), "m_buttons");

    private static readonly MethodInfo KeyToPath =
        AccessTools.Method(typeof(ZInput), "KeyCodeToPath", new[] { typeof(KeyCode), typeof(bool) });

    private string _checkedFor;
    private Dictionary<KeyCode, string> _owners = new();

    internal KeyCode SmallKey { get; private set; } = KeyCode.None;
    internal KeyCode FullKey { get; private set; } = KeyCode.None;
    internal KeyState SmallState { get; private set; } = KeyState.Unbound;
    internal KeyState FullState { get; private set; } = KeyState.Unbound;

    /// <summary>Expected outcome: returns whether the keys were (re)checked in this call.</summary>
    internal bool CheckIfNeeded()
    {
        KeyCode small = ModSettings.SmallCameraKey.Value.MainKey, full = ModSettings.FullScreenKey.Value.MainKey;
        string sig = small + "/" + full;
        bool changed = sig != _checkedFor;
        if (changed)
        {
            Recheck(sig, small, full);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyBindings.CheckIfNeeded", RuleLog.HotSeconds,
                $"KeyBindings.CheckIfNeeded: returns {changed} (keys {sig})");
        }

        return changed;
    }

    private void Recheck(string sig, KeyCode small, KeyCode full)
    {
        _checkedFor = sig;
        Dictionary<KeyCode, string> owners = Collect(new[] { small, full, SmallBackup, FullBackup });
        _owners = owners;
        SmallState = KeyConflict.Resolve((int)small, (int)SmallBackup,
            k => owners.ContainsKey((KeyCode)k) || (k != 0 && k == (int)full), out int s);
        SmallKey = (KeyCode)s;
        FullState = KeyConflict.Resolve((int)full, (int)FullBackup,
            k => owners.ContainsKey((KeyCode)k) || (k != 0 && k == s), out int f);
        FullKey = (KeyCode)f;
        ModLog.Info("KeyBindings: small camera " + small + " -> " + SmallKey + " (" + SmallState + "), full screen " +
                    full + " -> " + FullKey + " (" + FullState + ")"
                    + "; checked against " + owners.Count + " taken key(s) of interest");
        Tell("SmallCameraKey", small, SmallBackup, SmallState, Owner(owners, small, full),
            Owner(owners, SmallBackup, full));
        Tell("FullScreenKey", full, FullBackup, FullState, Owner(owners, full, SmallKey),
            Owner(owners, FullBackup, SmallKey));
    }

    private static string Owner(Dictionary<KeyCode, string> owners, KeyCode key, KeyCode ourOther)
    {
        string owner = "?";
        if (owners.TryGetValue(key, out string who))
        {
            owner = who;
        }
        else if (key == ourOther)
        {
            owner = OtherKeyOwner;
        }
        else
        {
            // another mod or the game does not use this key: stays unknown
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyBindings.Owner", RuleLog.HotSeconds,
                $"KeyBindings.Owner: returns {owner} (key={key}, ourOther={ourOther})");
        }

        return owner;
    }

    /// The configured key is pressed but does nothing this session (state Off). Expected outcome: the note text, or
    /// null when the key works.
    internal string NoticeFor(KeyCode pressed)
    {
        KeyCode small = ModSettings.SmallCameraKey.Value.MainKey, full = ModSettings.FullScreenKey.Value.MainKey;
        string notice = null;
        if (pressed == small && SmallState == KeyState.Off)
        {
            notice = Loc.T("rearviewcamera_notice_key_off", small.ToString(), Owner(_owners, small, full),
                SmallBackup.ToString(), Owner(_owners, SmallBackup, full), "SmallCameraKey");
        }
        else if (pressed == full && FullState == KeyState.Off)
        {
            notice = Loc.T("rearviewcamera_notice_key_off", full.ToString(), Owner(_owners, full, SmallKey),
                FullBackup.ToString(), Owner(_owners, FullBackup, SmallKey), "FullScreenKey");
        }
        else
        {
            // no other case: the value set above stays
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyBindings.NoticeFor", RuleLog.HotSeconds,
                $"KeyBindings.NoticeFor: returns {notice ?? "null"} (pressed={pressed})");
        }

        return notice;
    }

    private static void Tell(string entry, KeyCode configured, KeyCode backup, KeyState state, string owner,
        string backupOwner)
    {
        string msg = state switch
        {
            KeyState.Backup => Loc.T("rearviewcamera_msg_key_backup", configured.ToString(), owner,
                backup.ToString(), entry),
            KeyState.Off => Loc.T("rearviewcamera_msg_key_off", configured.ToString(), owner, backup.ToString(),
                backupOwner, entry),
            _ => null
        };
        if (msg == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("KeyBindings.Tell", RuleLog.HotSeconds,
                    $"KeyBindings.Tell: nothing to tell for {entry}, state {state} (configured={configured}, " +
                    $"backup={backup}, owner={owner}, backupOwner={backupOwner})");
            }

            return;
        }

        ModLog.Warn("KeyBindings: " + msg);
        if (MessageHud.instance != null)
        {
            MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, msg);
        }
    }

    /// Who uses each of the given keys: other mods' KeyCode / KeyboardShortcut (without modifiers) config entries and
    /// the game's keyboard bindings. Expected outcome: a map key -> "who" for the taken ones only.
    private static Dictionary<KeyCode, string> Collect(KeyCode[] keys)
    {
        var wanted = new HashSet<KeyCode>(keys);
        wanted.Remove(KeyCode.None);
        var owners = new Dictionary<KeyCode, string>();
        int entries = 0;
        foreach (PluginInfo info in Chainloader.PluginInfos.Values.Where(i => i != null && i.Instance != null &&
                                                                              i.Metadata.GUID != Plugin.ModGuid))
        {
            entries += CollectPlugin(info, wanted, owners);
        }

        int game = GameBindings(wanted, owners);
        ModLog.Verbose("KeyBindings: " + entries + " key entries in " + (Chainloader.PluginInfos.Count - 1) +
                       " other plugin(s), " + game + " game binding(s) checked");
        return owners;
    }

    /// The key an entry holds (a KeyCode, or a KeyboardShortcut without modifiers), None for any other entry.
    private static KeyCode KeyOf(object value)
    {
        KeyCode key = KeyCode.None;
        if (value is KeyCode kc)
        {
            key = kc;
        }
        else if (value is KeyboardShortcut ks && !HasModifiers(ks))
        {
            key = ks.MainKey;
        }
        else
        {
            // no other case: the value set above stays
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyBindings.KeyOf", RuleLog.HotSeconds, $"KeyBindings.KeyOf: returns {key}");
        }

        return key;
    }

    /// Adds the wanted keys one plugin's config uses to <paramref name="owners" />
    /// . Returns how many key entries it has.
    private static int CollectPlugin(PluginInfo info, HashSet<KeyCode> wanted, Dictionary<KeyCode, string> owners)
    {
        ConfigFile cfg;
        try
        {
            cfg = info.Instance.Config;
        }
        catch (Exception ex)
        {
            ModLog.Verbose(
                $"KeyBindings: {info.Metadata.GUID} has no readable config " +
                $"({ex.GetType().FullName}: {ex.Message}) - its keys are not checked");
            return 0;
        }

        int entries = 0;
        foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> kv in cfg ?? new ConfigFile(string.Empty, false))
        {
            KeyCode k = KeyOf(kv.Value.BoxedValue);
            if (k == KeyCode.None)
            {
                continue;
            }

            entries++;
            if (wanted.Contains(k) && !owners.ContainsKey(k))
            {
                owners[k] = info.Metadata.Name + " [" + kv.Key.Section + "] " + kv.Key.Key;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyBindings.CollectPlugin", RuleLog.HotSeconds,
                $"KeyBindings.CollectPlugin: returns {entries} for {info.Metadata.GUID}");
        }

        return entries;
    }

    private static bool HasModifiers(KeyboardShortcut ks)
    {
        bool has = ks.Modifiers.FirstOrDefault() != KeyCode.None; // no modifier -> None -> false
        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyBindings.HasModifiers", RuleLog.HotSeconds,
                $"KeyBindings.HasModifiers: returns {has} (ks={ks})");
        }

        return has;
    }

    /// The game's own keyboard bindings (ZInput.m_buttons, Unity Input System paths; both are private in the game, read
    /// by reflection). Expected outcome: number of bindings looked at (0 when the game changed and they cannot be read
    /// - logged).
    private static int GameBindings(HashSet<KeyCode> wanted, Dictionary<KeyCode, string> owners)
    {
        ZInput z = ZInput.instance;
        if (z == null || ButtonsField == null || KeyToPath == null)
        {
            ModLog.Warn("KeyBindings: game bindings not checked (ZInput " + (z != null) + ", m_buttons " +
                        (ButtonsField != null) + ", KeyCodeToPath " + (KeyToPath != null) + ")");
            return 0;
        }

        var paths = new Dictionary<string, KeyCode>(StringComparer.OrdinalIgnoreCase);
        foreach (KeyCode k in wanted)
        {
            string p = KeyToPath.Invoke(null, new object[] { k, false }) as string;
            if (!string.IsNullOrEmpty(p))
            {
                paths[p] = k;
            }
        }

        int n = 0;
        if (ButtonsField.GetValue(z) is IDictionary buttons)
        {
            foreach (DictionaryEntry e in buttons)
            {
                n += ClaimBindings(e, paths, owners);
            }

            ModLog.Verbose("KeyBindings: key paths checked: " +
                           string.Join(", ", new List<string>(paths.Keys).ToArray()));
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyBindings.GameBindings", RuleLog.HotSeconds,
                $"KeyBindings.GameBindings: returns {n} (wanted={wanted.Count}, owners={owners.Count})");
        }

        return n;
    }

    /// Marks the wanted keys one game button is bound to as taken by Valheim. Returns how many bindings it has.
    private static int ClaimBindings(DictionaryEntry e, Dictionary<string, KeyCode> paths,
        Dictionary<KeyCode, string> owners)
    {
        var def = e.Value as ZInput.ButtonDef;
        InputAction action = def != null ? def.ButtonAction : null;
        int n = 0;
        foreach (InputBinding b in action != null ? action.bindings : default)
        {
            n++;
            string p = b.effectivePath;
            if (!string.IsNullOrEmpty(p) && paths.TryGetValue(p, out KeyCode k) && !owners.ContainsKey(k))
            {
                owners[k] = "Valheim (" + e.Key + ")";
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("KeyBindings.ClaimBindings", RuleLog.HotSeconds,
                $"KeyBindings.ClaimBindings: returns {n} for {e.Key}");
        }

        return n;
    }
}
