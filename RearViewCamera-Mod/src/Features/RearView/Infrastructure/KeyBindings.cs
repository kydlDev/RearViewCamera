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

    private static readonly FieldInfo ButtonsField = AccessTools.Field(typeof(ZInput), "m_buttons");

    private static readonly MethodInfo KeyToPath =
        AccessTools.Method(typeof(ZInput), "KeyCodeToPath", new[] { typeof(KeyCode), typeof(bool) });

    private string _checkedFor;
    private Dictionary<KeyCode, string> _owners = new();

    internal KeyCode SmallKey { get; private set; } = KeyCode.None;
    internal KeyCode FullKey { get; private set; } = KeyCode.None;
    internal KeyState SmallState { get; private set; } = KeyState.Unbound;
    internal KeyState FullState { get; private set; } = KeyState.Unbound;

    /// Expected outcome: returns whether the keys were (re)checked in this call.
    internal bool CheckIfNeeded()
    {
        KeyCode small = ModSettings.SmallCameraKey.Value.MainKey, full = ModSettings.FullScreenKey.Value.MainKey;
        string sig = small + "/" + full;
        if (sig == _checkedFor)
        {
            bool checkIfNeeded = sig != _checkedFor;
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.CheckIfNeeded:38", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.CheckIfNeeded:38", RuleLog.HotSeconds,
                    $"KeyBindings.CheckIfNeeded: returns {checkIfNeeded} (line 38)");
            }

            return checkIfNeeded;
        }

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
        {
            bool checkIfNeededResult = sig == _checkedFor;
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.CheckIfNeeded:52", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.CheckIfNeeded:52", RuleLog.HotSeconds,
                    $"KeyBindings.CheckIfNeeded: returns {checkIfNeededResult} (line 52)");
            }

            return checkIfNeededResult;
        }
    }

    private static string Owner(Dictionary<KeyCode, string> owners, KeyCode key, KeyCode ourOther)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.Owner", RuleLog.HotSeconds))
        {
            ModLog.Every("KeyBindings.Owner", RuleLog.HotSeconds,
                $"KeyBindings.Owner(owners={owners}, key={key}, ourOther={ourOther})");
        }

        if (owners.TryGetValue(key, out string who))
        {
            string ownerResult = who;
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.Owner:58", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.Owner:58", RuleLog.HotSeconds,
                    $"KeyBindings.Owner: returns {ownerResult} (line 58)");
            }

            return ownerResult;
        }

        {
            string ownerValue = key == ourOther ? "RearViewCamera's other key" : "?";
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.Owner:59", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.Owner:59", RuleLog.HotSeconds,
                    $"KeyBindings.Owner: returns {ownerValue} (line 59)");
            }

            return ownerValue;
        }
    }

    /// The configured key is pressed but does nothing this session (state Off). Expected outcome: the note text, or
    /// null when the key works.
    internal string NoticeFor(KeyCode pressed)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.NoticeFor", RuleLog.HotSeconds))
        {
            ModLog.Every("KeyBindings.NoticeFor", RuleLog.HotSeconds, $"KeyBindings.NoticeFor(pressed={pressed})");
        }

        KeyCode small = ModSettings.SmallCameraKey.Value.MainKey, full = ModSettings.FullScreenKey.Value.MainKey;
        if (pressed == small && SmallState == KeyState.Off)
        {
            string noticeFor = Loc.T("rearviewcamera_notice_key_off", small.ToString(), Owner(_owners, small, full),
                SmallBackup.ToString(), Owner(_owners, SmallBackup, full), "SmallCameraKey");
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.NoticeFor:68", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.NoticeFor:68", RuleLog.HotSeconds,
                    $"KeyBindings.NoticeFor: returns {noticeFor} (line 68)");
            }

            return noticeFor;
        }

        if (pressed == full && FullState == KeyState.Off)
        {
            string noticeForResult = Loc.T("rearviewcamera_notice_key_off", full.ToString(),
                Owner(_owners, full, SmallKey), FullBackup.ToString(), Owner(_owners, FullBackup, SmallKey),
                "FullScreenKey");
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.NoticeFor:70", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.NoticeFor:70", RuleLog.HotSeconds,
                    $"KeyBindings.NoticeFor: returns {noticeForResult} (line 70)");
            }

            return noticeForResult;
        }

        {
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.NoticeFor:71", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.NoticeFor:71", RuleLog.HotSeconds,
                    $"KeyBindings.NoticeFor: returns null (line 71) - inputs (pressed={pressed})");
            }

            return null;
        }
    }

    private static void Tell(string entry, KeyCode configured, KeyCode backup, KeyState state, string owner,
        string backupOwner)
    {
        string msg = null;
        if (state == KeyState.Backup)
        {
            msg = Loc.T("rearviewcamera_msg_key_backup", configured.ToString(), owner, backup.ToString(), entry);
        }
        else if (state == KeyState.Off)
        {
            msg = Loc.T("rearviewcamera_msg_key_off", configured.ToString(), owner, backup.ToString(), backupOwner,
                entry);
        }

        if (msg == null)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.Tell:81", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.Tell:81", RuleLog.HotSeconds,
                    $"KeyBindings.Tell: returns (line 81) - inputs (entry={entry}, configured={configured}, " +
                    $"backup={backup}, state={state}, owner={owner}, backupOwner={backupOwner})");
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
        foreach (PluginInfo info in Chainloader.PluginInfos.Values)
        {
            if (info == null || info.Instance == null || info.Metadata.GUID == Plugin.ModGuid)
            {
                continue;
            }

            ConfigFile cfg;
            try
            {
                cfg = info.Instance.Config;
            }
            catch (NullReferenceException ex)
            {
                ModLog.Verbose(
                    $"KeyBindings: {info.Metadata.GUID} has no readable config " +
                    $"({ex.GetType().FullName}: {ex.Message}) - its keys are not checked");
                continue;
            }

            if (cfg == null)
            {
                continue;
            }

            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> kv in cfg)
            {
                KeyCode k = KeyCode.None;
                object v = kv.Value.BoxedValue;
                if (v is KeyCode kc)
                {
                    k = kc;
                }
                else if (v is KeyboardShortcut ks && !HasModifiers(ks))
                {
                    k = ks.MainKey;
                }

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
        }

        int game = GameBindings(wanted, owners);
        ModLog.Verbose("KeyBindings: " + entries + " key entries in " + (Chainloader.PluginInfos.Count - 1) +
                       " other plugin(s), " + game + " game binding(s) checked");
        return owners;
    }

    private static bool HasModifiers(KeyboardShortcut ks)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.HasModifiers", RuleLog.HotSeconds))
        {
            ModLog.Every("KeyBindings.HasModifiers", RuleLog.HotSeconds, $"KeyBindings.HasModifiers(ks={ks})");
        }

        {
            bool firstOrDefault = ks.Modifiers.FirstOrDefault() != KeyCode.None;
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.HasModifiers:120", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.HasModifiers:120", RuleLog.HotSeconds,
                    $"KeyBindings.HasModifiers: returns {firstOrDefault} (line 120)");
            }

            return firstOrDefault;
        } // no modifier -> None -> false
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

        if (!(ButtonsField.GetValue(z) is IDictionary buttons))
        {
            if (RuleLog.IsOn() && ModLog.IsDue("KeyBindings.GameBindings:142", RuleLog.HotSeconds))
            {
                ModLog.Every("KeyBindings.GameBindings:142", RuleLog.HotSeconds,
                    $"KeyBindings.GameBindings: returns 0 (line 142) - inputs (wanted={wanted}, owners={owners})");
            }

            return 0;
        }

        int n = 0;
        foreach (DictionaryEntry e in buttons)
        {
            var def = e.Value as ZInput.ButtonDef;
            InputAction action = def != null ? def.ButtonAction : null;
            if (action == null)
            {
                continue;
            }

            foreach (InputBinding b in action.bindings)
            {
                n++;
                string p = b.effectivePath;
                if (string.IsNullOrEmpty(p) || !paths.TryGetValue(p, out KeyCode k) || owners.ContainsKey(k))
                {
                    continue;
                }

                owners[k] = "Valheim (" + e.Key + ")";
            }
        }

        ModLog.Verbose("KeyBindings: key paths checked: " + string.Join(", ", new List<string>(paths.Keys).ToArray()));
        return n;
    }
}
