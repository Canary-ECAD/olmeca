// SmartPanelProof harness (Sprint 8 preparation).
//
// This is a LOOSE source file, deliberately not a project and not
// in Olmeca.sln: the real run must be wired on the author's EPLAN
// 2026 machine, and adding a project here would force solution/CI
// decisions nobody has made. docs/EPLAN2026-PROOF.md explains how
// to compile it in a scratch folder (in-memory mode, no EPLAN) and
// how the real host is wired inside EPLAN / eplan-mcp.
//
// Default mode needs no EPLAN: it builds the SmartPanel program,
// validates it with Check(), optionally checks a macro folder
// against the Sprint 7 contract, prints the dry_run report and
// executes against InMemoryMacroHost. It proves the plan and the
// executor only. It does NOT prove anything about real EPLAN.
//
// Usage:
//   SmartPanelProof [--macro-root <path>] [--changed-motor]
//     --macro-root <path>  validate <path> (or <path>\Olmeca)
//                          against MacroContract before running
//     --changed-motor      motor 1 at 1.1 kW / 2.7 A instead of
//                          0.75 kW / 1.9 A (parameter-change step of
//                          the proof; compare the printed operation
//                          parameters between runs)
//
// Real mode is compiled only with EPLAN_2026_REAL (and references
// to Olmeca.Eplan2026 built the same way plus the EPLAN 2026 Bin
// DLLs). Even then this file cannot create an Eplan2026Host on its
// own: the host needs a live EPLAN Project plus page/structure
// resolvers supplied by the hosting application (EPLAN script host
// or eplan-mcp). CreateRealHost() below is the explicit wiring
// point and throws until it is filled in there. Do not invent
// EPLAN application-startup code here.

using System;
using Olmeca;
using Olmeca.Execution;
#if EPLAN_2026_REAL
using Olmeca.Eplan2026;
#endif

namespace Olmeca.Examples.SmartPanelProof
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            string macroRoot = null;
            var changedMotor = false;
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] == "--macro-root" && i + 1 < args.Length) macroRoot = args[++i];
                else if (args[i] == "--changed-motor") changedMotor = true;
                else
                {
                    Console.WriteLine("Unknown argument: " + args[i]);
                    Console.WriteLine("Usage: SmartPanelProof [--macro-root <path>] [--changed-motor]");
                    return 2;
                }
            }

            // 1. Macro contract folder check (no EPLAN involved).
            if (macroRoot != null)
            {
                var contract = MacroContractValidator.Validate(macroRoot);
                Console.WriteLine(contract);
                Console.WriteLine();
                if (!contract.IsComplete)
                {
                    Console.WriteLine("Macro folder is incomplete; create the macros " +
                                      "first (docs/MACROS.md). Continuing with the " +
                                      "in-memory run only.");
                    Console.WriteLine();
                }
            }

            // 2. The program: same panel shape as examples/SmartPanel.
            var plan = BuildPanel(changedMotor).EnsureValid();
            Console.WriteLine("pages=" + plan.Pages.Count +
                              " devices=" + plan.DeviceCount +
                              " connections=" + plan.ConnectionCount);
            foreach (var page in plan.Pages)
                foreach (var op in page.Operations)
                {
                    Console.Write("  operation: " + page.Name + " / " + op.Builder +
                                  " variant " + op.Variant +
                                  (op.Structure != null ? " (" + op.Structure + ")" : ""));
                    foreach (var parameter in op.Parameters)
                        Console.Write(" " + parameter.Key + "=" + parameter.Value);
                    Console.WriteLine();
                }
            Console.WriteLine();

            var executor = new MacroPlanExecutor();

            // 3. dry_run first, always: touches no host.
            var dry = executor.Execute(plan, null, dryRun: true);
            foreach (var action in dry.Actions)
                Console.WriteLine("  dry_run: " + action);
            Console.WriteLine();

            // 4. Execute. In-memory by default; real host only when
            //    compiled with EPLAN_2026_REAL and wired by hand.
            IEplanMacroHost host;
#if EPLAN_2026_REAL
            host = CreateRealHost();
