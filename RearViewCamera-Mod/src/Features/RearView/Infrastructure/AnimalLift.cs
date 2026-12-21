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
    private const int BufferSize = 16;
    private const float MinProbeDistance = 0.01f;
    private static readonly RaycastHit[] Hits = new RaycastHit[BufferSize];
    private static readonly Collider[] Overlaps = new Collider[BufferSize];

    // instance id, 0 = none: log only when the animal changes (T-G006: the old text with heights logged every render)
    private int _lastBlocker;

    private float _lastTime = -1f;
    private int _mask = -1;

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

        float target = UpdateTarget(player, eye, position);
        float now = Time.unscaledTime;
        float dt = _lastTime < 0f ? 1f : now - _lastTime;
        _lastTime = now;
        Lift = OccluderLift.Toward(Lift, target, ModSettings.LiftSpeed.Value, dt);
        if (Lift > 0f)
        {
            OccluderLift.For(0f, Lift - ModSettings.LiftClearance.Value, ModSettings.LiftClearance.Value,
                ModSettings.LiftMax.Value, ModSettings.LiftLookAhead.Value,
                out _, out float pitch);
            position += Vector3.up * Lift;
            rotation *= Quaternion.Euler(pitch, 0f, 0f); // positive X = look down
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("AnimalLift.Apply", RuleLog.HotSeconds,
                $"AnimalLift.Apply: lift {Lift:0.00} m, target {target:0.00} m (player={player}, eye={eye}, " +
                $"look={look}, position={position}, rotation={rotation})");
        }
    }

    /// The lift (metres) the camera should have; logs when the blocking animal changes.
    private float UpdateTarget(Player player, Vector3 eye, Vector3 position)
    {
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

        if (RuleLog.IsOn())
        {
            RuleLog.Every("AnimalLift.UpdateTarget", RuleLog.HotSeconds,
                $"AnimalLift.UpdateTarget: returns {target:0.00} m (blocker id {id})");
        }

        return target;
    }

    /// Resets the smoothing when the rearview is hidden.
    internal void Reset()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("AnimalLift.Reset", RuleLog.HotSeconds,
                $"AnimalLift.Reset() - lift was {Lift:0.00} m, last blocker {_lastBlocker}");
        }

        Lift = 0f;
        _lastTime = -1f;
        _lastBlocker = 0;
    }

    private Character FindBlocker(Player player, Vector3 eye, Vector3 camera, out float top)
    {
        top = float.MinValue;
        Character best = null;
        Vector3 dir = camera - eye;
        float dist = dir.magnitude + ModSettings.LiftProbeRadius.Value;
        if (dist > MinProbeDistance)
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

        if (RuleLog.IsOn())
        {
            RuleLog.Every("AnimalLift.FindBlocker", RuleLog.HotSeconds,
                $"AnimalLift.FindBlocker: returns {best} (player={player}, eye={eye}, camera={camera}, top={top})");
        }

        return best;
    }

    private static Character Higher(Collider c, Player player, Character best, ref float top)
    {
        Character result = best;
        Character ch = c != null ? c.GetComponentInParent<Character>() : null;
        if (ch != null && ch != player && c.bounds.max.y > top)
        {
            top = c.bounds.max.y;
            result = ch;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("AnimalLift.Higher", RuleLog.HotSeconds,
                $"AnimalLift.Higher: returns {result} (c={c}, player={player}, best={best}, top={top})");
        }

        return result;
    }
}
