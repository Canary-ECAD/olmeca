# Olmeca — roadmap

The central idea: **an AI generates an EPLAN schematic by writing a short
C# program, not by fighting the raw EPLAN API.** One line per device or
output, loops for repetition, typed parameters for variants. The framework
compiles that program into an inspectable plan, validates it before EPLAN
is touched, and only then executes it — macro backend first, because a
macro already carries its geometry.

Olmeca is a **programming framework** (a C# library). It is not a skill,
not a new language or DSL, and not an EEC Pro clone. C# is the format
because C# is what an AI writes best and what the existing script host
already compiles.

Each sprint fits in one or a few sessions. Between sprints, start a fresh
session (`/clear` or equivalent) so the agent re-reads state instead of
remembering it wrong.

## How to start a sprint

In a fresh session, paste the sprint's **agent prompt** (at the end of each
sprint section below). The agent must first read this roadmap, `README.md`,
`ANALYSIS.md`, and the code the sprint touches, then work the task list in
order. Facts about the EPLAN API are looked up in the scraped 2026
documentation or live introspection — never guessed. Decisions are the
author's; if a task needs one, stop and ask with a recommendation.

## How to close a sprint

- Tick the task checkboxes that are actually done; leave the rest unticked
  and say why. A ticked box means verified, not written.
- Update the sprint **Status** line and the table below with the date.
- Record what was verified and how (CI run, test count, scratch project),
  and what is still unverified. No silent optimism: if it has not compiled
  or has not run against real EPLAN, the roadmap says so.
- Commit in English, one commit per sprint where possible.

## Status

> **Documentation rewritten in English (2026-12-17).** The author reviewed
> the first roadmap awake and found it too thin; this version follows the
> depth and format of his Pispo sprint docs (dated decision blocks, status
> table, per-sprint goal/context/tasks/out-of-scope/done-when, agent
> prompts). The whole repository — docs, code comments, error messages,
> example strings — is in English from now on, even when the conversation
> with the author is in Spanish.

> **Full run 2026-12-17: every sprint taken to the EPLAN door.** The
> author asked for all sprints finished. Sprints 1–6 are verified in the
> dev pod: .NET SDK 8 installed there, `dotnet build Olmeca.sln -c
> Release` green with 0 warnings, SmartPanel example runs (8 pages, 85
> devices, 42 connections, 11 dry-run insertions), and all 74 xUnit
> tests pass (executed via a reflection runner because vstest's testhost
> would not connect in the pod; the CI workflow file still needs the
> author to add it by hand and CI remains the canonical run). Three real
> bugs were found and fixed by that first compile/test cycle: two broken
> string literals in `Check()`, the shared `-XPLC` strip flagged as a
> duplicate tag across pages, and parts-catalog boundary resolution
> picking the larger frame. Sprints 7–13 are implemented and tested on
> the Olmeca side — macro contract + validator + authoring guide,
> scratch-proof procedures, host API with approval-bound execution,
> parts catalog with placeholder data, Bochica preflight, symbol-by-
> symbol backend, real 2027 host behind its symbol — and each stops
> exactly where real EPLAN or the author's machine begins, marked as
> such below. Nothing has run against real EPLAN, 2026 or 2027, and the
> macro files still do not exist.

> **Sprints 1–5 implemented in code (2026-12-17), none verified live yet.**
> Core, macro backend, PLC/terminal builders, layout engine and the 2027
> adapter exist as code with 25 xUnit tests and a runnable example. The
> code had not compiled when this block was written; the full run later
> the same day compiled and tested it in the dev pod (block above). The
> GitHub CI run is still waiting on the author adding
> `.github/workflows/ci.yml` by hand (the integration that pushes code
> has no workflows permission). Nothing has
> run against real EPLAN, 2026 or 2027. The macro catalog points at
> `$(MD_MACROS)\Olmeca\*.ema|emp|ems` files that do not exist yet — they
> are a contract, not a deliverable. Sprints 6–8 exist to close exactly
> those three gaps, in that order.

> **Name and repository (2026-12-17).** The framework is called **Olmeca**
> (pre-Columbian, like Bochica) precisely so the product name carries no
> EPLAN trademark. It lives in its own repository, `Canary-ECAD/olmeca`,
> not inside eplan-mcp: eplan-mcp and Bochica are consumers, not
> containers. The README carries the non-affiliation notice; EPLAN is
> mentioned only to state compatibility (nominative use).

> **EPLAN 2026 is the stable target (2026-12-17).** The scraped API
> documentation is 2026, the eplan-mcp script host and read helpers are
> proven there, and the installed user base is there. The core is
> runtime-independent (`netstandard2.0`, C# 7.3, nothing netfx-only or
> net8-only) so porting to 2027 is an adapter change and a recompile, not
> a rewrite. 2027 is validated after 2026 works, not before.

| # | Sprint | Phase | Status |
|---|---|---|---|
| 1 | Core skeleton and checkable plan, no EPLAN | A · Core | Done and verified 2026-12-17 (build + tests green in pod) |
| 2 | Macro backend and EPLAN 2026 adapter | B · Backends | Code done and compiling 2026-12-17, not verified live |
| 3 | PLC I/O, terminals, signalling, selector | A · Core | Done and verified 2026-12-17 (build + tests green in pod) |
| 4 | Symbol-by-symbol layout engine | B · Backends | Done and verified 2026-12-17 (build + tests green in pod) |
| 5 | EPLAN 2027 adapter on the same core | B · Backends | Code done and compiling 2026-12-17, not verified live |
| 6 | First CI compile and fixes | C · Verification | Compile/test verified in pod 2026-12-17; CI workflow file still author's to add |
| 7 | Olmeca macro project with variants | C · Verification | Contract + validator + guide done 2026-12-17; macros themselves need EPLAN |
| 8 | Real EPLAN 2026 scratch-project proof | C · Verification | Procedure + harness ready 2026-12-17; proof needs author's EPLAN |
| 9 | eplan-mcp script-host integration | D · Consumers | Olmeca-side host API done/tested 2026-12-17; eplan-mcp change described, not applied |
| 10 | Parts catalog: device kind → article | D · Consumers | Catalog/resolution/tests done 2026-12-17; EPLAN assignment unverified |
| 11 | Bochica integration | D · Consumers | Preflight + integration doc done 2026-12-17; Bochica change not applied |
| 12 | Symbol-by-symbol backend (`Function.Create`) | E · Depth | Backend implemented/tested 2026-12-17 at author's request; live proof pending |
| 13 | Real EPLAN 2027 validation | E · Depth | Real host implemented behind symbol 2026-12-17; live validation pending |

## Decisions

Recorded so they are not re-litigated every session. Changing one needs
the author to say so; the change gets a dated block in **Status** above.

1. **Framework, not skill, not DSL.** The deliverable is a C# library an AI
   writes programs against. A skill can later teach an agent to use it;
   the skill is not the product. No invented language: agents do not know
   it, and compile-time errors in C# are the cheapest validation there is.
