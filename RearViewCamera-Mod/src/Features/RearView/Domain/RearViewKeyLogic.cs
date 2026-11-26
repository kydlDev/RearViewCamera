using System;
using RearViewCamera.Core;

namespace RearViewCamera.Logic;

/// <summary>
/// Turns the two keys into a <see cref="RearViewMode"/> (D-005, D-012). Pure logic, no Unity / Valheim types: unit-tested.
///  * Small-camera key: Toggle or Hold (player config). Full-screen key: shown only while held, wins over the small camera.
///  * While text entry is open (or a UI-opening key goes down) the keys are ignored; an already-on toggle stays on.
///  * After a block, input is accepted again only once both keys are released - a key held while closing chat must not
///    switch anything.
///  * Switching the config between Toggle and Hold resets the toggle to off, so a stale toggle never shows up unasked.
///  * Large map open (D-026): a shown small camera stays (toggle on / key held); its key can only hide it; nothing new is shown and
///    the full-screen view never opens.
///  * Inventory / menu / loading screen open (D-036): nothing is shown, presses are ignored, the toggle is kept, so the same view
///    returns when the screen closes.
/// Logs every state change through the sink it gets (the controller passes ModLog.Verbose).
/// </summary>
internal sealed class RearViewKeyLogic
{
    readonly Action<string> _log;
    bool _toggleOn;
    bool _suppressed;
    bool _modeKnown;
    SmallCameraMode _mode;
    RearViewMode _current = RearViewMode.Off;

    internal RearViewKeyLogic(Action<string> log)
    {
        if (RuleLog.IsOn()) RuleLog.Verbose($"RearViewKeyLogic.RearViewKeyLogic(log={log})");
        _log = log ?? (s => { });
        _log("RearViewKeyLogic: created (toggle off, mode Off)");
    }

    internal RearViewMode Current { get { return _current; } }
    internal bool ToggleOn { get { return _toggleOn; } }
    internal bool Suppressed { get { return _suppressed; } }

