// TestHooks.cs - DrakesTestLab hooks (tests/TestLab/suites/RearViewCamera); names "RearViewCamera.*"

using KydlCore.Common;
using RearViewCamera.Bootstrap;

namespace RearViewCamera.Testing;

/// <summary>
///     DrakesTestLab hooks (tests/TestLab/suites/RearViewCamera); names "RearViewCamera.*". They read the REAL
///     controller state; key presses come from the lab's own pressKey step (the game reads them through ZInput like
///     real keys).
/// </summary>
internal static class TestHooks
{
    /// Every test starts here (MIGRATION_PLAN C26).
    [TestHook("RearViewCamera.arena")]
    private static string Arena()
    {
        return TestArena.MovePlayer();
    }

    [TestHook("RearViewCamera.selftest")]
    private static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// What the rear view shows now: Off / Small / FullScreen.
    [TestHook("RearViewCamera.shown")]
    private static string Shown()
    {
        return RearViewController.Shown.ToString();
    }

    [TestHook("RearViewCamera.featureRunning")]
    private static bool FeatureRunning(string id)
    {
        return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id);
    }
}