2. **Name: Olmeca.** No EPLAN trademark in the product name. Compatibility
   is stated nominatively in the README with a non-affiliation notice.
3. **Own repository.** `Canary-ECAD/olmeca`. eplan-mcp (script host, write
   gate, read helpers) and Bochica (desktop app) consume Olmeca; neither
   contains it. Extraction later would cost more than a repo now.
4. **EPLAN 2026 stable, 2027 second.** Core `netstandard2.0` + C# 7.3 so
   .NET Framework 4.8 (2026, `Eplan.EplApi.*u.dll`) and .NET 8 (2027,
   `Eplan.EplApi.*Netu.dll`) both consume it. The 2027 `*u.dll` files are
   native twins and are never referenced.
5. **Macro backend first.** `HEServices.Insert.WindowMacro/PageMacro/
   SymbolMacro` with a variant index: geometry, symbols and cross-
   references already solved inside the macro. Symbol-by-symbol
   (`Function.Create`) is Sprint 12, only if real use shows macros falling
   short — it is roughly 60% of the total work and must not block the rest.
6. **Plan before write, always.** Every program compiles to a
   `ProjectPlan` that can be printed, diffed and validated with `Check()`
   before any backend touches EPLAN. `dry_run` shows the plan; the write
   gate (in eplan-mcp) approves it; only then does execution happen.
   First writes go to a scratch clone of the project, never the real one.
7. **No hand-written coordinates in the AI's program.** Placement belongs
   to the macro or to the layout engine. If the AI is computing X/Y, the
   framework has failed at its one job.
8. **Regeneration must not duplicate.** Operations carry their structure
   (e.g. `=MOTOR1+CAB`); the executor skips what already exists. EPLAN is
   neither declarative nor idempotent, so idempotence is Olmeca's problem
   to solve, not the user's.
9. **Not competing with EEC Pro.** If a client has EEC Pro, Bochica/Olmeca
   pilots it. Olmeca's own generator is for plain P8 users without an
   EEC Pro licence. Wrapping EEC Pro typicals is a consumer concern, not
   core scope.
10. **English everywhere in the repo.** Docs, comments, error messages,
    commit messages, example strings. The author talks Spanish; the repo
    does not.

## Principles

- **~1 line per device or output.** A motor output with protection,
  contactors, field terminals, motor and control is one `MotorStarter`
  call. Repetition is a loop; variants are typed enum parameters
  (`StartKind.Direct/Reversing/StarDelta/Vfd`, `ControlKind`,
  `ProtectionKind`), so an invalid variant fails at compile time, not
  inside EPLAN.
- **Errors as early as possible.** Compile time first (typed API), then
  `Check()` (parameters, duplicates, basic electrical rules with stable
  `OLM0xx` codes), then `dry_run`, then the write gate. An error that
  first surfaces inside the EPLAN project is a framework bug.
- **The plan knows nothing about EPLAN.** `ProjectPlan`/`PagePlan`/
  `DevicePlan`/`ConnectionPlan`/`OperationPlan` are plain data. Backends
  translate operations; the core never references `Eplan.EplApi.*`.
- **Catalog is data, not code.** Which macro file, symbol or article a
  builder maps to lives in a catalog the user can replace. No catalog
  entry, no builder — the executor fails loudly instead of guessing.
- **Connections are provoked, not drawn.** In the symbol-by-symbol route,
  terminals align on a column axis and EPLAN's autoconnect + regeneration
  creates the connection. Olmeca never draws connection lines.
- **Honest status.** Written ≠ compiled ≠ verified live. The roadmap
  distinguishes all three, per sprint, with dates.

## Architecture

```
AI-written C# program
        │  Project / Page / builders (typed, ~1 line per output)
        ▼
   ProjectPlan ──► Check() ──► dry_run report ──► write gate (eplan-mcp)
        │                                              │ approved
        ├──────────────┬───────────────────────────────┘
        ▼              ▼
 Macro backend    Layout engine (symbol-by-symbol plan)
 MacroCatalog     LayoutEngine.Place / Check / CrossReferences
 MacroPlanExecutor        │
        │                 ▼ (Sprint 12)
        ▼            Function.Create backend
 IEplanMacroHost
   ├─ InMemoryMacroHost        (tests, dry_run)
   ├─ Eplan2026Host            (behind EPLAN_2026_REAL, *u.dll)
   └─ Eplan2027 host           (behind EPLAN_2027_REAL, *Netu.dll)
```

| Project | Target | What it is |
|---|---|---|
| `src/Olmeca` | `netstandard2.0`, C# 7.3 | Core: `Project`, `Page`, builders (`Distribution`, `MotorStarter`, `PlcIo`, `Terminals`, `Signalling`, `SelectorMan0Auto`), plan types, `Check()`, macro catalog + executor, layout engine |
| `src/Olmeca.Eplan2026` | `netstandard2.0` | Stable adapter. Real host behind `EPLAN_2026_REAL`, compiled against the EPLAN 2026 Bin DLLs (not in this repo) |
| `src/Olmeca.Eplan2027` | `net8.0` | 2027 adapter: same core and executor, net8 runtime, `*Netu.dll` assemblies |
| `tests/Olmeca.Tests` | `net8.0`, xUnit | 25 tests, one file per sprint, no EPLAN required |
| `examples/SmartPanel` | `net8.0` | Complete panel (power + 4 motor outputs + PLC + door + terminals) in under 30 lines; prints plan counts and the `dry_run` actions |

Consumers (not in this repo): **eplan-mcp** preloads Olmeca in its Roslyn
script host (`compile_only` → `dry_run` → write gate) so an agent writes
Olmeca programs through the existing tools; **Bochica** embeds the same
library for its schematic-generation feature. Both are Sprints 9 and 11.

## Risks and known unknowns

- **CI has never run.** The code compiled and its 74 tests passed in the
  dev pod (2026-12-17), but vstest's testhost would not connect there, so
  tests ran through a reflection runner. The first real CI run (author
  adds the workflow) is still the canonical verdict.
- **Nothing verified against real EPLAN.** Insert signatures are verified
  against the scraped 2026 documentation (`Api/Asm/Insert`), not against a
  running EPLAN. Page creation is deliberately not invented: the 2026
  host throws if a page does not exist, because sheet formats and title
  blocks belong to the user. Sprint 8 will find out what else reality
  disagrees with.
