# Integrating Olmeca into the eplan-mcp script host (Sprint 9)

**Status: proposal, not applied.** Nothing in this document has been changed
in eplan-mcp, and nothing here is verified against a running EPLAN. Per the
roadmap, Sprint 9 depends on Sprint 8 (proven generation in a scratch
project) — do not integrate an unproven backend into the tool used daily.

The file, type and tool names below are taken from the real
`Canary-ECAD/eplan-mcp` code as cloned on 2026-12-17 (`dotnet/src/...`,
`python/mcp_server/api/actions/scripthost.py`), not invented. Where a name
is new, it is marked *(new)*.

## The idea in one paragraph

An agent working through eplan-mcp writes an Olmeca program instead of a raw
API script. Olmeca stays a library in its own repository; eplan-mcp
references it. No Olmeca code moves into eplan-mcp, and no MCP concepts leak
into Olmeca's core: the core exposes `OlmecaHost.DryRun(Project)` and
`OlmecaHost.Execute(Project, IEplanMacroHost, WriteApproval)`
(`src/Olmeca/HostApi.cs`), and eplan-mcp's existing flow —
`compile_only` → `dry_run` → write gate → execute — drives them.

## What eplan-mcp already provides (verified in the clone)

- **Two host flavors**: `netfx` for EPLAN 2026 (.NET Framework 4.8.1, host
  brings Roslyn) and `net8` for EPLAN 2027+ (EPLAN's Roslyn, collectible
  load contexts). Olmeca's core is `netstandard2.0` / C# 7.3 precisely so
  the same `Olmeca.dll` loads in both.
- **Per-request references are already plumbed.** `RunRequest.References`
  (`EplanMcp.Contracts`) flows into
  `ReferenceSet.FromCurrentProcess(env.ReferenceSearchDirs, req.References)`
  in `RunPipeline.Execute`. The Python side currently hardcodes
  `"references": []` in `_start_job` (`scripthost.py`) — that is the one
  line that keeps extra assemblies out today.
- **Snippet usings** live in `EplanEnvironment.DefaultSnippets`
  (`EplanMcp.Scripting/EplanEnvironment.cs`); a snippet may also write its
  own `using` lines, which `SourceComposer` lifts out of the body.
- **The write gate (D7)** is `WriteGate.Decide`: ad-hoc code may write only
  to a marked scratch clone; a real project needs a saved script,
  `allow_real_project`, canonical arguments and a `confirm` code equal to
  the start of the approval hash (source + helpers + args + project +
  dry_run) that a `compile_only` run returned. The run's verdict reaches
  the script as `ctx.WriteAllowed` and `ctx.DryRun` (`ScriptContext`).
- **Undo**: a writing run already opens an EPLAN `UndoStep`
  (`EplanEnvironment.Session.BeginWrite`), so an Olmeca execution inside
  one run is one undo step without Olmeca doing anything.
- **Helper sources** (`RunRequest.HelperSources`, the `helpers` argument)
  are compiled with the script and are *not* safety-checked: "reviewed
  library code". That is the seam for the host-side glue below.
- **Read layer**: `EplanMcp.Eplan.Pages.Find/Require/All` already resolve
  pages by name — exactly what `Eplan2026Host`'s constructor asks for
  (`Func<string, Page>` page resolver, `Func<string, bool>` structure
  check).

## Preloading Olmeca

Two routes; the first needs no host release, the second is the end state.

### Route A — per-request references (prototype)

Patch `scripthost.py` so `_start_job` fills `"references"` with the Olmeca
assemblies for the chosen flavor instead of `[]`:

- 2026 (`netfx`): `Olmeca.dll` + `Olmeca.Eplan2026.dll`
- 2027 (`net8`): `Olmeca.dll` + `Olmeca.Eplan2027.dll`

The paths must come from server configuration (an environment variable set
by a person, like `EPLAN_MCP_HOST_DIR`), never from a tool argument: a
model-chosen reference path is a model-chosen code path. Note the compile
cache already keys on reference file stamps (`RunPipeline`), so swapping
the DLL invalidates cached scripts correctly.

### Route B — ship Olmeca inside the host (end state)

Put `Olmeca.dll` and the flavor's adapter next to the host assemblies in
the host release (`host-v<version>`, installed under
`~/.eplan-mcp/host/<version>/<flavor>/`), and reference them the way
`HostEntry.AddEplanApiReferences` already references every EPLAN API
assembly in the Bin folder: a sibling `AddOlmecaReferences(req)` *(new)* in
`dotnet/src/EplanMcp.Scripting/HostEntry.cs` that adds the two DLLs from
the host folder when present. Add `"Olmeca"` and `"Olmeca.Execution"` to
`EplanEnvironment.DefaultSnippets.Usings` so snippets need no using lines
of their own. Pin the Olmeca version next to `HOST_VERSION` in
`scripthost.py` and report it in `HelloResult` *(new field)*, so a stale
Olmeca is visible in `eplan_script_hello` instead of failing as a missing
type.

