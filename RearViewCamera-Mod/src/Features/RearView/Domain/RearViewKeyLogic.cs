// RearViewKeyLogic.cs - Turns the two keys into a (D-005, D-012)

using System;
using RearViewCamera.Core;

namespace RearViewCamera.Logic;

/// <summary>
///     <para>
///         Turns the two keys into a <see cref="RearViewMode" /> (D-005, D-012). Pure logic, no Unity / Valheim types:
///         unit-tested.
///     </para>
///     <para>
///         Small-camera key: Toggle or Hold (player config). Full-screen key: shown only while held, wins over the
///         small camera.
///     </para>
///     <para>
///         While text entry is open (or a UI-opening key goes down) the keys are ignored; an already-on toggle stays
///         on.
///     </para>
///     <para>
///         After a block, input is accepted again only once both keys are released - a key held while closing chat must
///         not switch anything.
///     </para>
///     <para>
///         Switching the config between Toggle and Hold resets the toggle to off, so a stale toggle never shows up
///         unasked.
///     </para>
///     <para>
///         Large map open (D-026): a shown small camera stays (toggle on / key held); its key can only hide it;
///         nothing new is shown and the full-screen view never opens.
///     </para>
///     <para>
///         Inventory / menu / loading screen open (D-036): nothing is shown, presses are ignored, the toggle is kept,
///         so the same view returns when the screen closes.
///     </para>
///     <para>
///         Logs every state change through the sink it gets (the controller passes ModLog.Verbose).
///     </para>
/// </summary>
internal sealed class RearViewKeyLogic
{
    private readonly Action<string> _log;
    private SmallCameraMode _mode;
    private bool _modeKnown;

