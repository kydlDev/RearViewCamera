// RuleLogOn.cs - Switches the pure code's debug logging on for every unit test (so the log lines run too)

using System.Collections.Generic;
using RearViewCamera.Core;

namespace RearViewCamera.Tests.Unit;

/// <summary>
///     Runs once for all unit tests of this namespace: debug logging of the pure code is on and its lines are
///     collected, so the logging branches of the Domain code are executed (and counted in the coverage) like they are
///     in the game with debug logging on.
/// </summary>
[SetUpFixture]
public class RuleLogOn
{
    /// <summary>Every line the pure code wrote since the start of the run.</summary>
    internal static readonly List<string> Lines = new();

    [OneTimeSetUp]
    public void SwitchOn()
    {
        RuleLog.Sink = line =>
        {
            lock (Lines)
            {
                Lines.Add(line);
            }
        };
        RuleLog.DebugOn = () => true;
    }

    [OneTimeTearDown]
    public void SwitchOff()
    {
        RuleLog.Sink = null;
        RuleLog.DebugOn = null;
    }
}
