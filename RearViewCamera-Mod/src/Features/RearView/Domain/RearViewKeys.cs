// RearViewKeys.cs - The key state of one frame, read by the controller from the game and handed to

using System;
using RearViewCamera.Core;

namespace RearViewCamera.Logic;

/// <summary>
///     The key state of one frame, read by the controller from the game and handed to <see cref="RearViewKeyLogic" /> .
/// </summary>
internal struct RearViewKeys : IEquatable<RearViewKeys>
{
    /// Small-camera key is down this frame (held).
    internal bool SmallHeld;

    /// Small-camera key went down this frame (edge).
    internal bool SmallPressed;

    /// Full-screen key is down this frame (held).
    internal bool FullHeld;

    /// Chat / console / Configuration Manager / a text field has the keyboard (D-012).
    internal bool Blocked;

    /// A key that opens chat / console / config (Enter, /, F5, F2) went down this frame: the UI may not report focus
    /// yet.
    internal bool UiOpeningKey;

    /// The large map is open (D-026): a shown small camera may stay or be hidden by its key, nothing may be shown
    /// newly, no full screen.
    internal bool MapOpen;

    /// Inventory / escape menu / loading or teleport screen is open (D-036): nothing is shown, presses are ignored, the
    /// state is kept.
    internal bool ScreenHidden;

    /// Exact equality of every flag.
    public bool Equals(RearViewKeys other)
    {
        bool same = SmallHeld == other.SmallHeld && SmallPressed == other.SmallPressed && FullHeld == other.FullHeld &&
                    Blocked == other.Blocked && UiOpeningKey == other.UiOpeningKey && MapOpen == other.MapOpen &&
                    ScreenHidden == other.ScreenHidden;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeys.Equals", RuleLog.HotSeconds, $"RearViewKeys.Equals: returns {same}");
        }

        return same;
    }

    public override bool Equals(object obj)
    {
        bool same = obj is RearViewKeys other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeys.Equals(object)", RuleLog.HotSeconds,
                $"RearViewKeys.Equals(object): returns {same}");
        }

        return same;
    }

    public override int GetHashCode()
    {
        int hash = (SmallHeld, SmallPressed, FullHeld, Blocked, UiOpeningKey, MapOpen, ScreenHidden).GetHashCode();
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeys.GetHashCode", RuleLog.HotSeconds, $"RearViewKeys.GetHashCode: returns {hash}");
        }

        return hash;
    }

    public override string ToString()
    {
        string toString = "small held " + SmallHeld + ", small pressed " + SmallPressed + ", full held " + FullHeld +
                          ", blocked " + Blocked + ", ui key " + UiOpeningKey + ", map " + MapOpen +
                          ", screen hidden " + ScreenHidden;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RearViewKeys.ToString", RuleLog.HotSeconds,
                $"RearViewKeys.ToString: returns {toString}");
        }

        return toString;
    }
}