#else
            host = new InMemoryMacroHost();
            Console.WriteLine("Executing against InMemoryMacroHost (no EPLAN). " +
                              "This proves plan + executor, nothing about EPLAN.");
#endif
            var report = executor.Execute(plan, host);
            foreach (var action in report.Actions)
                Console.WriteLine("  executed: " + action);
            foreach (var skipped in report.Skipped)
                Console.WriteLine("  skipped:  " + skipped);

            var memory = host as InMemoryMacroHost;
            if (memory != null)
            {
                foreach (var insertion in memory.Insertions)
                    Console.WriteLine("  host saw: " + insertion);

                // 5. Idempotent regeneration, simulated: pretend the
                //    structures now exist in EPLAN (the in-memory
                //    host does not register them on insert, so seed
                //    them from the plan) and run again. Only
                //    MotorStarter operations carry a Structure today,
                //    so only those can be skipped; the rest would be
                //    inserted again. That gap is part of the proof.
                foreach (var page in plan.Pages)
                    foreach (var op in page.Operations)
                        if (op.Structure != null) memory.Structures.Add(op.Structure);
                Console.WriteLine();
                Console.WriteLine("Regenerating with motor structures already present " +
                                  "(simulated):");
                var again = executor.Execute(plan, memory);
                foreach (var action in again.Actions)
                    Console.WriteLine("  executed: " + action);
                foreach (var skipped in again.Skipped)
                    Console.WriteLine("  skipped:  " + skipped);
            }
            return 0;
        }

        private static Project BuildPanel(bool changedMotor)
        {
            var p = new Project("SmartPanel", voltage: 400, controlVoltage: 24);
            p.Page("Power", PageRole.PowerDistribution)
             .Distribution(amps: 63, lines: 2, powerMeter: true);

            // All four start variants, one motor each.
            p.Page("Motor 1", PageRole.MotorOutput)
             .MotorStarter(1, kw: changedMotor ? 1.1 : 0.75,
                           amps: changedMotor ? 2.7 : 1.9, start: StartKind.Direct);
            p.Page("Motor 2", PageRole.MotorOutput)
             .MotorStarter(2, kw: 5.5, amps: 11.5, start: StartKind.StarDelta);
            p.Page("Motor 3", PageRole.MotorOutput)
             .MotorStarter(3, kw: 7.5, amps: 15.2, start: StartKind.Vfd);
            p.Page("Motor 4", PageRole.MotorOutput)
             .MotorStarter(4, kw: 2.2, amps: 5.0, start: StartKind.Reversing);

            p.Page("PLC", PageRole.PlcIo)
             .PlcIo("-A2", "plc_di16", new[]
             {
                 new PlcSignal("I0.0", "Run"), new PlcSignal("I0.1", "General fault")
             })
             .PlcIo("-A3", "plc_do16", new[] { new PlcSignal("Q0.0", "Main contactor") });
            p.Page("Door").SelectorMan0Auto().Signalling();
            p.Page("Terminals", PageRole.Terminals)
             .Terminals("-X1", count: 24).Terminals("-X2", count: 12, cableMm2: 4);
            return p;
        }

#if EPLAN_2026_REAL
        // Wiring point for the real proof (docs/EPLAN2026-PROOF.md).
        // Fill this in where a live EPLAN session exists (script
        // host / eplan-mcp), with the SCRATCH project only:
        //
        //   return new Eplan2026Host(
        //       project,          // Eplan.EplApi.DataModel.Project of the scratch clone
        //       pageByName,       // Func<string, Page>: resolve by page name, null if absent
        //       structureExists); // Func<string, bool>: does "=MOTOR1+CAB" already exist?
        //
        // Page/structure resolution belongs to the host application;
        // Olmeca deliberately does not invent it, and EnsurePage
        // throws for pages that do not exist yet.
        private static IEplanMacroHost CreateRealHost()
        {
            throw new NotImplementedException(
                "Wire Eplan2026Host to the scratch EPLAN 2026 project here; " +
                "see docs/EPLAN2026-PROOF.md. Never point this at a real project.");
        }
#endif
    }
}
