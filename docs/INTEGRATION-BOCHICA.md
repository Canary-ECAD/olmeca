# Integrating Olmeca into Bochica (Sprint 11)

**Status: proposal, not applied.** Nothing here has been changed in
Bochica, and nothing is verified against a running EPLAN. Per the roadmap,
Sprint 11 depends on Sprints 8–9 (proven generation, proven agent flow).

File, type and tool names below are from the real `Canary-ECAD/bochica`
code as cloned on 2026-12-17. New names are marked *(new)*.

## The shape of the problem

Bochica is a TypeScript/Electron desktop app. It has no .NET runtime of its
own and must not grow one for this feature. What it already does is bundle
eplan-mcp: the installer carries a runtime (`resources/runtime`, assembled
by `apps/desktop/scripts/prepare-runtime.ts`) with its own Python,
eplan-mcp itself and the built-in skills, all pinned to exact commits in
`components.lock.json` so a push to another repository can never break a
released app.

So "Bochica embeds Olmeca" means, concretely: **Olmeca rides inside the
eplan-mcp script host that Bochica already ships**, and Bochica's own work
is pinning, policy, approval UX and first-run checks. The generation flow
itself is the Sprint 9 flow (see `INTEGRATION-ECPLAN-MCP.md`); this
document covers only what is Bochica-specific. Olmeca code is never forked
into Bochica, and Bochica gains no C# of its own.

## The blocker that exists today, in Bochica's own words

Bochica currently does **not offer** the script-host tools at all.
`packages/eplan/src/modes.ts` puts `eplan_script_hello/run/status/cancel/
list/offline_stop/host_install` in `notOffered`, with the reasons recorded:
on first use the host downloads itself from a GitHub release into the user
profile, outside the pinned runtime an update replaces; that release was
not published yet; it needs the EPLAN API developer licence; and ad-hoc C#
would bypass the parts guard, which reads only `eplan_execute_*_script`.
The comment also states the condition for return: *"It comes back once the
host ships inside the runtime and the guard reads its scripts."*

Sprint 11 is therefore gated on those two conditions, in that order:

1. **Host inside the pinned runtime.** The script host assemblies
   (both flavors, `netfx` for EPLAN 2026 and `net8` for 2027+) and
   `Olmeca.dll` + the flavor adapter ship in `resources/runtime`, built and
   pinned like every other component. `eplan_script_host_install` stays in
   `notOffered` permanently: a runtime download is incompatible with
   pinning and with strict-privacy offline mode (below).
2. **Parts guard reads script-host scripts.** Whatever the guard inspects
   in `eplan_execute_*_script` today, it must inspect in
   `eplan_script_run` code and helpers too, before the tools are offered.

One product fact to face before building on this: the script host needs
the **EPLAN API developer licence** (the host is unsigned; see the
`scripthost.py` module docstring in eplan-mcp). Roadmap Decision 9 aims
Olmeca generation at plain-P8 users without EEC Pro. Whether those users
hold an API licence is a question for the author, not an assumption this
document makes. If they typically do not, generation in Bochica is a
feature for licensed users first, and the roadmap should say so.

## Pinning and updates