- **The macro project does not exist.** Catalog defaults
  (`DISTRIBUTION.emp`, `MOTOR_STARTER.ema`, `PLC_IO.ema`, `TERMINALS.ema`,
  `SIGNALLING.ems` under `$(MD_MACROS)\Olmeca\`) are a naming contract.
  Until Sprint 7 builds those macros with the right variants and
  placeholders, the macro backend has nothing real to insert.
- **Variant semantics are assumed.** `MotorStarter` maps `StartKind` index
  → macro variant (Direct 0, Reversing 1, StarDelta 2, Vfd 3);
  `Distribution` variant is 1 with power meter, 0 without; `Signalling`
  variant 0, selector variant 1. The macro project must honour exactly
  this, or the catalog/builders change in Sprint 7 — one of the two, on
  purpose, recorded here.
- **Layout is a placement plan, not a drawing.** Sprint 4 proves no
  overlaps and column alignment on paper. Whether EPLAN autoconnect
  behaves as expected at those coordinates is Sprint 12's problem.
- **Two runtimes.** netfx (2026) and net8 (2027) with different assembly
  suffixes. The core avoids the issue; adapters and consumers cannot.
  Referencing a 2027 `*u.dll` native twin is the classic foot-gun.
- **EPLAN could close the door.** No extra API licence is needed today and
  scripts reach the full `Eplan.EplApi.*` surface; that is EPLAN's choice
  to keep. Olmeca stays a thin layer so the blast radius stays small.
- **Trademark.** Mitigated by the Olmeca name and the non-affiliation
  notice, not eliminated. No EPLAN logos, no implied endorsement, ever.

## Non-goals

- No skill, no DSL, no new language (Decision 1).
- No EEC Pro clone and no head-on competition with it (Decision 9).
- No panel-layout / 3D cabinet design in the core. `PageRole.PanelLayout`
  exists as a role; filling it is not on this roadmap.
- No article database of our own. Sprint 10 maps device kinds to the
  user's existing parts database; Olmeca does not ship one.
- No cloud/SaaS relay. EPLAN accepts no inbound control channel worth
  building on; Olmeca runs where EPLAN runs. (Explored and shelved
  2026-12-08; do not revive as if agreed.)
- No new OpenECraft fronts while Sprints 6–8 are open: closing the
  requested changes on PR #1022 and the PR #616 review come first there.

---

## Sprint 1 · Core skeleton and checkable plan, no EPLAN

**Status:** done and verified (2026-12-17): builds and its tests pass in
the dev pod (Sprint 6). CI run still pending the author's workflow file.

### Goal

A C# library that compiles and tests without EPLAN installed, where a
short program builds an inspectable operation plan and `Check()` catches
invalid parameters and duplicates before any backend exists. This sprint
proves the API shape: if the example program reads like the panel it
describes, the framework is on the right track; if it reads like API
plumbing, it is not.

### Context

- `ANALYSIS.md` (feasibility: host exists, full API reachable, two
  generation routes, read layer already wrapped in eplan-mcp)
- The raw-API pain this replaces, measured in eplan-mcp: 2,642 lines of
  read helpers (`MacroBoxes`, `Parts`, `TextPlacements`, `PropertyReader`,
  a `Safe` wrapper) just to read safely; opaque property names
  (`FUNC_DEVICETAG_FULLNAME`), `DMObjectsFinder` filters, nulls everywhere
- Reference panel: a public EPLAN project PDF (CIFP Politécnico de
  Santiago "Smart Panel") — incomer, 400 V distribution, 24 VDC control,
  VFD line, PLC, HMI. The example is modelled on that shape, not copied

### Tasks

#### A. Core types and plan

- [x] `Project(name, voltage, controlVoltage)` with `Page(name, role)`;
  roles: `Schematic`, `PowerDistribution`, `MotorOutput`, `PlcIo`,
  `Terminals`, `PanelLayout`
- [x] Plan as plain data: `ProjectPlan` → `PagePlan` → `DevicePlan`
  (tag, kind, optional part number, typed property bag, layout size),
  `ConnectionPlan` (source, target, potential), `OperationPlan`
  (kind, builder, macro variant, structure, parameters)
- [x] `BuildPlan()` compiles the program to a plan; `DeviceCount` /
  `ConnectionCount` for quick inspection
- [x] Escape hatches that stay honest: `Page.Device(tag, kind, partNumber)`
  and `Page.Connect(source, target, potential)` for whatever no builder
  covers yet

#### B. First builders

- [x] `Distribution(amps, lines, powerMeter)`: main breaker `-Q0`, optional
  power meter `-P1`, protected lines `-Q1..-Qn` wired L1/L2/L3, earth bar
  `-X0`; emits one `InsertPageMacro` operation (variant 1 with meter)
- [x] `MotorStarter(n, kw, amps, start, control, protection, cableMm2)`:
  protection (motor breaker, or fuses + thermal relay), contactors per
  start type (Direct ×1, Reversing ×2, StarDelta ×3 + timer, Vfd drive),
  field terminal strip, motor in `+FLD`, phase + PE connections, control
  devices per `ControlKind`; emits one `InsertWindowMacro` operation with
  variant = `StartKind` index and structure `=MOTOR{n}+CAB`
- [x] Cable cross-section defaults from `Project.MinCableMm2(amps)`
  (guideline table, Cu/PVC approx. method B2) when not given

#### C. Validation and proof

- [x] `Check()` with stable codes: `OLM001/002` unsupported voltages
  (power 230/400, control 24/230), `OLM003` duplicate page, `OLM004`
  duplicate tag, `OLM005` connection without potential (warning),
  `OLM006` connection to missing device, `OLM010/011` non-positive
  kW/amps, `OLM020` protection setting inconsistent with rated current
  (ratio outside 0.8–1.25), `OLM021` undersized cable
- [x] `EnsureValid()` throws on the first error-severity issue
- [x] Example program: incomer + 4 motor outputs (all four start kinds)
  in a loop; 7 xUnit tests (`Sprint1Tests`) covering plan shape, variant
  mapping, star-delta device set, and the error codes above
- [x] Compile + tests green (verified in dev pod 2026-12-17, Sprint 6;
  CI run pending author's workflow file)

### Out of scope

- Any reference to `Eplan.EplApi.*` in the core. Ever.
- Coordinates. Builders emit operations and logical connections only.
- PLC, terminals, signalling builders (Sprint 3).

### Done when

- The example builds the expected plan (5 pages, ≥30 devices, ≥28
  connections) and the 7 tests pass in CI without Windows or EPLAN.
- An invalid parameter fails at compile time or in `Check()` with a stable
  code — never inside EPLAN.

### Agent prompt

> Implement Sprint 1 of Olmeca: a C# library (`netstandard2.0`, C# 7.3)
> that compiles without EPLAN. `Project`/`Page` with typed builders
> `Distribution` and `MotorStarter` (Direct/Reversing/StarDelta/Vfd),
> compiling to an inspectable `ProjectPlan` validated by `Check()` with
> stable `OLM0xx` codes. Include the SmartPanel example (incomer + 4 motor
> outputs in a loop) and xUnit tests that pass without Windows or EPLAN.
> Stable target is EPLAN 2026; the core stays runtime-independent for the
> 2027 port. It is a programming framework, not a skill and not a DSL:
> short C# against typed builders, no hand-written coordinates.

---

## Sprint 2 · Macro backend and EPLAN 2026 adapter

**Status:** code done (2026-12-17). **Not verified against real EPLAN**;
the real host compiles only behind `EPLAN_2026_REAL` with the EPLAN 2026
Bin DLLs, which are not in this repo and not in the dev environment.

### Goal

Execute a validated plan by inserting macros — the route where geometry
is already solved — with `dry_run` showing exactly what would happen and
regeneration never duplicating what exists. The 2026 adapter is the
stable target; everything EPLAN-specific hides behind one host interface
so tests run without EPLAN.

### Context

- Signatures verified in the scraped 2026 documentation
  (`Api/Asm/Insert`): `Insert.WindowMacro(string, int, Page, PointD,
  MoveKind)`, `Insert.PageMacro(string, Page, Project, bool)`,
  `Insert.SymbolMacro(string, int, Page, PointD, MoveKind)`;
  `PointD` from `Eplan.EplApi.Base`
- eplan-mcp script host already provides Roslyn compile, `compile_only`,
  `dry_run`, write gate and a safety analyzer; Olmeca plugs into that flow
  in Sprint 9, so the executor's report is shaped for it now
- Macro variant semantics assumed here are listed under **Risks**; Sprint 7
  must honour or renegotiate them

### Tasks

#### A. Catalog and executor (core, no EPLAN)

- [x] `MacroCatalog`: builder → (operation kind, file pattern with
  substitutable `{variant}`); `MacroCatalog.Default()` with the five
  contract files under `$(MD_MACROS)\Olmeca\`
- [x] `IEplanMacroHost`: `PageExists`, `EnsurePage`, `StructureExists`,
  `InsertWindowMacro`, `InsertPageMacro`, `InsertSymbolMacro` — the whole
  surface a backend needs from the host
- [x] `MacroPlanExecutor.Execute(plan, host, dryRun)`: dry-run touches no
  host and returns the action list; real run ensures pages, skips
  operations whose structure already exists (reported in `Skipped`, never
  duplicated), places window/symbol macros in default 80 mm columns
- [x] Unknown builder fails loudly (`InvalidOperationException`), never a
  silent skip; non-macro operation kinds rejected by this backend
- [x] `InMemoryMacroHost` for tests and dry-run; 5 xUnit tests
  (`Sprint2Tests`): dry-run purity, variant insertion, idempotent
  regeneration, unknown-builder failure, adapter facts

#### B. EPLAN 2026 adapter

- [x] `src/Olmeca.Eplan2026` (`netstandard2.0`, loadable by the netfx
  script host); `Eplan2026Info` declares version, runtime and the
  `u.dll` assembly suffix
- [x] `Eplan2026Host` behind `EPLAN_2026_REAL`: implements
  `IEplanMacroHost` with `HEServices.Insert`, page/structure resolution
  supplied by the host application (eplan-mcp already reads projects)
- [x] Deliberate refusal: `EnsurePage` throws if the page does not exist.
  Olmeca does not invent sheet formats or title blocks; those belong to
  the user. (Revisit in Sprint 8 if reality demands page creation.)
- [ ] Compile the real host against the 2026 Bin DLLs and insert one macro
  into a scratch project (Sprint 8)

### Out of scope

- Creating pages, sheet formats, title blocks, project structure beyond
  what operations carry.
- Placeholder/value-set assignment on inserted macros (Sprint 7/8 will
  show what is actually needed; do not build it speculatively).
- eplan-mcp integration itself (Sprint 9).

### Done when

- From a short program, `dry_run` lists the exact macro insertions
  (file, variant, page, structure) and a real run against the in-memory
  host inserts them; regenerating skips existing structures.
- The 2026 adapter compiles in CI (without the real host) and its
  unverified status is stated wherever it is mentioned.

### Agent prompt

> Implement Sprint 2 of Olmeca: the macro backend. In the core, a
> replaceable `MacroCatalog` (builder → macro file + operation kind), an
> `IEplanMacroHost` interface, and a `MacroPlanExecutor` with `dry_run`
> (touches no host, returns the action list) and idempotent regeneration
> (skip existing structures, report them). Add `src/Olmeca.Eplan2026`
> with the real host behind `EPLAN_2026_REAL` using the documented
> `HEServices.Insert.WindowMacro/PageMacro/SymbolMacro` signatures —
> verify signatures in the scraped 2026 docs, never guess them. Tests run
> against an in-memory host; nothing may claim live EPLAN verification.

---

## Sprint 3 · PLC I/O, terminals, signalling, selector

**Status:** done and verified (2026-12-17): builds and its tests pass in
the dev pod (Sprint 6).

### Goal

The builders a real panel needs beyond power: PLC I/O cards with checked
addresses, numbered field terminals, door signalling and the MAN-0-AUTO
selector — so the complete example panel (power + control + terminals)
comes out of a program under 30 lines.

### Context

- Sprint 1 builders and `Check()` codes; this sprint extends both
- Reference panel shape: PLC DI/DO cards, door devices, field terminal
  strips `-X1`/`-X2`
- Address/terminal duplication is the classic silent schematic bug; it is
  an error here, always, no warning level

### Tasks

#### A. Builders

- [x] `PlcSignal(address, text)` and `Page.PlcIo(cardTag, kind, signals)`:
  card device + one channel device per signal (`plc_channel` with
  `plc_address` and function text), DI/DO potential by address prefix,
  wired to the `-XPLC` strip; one `InsertWindowMacro` operation
- [x] `Page.Terminals(stripTag, count, cableMm2, start)`: numbered
  terminals from `start`, each with cross-section and layout size
  (6×60 mm); one `InsertWindowMacro` operation
- [x] `Page.Signalling(running, fault, power)`: door lamps `-H0/-H1/-H2`
  on `+24V`; `InsertSymbolMacro` variant 0
- [x] `Page.SelectorMan0Auto(tag, emergencyStop)`: selector, start/stop
  pushbuttons, emergency stop `-S9`; `InsertSymbolMacro` variant 1
- [x] Control/protection variants completed in `MotorStarter`:
  `ControlKind.Plc/Pushbuttons/SelectorMan0Auto`,
  `ProtectionKind.MotorBreaker/FusesAndThermal`

#### B. Validation and proof

- [x] New `Check()` rules: `OLM030` duplicate PLC address (error),
  `OLM031` suspicious PLC address (warning; not starting I/Q),
  `OLM032` duplicate terminal (error)
- [x] Example extended to the full panel: power, 4 motors, PLC DI16+DO16,
  door page, `-X1`×24 + `-X2`×12 terminals — under 30 lines, prints plan
  counts and `dry_run` actions
- [x] 6 xUnit tests (`Sprint3Tests`): channels created, duplicate address
  and terminal errors, numbering from `start`, selector/signalling device
  set, fuses+thermal variant
- [x] Compile + tests green (verified in dev pod 2026-12-17, Sprint 6)

### Out of scope

- Analogue I/O semantics beyond address strings; safety PLC; bus systems
  (Profinet/EtherCAT topology is a consumer concern until real use asks).
- Terminal strip accessories (end brackets, bridges, markers) — the macro
  owns those.

### Done when

- The full example panel builds and validates from <30 lines, and
  duplicating a PLC address or a terminal number is a `Check()` error
  with a stable code, covered by tests.

### Agent prompt

> Implement Sprint 3 of Olmeca: builders `PlcIo` (card + channels with
> addresses and function texts), `Terminals` (numbered field strip),
> `Signalling` (door lamps) and `SelectorMan0Auto` (with emergency stop),
> plus the control/protection variants in `MotorStarter`. Extend
> `Check()` with duplicate PLC address (`OLM030`), suspicious address
> (`OLM031`) and duplicate terminal (`OLM032`) rules. Extend the
> SmartPanel example to the full panel in under 30 lines and cover
> everything with xUnit tests. No EPLAN references in the core.

---

## Sprint 4 · Symbol-by-symbol layout engine

**Status:** done and verified (2026-12-17) as a placement plan: builds
and its tests pass in the dev pod. The backend that turns placements into `Function.Create` calls is
Sprint 12 and starts only if macros fall short in real use.

### Goal

Prove, without EPLAN, that devices can be placed on a page grid with no
overlaps, straight potentials and usable cross-references — the hard 60%
of the symbol-by-symbol route, isolated as a checkable plan before anyone
writes the backend. If this plan cannot be made clean on paper, the
backend must not be built.

### Context

- `Function.Create(Page, SymbolVariant, PointD, PointD)` verified in the
  scraped 2026 documentation; connections are provoked by terminal
  alignment + regeneration, never drawn
- Device sizes come from the plan (`DevicePlan.WidthMm/HeightMm`, defaults
  45×90 mm; VFD 90×180, terminal 6×60)
- Default page: usable A3 landscape (400×277 mm, 20 mm margins)

### Tasks

#### A. Placement

- [x] `LayoutOptions` (page size, margins, column/row gaps) and
  `LayoutEngine.Place(plan)`: devices flow down a column, wrap to a new
  column when the page height runs out, fail loudly when the page width
  runs out (no silent overflow, no shrinking)
- [x] `Placement` with tag, page, X/Y, size, column index, and
  `ConnectionX` (column axis) for autoconnect alignment
- [x] `LayoutEngine.Check(placements)`: pairwise overlap detection per
  page, reported as `OLM040`

#### B. References and potentials

- [x] `CrossReferences(placements)`: every device → page/column, the raw
  material for EPLAN cross-reference text
- [x] `PotentialColumns(plan, placements)`: per potential, the connection
  X values of its devices — detects potentials that jump columns and will
  need interruption points in the backend
- [x] 5 xUnit tests (`Sprint4Tests`): no overlaps on the full example,
  one vertical band per column, cross-references cover every device,
  potentials tracked (L1, PE), oversized page fails loudly
- [x] Compile + tests green (verified in dev pod 2026-12-17, Sprint 6)

### Out of scope

- The `Function.Create` backend, symbol selection, property assignment
  (Sprint 12).
- Aesthetic layout: wire-number placement, text collision, title-block
  avoidance beyond margins. Legible beats pretty; pretty is later.
- Multi-page flow of one builder's devices. A page that does not fit is
  an error the program author fixes by splitting pages.

### Done when

- The full example panel places with zero `OLM040` overlaps, every device
  has a cross-reference, and an oversized page fails with a clear error —
  all in tests, no EPLAN involved.

### Agent prompt

> Implement Sprint 4 of Olmeca: a symbol-by-symbol layout engine as a
> checkable placement plan, no EPLAN. `LayoutEngine.Place` puts each
> page's devices in grid columns (A3 landscape defaults) with no overlaps
> and a shared connection axis per column; `Check` reports overlaps as
> `OLM040`; `CrossReferences` and `PotentialColumns` expose where every
> device and potential lives. Oversized pages fail loudly. Cover with
> xUnit tests on the full SmartPanel example. Do not build the
> `Function.Create` backend — that is Sprint 12.

---

## Sprint 5 · EPLAN 2027 adapter on the same core

**Status:** code done (2026-12-17). **Not verified against real EPLAN
2027**; no 2027 install in the dev environment.

### Goal

Prove the runtime-independence bet on paper: the same core, catalog,
executor and example run under .NET 8 for EPLAN 2027, with the adapter
documenting exactly what changes (runtime, assembly suffix) and what does
not (the whole API surface Olmeca uses).

### Context

- EPLAN 2026: .NET Framework 4.8, managed assemblies `Eplan.EplApi.*u.dll`
- EPLAN 2027: .NET 8, managed assemblies `Eplan.EplApi.*Netu.dll`; the
  2027 `*u.dll` files are native twins, never to be referenced
- eplan-mcp script host already distinguishes netfx (2026) from net8
  (2027+); Olmeca mirrors that split instead of inventing its own

### Tasks

- [x] `src/Olmeca.Eplan2027` (`net8.0`) referencing the unchanged
  `netstandard2.0` core; `Eplan2027Info` declares version, runtime,
  `Netu.dll` suffix, and `CreateExecutor()` for any `IEplanMacroHost`
- [x] Adapter header documents the 2026→2027 deltas and the
  not-verified-live status, including how the real host will compile
  (`EPLAN_2027_REAL` + `*Netu.dll` references)
- [x] 2 xUnit tests (`Sprint5Tests`): adapter facts differ from 2026 where
  they must; the Sprint 3 example plan executes through the 2027 executor
  against the in-memory host with no core changes
- [x] Compile + tests green (verified in dev pod 2026-12-17, Sprint 6); live 2027 proof is Sprint 13

### Out of scope

- The real 2027 host implementation (Sprint 13, after 2026 is proven).
- Any core change to accommodate 2027. If the core needs one, that is a
  finding to record here, not a silent edit.

### Done when

- CI builds the 2027 adapter and its tests pass, with the core untouched
  since Sprint 4.

### Agent prompt

> Implement Sprint 5 of Olmeca: `src/Olmeca.Eplan2027` on `net8.0`
> referencing the unchanged `netstandard2.0` core. Document what changes
> versus 2026 (runtime, `*Netu.dll` vs `*u.dll`, native-twin warning) and
> what does not (the `HEServices.Insert` surface). Provide
> `CreateExecutor()` and tests proving the Sprint 3 example runs through
> the 2027 executor with zero core changes. State plainly that nothing is
> verified against real EPLAN 2027.

---

## Sprint 6 · First CI compile and fixes

**Status:** compile/test half done in the dev pod (2026-12-17, see Status
block: build green 0 warnings, example runs, 74/74 tests pass via
reflection runner, three real bugs fixed). Still blocked on the author adding
`.github/workflows/ci.yml` by hand — the integration that pushes code to
this repo has no workflows permission (403), by design. The workflow
content is ready: checkout, setup-dotnet 8.0.x, `dotnet build Olmeca.sln
-c Release`, `dotnet test`, run the SmartPanel example.

### Goal

The first honest compile. Everything written in Sprints 1–5 either builds
and passes its 25 tests in CI, or the failures get fixed here — in the
open, with the roadmap updated to match reality.

### Context

- No usable .NET SDK in the dev environment when Sprints 1–5 were
  written; code was written to C# 7.3 in the core and net8 idioms only in
  tests/example/adapters
- CI runs on Ubuntu: it proves core, executor, layout, tests and example.
  It cannot prove anything about real EPLAN (Sprints 8/13) and must not
  be described as if it does

### Tasks

#### A. Get CI running

- [ ] Author adds `.github/workflows/ci.yml` (English step names: Build /
  Tests (no EPLAN) / SmartPanel example)
- [ ] First run observed end to end; result recorded here with date and
  run link, pass or fail

#### B. Fix what it finds

- [ ] Compile errors fixed at the root; no warning suppression to make it
  green, no test weakened to pass
- [ ] If a test expectation was wrong (not the code), fix the test and say
  so in the commit message
- [ ] Example output sanity-checked: page/device/connection counts and
  `dry_run` action list match what the README claims

#### C. Close the honesty gap

- [ ] Status table and Sprints 1/3/4/5 status lines updated from "compile
  pending CI" to the verified state, with date
- [ ] README status section updated to match

### Out of scope

- New features. This sprint only makes existing code true.
- Real-EPLAN verification of any kind.

### Done when

- CI is green on `main`: solution builds, 25 tests pass, example runs.
- The roadmap no longer contains "has not compiled yet" anywhere.

### Agent prompt

> Sprint 6 of Olmeca: make CI green. The author has added
> `.github/workflows/ci.yml`; read the failing run, fix compile/test
> failures at the root (no warning suppression, no weakened tests), and
> update ROADMAP.md/README.md status lines to the verified state with the
> date and run link. No new features. If a failure reveals a design
> problem rather than a detail error, stop and report it instead of
> patching around it.

---

## Sprint 7 · Olmeca macro project with variants

**Status:** contract side done (2026-12-17): `MacroContract` manifest +
on-disk validator with tests, `docs/MACROS.md` authoring guide. The
macros themselves need the author's EPLAN 2026 machine; macros are
authored in EPLAN, not in code.

### Goal

The five catalog contract files become real macros with the variants the
builders already emit, so the macro backend has something true to insert.
This is the sprint where assumed variant semantics meet EPLAN reality.

### Context

- Contract: `$(MD_MACROS)\Olmeca\DISTRIBUTION.emp` (page macro; variant 0
  plain, 1 with power meter), `MOTOR_STARTER.ema` (window macro; variants
  0 Direct, 1 Reversing, 2 StarDelta, 3 Vfd), `PLC_IO.ema`,
  `TERMINALS.ema`, `SIGNALLING.ems` (symbol macro; variant 0 lamps,
  1 selector)
- Builders emit parameters per operation (`kw`, `amps`, `control`,
  `protection`, `cable_mm2`, card, strip, count…); which of these become
  macro placeholders/value sets is decided here, from what EPLAN actually
  supports on insert — verified in the 2026 docs / live, not assumed
- Macros are drawn once, by hand, to the author's standards (symbols,
  texts, cross-references). Olmeca does not generate macro geometry

### Tasks

#### A. Macro project

- [ ] Macro project created in EPLAN 2026; the five files exist with the
  exact names and variant counts above
- [ ] Each variant checked device by device against what the builder's
  plan claims (protection, contactors, timer, drive, terminals, motor,
  control devices) — plan and macro must describe the same circuit
- [ ] Placeholders/value sets defined for the parameters that vary per
  insertion; the rest documented as fixed in the macro

#### B. Contract reconciliation

- [ ] Where reality disagrees with the assumed contract (variant order,
  page vs window macro, parameter handling), change one side on purpose
  and record the decision in this roadmap
- [ ] Catalog defaults updated if file names/paths change; tests updated
  in the same commit
- [ ] Macro files versioned somewhere durable (this repo if licence/size
  allow, otherwise documented location + version note here)

### Out of scope

- Inserting them via Olmeca (Sprint 8).
- A macro library for every panel type. Five macros, done well.
- EEC Pro typicals.

### Done when

- All five macro files exist with the contracted variants, each variant's
  device set matches its builder's plan, and every builder parameter is
  either a placeholder, a value set, or documented as fixed.

### Agent prompt

> Sprint 7 of Olmeca is macro authoring in EPLAN 2026 with the author;
> your job is the contract side. Verify each macro variant's device set
> against the corresponding builder plan in `src/Olmeca`, list every
> mismatch, and reconcile catalog/builders/tests where the author decides
> the code side changes. Record decisions in ROADMAP.md. Never claim a
> macro exists or matches until the author shows it in EPLAN.

---

## Sprint 8 · Real EPLAN 2026 scratch-project proof

**Status:** procedure ready (2026-12-17): `docs/EPLAN2026-PROOF.md` +
`examples/SmartPanelProof` harness. The proof itself needs the author's
EPLAN 2026 machine and Sprint 7's macros.

### Goal

The first end-to-end truth: a short Olmeca program generates a real panel
in a scratch EPLAN 2026 project via macro insertion, regenerating does
not duplicate, and every surprise reality produces is recorded and fixed.

### Context

- `Eplan2026Host` behind `EPLAN_2026_REAL`, compiled against
  `Eplan.EplApi.DataModelu.dll` / `HEServicesu.dll` from the 2026 Bin
- Host application supplies page/structure resolution; `EnsurePage`
  currently throws for missing pages (sheet formats belong to the user) —
  this sprint decides whether that stance survives contact with reality
- Writes go to a scratch clone only. The author's real projects are not
  test fixtures

### Tasks

#### A. Compile the real host

- [ ] Adapter built with `EPLAN_2026_REAL` and Bin references on the
  author's machine; signature mismatches vs the scraped docs fixed and
  noted here (docs vs reality is a finding, not an embarrassment)
- [ ] Minimal harness: run the SmartPanel example program against a
  scratch project, `dry_run` first, print the report, then execute

#### B. Generate and inspect

- [ ] Distribution page macro, four motor window macros (all start
  variants), PLC, terminals and signalling inserted; result inspected in
  EPLAN by the author: devices, tags, structures, cross-references,
  potentials
- [ ] Regenerate the same program: existing structures skipped, zero
  duplicates, report says what was skipped
- [ ] Change one parameter (e.g. a motor's kW/amps) and regenerate:
  behaviour observed and documented — update, duplicate or ignore is a
  decision to record, not an accident to ship

#### C. Record reality

- [ ] Every gap found (page creation, placeholder assignment, structure
  naming, insertion point/columns, locking/transactions) becomes a task
  here or a new sprint, with the fix or the explicit deferral
- [ ] Status lines for Sprints 2 and 8 updated with what is now verified
  live, dated

### Out of scope

- eplan-mcp/Bochica integration (Sprints 9/11) — a console harness is
  enough here.
- Symbol-by-symbol generation.
- Performance. One panel, correct, beats a hundred panels, wrong.

### Done when

- The SmartPanel example generates a correct, author-inspected panel in a
  scratch EPLAN 2026 project from a <30-line program, and regenerating it
  duplicates nothing.

### Agent prompt

> Sprint 8 of Olmeca: prove it in real EPLAN 2026 with the author.
> Compile `Olmeca.Eplan2026` with `EPLAN_2026_REAL` against the 2026 Bin
> DLLs, run the SmartPanel program against a scratch project only
> (`dry_run` first), and verify insertion, tags, structures and
> idempotent regeneration with the author inspecting in EPLAN. Record
> every docs-vs-reality mismatch and gap in ROADMAP.md; fix code where
> the code is wrong. Never write to a real project.

---

## Sprint 9 · eplan-mcp script-host integration

**Status:** Olmeca side done (2026-12-17): `HostApi` dry-run report +
approval-bound execution with tests, `docs/INTEGRATION-ECPLAN-MCP.md`
based on the real eplan-mcp code. The eplan-mcp-side change is described
there, not applied; live flow still depends on Sprint 8.

### Goal

An agent working through eplan-mcp writes Olmeca programs instead of raw
API scripts: Olmeca types preloaded in the Roslyn script host,
`compile_only` catches type errors, `dry_run` shows the plan and the
executor report, the existing write gate approves, execution inserts.

### Context

- eplan-mcp already has: script host (netfx on 2026, net8 on 2027+),
  `compile_only`, `dry_run`, write gate, safety analyzer, ~290 tools, and
  the read helpers (2,642 lines) that resolve pages/structures Olmeca's
  host interface needs
- Olmeca stays a library; eplan-mcp references it. No Olmeca code moves
  into eplan-mcp and no MCP concepts leak into Olmeca's core

### Tasks

#### A. Preload and compile

- [ ] Olmeca assemblies referenced/preloaded in the script host for both
  runtimes; a script using `Project`/builders compiles with
  `compile_only` and type errors surface as compile errors
- [ ] Safety analyzer rules reviewed against Olmeca usage (no new holes:
  Olmeca programs must not bypass the write gate by construction)

#### B. Dry-run and write flow

- [ ] `dry_run` returns `Check()` issues + executor action list in a form
  an agent can read and a human can approve
- [ ] Approved execution runs against the real host with page/structure
  resolution from eplan-mcp's read layer; first writes to a scratch clone
- [ ] End-to-end demo recorded: agent prompt → Olmeca program → dry-run →
  approval → generated pages in scratch project

#### C. Teach the agent

- [ ] eplan-scripting skill updated with the Olmeca route: when to write
  an Olmeca program vs a raw script, the builder catalog, the
  plan/check/dry-run discipline. (The skill teaches; Olmeca is still the
  framework — Decision 1)

### Out of scope

- New MCP tools beyond what the flow needs; Olmeca does not grow an MCP
  surface of its own.
- Bochica (Sprint 11).

### Done when

- Through eplan-mcp alone, an agent generates the SmartPanel panel into a
  scratch project with compile-time errors, a readable dry-run and the
  write gate in between — no raw `Eplan.EplApi.*` in the agent's program.

### Agent prompt

> Sprint 9 of Olmeca: integrate into eplan-mcp's script host. Preload
> Olmeca for netfx (2026) and net8 (2027+), wire `Check()` + executor
> report into `dry_run`, keep the existing write gate as the only path to
> execution, and prove it end to end into a scratch project. Update the
> eplan-scripting skill with the Olmeca route. Olmeca's core gains no MCP
> concepts; eplan-mcp gains no copied Olmeca code.

---

## Sprint 10 · Parts catalog: device kind → article

**Status:** catalog side done (2026-12-17): `PartsCatalog` with range
exact resolution, file format, `OLM050` no-match warning, placeholder
seed data and tests; `docs/PARTS-CATALOG.md`. Article assignment inside
EPLAN remains unverified (Sprint 8 territory).

### Goal

Generated devices carry real articles from the user's parts database:
builder kind + parameters (kW, amps, start type…) resolve to a part
number, so the parts list/BOM comes out of generation instead of being
typed afterwards.

### Context

- `DevicePlan.PartNumber` already exists and is currently only settable
  by hand via `Page.Device(...)`; builders leave it empty
- eplan-mcp's read layer already wraps the parts database (`Parts.cs`);
  assignment mechanics (which property, which API call) are verified
  against the 2026 docs/live before coding
- Olmeca ships no article database (non-goal): the catalog maps to the
  user's database and is replaceable data, like the macro catalog

### Tasks

#### A. Catalog shape

- [ ] `PartsCatalog`: (device kind, parameter ranges) → part number, with
  the same replaceable-data discipline as `MacroCatalog`; a small default
  covering the SmartPanel device kinds, clearly marked as example data
- [ ] Resolution rules: exact match, range match (contactor by kW,
  breaker by amps/setting), no match = `Check()` warning with a stable
  code, never a guessed article
- [ ] Builders resolve part numbers into the plan; `dry_run` shows them

#### B. Assignment in EPLAN

- [ ] Executor/host assigns articles on inserted devices via the verified
  API route; scratch-project proof with the author inspecting the parts
  list
- [ ] Regeneration with a changed parameter updates the article or reports
  why not — behaviour decided and recorded, as in Sprint 8

#### C. Tests

- [ ] Unit tests: range resolution boundaries, no-match warning, catalog
  override; existing tests unchanged in intent

### Out of scope

- Pricing, availability, supplier data. Part number only.
- Creating articles in the user's database. Read/assign, never invent.

### Done when

- The SmartPanel panel generates with articles assigned from the catalog,
  the parts list in the scratch project matches the plan, and an
  unresolvable device is a visible warning, not a silent blank.

### Agent prompt

> Sprint 10 of Olmeca: parts catalog. Add a replaceable `PartsCatalog`
> mapping device kind + parameters (kW/amps ranges) to part numbers from
> the user's database; builders resolve into the plan, `dry_run` shows
> them, no-match is a `Check()` warning with a stable code. Verify the
> article-assignment API route in the 2026 docs/live before coding, and
> prove it in a scratch project with the author. Olmeca ships example
> mappings only, never an article database.

---

## Sprint 11 · Bochica integration

**Status:** Olmeca side done (2026-12-17): `Preflight` macro-presence
checks with tests, `docs/INTEGRATION-BOCHICA.md` based on the real
Bochica code. The Bochica-side change is described, not applied. Bochica is the author's Windows desktop app for working with
EPLAN Electric P8 through an AI agent.

### Goal

Bochica gains schematic generation as a feature, not a fork: it embeds
Olmeca, the agent writes Olmeca programs inside Bochica's existing
plan/approval/undo flow, and plain-P8 users without EEC Pro get the
generator Decision 9 promises them.

### Context

- Bochica already bundles eplan-mcp and related skills, supports local and
  cloud models, and has strict-privacy offline mode, plan/approval modes
  and undo — Olmeca generation must respect all of them, especially
  offline (no catalog or macro fetch from the network, ever)
- If the client has EEC Pro, Bochica pilots it; Olmeca generation is the
  no-EEC-Pro path. The two must not fight over the same project

### Tasks

#### A. Embed

- [ ] Olmeca referenced by Bochica; version pinned and recorded; update
  path documented (who bumps it, how often)
- [ ] Generation flow inside Bochica: program → `Check()` → dry-run report
  in the approval UI → execute → undo covers the insertion

#### B. Product shape

- [ ] First-run experience: macro project presence checked, missing macros
  explained in plain language with the fix, not a stack trace
- [ ] Demo: 2-minute real generation video from Bochica (real EPLAN, real
  panel — no invented footage)
- [ ] Pricing/freemium thinking recorded as a decision block if the author
  makes one; not decided by the agent

### Out of scope

- Bochica features unrelated to generation (code signing, onboarding
  friction, distribution are Bochica's own roadmap).
- EEC Pro piloting changes.

### Done when

- From Bochica, with approval and undo working, a user generates the
  SmartPanel panel into a scratch EPLAN project, offline mode included.

### Agent prompt

> Sprint 11 of Olmeca: embed it in Bochica. Reference the library (pinned
> version), put program → `Check()` → dry-run → approval → execute → undo
> inside Bochica's existing flow, respect strict-privacy offline mode,
> and handle missing macros with a plain-language fix. Prove it in a
> scratch project. Do not fork Olmeca code into Bochica and do not touch
> EEC Pro piloting.

---

## Sprint 12 · Symbol-by-symbol backend (`Function.Create`)

**Status:** backend implemented and tested (2026-12-17) at the author's
explicit request to finish all sprints, gate notwithstanding:
`SymbolBackend` (symbol catalog contract, `ISymbolHost`, executor with
dry-run/idempotence/connection-alignment checks, in-memory host, tests).
Live `Function.Create` proof in a scratch project is still pending; the
macro backend remains the primary route.

### Goal

Execute the Sprint 4 placement plan directly: create functions from
symbols at layout coordinates, assign properties/articles, align
terminals so autoconnect + regeneration creates connections, and produce
cross-references — generation without a macro project.

### Context

- `Function.Create(Page, SymbolVariant, PointD, PointD)` and property
  assignment via `FunctionPropertyList`, verified in the 2026 docs;
  connection regeneration via `Generate`/connection update
- Symbol selection is catalog data again: device kind → symbol library +
  variant, replaceable, no guessing
- This is the ~60% of the work the macro route avoided; it is split into
  batches with their own verification, like any big sprint

### Tasks

#### A. Symbols and placement

- [ ] Symbol catalog (kind → library/variant) with defaults for the
  SmartPanel kinds; missing symbol = loud failure before writing
- [ ] Backend executes placements: create function, set tag/structure,
  properties from the plan, article from Sprint 10's catalog
- [ ] Scratch proof: one motor output page generated symbol-by-symbol,
  author-inspected

#### B. Connections and references

- [ ] Terminal alignment from `ConnectionX`; regeneration triggered;
  resulting connections compared against the plan's `ConnectionPlan` list
  — every planned connection exists, no extras
- [ ] Potentials that jump columns get interruption points
  (`PotentialColumns` from Sprint 4 drives this)
- [ ] Cross-reference text from `CrossReferences` applied where EPLAN
  does not generate it itself

#### C. Parity

- [ ] Full SmartPanel generated symbol-by-symbol; side-by-side with the
  macro-generated version; differences listed and judged by the author
- [ ] Idempotent regeneration, same contract as the macro backend

### Out of scope

- Replacing the macro backend. Both routes coexist; the program does not
  change, the backend choice does.
- Aesthetic perfection. Legible, correct, complete — in that order.

### Done when

- The SmartPanel panel generates symbol-by-symbol into a scratch project
  with connections matching the plan exactly, and the author judges it
  usable next to the macro version.

### Agent prompt

> Sprint 12 of Olmeca (only if the author has opened the gate): the
> symbol-by-symbol backend. Execute Sprint 4 placements via
> `Function.Create` with a replaceable symbol catalog, assign properties
> and articles, align terminals for autoconnect, regenerate, and verify
> created connections match the plan exactly in a scratch project. Batch
> it: one motor page first, full panel second, parity report last. The
> macro backend stays; programs do not change between backends.

---

## Sprint 13 · Real EPLAN 2027 validation

**Status:** host implemented (2026-12-17) behind `EPLAN_2027_REAL`
mirroring 2026, `docs/EPLAN2027.md` procedure ready. Live validation
depends on Sprint 8 (2026 proven) and an EPLAN 2027 install on the
author's machine.

### Goal

The Sprint 5 bet, cashed: the same core, catalog, macros and example
generate the same panel in real EPLAN 2027, with the real host compiled
against `*Netu.dll` assemblies.

### Context

- 2027: .NET 8 runtime, `Eplan.EplApi.*Netu.dll` managed assemblies,
  `*u.dll` native twins never referenced
- The 2027 documentation exists only as the author's RAG (no markdown
  corpus); API facts are verified there or by live introspection

### Tasks

- [ ] Real 2027 host implemented behind `EPLAN_2027_REAL`, mirroring the
  2026 host; any API surface difference recorded here
- [ ] SmartPanel generated into a scratch 2027 project; author-inspected;
  regeneration idempotent
- [ ] eplan-mcp net8 script host runs the same Olmeca program (Sprint 9
  flow) against 2027
- [ ] Decision recorded: does 2027 become the stable target, and when?
  (Author's call, dated block in **Status**.)

### Out of scope

- Dropping 2026 support. Both adapters live until the author says
  otherwise.
- 2027-only features in the core.

### Done when

- The same <30-line program generates the panel in real EPLAN 2027 and
  regenerates without duplicates, with the core unchanged since Sprint 4.

### Agent prompt

> Sprint 13 of Olmeca: validate in real EPLAN 2027 with the author.
> Implement the real host behind `EPLAN_2027_REAL` against the
> `*Netu.dll` assemblies (never the native `*u.dll` twins), generate the
> SmartPanel panel into a scratch 2027 project, verify idempotent
> regeneration, and record every 2026→2027 API difference in ROADMAP.md.
> The core must not change; if it has to, stop and report why.
