using KydlCore.Common;
using RearViewCamera.Logic;
using UnityEngine;
using RearViewCamera.Core;

namespace RearViewCamera.Rendering;
// kydl:read-only-observer - only READS the creature between the player and the rear camera to lift the camera over it; it never moves, commands or spawns a creature (PROJECT_RULES 28).

/// <summary>
/// R7 / D-031, game side: finds a creature between the player's eyes and the rear camera (or around the camera point) and lifts /
/// tilts the camera over it (<see cref="OccluderLift"/>). Allocation-free: fixed hit buffers, run once per rear-view render.
/// </summary>
internal sealed class AnimalLift
{
    static readonly RaycastHit[] Hits = new RaycastHit[16];
    static readonly Collider[] Overlaps = new Collider[16];
    static int _mask = -1;

    float _lift;
    float _lastTime = -1f;
    int _lastBlocker;   // instance id, 0 = none: log only when the animal changes (T-G006: the old text with heights logged every render)

    /// Metres the camera is lifted right now (diagnostics).
    internal float Lift { get { return _lift; } }

    /// Expected outcome: the camera position / rotation for this render, lifted and tilted when an animal is in the way.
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
            OccluderLift.For(eye.y, top, ModSettings.LiftClearance.Value, ModSettings.LiftMax.Value, ModSettings.LiftLookAhead.Value, out target, out _);
        int id = blocker != null ? blocker.GetInstanceID() : 0;
        if (id != _lastBlocker)
        {
            ModLog.Verbose("AnimalLift: " + (blocker != null ? "animal in the way: " + blocker.m_name + " (top " + top.ToString("F2") + " m, eye " + eye.y.ToString("F2")
                + " m), lift to " + target.ToString("F2") + " m" : "no animal in the way, lift back to 0"));
            _lastBlocker = id;
        }
        float now = Time.unscaledTime;
        float dt = _lastTime < 0f ? 1f : now - _lastTime;
        _lastTime = now;
        _lift = OccluderLift.Toward(_lift, target, ModSettings.LiftSpeed.Value, dt);
        if (_lift <= 0f) { if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Apply:48", 2d)) ModLog.Every("AnimalLift.Apply:48", 2d, $"AnimalLift.Apply: returns (line 48) - inputs (player={player}, eye={eye}, look={look}, position={position}, rotation={rotation})"); return; }
        OccluderLift.For(0f, _lift - ModSettings.LiftClearance.Value, ModSettings.LiftClearance.Value, ModSettings.LiftMax.Value, ModSettings.LiftLookAhead.Value,
            out _, out float pitch);
        position += Vector3.up * _lift;
        rotation *= Quaternion.Euler(pitch, 0f, 0f);    // positive X = look down
    }

    /// Resets the smoothing when the rearview is hidden.
    internal void Reset()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Reset", 2d)) ModLog.Every("AnimalLift.Reset", 2d, $"AnimalLift.Reset() - lift was {_lift:0.00} m, last blocker {_lastBlocker}");
        _lift = 0f;
        _lastTime = -1f;
        _lastBlocker = 0;
    }

    Character FindBlocker(Player player, Vector3 eye, Vector3 camera, out float top)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.FindBlocker", 2d)) ModLog.Every("AnimalLift.FindBlocker", 2d, $"AnimalLift.FindBlocker(player={player}, eye={eye}, camera={camera})");
        top = float.MinValue;
        Character best = null;
        Vector3 dir = camera - eye;
        float dist = dir.magnitude + ModSettings.LiftProbeRadius.Value;
        if (dist > 0.01f)
        {
            int n = Physics.SphereCastNonAlloc(eye, ModSettings.LiftProbeRadius.Value, dir.normalized, Hits, dist, _mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) best = Higher(Hits[i].collider, player, best, ref top);
        }
        int m = Physics.OverlapSphereNonAlloc(camera, ModSettings.LiftProbeRadius.Value, Overlaps, _mask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < m; i++) best = Higher(Overlaps[i], player, best, ref top);
        { var returnedAt78 = best; if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.FindBlocker:78", 2d)) ModLog.Every("AnimalLift.FindBlocker:78", 2d, $"AnimalLift.FindBlocker: returns {returnedAt78} (line 78)"); return returnedAt78; }
    }

    static Character Higher(Collider c, Player player, Character best, ref float top)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher", 2d)) ModLog.Every("AnimalLift.Higher", 2d, $"AnimalLift.Higher(c={c}, player={player}, best={best}, top={top})");
        if (c == null) { var returnedAt84 = best; if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher:84", 2d)) ModLog.Every("AnimalLift.Higher:84", 2d, $"AnimalLift.Higher: returns {returnedAt84} (line 84)"); return returnedAt84; }
        Character ch = c.GetComponentInParent<Character>();
        if (ch == null || ch == player) { var returnedAt86 = best; if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher:86", 2d)) ModLog.Every("AnimalLift.Higher:86", 2d, $"AnimalLift.Higher: returns {returnedAt86} (line 86)"); return returnedAt86; }
        float y = c.bounds.max.y;
        if (y <= top) { var returnedAt88 = best; if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher:88", 2d)) ModLog.Every("AnimalLift.Higher:88", 2d, $"AnimalLift.Higher: returns {returnedAt88} (line 88)"); return returnedAt88; }
        top = y;
        { var returnedAt90 = ch; if (RuleLog.IsOn() && ModLog.IsDue("AnimalLift.Higher:90", 2d)) ModLog.Every("AnimalLift.Higher:90", 2d, $"AnimalLift.Higher: returns {returnedAt90} (line 90)"); return returnedAt90; }
    }
}
