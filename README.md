# Olmeca

A C# **programming framework** that lets an AI generate EPLAN Electric P8
schematics by writing a short program against typed builders, instead of
fighting the raw EPLAN API. One line per device or output, loops for
repetition, typed parameters for variants. The program compiles to an
inspectable plan, `Check()` validates it before EPLAN is touched, and a
backend executes it — macros first, because a macro already carries its
geometry.

It is not a skill, not a new language or DSL, and not an EEC Pro clone.
C# is the format because C# is what an AI writes best.

```csharp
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

var plan = p.EnsureValid();              // Check() before touching EPLAN
var dry = new MacroPlanExecutor()
    .Execute(plan, null, dryRun: true);  // what dry_run would show
```

That program is `examples/SmartPanel`. It builds a plan of 8 pages
(power, four motor outputs, PLC, door, terminals), validates it, and
prints the macro insertions a real run would perform.

## How it works

1. **Program.** Typed builders — `Distribution`, `MotorStarter`
   (Direct/Reversing/StarDelta/Vfd × Plc/Pushbuttons/Selector control ×
   motor-breaker or fuses+thermal protection), `PlcIo`, `Terminals`,
   `Signalling`, `SelectorMan0Auto`. No hand-written coordinates:
   placement belongs to the macro or the layout engine.
2. **Plan.** The program compiles to a `ProjectPlan`: pages, devices,
   logical connections with potentials, and executable operations. Plain
   data, no EPLAN references, printable and diffable.
3. **Check.** `Check()` validates parameters, duplicate tags/pages/PLC
   addresses/terminals, and basic electrical rules (protection setting vs
   rated current, cable cross-section) with stable `OLM0xx` codes.
   Errors surface at compile time or here — never first inside EPLAN.
4. **Dry-run.** The executor lists exactly what it would insert (macro
   file, variant, page, structure) without touching the host. In
   eplan-mcp this feeds the existing write gate.
5. **Execute.** The macro backend inserts via
   `HEServices.Insert.WindowMacro/PageMacro/SymbolMacro`. Regenerating
   skips structures that already exist; it never duplicates.

A symbol-by-symbol layout engine (grid columns, no overlaps, straight
potentials, cross-references) is included as a checkable placement plan;
its `Function.Create` backend (roadmap Sprint 12) is implemented as an
alternative executor over the same plan, unverified against real EPLAN.

## Repository layout

| Project | Target | What it is |
|---|---|---|
| `src/Olmeca` | `netstandard2.0`, C# 7.3 | Core: `Project`, `Page`, builders, plan types, `Check()`, macro catalog + executor, layout engine |
| `src/Olmeca.Eplan2026` | `netstandard2.0` | Stable adapter (EPLAN 2026, .NET Framework 4.8, `Eplan.EplApi.*u.dll`). Real host behind `EPLAN_2026_REAL` |
| `src/Olmeca.Eplan2027` | `net8.0` | EPLAN 2027 adapter (.NET 8, `Eplan.EplApi.*Netu.dll`), same core |
| `tests/Olmeca.Tests` | `net8.0`, xUnit | 74 tests, one file per sprint, no EPLAN required |
| `examples/SmartPanel` | `net8.0` | The panel above; prints plan counts and `dry_run` actions |

`ROADMAP.md` is the sprint plan with decisions, status and agent prompts.
`ANALYSIS.md` is the feasibility analysis the design came from.

## Status — honest version

All thirteen roadmap sprints have been taken as far as they can go
without a real EPLAN install (2026-12-17 run): core, macro backend,
PLC/terminal builders, layout engine, symbol-by-symbol backend, parts
catalog, host API for script hosts, preflight checks, macro contract +
validator, and both adapters. **It compiles**: `dotnet build Olmeca.sln
-c Release` is green with 0 warnings on .NET SDK 8, the SmartPanel
example runs (8 pages, 85 devices, 42 connections, 11 dry-run macro
insertions), and all 74 xUnit tests pass. (In the dev pod the tests were
executed through a reflection runner because vstest's testhost would not
connect there; the GitHub CI workflow still needs the author to add
`.github/workflows/ci.yml` by hand — the pushing integration has no
workflows permission — and CI remains the canonical test run.)

What that does **not** mean yet:

- **Not verified against real EPLAN**, 2026 or 2027. Insert signatures
  are verified against the scraped 2026 documentation. The real hosts
  compile only behind `EPLAN_2026_REAL` / `EPLAN_2027_REAL` with the
  EPLAN Bin DLLs (not in this repo). `docs/EPLAN2026-PROOF.md` and
  `docs/EPLAN2027.md` are the ready-to-run scratch-project procedures.
- **The macro project does not exist yet.** The default catalog points at
  `$(MD_MACROS)\Olmeca\DISTRIBUTION.emp`, `MOTOR_STARTER.ema`,
  `PLC_IO.ema`, `TERMINALS.ema`, `SIGNALLING.ems`. The contract is now
  executable (`MacroContract` manifest + on-disk validator) and
  `docs/MACROS.md` is the step-by-step authoring guide, but the macros
  themselves are authored in EPLAN, by hand.
- **Consumers are integrated on the Olmeca side only.** The host API
  (dry-run report, approval-bound execution) and preflight checks exist
  with tests; `docs/INTEGRATION-ECPLAN-MCP.md` and
  `docs/INTEGRATION-BOCHICA.md` describe the changes needed in those
  repos, which have not been applied there.
- **Parts data is placeholder.** `PartsCatalog.Default()` maps device
  kinds to `PLACEHOLDER-…` numbers, never real manufacturer references;
  article assignment inside EPLAN is unverified (`docs/PARTS-CATALOG.md`).

EPLAN 2026 is the stable target; the core is runtime-independent so 2027
is an adapter change, not a rewrite.

## Consumers

- **eplan-mcp** — preloads Olmeca in its Roslyn script host
  (`compile_only` → `dry_run` → write gate) so an agent writes Olmeca
  programs through the existing tools. Roadmap Sprint 9.
- **Bochica** — embeds Olmeca for schematic generation inside its
  plan/approval/undo flow, for plain P8 users without EEC Pro. Roadmap
  Sprint 11.

> Independent project, not affiliated with or endorsed by
> EPLAN GmbH & Co. KG. EPLAN is a trademark of its owner; it is mentioned
> only to state compatibility.
