// RearViewFeature.cs - The rear view (small window + full screen)

using KydlCore.Common;
using KydlCore.Core;
using RearViewCamera.Core;

namespace RearViewCamera.Features.RearView.Infrastructure;

/// <summary>
///     The rear view (small window + full screen). Gate: [General] Enable Mod (one functionality).
///     RearViewController.Tick already hides and frees everything while EnableMod is off; Stop does the same at once so
///     nothing waits for the next frame.
/// </summary>
internal sealed class RearViewFeature : IFeature
{
    internal const string FeatureId = "rear-view";
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool isEnabled = ModSettings.On;
        if (RuleLog.IsOn() && ModLog.IsDue("RearViewFeature.IsEnabled", RuleLog.HotSeconds))
        {
            ModLog.Every("RearViewFeature.IsEnabled", RuleLog.HotSeconds,
                $"RearViewFeature.IsEnabled: returns {isEnabled}");
        }

        return isEnabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose($"RearViewFeature: started - running={Running}");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        bool released = RearViewController.Shutdown();
        ModLog.Verbose("RearViewFeature: stopped (camera released " + released + ")");
        return !Running;
    }
}