Either way: **never reference a 2027 `*u.dll` native twin**, and keep the
adapter matching the flavor — the core is shared, the adapter is not.

## The flow, mapped onto the existing tools

1. **`compile_only`** — the agent sends the Olmeca program as a snippet (or
   saved script) with `compile_only=true`. Roslyn catches type errors
   (wrong builder argument, invalid `StartKind`) as compile diagnostics
   with the agent's own line numbers. Nothing runs.
2. **`dry_run`** — same program with `dry_run=true`. The program builds the
   `Project` and returns `OlmecaHost.DryRun(p).ToDictionary()` (or
   `ToText()`): page/device/connection/operation counts, every `Check()`
   issue with its `OLM0xx` code, the executor's action list, and the
   **plan fingerprint**. Nothing is written; `DryRun` touches no host.
3. **Write gate** — unchanged, and it stays the only path to a write.
   Scratch clone for ad-hoc programs; saved script + `confirm` code for a
   real project. The fingerprint from step 2 is shown to the human next to
   the action list, so what is approved is the plan, not just the source.
4. **Execute** — same program, `dry_run=false`, header `// @writes true`.
   The program calls `OlmecaHost.Execute(p, host, approval)` where `host`
   and `approval` come from the reviewed helper (below). `Execute` refuses
   before touching EPLAN when there is no approval, when the approval's
   fingerprint does not match the program as executed, or when `Check()`
   has errors. Regeneration skips existing structures and reports them.

## The approval, and why the helper mints it

`OlmecaHost.Execute` demands a `WriteApproval` bound to the dry run's plan
fingerprint. Only host code may mint one (`WriteApproval.HostGranted`);
an agent program approving its own write would make the gate theatre. But
the script is where `Execute` is called, so the approval has to reach it
through reviewed code: a helper source, e.g. `olmeca_host.cs` *(new)* in
eplan-mcp's script library, compiled via `helpers` and therefore outside
the safety check by design:

```csharp
// olmeca_host.cs — reviewed helper, compiled with the script (not safety-checked).
using System;
using EplanMcp.Eplan;      // Pages.Find
using EplanMcp.Scripting;  // ScriptContext
using Olmeca;
using Olmeca.Eplan2026;    // flavor-specific; 2027 swaps this one line
using Olmeca.Execution;

public static class OlmecaScriptHost
{
    public static IEplanMacroHost Host(ScriptContext ctx)
    {
        var project = ctx.RequireProject();
        return new Eplan2026Host(
            project,
            name => Pages.Find(project, name, out _),
            structure => StructureExists(ctx, structure)); // via the read layer
    }

    // Mints an approval only when this run passed the write gate, is not a
    // dry run, and the program still builds the exact plan the human saw.
    public static WriteApproval Approval(ScriptContext ctx, HostReport dryRun)
    {
        if (ctx.DryRun || !ctx.WriteAllowed) return null;
        var approved = ctx.Args.String("plan_fingerprint");
        if (approved == null || approved != dryRun.PlanFingerprint) return null;
        return WriteApproval.HostGranted(
            "eplan-mcp write gate",
            "scratch clone or confirmed saved script; plan fingerprint approved by the user",
            dryRun.PlanFingerprint);
    }
}
```

Passing `plan_fingerprint` as an argument also puts it inside the gate's
approval hash (args are hashed), so for a real project the confirm code
covers the exact plan twice over. `StructureExists` above is a sketch: the
real check must use eplan-mcp's read layer against `ctx.Project` only, and
its exact API route is verified live in Sprint 8/9, not guessed here. The
same applies to resolving `$(MD_MACROS)` in catalog paths for
`MacroPreflight` — no path-variable resolver was found in the cloned
eplan-mcp code, so that piece is genuinely new work on that side.

## The agent's program

What the agent writes stays short and contains no raw `Eplan.EplApi.*`:

```csharp
// @writes true
// @arg plan_fingerprint string optional Fingerprint from the approved dry run
var p = new Project("SmartPanel", voltage: 400, controlVoltage: 24);
p.Page("Power", PageRole.PowerDistribution).Distribution(amps: 63, lines: 2, powerMeter: true);
p.Page("Motor 1", PageRole.MotorOutput)
 .MotorStarter(1, kw: 5.5, amps: 11.5, start: StartKind.StarDelta);
p.Page("Motor 2", PageRole.MotorOutput)
 .MotorStarter(2, kw: 7.5, amps: 15.2, start: StartKind.Vfd);

var dry = OlmecaHost.DryRun(p);
if (ctx.DryRun || !dry.CanExecute) return dry.ToDictionary();
return OlmecaHost.Execute(p, OlmecaScriptHost.Host(ctx),
                          OlmecaScriptHost.Approval(ctx, dry)).ToDictionary();
```

One program serves both the `dry_run` and the execute call, so the plan
that was approved is the plan that runs — and if the agent edits the
program between the two, the fingerprint check refuses and it must dry-run
again.

## Safety analyzer: the hole Olmeca opens, and the patch

`SafetyAnalyzer` (`EplanMcp.Scripting.Core`) in read-only mode flags write
verbs and assignments **on `Eplan.*` types only**. Olmeca types are not
`Eplan.*`, and the actual `Insert.WindowMacro` call happens inside
`Olmeca.dll`, not in the script's syntax tree. So today a read-only script
could call `OlmecaHost.Execute(...)` with a self-minted
`WriteApproval.HostGranted(...)` and a self-constructed `Eplan2026Host`,
and the analyzer would say nothing. The write gate would still have
approved only a scratch clone for ad-hoc code — but "read-only run writes"
breaks the analyzer's contract and must be closed before Olmeca ships in
the host. Proposed patch, all in
`dotnet/src/EplanMcp.Scripting.Core/SafetyAnalyzer.cs`:

1. Add `("Olmeca.WriteApproval", new[] { "HostGranted" })` to `Denied`
   (always denied in script code, `@unsafe` aside). The reviewed helper is
   not safety-checked, so it can still mint approvals; the agent's program
   cannot.
2. In read-only mode, treat these as writes (new `EMCP002` cases):
   `Olmeca.OlmecaHost.Execute` and
   `Olmeca.Execution.MacroPlanExecutor.Execute` (the direct-executor bypass
   around the approval). `OlmecaHost.DryRun`, `Project.Check` and
   `MacroPreflight` stay allowed: they write nothing.
3. A writing script must still stay inside `ctx.Project` (the existing
   `OtherProjectTypes` rule). `Eplan2026Host` constructed by the helper
   from `ctx.RequireProject()` satisfies this; a script constructing its
   own host from another project reference is already caught by the
   `ProjectManager`/`SelectionSet` denial.

Add analyzer tests next to the existing ones in
`dotnet/tests/EplanMcp.Scripting.Core.Tests` for both rules, including the
negative case: `OlmecaHost.DryRun` in a read-only run stays clean.

## Patch checklist for eplan-mcp (described, not applied)

| Where | Change |
|---|---|
| `python/mcp_server/api/actions/scripthost.py` | Route A: fill `"references"` from server config. Route B: pin/report the Olmeca version next to `HOST_VERSION`. |
| `dotnet/src/EplanMcp.Scripting/HostEntry.cs` | Route B: `AddOlmecaReferences` beside `AddEplanApiReferences`. |
| `dotnet/src/EplanMcp.Scripting/EplanEnvironment.cs` | Add `Olmeca`, `Olmeca.Execution` to `DefaultSnippets.Usings`. |
| `dotnet/src/EplanMcp.Scripting.Core/SafetyAnalyzer.cs` | Deny `WriteApproval.HostGranted`; flag `OlmecaHost.Execute` / `MacroPlanExecutor.Execute` in read-only runs. |
| `dotnet/scripts/olmeca_host.cs` *(new)* | Reviewed helper: host construction via `Pages.Find`, approval minting from `ctx.WriteAllowed`/`ctx.DryRun` + `plan_fingerprint` arg. |
| eplan-scripting skill | Teach the Olmeca route: when to write a program vs a raw script, the builder catalog, compile → dry-run → gate → execute discipline. The skill teaches; Olmeca is still the framework. |

## What stays unverified until the author's machine

- That `Olmeca.dll` (netstandard2.0) loads and binds in both host flavors
  inside real EPLAN 2026/2027, including the netfx facades question
  `ReferenceSet.AddRuntimeDirectory` already handles for other
  netstandard2.0 libraries.
- `Eplan2026Host` against real `HEServices.Insert` (Sprint 8), page and
  structure resolution through the read layer, `$(MD_MACROS)` resolution.
- The end-to-end demo the roadmap asks for: agent prompt → Olmeca program →
  dry-run report → approval → generated pages in a scratch project, with no
  raw `Eplan.EplApi.*` in the agent's program.