    internal RearViewKeyLogic(Action<string> log)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"RearViewKeyLogic.RearViewKeyLogic(log={log})");
        }

        _log = log ?? (s => { });
        _log("RearViewKeyLogic: created (toggle off, mode Off)");
    }

    internal RearViewMode Current { get; private set; } = RearViewMode.Off;

    internal bool ToggleOn { get; private set; }

    internal bool Suppressed { get; private set; }

    /// One frame. Expected outcome: returns the mode for this frame, also kept in Current.
    internal RearViewMode Step(RearViewKeys keys, SmallCameraMode mode)
    {
        TrackModeChange(mode);
        RearViewMode next = NextMode(keys, out string why);
        if (next != Current)
        {
            _log("RearViewKeyLogic: " + Current + " -> " + next + " (" + why + "; " + keys + ", mode " + _mode + ")");
            Current = next;
        }

        RearViewMode step = Current;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeyLogic.Step", RuleLog.HotSeconds,
                $"RearViewKeyLogic.Step: returns {step} (keys={keys}, mode={mode})");
        }

        return step;
    }

    /// The mode the keys ask for this frame, with the reason in `why`.
    private RearViewMode NextMode(RearViewKeys keys, out string why)
    {
        RearViewMode next;
        if (keys.Blocked || keys.UiOpeningKey)
        {
            next = Suppress(keys);
            why = "keys suppressed"; // logged on a change, covered by Reason_WhileBlocked_AFullScreenViewEnds
        }
        else if (Suppressed && (keys.SmallHeld || keys.FullHeld))
        {
            next = KeptMode();
            why = "waiting until both keys are released after a block";
        }
        else if (keys.ScreenHidden)
        {
            next = RearViewMode.Off;
            why = "inventory / menu / loading screen open (state kept: toggle " + OnOff(ToggleOn) + ")";
        }
        else
        {
            AcceptInputAgain();
            next = keys.MapOpen ? DecideOnMap(keys, out why) : Decide(keys, out why);
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeyLogic.NextMode", RuleLog.HotSeconds,
                $"RearViewKeyLogic.NextMode: returns {next} because {why}");
        }

        return next;
    }

    /// Text entry or a UI-opening key: the keys are ignored until released. Expected outcome: the kept mode.
    private RearViewMode Suppress(RearViewKeys keys)
    {
        if (!Suppressed)
        {
            string cause = keys.Blocked ? "text entry open" : "UI-opening key pressed";
            _log("RearViewKeyLogic: keys suppressed (" + cause + "), toggle stays " + OnOff(ToggleOn));
        }

        Suppressed = true;
        RearViewMode kept = KeptMode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeyLogic.Suppress", RuleLog.HotSeconds,
                $"RearViewKeyLogic.Suppress: returns {kept} (keys={keys})");
        }

        return kept;
    }

    /// The keys are free again after a block.
    private void AcceptInputAgain()
    {
        if (Suppressed)
        {
            Suppressed = false;
            _log("RearViewKeyLogic: keys released after a block, input accepted again");
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeyLogic.AcceptInputAgain", RuleLog.HotSeconds,
                $"RearViewKeyLogic.AcceptInputAgain: suppressed={Suppressed}");
        }
    }

    /// Free input (not suppressed). Expected outcome: the mode the keys ask for, with the reason in `why`.
    private RearViewMode Decide(RearViewKeys keys, out string why)
    {
        if (_mode == SmallCameraMode.Toggle && keys.SmallPressed)
        {
            ToggleOn = !ToggleOn;
            _log("RearViewKeyLogic: small-camera key pressed, toggle now " + OnOff(ToggleOn));
        }

        RearViewMode decide;
        if (keys.FullHeld)
        {
            why = "full-screen key held";
            decide = RearViewMode.FullScreen;
        }
        else if (_mode == SmallCameraMode.Hold && keys.SmallHeld)
        {
            why = "small-camera key held (Hold mode)";
            decide = RearViewMode.Small;
        }
        else if (_mode == SmallCameraMode.Toggle && ToggleOn)
        {
            why = "toggle on";
            decide = RearViewMode.Small;
        }
        else
        {
            why = _mode == SmallCameraMode.Toggle ? "toggle off, full-screen key not held" : "no key held";
            decide = RearViewMode.Off;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeyLogic.Decide", RuleLog.HotSeconds,
                $"RearViewKeyLogic.Decide: returns {decide} because {why} (keys={keys})");
        }

        return decide;
    }

    /// Large map open: only what is already shown as the small camera may stay; the key can only hide it. Expected
    /// outcome: Off or Small.
    private RearViewMode DecideOnMap(RearViewKeys keys, out string why)
    {
        bool wasSmall = Current == RearViewMode.Small;
        LogMapKeys(keys);
        RearViewMode decide;
        if (_mode == SmallCameraMode.Toggle && ToggleOn && (wasSmall || Current == RearViewMode.FullScreen))
        {
            why = "large map open, small camera was shown and stays";
            decide = RearViewMode.Small;
        }
        else if (_mode == SmallCameraMode.Hold && keys.SmallHeld && wasSmall)
        {
            // Stryker disable once String : only logged when the mode changes, and Small -> Small never is (wasSmall is
            // required here)
            why = "large map open, small-camera key still held";
            decide = RearViewMode.Small;
        }
        else
        {
            why = "large map open, nothing new is shown";
            decide = RearViewMode.Off;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeyLogic.DecideOnMap", RuleLog.HotSeconds,
                $"RearViewKeyLogic.DecideOnMap: returns {decide} because {why} (keys={keys})");
        }

        return decide;
    }

    /// Keys pressed on the large map that can have no effect (or only hide the camera) are written to the log.
    private void LogMapKeys(RearViewKeys keys)
    {
        if (_mode == SmallCameraMode.Toggle && keys.SmallPressed)
        {
            if (ToggleOn)
            {
                ToggleOn = false;
                _log("RearViewKeyLogic: small-camera key pressed on the large map, toggle now off");
            }
            else
            {
                _log(
                    "RearViewKeyLogic: small-camera key pressed on the large map while off - ignored (the map may " +
                    "only hide it)");
            }
        }

        if (keys.FullHeld && Current != RearViewMode.FullScreen)
        {
            _log("RearViewKeyLogic: full-screen key held on the large map - ignored");
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeyLogic.LogMapKeys", RuleLog.HotSeconds,
                $"RearViewKeyLogic.LogMapKeys: toggle on={ToggleOn} (keys={keys})");
        }
    }

    /// While keys are ignored only an on toggle keeps showing; a held key (Hold / full screen) does not.
    private RearViewMode KeptMode()
    {
        RearViewMode keptMode = _mode == SmallCameraMode.Toggle && ToggleOn ? RearViewMode.Small : RearViewMode.Off;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeyLogic.KeptMode", RuleLog.HotSeconds,
                $"RearViewKeyLogic.KeptMode: returns {keptMode} (mode={_mode}, toggle on={ToggleOn})");
        }

        return keptMode;
    }

    private void TrackModeChange(SmallCameraMode mode)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeyLogic.TrackModeChange", RuleLog.HotSeconds,
                $"RearViewKeyLogic.TrackModeChange(mode={mode})");
        }

        if (_modeKnown && mode == _mode)
        {
            if (RuleLog.IsOn())
            {
                RuleLog.Every("RearViewKeyLogic.TrackModeChange:141", RuleLog.HotSeconds,
                    $"RearViewKeyLogic.TrackModeChange: returns (line 141) - inputs (mode={mode})");
            }

            return;
        }

        if (_modeKnown)
        {
            _log("RearViewKeyLogic: small-camera mode " + _mode + " -> " + mode +
                 (ToggleOn ? ", toggle reset to off" : ""));
            ToggleOn = false;
        }
        else
        {
            _log("RearViewKeyLogic: small-camera mode " + mode);
        }

        _mode = mode;
        _modeKnown = true;
    }

    private static string OnOff(bool on)
    {
        string onOffResult = on ? "on" : "off";
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"RearViewKeyLogic.OnOff: returns {onOffResult} (on={on})");
        }

        return onOffResult;
    }
}
