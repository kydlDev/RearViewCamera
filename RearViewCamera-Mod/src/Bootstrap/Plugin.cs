// Plugin.cs - RearViewCamera: client-only rear view - a small camera window under the minimap (key N, to

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using KydlCore.Common;
using RearViewCamera.Bootstrap;
using RearViewCamera.Configuration;
using RearViewCamera.Core;
using RearViewCamera.Ui;
using UnityEngine;

namespace RearViewCamera;

/// <summary>
///     RearViewCamera: client-only rear view - a small camera window under the minimap (key N, toggle or hold) and a
///     full-screen rear view while J is held; the character keeps facing forward. The work is in RearViewController.
///     Entry point. Order in Awake matters: log first, then the config (player settings), then text, then everything
///     that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
[BepInDependency("com.kydldev.KydlCore",
    "1.3.0")] // the UI (panel, input lock, KY hub): manifest KydlDev-KydlCore-1.1.3, same version
// Network check: ModSync.cs (KydlCore 1.2.0 KyNetwork, ClientOnly - MIGRATION_PLAN part 0).
public sealed class Plugin : BaseUnityPlugin, IDisposable
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.RearViewCamera";
    internal const string ModName = "RearViewCamera";
    internal const string ModVersion = "2.0.3";
    internal const string BundleName = "rearviewcamera";

    private ConfigReloader _cfgWatcher;
    private ModInstaller _installer;

    internal static Plugin Instance { get; private set; }

    /// This mod's AssetBundle (null while the mod has none yet: Unity has not built one).
    internal static AssetBundle Bundle { get; private set; }

    private void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll built " +
                    File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd HH:mm:ss") +
                    ")");

        // 2.0.0: KydlCore owns the UI root, the log sinks of the UI kit and the input lock - this mod sets none of them
        ModSettings.Bind(Config);
        int adminShared =
            ModSync.ShareAdminOnly(Config); // network check + server-decided settings (KydlCore KyNetwork)
        RuleLog.Sink = ModLog.Verbose; // the pure code logs through ModLog (PROJECT_RULES 8, KydlCore D-103)
        RuleLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;
        _cfgWatcher = new ConfigReloader(Config);
        Loc.Register(UiText.En);

        Bundle = LoadBundle();
        new Harmony(ModGuid).PatchAll(typeof(Plugin)
            .Assembly); // no Harmony patches today; new ones go into src/Integrations/Harmony
        _installer = new ModInstaller(Config);
        bool installed = _installer.Install();
        KyConfigText.Register(Config); // after the last Bind: F6 / F1 texts come from English.json (1.3.0)
        Config.SettingChanged += (s, e) =>
        {
            if (_installer != null)
            {
                _installer.Refresh();
            }
        };
        ModLog.Verbose("Plugin: Awake finished (architecture " + Architecture.Tag + ", features " +
                       (installed ? "started" : "had failures") + ", small key " +
                       ModSettings.SmallCameraKey.Value.MainKey + " " + ModSettings.SmallCameraKeyMode.Value +
                       ", full-screen key " + ModSettings.FullScreenKey.Value + ")");
    }

    private void Update()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Plugin.Update", RuleLog.HotSeconds))
        {
            ModLog.Every("Plugin.Update", RuleLog.HotSeconds, $"Plugin.Update() - watcher={_cfgWatcher != null}");
        }

        if (_cfgWatcher != null)
        {
            _cfgWatcher.Tick();
        }

        RearViewController.Tick(); // also handles EnableMod off (hides and frees everything)
    }

    private void LateUpdate()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Plugin.LateUpdate", RuleLog.HotSeconds))
        {
            ModLog.Every("Plugin.LateUpdate", RuleLog.HotSeconds, $"Plugin.LateUpdate() - debug={ModSettings.On}");
        }

        RearViewController.LateTick();
    }

    private void OnDestroy()
    {
        Dispose();
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        RearViewController.Shutdown();
        ModLog.Verbose($"Plugin: destroyed ({ModGuid} {ModVersion})");
    }

    /// Frees the config watcher.
    public void Dispose()
    {
        if (_cfgWatcher != null)
        {
            _cfgWatcher.Dispose();
            _cfgWatcher = null;
        }

        ModLog.Verbose($"Plugin: disposed, watcher={_cfgWatcher != null}");
    }

    // 1) embedded in the DLL (Kydl.Mod.targets embeds Assets\<bundle>; read fully into memory: LoadFromStream breaks
    // once the stream
    //    is disposed), 2) the file next to the DLL (the Gale test profile gets both). No bundle at all is normal for a
    //    new mod.
    private static AssetBundle LoadBundle()
    {
        Assembly asm = typeof(Plugin).Assembly;
        foreach (string res in asm.GetManifestResourceNames())
        {
            if (res != BundleName && !res.EndsWith("." + BundleName))
            {
                continue;
            }

            using (Stream stream = asm.GetManifestResourceStream(res))
            {
                using (var ms = new MemoryStream())
                {
                    if (stream != null)
                    {
                        stream.CopyTo(ms);
                    }

                    var b = AssetBundle.LoadFromMemory(ms.ToArray());
                    if (b != null)
                    {
                        ModLog.Verbose("Plugin: bundle '" + BundleName + "' loaded from the DLL (" +
                                       b.GetAllAssetNames().Length + " asset(s))");
                        return b;
                    }

                    ModLog.Warn("Plugin: the embedded bundle '" + res + "' could not be loaded");
                }
            }
        }

        string path = Path.Combine(Path.GetDirectoryName(asm.Location) ?? "", BundleName);
        if (!File.Exists(path))
        {
            ModLog.Verbose("Plugin: no bundle '" + BundleName + "' (not embedded, not at " + path +
                           ") - fine until the mod has assets");
            return null;
        }

        var fromFile = AssetBundle.LoadFromFile(path);
        if (fromFile == null)
        {
            ModLog.Warn("Plugin: bundle file " + path + " could not be loaded");
        }
        else
        {
            ModLog.Verbose("Plugin: bundle loaded from " + path);
        }

        return fromFile;
    }
}