    /// One frame. Expected outcome: returns the mode for this frame (also kept in <see cref="Current"/>).
    internal RearViewMode Step(RearViewKeys keys, SmallCameraMode mode)
    {
        if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.Step", 2d, $"RearViewKeyLogic.Step(keys={keys}, mode={mode})");
        TrackModeChange(mode);
        string why;
        RearViewMode next;
        if (keys.Blocked || keys.UiOpeningKey)
        {
            if (!_suppressed)
                _log("RearViewKeyLogic: keys suppressed (" + (keys.Blocked ? "text entry open" : "UI-opening key pressed") + "), toggle stays " + OnOff(_toggleOn));
            _suppressed = true;
            next = KeptMode();
            why = "keys suppressed";   // logged on a change, covered by Reason_WhileBlocked_AFullScreenViewEnds
        }
        else if (_suppressed && (keys.SmallHeld || keys.FullHeld))
        {
            next = KeptMode();
            why = "waiting until both keys are released after a block";
        }
        else if (keys.ScreenHidden)
        {
            next = RearViewMode.Off;
            why = "inventory / menu / loading screen open (state kept: toggle " + OnOff(_toggleOn) + ")";
        }
        else
        {
            if (_suppressed)
            {
                _suppressed = false;
                _log("RearViewKeyLogic: keys released after a block, input accepted again");
            }
            next = keys.MapOpen ? DecideOnMap(keys, out why) : Decide(keys, out why);
        }
        if (next != _current)
        {
            _log("RearViewKeyLogic: " + _current + " -> " + next + " (" + why + "; " + keys + ", mode " + _mode + ")");
            _current = next;
        }
        { var returnedAt78 = _current; if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.Step:78", 2d, $"RearViewKeyLogic.Step: returns {returnedAt78} (line 78)"); return returnedAt78; }
    }

    /// Free input (not suppressed). Expected outcome: the mode the keys ask for, with the reason in `why`.
    RearViewMode Decide(RearViewKeys keys, out string why)
    {
        if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.Decide", 2d, $"RearViewKeyLogic.Decide(keys={keys})");
        if (_mode == SmallCameraMode.Toggle && keys.SmallPressed)
        {
            _toggleOn = !_toggleOn;
            _log("RearViewKeyLogic: small-camera key pressed, toggle now " + OnOff(_toggleOn));
        }
        if (keys.FullHeld) { why = "full-screen key held"; { var returnedAt90 = RearViewMode.FullScreen; if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.Decide:90", 2d, $"RearViewKeyLogic.Decide: returns {returnedAt90} (line 90)"); return returnedAt90; } }
        if (_mode == SmallCameraMode.Hold && keys.SmallHeld) { why = "small-camera key held (Hold mode)"; { var returnedAt91 = RearViewMode.Small; if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.Decide:91", 2d, $"RearViewKeyLogic.Decide: returns {returnedAt91} (line 91)"); return returnedAt91; } }
        if (_mode == SmallCameraMode.Toggle && _toggleOn) { why = "toggle on"; { var returnedAt92 = RearViewMode.Small; if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.Decide:92", 2d, $"RearViewKeyLogic.Decide: returns {returnedAt92} (line 92)"); return returnedAt92; } }
        why = _mode == SmallCameraMode.Toggle ? "toggle off, full-screen key not held" : "no key held";
        { var returnedAt94 = RearViewMode.Off; if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.Decide:94", 2d, $"RearViewKeyLogic.Decide: returns {returnedAt94} (line 94)"); return returnedAt94; }
    }

    /// Large map open: only what is already shown as the small camera may stay; the key can only hide it. Expected outcome: Off or Small.
    RearViewMode DecideOnMap(RearViewKeys keys, out string why)
    {
        if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.DecideOnMap", 2d, $"RearViewKeyLogic.DecideOnMap(keys={keys})");
        bool wasSmall = _current == RearViewMode.Small;
        if (_mode == SmallCameraMode.Toggle && keys.SmallPressed)
        {
            if (_toggleOn)
            {
                _toggleOn = false;
                _log("RearViewKeyLogic: small-camera key pressed on the large map, toggle now off");
            }
            else
            {
                _log("RearViewKeyLogic: small-camera key pressed on the large map while off - ignored (the map may only hide it)");
            }
        }
        if (keys.FullHeld && _current != RearViewMode.FullScreen)
            _log("RearViewKeyLogic: full-screen key held on the large map - ignored");
        if (_mode == SmallCameraMode.Toggle && _toggleOn && (wasSmall || _current == RearViewMode.FullScreen))
        {
            why = "large map open, small camera was shown and stays";
            { var returnedAt119 = RearViewMode.Small; if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.DecideOnMap:119", 2d, $"RearViewKeyLogic.DecideOnMap: returns {returnedAt119} (line 119)"); return returnedAt119; }
        }
        if (_mode == SmallCameraMode.Hold && keys.SmallHeld && wasSmall)
        {
            // Stryker disable once String : only logged when the mode changes, and Small -> Small never is (wasSmall is required here)
            why = "large map open, small-camera key still held";
            { var returnedAt125 = RearViewMode.Small; if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.DecideOnMap:125", 2d, $"RearViewKeyLogic.DecideOnMap: returns {returnedAt125} (line 125)"); return returnedAt125; }
        }
        why = "large map open, nothing new is shown";
        { var returnedAt128 = RearViewMode.Off; if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.DecideOnMap:128", 2d, $"RearViewKeyLogic.DecideOnMap: returns {returnedAt128} (line 128)"); return returnedAt128; }
    }

    /// While keys are ignored only an on toggle keeps showing; a held key (Hold / full screen) does not.
    RearViewMode KeptMode()
    {
        if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.KeptMode", 2d, $"RearViewKeyLogic.KeptMode() - mode={_mode}, toggle on={_toggleOn}");
        { var returnedAt135 = _mode == SmallCameraMode.Toggle && _toggleOn ? RearViewMode.Small : RearViewMode.Off; if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.KeptMode:135", 2d, $"RearViewKeyLogic.KeptMode: returns {returnedAt135} (line 135)"); return returnedAt135; }
    }

    void TrackModeChange(SmallCameraMode mode)
    {
        if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.TrackModeChange", 2d, $"RearViewKeyLogic.TrackModeChange(mode={mode})");
        if (_modeKnown && mode == _mode) { if (RuleLog.IsOn()) RuleLog.Every("RearViewKeyLogic.TrackModeChange:141", 2d, $"RearViewKeyLogic.TrackModeChange: returns (line 141) - inputs (mode={mode})"); return; }
        if (_modeKnown)
        {
            _log("RearViewKeyLogic: small-camera mode " + _mode + " -> " + mode + (_toggleOn ? ", toggle reset to off" : ""));
            _toggleOn = false;
        }
        else
        {
            _log("RearViewKeyLogic: small-camera mode " + mode);
        }
        _mode = mode;
        _modeKnown = true;
    }

    static string OnOff(bool on) { return on ? "on" : "off"; }
}
