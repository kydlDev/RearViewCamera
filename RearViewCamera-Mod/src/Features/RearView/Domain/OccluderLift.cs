// OccluderLift.cs - R7 / D-031: when a creature (a lox you ride, a wolf following you) is between the player a

using System;
using RearViewCamera.Core;

namespace RearViewCamera.Logic;

/// <summary>
///     R7 / D-031: when a creature (a lox you ride, a wolf following you) is between the player and the rear camera,
///     the camera goes up over its back and tilts down so it looks past the animal instead of into it. Pure logic:
///     unit-tested.
/// </summary>
internal static class OccluderLift
{
    private const double MaxPitchDegrees = 89.0;
    private const double DegreesPerRadian = 180.0 / Math.PI;

    /// <param name="eyeY">Player eye height, metres (world).</param>
    /// <param name="occluderTopY">Top of the animal's collider, metres (world).</param>
    /// <param name="clearance">How far above the animal's top the camera goes, metres.</param>
    /// <param name="maxRaise">Highest raise allowed, metres.</param>
    /// <param name="lookAhead">Distance behind the player the tilted camera aims at, metres.</param>
    /// <param name="raise">Metres to move the camera up (0..maxRaise).</param>
    /// <param name="pitchDegrees">
    ///     Degrees to tilt the camera down so it aims at eye height lookAhead metres behind (0..89).
    /// </param>
    internal static void For(float eyeY, float occluderTopY, float clearance, float maxRaise, float lookAhead,
        out float raise, out float pitchDegrees)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("OccluderLift.For", RuleLog.HotSeconds,
                $"OccluderLift.For(eyeY={eyeY}, occluderTopY={occluderTopY}, clearance={clearance}, " +
                $"maxRaise={maxRaise}, lookAhead={lookAhead})");
        }

        raise = Math.Max(0f, Math.Min(maxRaise, occluderTopY + clearance - eyeY));
        // Stryker disable once Equality : raise == 0 gives atan2(0, lookAhead) = 0 degrees anyway
        pitchDegrees = raise <= 0f || lookAhead <= 0f
            ? 0f
            : (float)Math.Min(MaxPitchDegrees, Math.Atan2(raise, lookAhead) * DegreesPerRadian);
    }

    /// Moves `current` towards `target` by at most speed * seconds (smooth lift, no jumps at 15 renders a second).
    internal static float Toward(float current, float target, float speed, float seconds)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("OccluderLift.Toward", RuleLog.HotSeconds,
                $"OccluderLift.Toward(current={current}, target={target}, speed={speed}, seconds={seconds})");
        }

        float step = Math.Max(0f, speed * seconds);
        // Stryker disable once Equality : a distance of exactly one step lands on the target either way
        if (Math.Abs(target - current) <= step)
        {
            float toward = target;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("OccluderLift.Toward:33", RuleLog.HotSeconds,
                    $"OccluderLift.Toward: returns {toward} (line 33)");
            }

            return toward;
        }

        {
            float towardResult = current + Math.Sign(target - current) * step;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("OccluderLift.Toward:34", RuleLog.HotSeconds,
                    $"OccluderLift.Toward: returns {towardResult} (line 34)");
            }

            return towardResult;
        }
    }
}
