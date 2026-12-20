// AnimalLift.cs - R7 / D-031, game side: finds a creature between the player's eyes and the rear camera (or

using KydlCore.Common;
using RearViewCamera.Core;
using RearViewCamera.Logic;
using UnityEngine;

namespace RearViewCamera.Rendering;
// kydl:read-only-observer - only READS the creature between the player and the rear camera to lift the camera over it;
// it never moves, commands or spawns a creature (PROJECT_RULES 28).

/// <summary>
///     R7 / D-031, game side: finds a creature between the player's eyes and the rear camera (or around the camera
///     point) and lifts / tilts the camera over it (<see cref="OccluderLift" />). Allocation-free: fixed hit buffers,
///     run once per rear-view render.
/// </summary>
internal sealed class AnimalLift
{
    private static readonly RaycastHit[] Hits = new RaycastHit[16];
    private static readonly Collider[] Overlaps = new Collider[16];
    private static int _mask = -1;

    private int
        // instance id, 0 = none: log only when the animal changes (T-G006: the old text with heights logged every
        // render)
        _lastBlocker;

    private float _lastTime = -1f;

    /// Metres the camera is lifted right now (diagnostics).
    internal float Lift { get; private set; }

    /// Expected outcome: the camera position / rotation for this render, lifted and tilted when an animal is in the
    /// way.
    internal void Apply(Player player, Vector3 eye, Vector3 look, ref Vector3 position, ref Quaternion rotation)
    {
        if (_mask == -1)
        {
            _mask = LayerMask.GetMask("character", "character_net", "character_ghost", "character_noenv");
            ModLog.Verbose("AnimalLift: character layer mask 0x" + _mask.ToString("X8"));
        }

        Character blocker = FindBlocker(player, eye, position, out float top);
        float target = 0f;
        if (blocker != null)
        {
            OccluderLift.For(eye.y, top, ModSettings.LiftClearance.Value, ModSettings.LiftMax.Value,
                ModSettings.LiftLookAhead.Value, out target, out _);
        }

        int id = blocker != null ? blocker.GetInstanceID() : 0;
        if (id != _lastBlocker)
        {
            ModLog.Verbose("AnimalLift: " + (blocker != null
                ? "animal in the way: " + blocker.m_name + " (top " + top.ToString("F2") + " m, eye " +
                  eye.y.ToString("F2")
                  + " m), lift to " + target.ToString("F2") + " m"
                : "no animal in the way, lift back to 0"));
            _lastBlocker = id;
        }

        float now = Time.unscaledTime;
        float dt = _lastTime < 0f ? 1f : now - _lastTime;
        _lastTime = now;
        Lift = OccluderLift.Toward(Lift, target, ModSettings.LiftSpeed.Value, dt);
        if (Lift <= 0f)
        {
            if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Apply:48", RuleLog.HotSeconds))
            {
                ModLog.Every("AnimalLift.Apply:48", RuleLog.HotSeconds,
                    $"AnimalLift.Apply: returns (line 48) - inputs (player={player}, eye={eye}, look={look}, " +
                    $"position={position}, rotation={rotation})");
            }

            return;
        }

        OccluderLift.For(0f, Lift - ModSettings.LiftClearance.Value, ModSettings.LiftClearance.Value,
            ModSettings.LiftMax.Value, ModSettings.LiftLookAhead.Value,
            out _, out float pitch);
        position += Vector3.up * Lift;
        rotation *= Quaternion.Euler(pitch, 0f, 0f); // positive X = look down
    }

    /// Resets the smoothing when the rearview is hidden.
    internal void Reset()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Reset", RuleLog.HotSeconds))
        {
            ModLog.Every("AnimalLift.Reset", RuleLog.HotSeconds,
                $"AnimalLift.Reset() - lift was {Lift:0.00} m, last blocker {_lastBlocker}");
        }

        Lift = 0f;
        _lastTime = -1f;
        _lastBlocker = 0;
    }

    private Character FindBlocker(Player player, Vector3 eye, Vector3 camera, out float top)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.FindBlocker", RuleLog.HotSeconds))
        {
            ModLog.Every("AnimalLift.FindBlocker", RuleLog.HotSeconds,
                $"AnimalLift.FindBlocker(player={player}, eye={eye}, camera={camera})");
        }

        top = float.MinValue;
        Character best = null;
        Vector3 dir = camera - eye;
        float dist = dir.magnitude + ModSettings.LiftProbeRadius.Value;
        if (dist > 0.01f)
        {
            int n = Physics.SphereCastNonAlloc(eye, ModSettings.LiftProbeRadius.Value, dir.normalized, Hits, dist,
                _mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                best = Higher(Hits[i].collider, player, best, ref top);
            }
        }

        int m = Physics.OverlapSphereNonAlloc(camera, ModSettings.LiftProbeRadius.Value, Overlaps, _mask,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < m; i++)
        {
            best = Higher(Overlaps[i], player, best, ref top);
        }

        {
            Character findBlocker = best;
            if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.FindBlocker:78", RuleLog.HotSeconds))
            {
                ModLog.Every("AnimalLift.FindBlocker:78", RuleLog.HotSeconds,
                    $"AnimalLift.FindBlocker: returns {findBlocker} (line 78)");
            }

            return findBlocker;
        }
    }

    private static Character Higher(Collider c, Player player, Character best, ref float top)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher", RuleLog.HotSeconds))
        {
            ModLog.Every("AnimalLift.Higher", RuleLog.HotSeconds,
                $"AnimalLift.Higher(c={c}, player={player}, best={best}, top={top})");
        }

        if (c == null)
        {
            Character higher = best;
            if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher:84", RuleLog.HotSeconds))
            {
                ModLog.Every("AnimalLift.Higher:84", RuleLog.HotSeconds,
                    $"AnimalLift.Higher: returns {higher} (line 84)");
            }

            return higher;
        }

        Character ch = c.GetComponentInParent<Character>();
        if (ch == null || ch == player)
        {
            Character higherResult = best;
            if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher:86", RuleLog.HotSeconds))
            {
                ModLog.Every("AnimalLift.Higher:86", RuleLog.HotSeconds,
                    $"AnimalLift.Higher: returns {higherResult} (line 86)");
            }

            return higherResult;
        }

        float y = c.bounds.max.y;
        if (y <= top)
        {
            Character higherValue = best;
            if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher:88", RuleLog.HotSeconds))
            {
                ModLog.Every("AnimalLift.Higher:88", RuleLog.HotSeconds,
                    $"AnimalLift.Higher: returns {higherValue} (line 88)");
            }

            return higherValue;
        }

        top = y;
        {
            Character higher2 = ch;
            if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher:90", RuleLog.HotSeconds))
            {
                ModLog.Every("AnimalLift.Higher:90", RuleLog.HotSeconds,
                    $"AnimalLift.Higher: returns {higher2} (line 90)");
            }

            return higher2;
        }
    }
}
