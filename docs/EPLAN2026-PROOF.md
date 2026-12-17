# Real EPLAN 2026 proof — scratch-project procedure (Sprint 8)

**Purpose:** the first end-to-end truth. A short Olmeca program generates
the SmartPanel panel in a **scratch** EPLAN 2026 project by macro
insertion, regeneration behaviour is observed, and every surprise is
recorded. This document is the ready-to-run procedure for the author's
machine.

**Honest status:** none of this has run yet. The real host
(`Eplan2026Host`, behind `EPLAN_2026_REAL`) has never compiled against the
EPLAN Bin DLLs and nothing has been inserted into real EPLAN. Insert
signatures come from the scraped 2026 documentation, not from a running
EPLAN. Treat every step below as a test, not a formality.

**Safety rule, no exceptions:** writes go to a scratch clone of a project,
never to a real/client project. If in doubt about which project is open,
stop.

## Prerequisites

- [ ] Sprint 6 done: solution compiles and tests pass (CI or locally).
- [ ] Sprint 7 done: the five macros exist per `docs/MACROS.md`, and
      `MacroContractValidator` reports the macro folder complete.
- [ ] EPLAN Electric P8 **2026** installed and licensed on the machine.
      (2027 is Sprint 13; its managed assemblies are `*Netu.dll` and the
      `*u.dll` files there are native twins — never reference those.)
- [ ] A scratch project: clone/copy an empty or template project, name it
      clearly (e.g. `OlmecaProof_Scratch`), and keep a pristine copy to
      re-clone between runs. The author's sheet format / title block come
      from this project; Olmeca does not invent them.

Known gaps going in (from `docs/MACROS.md`; the proof confirms or refutes
each one, it does not assume them away):

1. No placeholder/value-set assignment: parameters (`kw`, `amps`, card
   tag, …) do not reach inserted macros today.
2. `Insert.PageMacro` takes no variant: Distribution with/without power
   meter cannot be selected programmatically today.
3. Only motor operations carry a structure, so only motors can be skipped
   on regeneration; the other operations will insert again unless the
   host/checks change.
4. `EnsurePage` throws for missing pages, including the Power page that
   the page macro would normally create.
5. Window/symbol placement is fixed 80 mm columns at y = 0; two PLC cards
   and two terminal strips share a page and may overlap.

## Step 1 — In-memory harness run (no EPLAN, anywhere)

`examples/SmartPanelProof/Program.cs` is a loose harness file, deliberately
not a project and not in `Olmeca.sln`. Compile it in a scratch folder
outside the repo so the solution and CI stay untouched. PowerShell:

```powershell
$scratch = "$env:TEMP\OlmecaProof"
New-Item -ItemType Directory -Force $scratch | Out-Null
Set-Location $scratch
dotnet new console -n SmartPanelProof -f net8.0 --force
# Replace the generated Program.cs with a link to the harness, and
# reference the Olmeca core. Adjust the repo path to your clone.
dotnet add SmartPanelProof reference <repo>\src\Olmeca\Olmeca.csproj
```

Then edit `SmartPanelProof\SmartPanelProof.csproj`: remove the generated
`Program.cs` from compilation and include the harness instead, e.g.

```xml
<ItemGroup>
  <Compile Remove="Program.cs" />
  <Compile Include="<repo>\examples\SmartPanelProof\Program.cs" Link="Program.cs" />
</ItemGroup>
```

Run it, pointing `--macro-root` at the real macro folder (the directory
`$(MD_MACROS)` resolves to, or its `Olmeca` subfolder):

```powershell
dotnet run --project SmartPanelProof -- --macro-root "<MD_MACROS path>"
```

Expected: contract report (complete, if Sprint 7 is done), page/device/
connection counts, 11 operations (1 distribution, 4 motors, 2 PLC cards,
selector, signalling, 2 terminal strips), the `dry_run` action list, the
in-memory execution, and a simulated regeneration where the 4 motor
operations are skipped and the other 7 execute again (gap 3, made
visible). Record the actual counts and action list; they are the
expectation the real run is compared against. Any mismatch here is a code
bug, fixed before EPLAN is opened.

Also run the parameter-change variant and save both outputs for Step 6:

```powershell
dotnet run --project SmartPanelProof -- --changed-motor
```

Motor 1 changes 0.75 kW / 1.9 A → 1.1 kW / 2.7 A; only its operation
parameters should differ.

## Step 2 — Compile the real adapter against the 2026 Bin

The adapter project in the repo has no EPLAN references (the DLLs are not
in the repo and must not be committed). Compile the real host in the
scratch folder too: a small project that includes
`src/Olmeca.Eplan2026/Eplan2026Host.cs`, defines `EPLAN_2026_REAL`,
references the Olmeca core, and references the EPLAN 2026 Bin assemblies.

