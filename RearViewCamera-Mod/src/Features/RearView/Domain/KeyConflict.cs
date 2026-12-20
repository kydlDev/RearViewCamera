// KeyConflict.cs - Picks the key a rear-view action really uses this session

using System;
using RearViewCamera.Core;

namespace RearViewCamera.Logic;

/// <summary>Result of the key check for one rear-view key (D-035 / D-038).</summary>
internal enum KeyState
{
    /// The configured key is free and used.
    Free,

    /// The configured key is taken; the fixed backup key (Home / End) is used this session.
    Backup,

    /// The configured key and the backup key are both taken: this rear view stays off until the player picks a free
    /// key.
    Off,

    /// The player set the key to None.
    Unbound
}

/// <summary>
///     Picks the key a rear-view action really uses this session. Key codes are ints here (UnityEngine.KeyCode values)
///     so the rule is testable without Unity; 0 = KeyCode.None. Pure logic: unit-tested.
/// </summary>
internal static class KeyConflict
{
    /// <param name="configured">The player's key (0 = none).</param>
    /// <param name="backup">The fixed backup key (Home for the small camera, End for full screen).</param>
    /// <param name="taken">Whether a key is used by the game or another mod (or by this mod's other key).</param>
    /// <param name="used">The key to read this session (0 = none).</param> Expected outcome: the state, with
    /// <paramref name="used" />
    /// set accordingly.
    internal static KeyState Resolve(int configured, int backup, Func<int, bool> taken, out int used)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("KeyConflict.Resolve", RuleLog.HotSeconds,
                $"KeyConflict.Resolve(configured={configured}, backup={backup}, taken={taken})");
        }

        if (configured == 0)
        {
            used = 0;
            {
                KeyState resolve = KeyState.Unbound;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("KeyConflict.Resolve:33", RuleLog.HotSeconds,
                        $"KeyConflict.Resolve: returns {resolve} (line 33)");
                }

                return resolve;
            }
        }

        if (!taken(configured))
        {
            used = configured;
            {
                KeyState resolveResult = KeyState.Free;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("KeyConflict.Resolve:34", RuleLog.HotSeconds,
                        $"KeyConflict.Resolve: returns {resolveResult} (line 34)");
                }

                return resolveResult;
            }
        }

        if (!taken(backup))
        {
            used = backup;
            {
                KeyState resolveValue = KeyState.Backup;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("KeyConflict.Resolve:35", RuleLog.HotSeconds,
                        $"KeyConflict.Resolve: returns {resolveValue} (line 35)");
                }

                return resolveValue;
            }
        }

        used = 0;
        {
            KeyState resolve2 = KeyState.Off;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("KeyConflict.Resolve:37", RuleLog.HotSeconds,
                    $"KeyConflict.Resolve: returns {resolve2} (line 37)");
            }

            return resolve2;
        }
    }
}
