# EPLAN 2027 adapter — differences and scratch validation

Status: **not verified live.** Nothing in this document has run against a
real EPLAN 2027 install. The real host exists as code behind the
`EPLAN_2027_REAL` symbol (`src/Olmeca.Eplan2027/Eplan2027Host.cs`),
mirroring the 2026 host member for member; this document is the procedure
for proving it, and the place to record what reality disagrees with.
EPLAN 2026 remains the stable target until that validation is done and
the author decides otherwise (ROADMAP Sprint 13).

## What changes from 2026 to 2027

| Aspect | EPLAN 2026 (stable) | EPLAN 2027 |
|---|---|---|
| Runtime | .NET Framework 4.8 (eplan-mcp netfx script host) | .NET 8 (eplan-mcp net8 script host) |
| Adapter project | `src/Olmeca.Eplan2026`, `netstandard2.0` | `src/Olmeca.Eplan2027`, `net8.0` |
| Managed EPLAN assemblies | `Eplan.EplApi.*u.dll` | `Eplan.EplApi.*Netu.dll` |
| Compile symbol for the real host | `EPLAN_2026_REAL` | `EPLAN_2027_REAL` |
| Core (`src/Olmeca`) | `netstandard2.0`, C# 7.3 | unchanged — same assembly |

The classic foot-gun: in a 2027 Bin, the `*u.dll` files are **native
twins** of the managed `*Netu.dll` assemblies. Never reference a 2027
`*u.dll` from managed code. If a reference resolves but types are missing
or loading fails at runtime, check the suffix first.

## What is assumed unchanged (to be verified, not yet fact)

- The `HEServices.Insert` surface Olmeca uses, with the signatures
  verified against the scraped 2026 documentation (`Api/Asm/Insert`):
  `WindowMacro(string, int, Page, PointD, MoveKind)`,
  `PageMacro(string, Page, Project, bool)`,
  `SymbolMacro(string, int, Page, PointD, MoveKind)`.
- `DataModel.Project` / `DataModel.Page` and `Base.PointD` as the types
  crossing that surface, in the same namespaces.
- Macro files, variants and the catalog contract: the same
  `$(MD_MACROS)\Olmeca\*.ema|emp|ems` files and variant indices as 2026.
- Page/structure resolution supplied by the host application; `EnsurePage`
  still refuses to invent sheet formats or title blocks.

The 2027 documentation exists only as the author's RAG (no markdown
corpus), so API facts are verified there or by live introspection —
never guessed. The exact managed assembly file names in the 2027 Bin
(expected `Eplan.EplApi.DataModelNetu.dll`, `HEServicesNetu.dll`,
`BaseNetu.dll` by the suffix rule) are part of what validation confirms.

## What does not exist yet, for either version

- A real `ISymbolHost` (the Sprint 12 symbol-by-symbol backend,
  `Function.Create`). The core backend, catalog, connection verification
  and in-memory host are implemented and tested without EPLAN; the real
  host implementation is behind the same real-EPLAN gate as everything
  else here, 2026 first.
- Page creation, placeholder/value-set assignment, article assignment.
  Unchanged from the 2026 stance; see the roadmap.

## Scratch validation procedure

Prerequisites: an EPLAN 2027 install, the Olmeca macro project from
Sprint 7 (or at minimum one window macro), and a **scratch clone** of a
project. First writes never go to a real project.

1. **Reference the managed assemblies.** In `Olmeca.Eplan2027`, add
   references to the `*Netu.dll` files from the 2027 Bin (DataModel,
   HEServices, Base as needed). Confirm each file name in the Bin and
   record the exact list below. No `*u.dll` reference may remain.
2. **Compile the real host.** Define `EPLAN_2027_REAL` and build. Fix
   signature mismatches against the 2027 documentation/introspection;
   every mismatch is a finding — record it in the table below and in the
   roadmap, docs-vs-reality included. Without the symbol, the project
   must still build anywhere (CI, no EPLAN): that property is not
   negotiable.
3. **Dry-run first.** Run the SmartPanel example program through
   `Eplan2027Info.CreateExecutor()` with `dryRun: true` and read the
   action list before any write, exactly as on 2026.
4. **Generate into the scratch project.** Construct `Eplan2027Host` with
   page/structure resolvers from the host application (eplan-mcp net8
   script host, or a minimal harness), execute for real, and inspect in
   EPLAN: distribution page macro, the four motor window macros (all
   start variants), PLC, terminals and signalling — devices, tags,
   structures, cross-references, potentials.
5. **Regenerate.** Run the same program again: existing structures are
   skipped, zero duplicates, and the report says what was skipped.
6. **Change one parameter** (e.g. a motor's kW/amps) and regenerate.
   Observe and document the behaviour — update, duplicate or ignore is a
   decision to record, not an accident to ship. Same question as
   Sprint 8 on 2026; the answers should match.
7. **Record reality.** Fill in the findings table, update the Sprint 13
   status in `ROADMAP.md` with date and what is now verified live, and
   only then consider the author's decision: does 2027 become the stable
   target, and when? Both adapters live until the author says otherwise;
   dropping 2026 is out of scope.

## Findings (fill in during validation)

| Date | Finding | 2026 behaviour | 2027 behaviour | Action taken |
|---|---|---|---|---|
| — | _nothing verified live yet_ | — | — | — |