1. Locate the Bin folder of the EPLAN 2026 installation on the machine
   and list its `Eplan.EplApi.*u.dll` files. You need the assemblies for
   `Eplan.EplApi.Base` (`PointD`), `Eplan.EplApi.DataModel` (`Project`,
   `Page`) and `Eplan.EplApi.HEServices` (`Insert`) — confirm the exact
   file names from that listing; do not copy names from this document.
2. Create the scratch project. First try the adapter's declared shape
   (`netstandard2.0`, C# 7.3). If referencing the .NET Framework EPLAN
   assemblies from `netstandard2.0` fails, retry targeting .NET Framework
   4.8 (`net48`, needs the targeting pack / Visual Studio) and record
   which shape actually compiles — that is a Sprint 8 finding about how
   the adapter must be packaged for the netfx script host, not a detail
   to silently work around in the repo.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <LangVersion>7.3</LangVersion>
    <DefineConstants>EPLAN_2026_REAL</DefineConstants>
    <AssemblyName>Olmeca.Eplan2026</AssemblyName>
    <RootNamespace>Olmeca.Eplan2026</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="<repo>\src\Olmeca.Eplan2026\Eplan2026Host.cs" Link="Eplan2026Host.cs" />
    <ProjectReference Include="<repo>\src\Olmeca\Olmeca.csproj" />
    <!-- One Reference per EPLAN assembly, from the Bin listing above.
         CopyLocal false: these DLLs belong to the EPLAN installation. -->
    <Reference Include="Eplan.EplApi.Baseu">
      <HintPath><EPLAN 2026 Bin>\Eplan.EplApi.Baseu.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="Eplan.EplApi.DataModelu">
      <HintPath><EPLAN 2026 Bin>\Eplan.EplApi.DataModelu.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="Eplan.EplApi.HEServicesu">
      <HintPath><EPLAN 2026 Bin>\Eplan.EplApi.HEServicesu.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
</Project>
```

(Assembly file names above follow the documented `*u.dll` pattern; verify
against the Bin listing and fix the snippet in this file with what was
real.)

3. Build it. Signature mismatches against the scraped documentation
   (`Insert.WindowMacro(string, int, Page, PointD, MoveKind)`,
   `Insert.PageMacro(string, Page, Project, bool)`,
   `Insert.SymbolMacro(string, int, Page, PointD, MoveKind)`) are findings:
   fix `Eplan2026Host.cs` to reality and note docs-vs-reality in
   `ROADMAP.md`. Do not change the core to fit a wrong signature guess.

## Step 3 — Wire the host inside EPLAN

`Eplan2026Host` needs a live `Project` plus two resolvers supplied by the
hosting application:

```csharp
new Eplan2026Host(
    project,          // scratch project only
    pageByName,       // Func<string, Page>: page by name, null if absent
    structureExists)  // Func<string, bool>: e.g. does "=MOTOR1+CAB" exist?
```

A standalone console program cannot conjure these; the harness must run
where an EPLAN session exists — the EPLAN script host, or eplan-mcp's
script host (which already reads projects and is the Sprint 9 consumer).
Page/structure resolution belongs to that host layer; Olmeca deliberately
does not invent it.

Concretely, in that environment:

1. Open the **scratch** project. Confirm its name out loud / in the log
   before any write.
2. Pre-create the eight pages with the project's sheet format, named
   exactly as the program names them: `Power`, `Motor 1`, `Motor 2`,
   `Motor 3`, `Motor 4`, `PLC`, `Door`, `Terminals`. (`EnsurePage` throws
   otherwise — gap 4. Note the tension: the distribution page macro may
   want to create its own page; observe what it does with `Power` already
   existing, and record it.)
3. Implement `pageByName` over the scratch project's pages and
   `structureExists` over its structure identifiers, using the host
   layer's existing read helpers where available.
4. Fill in `CreateRealHost()` in the harness copy you compile with
   `EPLAN_2026_REAL` (the repo copy throws `NotImplementedException` on
   purpose; never commit a version wired to a specific project).
5. Confirm the macro folder the catalog paths resolve to is the Sprint 7
   folder: `$(MD_MACROS)\Olmeca\…`. If EPLAN resolves `$(MD_MACROS)`
   differently in the script-host context, that is a finding; a catalog
   override (`MacroCatalog.Add(...)` with absolute paths) is the
   workaround to test, not a silent default change.

## Step 4 — Dry-run, then execute once

1. Run the harness with `dryRun: true` in the EPLAN context and compare
   the action list with Step 1, line by line. `dry_run` must touch
   nothing: no page created, no macro inserted, project unmodified.
2. Execute for real, once, into the scratch project. Watch for EPLAN
   prompts (locking, transactions, placeholder dialogs, variant dialogs):
   each prompt is a finding — what triggered it and what answer was given.
3. Save the execution report (actions + skipped) next to the Step 1
   output. Expected first run: 11 actions, 0 skipped. Anything else is
   explained in the record, not shrugged at.

## Step 5 — Inspection checklist (author, in EPLAN)

Inspect the generated scratch project page by page against the plan and
`docs/MACROS.md`. Tick only what was actually seen:

- [ ] `Power`: main breaker `-Q0`, line breakers `-Q1`/`-Q2`, earth bar
      `-X0`; power meter `-P1` present or absent — and which distribution
      variant EPLAN actually inserted (gap 2). No duplicate/extra page
      created by the page macro, or the extra page is recorded.
- [ ] `Motor 1` (Direct): `-KM1`, protection as drawn, `-X1`, motor
      `+FLD-M1`, control devices as drawn; structure `=MOTOR1+CAB`.
- [ ] `Motor 2` (StarDelta): `-KM1/-KM2/-KM3`, timer `-KT1`, rest as
      Motor 1 under `=MOTOR2+CAB`.
- [ ] `Motor 3` (Vfd): drive `-U1`, no contactor, `=MOTOR3+CAB`.
- [ ] `Motor 4` (Reversing): `-KM1/-KM2`, `=MOTOR4+CAB`.
- [ ] Variant mapping confirmed: plan variant 0/1/2/3 inserted the
      Direct/Reversing/StarDelta/Vfd variant respectively (letter↔index).
- [ ] `PLC`: both cards (`-A2` DI, `-A3` DO) present, channels with
      addresses/texts as drawn, `-XPLC` strip; the two window macros do
      not overlap (80 mm slots) — or the overlap is measured and recorded.
- [ ] `Door`: selector + `-S2`/`-S0`/`-S9`, lamps `-H0/-H1/-H2`, `+24V`
      potentials, `-XPLC`.
- [ ] `Terminals`: `-X1` and `-X2` strips, terminal numbering as drawn,
      no overlap between the two insertions.
- [ ] Tags/structures: inserted devices carry the macro-drawn tags (gap 1:
      no per-insertion values yet). Note every place the plan's tag and
      the inserted tag disagree.
- [ ] Potentials and cross-references regenerate without errors; run
      EPLAN's checks/messages and record anything reported.
- [ ] Insertion points: macros landed at sane positions (x = 20 + slot·80,
      y = 0 in plan coordinates) — record what y = 0 means on the sheet
      and whether placement must change.

## Step 6 — Regeneration and parameter change

1. **Regenerate unchanged:** run the same program again against the same
   scratch project. Expected from today's code: the 4 motor operations
   are skipped (structures exist) and reported in `Skipped`; the other 7
   operations insert again and duplicate (gap 3). Confirm or refute,
   count the duplicates, and decide: extend structure coverage to every
   operation, check by page+builder, or document manual cleanup. The
   decision goes in `ROADMAP.md`; "duplicates, whatever" is not a
   decision.
2. **Change one parameter:** run with `--changed-motor` (Motor 1:
   0.75 → 1.1 kW). Expected today: the operation is skipped as existing,
   so nothing updates — the parameter change is silently ignored, and
   even on a fresh insert the kW text would be whatever the macro was
   drawn with (gap 1). Observe, then decide the intended behaviour
   (update in place, delete-and-reinsert, or report-and-stop) as a
   recorded decision, not an accident.
3. **Fresh-clone rerun (optional but cheap):** re-clone the pristine
   scratch project, execute once, and confirm the result matches Step 5.
   This separates "works once" from "works repeatably".

## Step 7 — Record reality

Fill this in (here or in the Sprint 8 section of `ROADMAP.md`) with dates
and evidence, then update the Sprint 2/8 status lines to what is now
verified live — no more, no less:

| Question | Answer observed |
|---|---|
| Adapter target shape that compiled (`netstandard2.0` / `net48`) | |
| Signature mismatches docs vs reality | |
| Page macro behaviour with pre-existing `Power` page; variant inserted | |
| Variant letter↔index mapping | |
| Placement (80 mm columns, y = 0) usable? Overlaps? | |
| Prompts/locking/transactions during insert | |
| Regeneration: skipped vs duplicated, counts | |
| Parameter change: observed behaviour + decision | |
| Placeholder/value-set assignment route, if discovered | |
| Gaps turned into tasks/sprints | |

Sprint 8 is done when the SmartPanel program generates a correct,
author-inspected panel in the scratch project from the <30-line program
and regenerating it duplicates nothing — or when the record above shows
exactly which of those failed and what sprint owns the fix. A proof that
only reports success is not a proof.
