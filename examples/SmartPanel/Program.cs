using System;
using Olmeca;
using Olmeca.Execution;

// Complete panel in under 30 lines: power, control and terminals.
var p = new Project("SmartPanel", voltage: 400, controlVoltage: 24);
p.Page("Power", PageRole.PowerDistribution).Distribution(amps: 63, lines: 2, powerMeter: true);

var motors = new[]
{
    (1, 0.75, 1.9, StartKind.Direct), (2, 5.5, 11.5, StartKind.StarDelta),
    (3, 7.5, 15.2, StartKind.Vfd), (4, 2.2, 5.0, StartKind.Reversing)
};
foreach (var m in motors)
    p.Page("Motor " + m.Item1, PageRole.MotorOutput)
     .MotorStarter(m.Item1, kw: m.Item2, amps: m.Item3, start: m.Item4);

p.Page("PLC", PageRole.PlcIo)
 .PlcIo("-A2", "plc_di16", new[] { new PlcSignal("I0.0", "Run"), new PlcSignal("I0.1", "General fault") })
 .PlcIo("-A3", "plc_do16", new[] { new PlcSignal("Q0.0", "Main contactor") });
p.Page("Door").SelectorMan0Auto().Signalling();
p.Page("Terminals", PageRole.Terminals).Terminals("-X1", count: 24).Terminals("-X2", count: 12, cableMm2: 4);

var plan = p.EnsureValid();
var dry = new MacroPlanExecutor().Execute(plan, null, dryRun: true);
Console.WriteLine($"paginas={plan.Pages.Count} dispositivos={plan.DeviceCount} conexiones={plan.ConnectionCount}");
foreach (var action in dry.Actions) Console.WriteLine("  dry_run: " + action);