- Add an `olmeca` entry *(new)* to `components.lock.json` and to the
  `ComponentsLock` schema in `packages/eplan/src/components.ts`, pinned to
  an exact commit (and a release tag once Olmeca publishes releases, like
  eplan-mcp's pin). Bump it with the existing `bun run components:bump`
  flow; record who bumps it and how often in `docs/releasing.md` on the
  Bochica side.
- `prepare-runtime.ts` copies `Olmeca.dll` and the flavor adapter into the
  runtime next to the script-host assemblies; the runtime manifest
  (`packages/eplan/src/runtime.ts`) records the Olmeca version so a stale
  runtime is detectable. An update replaces the whole runtime, Olmeca
  included — there is no separate Olmeca update channel and no runtime
  fetch, ever.
- The Olmeca version also surfaces in the app (Settings or the generation
  card), so a bug report can name it.

## The generation flow inside Bochica's existing safeguards

Nothing here invents a parallel approval system. The flow reuses plan
mode, per-tool approval, the confirmation layer and the write gate:

1. **Program.** The agent writes an Olmeca program (short C#, typed
   builders, no raw `Eplan.EplApi.*`) and runs it with `compile_only`
   first: type errors come back as diagnostics, nothing runs.
2. **Dry run.** The same program with `dry_run=true` returns the
   `OlmecaHost.DryRun` report — counts, `Check()` issues, the action list,
   the plan fingerprint. Bochica renders `ToDictionary()` as the approval
   card content (pages/devices/operations, errors first, actions listed);
   `ToText()` is the fallback rendering. A plan with errors is shown as
   "cannot generate yet", not as an approvable action.
3. **Approval.** In plan mode the report is the plan the user approves
   (`bochica__propose_plan`); outside plan mode the execute call goes
   through the normal per-tool approval card. Either way the card names
   the target project and whether it is a scratch clone. First generation
   for a user goes to a scratch clone; a real project additionally needs
   the eplan-mcp confirm-code flow (saved script + fingerprint argument),
   and Bochica's confirmation layer (`packages/eplan/src/confirmation.ts`)
   classifies the call — generation is not destructive by itself, but the
   typed-confirmation rules for destructive script content still apply to
   what the agent wrote.
4. **Execute.** `dry_run=false`, `// @writes true`, approval minted by the
   reviewed helper only when the run passed the write gate and the plan
   fingerprint matches what the user saw. The report that comes back
   (actions + skipped existing structures) is shown in the chat, so
   "regenerating did not duplicate" is visible, not promised.
5. **Undo.** One execution run is one EPLAN undo step (the script host
   opens an `UndoStep` for writing runs), and the card says so: *Ctrl+Z in
   EPLAN undoes this generation.* Bochica's own rewind
   (`apps/desktop/src/main/checkpoints.ts`) restores files the agent
   changed; it does **not** undo EPLAN project changes, and the UI must
   not imply it does. Keeping those two undos distinct in wording is part
   of this sprint, not polish.

Mode placement (`packages/eplan/src/modes.ts`): generation belongs with
the drawing tools, so `eplan_script_run` is offered in **Draw** mode (and
arguably Tasks, once proven); Consult never gets it. **Local mode** has a
hard budget (`LOCAL_MODE_MAX_TOOLS = 20`): adding script tools there means
removing something else or raising the budget on purpose — a decision for
the author, recorded where the budget lives. Small local models writing
typed Olmeca programs is plausible (the API is small), but that is a claim
to test, not to ship on.

## Strict-privacy offline mode

The switch (`strictPrivacy` in `apps/desktop/src/main/settings.ts`) turns
off everything online: cloud models, documentation search, Data Portal,
update checks. Generation must be fully inside that boundary:

- **No downloads at generation time.** Host, Olmeca assemblies, catalog and
  macros are already on disk (installer/runtime + the user's macro
  folder). `eplan_script_host_install` is never offered (above).
- **No catalog or macro fetch.** The macro catalog is local data; missing
  macros are reported, never fetched. `MacroPreflight` only stats local
  files through an injected predicate — it cannot touch the network by
  construction.
- **Local model + offline + generation** is the combination strict privacy
  exists for; it must work end to end with the network cable pulled, and
  the demo below should prove exactly that configuration once.

## Missing macros: first run and every run

The macro project is the user's (Sprint 7); a fresh Bochica install will
usually not have it. That is a setup state, not an error:

- **First run / feature discovery:** run `MacroPreflight.CheckCatalog`
  (through the script host helper, which resolves `$(MD_MACROS)` — that
  resolver is new work on the eplan-mcp side) before offering generation.
  If files are missing, the feature card shows the preflight message
  verbatim — which files, where they were expected, how to fix it — with
  no stack trace and no generation button that is doomed to fail.
- **Before every execution:** `MacroPreflight.CheckProject` for the exact
  program, so a macro deleted since first run is caught before approval,
  not halfway through insertion. The dry-run card includes the preflight
  result; missing macros block the approve button with the same plain
  message.
- The fix text stays honest about ownership: install the Olmeca macro
  project under `$(MD_MACROS)\Olmeca\`, or point the catalog at the folder
  where the user's macros live. Bochica does not ship macro geometry and
  does not download it.

## EEC Pro boundary

Unchanged from Decision 9: if the client has EEC Pro, Bochica pilots it
(the `eec-pro-skill` route); Olmeca generation is the no-EEC-Pro path. The
two must not fight over the same project: when the agent detects EEC Pro
generation in use for a project, it does not also generate into it with
Olmeca. Detecting that reliably is a Bochica-side question to answer with
the author during the sprint; this document only records the rule.

## Patch checklist for Bochica (described, not applied)

| Where | Change |
|---|---|
| `components.lock.json`, `packages/eplan/src/components.ts` | Pin `olmeca` like the other components. |
| `apps/desktop/scripts/prepare-runtime.ts`, `packages/eplan/src/runtime.ts` | Ship script host + Olmeca assemblies in the runtime; record versions in the manifest. |
| `packages/eplan/src/modes.ts` | Move `eplan_script_*` out of `notOffered` once the two stated conditions hold (host in runtime, guard reads scripts); keep `eplan_script_host_install` unoffered; place generation in Draw (Tasks/Local per author decision). |
| `packages/eplan/src/tool-policy.ts`, `confirmation.ts` | Classify the generation call for approval/confirmation; keep destructive-content rules applying to agent code. |
| parts guard | Read `eplan_script_run` code and helpers, not only `eplan_execute_*_script`. |
| renderer (approval/plan cards) | Render the dry-run report and preflight message; distinct wording for EPLAN undo vs Bochica rewind. |
| built-in skills | Teach the Olmeca route (builder catalog, compile → dry-run → approve → execute, missing-macro message) in the scripting skill Bochica ships. |

## Proof and open decisions

- **Demo:** the roadmap's 2-minute real generation video from Bochica —
  real EPLAN, real panel, approval and undo shown, offline mode included.
  No invented footage.
- **Pricing/freemium:** recorded as a decision block only if the author
  makes one; not decided here.
- **API licence question** (above): who generation is for, if plain-P8
  users typically lack the EPLAN API developer licence.
- **Local-mode tool budget:** whether generation earns a slot in the 20.
- Everything live — host in runtime, guard coverage, preflight against a
  real `$(MD_MACROS)`, generation into a scratch project from Bochica —
  is verified on the author's Windows machine, in that order, before any
  of this is described as working.
