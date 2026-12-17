# Olmeca macros — authoring guide (Sprint 7 contract)

**Honest status first: these macros do not exist yet.** Nobody has drawn
them, inserted them, or verified them in EPLAN. This guide is the contract
they must be authored against, derived from what the builders in
`src/Olmeca` (`Page.cs`, `Builders.cs`) actually emit. The machine-readable
version of the same contract is `MacroContract` in
`src/Olmeca/MacroContract.cs` (contract version 1); if this guide and the
code disagree, that is a bug in one of them — fix both in the same commit
and bump `MacroContract.ContractVersion`.

Authoring happens by hand in **EPLAN Electric P8 2026**, to the author's own
standards (symbols, texts, cross-references, sheet format). Olmeca does not
generate macro geometry and never will in this sprint.

## Where the files live

The default catalog (`MacroCatalog.Default()` in `Execution.cs`) points at:

```
$(MD_MACROS)\Olmeca\DISTRIBUTION.emp
$(MD_MACROS)\Olmeca\MOTOR_STARTER.ema
$(MD_MACROS)\Olmeca\PLC_IO.ema
$(MD_MACROS)\Olmeca\TERMINALS.ema
$(MD_MACROS)\Olmeca\SIGNALLING.ems
```

`$(MD_MACROS)` is EPLAN's macro-directory path variable, so the files go in
an `Olmeca` subfolder of whatever directory that resolves to on the
author's machine (check it in EPLAN's directory settings; do not hard-code
a guessed path here). Exact file names, exact extensions:

| File | Macro type | Builder | Variants |
|---|---|---|---|
| `DISTRIBUTION.emp` | page macro | `Distribution` | 0 plain, 1 with power meter |
| `MOTOR_STARTER.ema` | window macro | `MotorStarter` | 0 Direct, 1 Reversing, 2 StarDelta, 3 Vfd |
| `PLC_IO.ema` | window macro | `PlcIo` | 0 only |
| `TERMINALS.ema` | window macro | `Terminals` | 0 only |
| `SIGNALLING.ems` | symbol macro | `Signalling` (+ `SelectorMan0Auto` as variant 1) | 0 lamps, 1 selector |

Variant indices are 0-based and are exactly what the builders emit in
`OperationPlan.Variant`. In EPLAN, macro variants are lettered (A, B, C…);
variant 0 is the first variant of the macro. Confirm the letter↔index
mapping on the first real insert (Sprint 8) and record it — it is assumed,
not verified.

You can check a folder against the contract without EPLAN:

```csharp
var report = MacroContractValidator.Validate(@"<$(MD_MACROS) path or its Olmeca subfolder>");
Console.WriteLine(report);   // present / MISSING / EMPTY / unexpected
```

The validator checks file names (case-insensitively), missing/empty files
and unexpected macro files only. It cannot check variants or contents;
that is the checklist at the end of this guide, done in EPLAN.

## What "placeholder / value-set / fixed" means here

Every builder parameter is classified in the manifest:

- **Placeholder** — a per-insertion value (tag, rating text, function text)
  meant for a placeholder-object variable. Geometry does not change.
- **Value-set** — a choice among predefined configurations. Where the
  choice changes the device set (protection, control, card kind), a
  placeholder value set alone may not add/remove geometry; Sprint 7/8 must
  decide between value sets, extra variants, or separate macros.
- **Fixed** — fixed in the macro as drawn. Counts of drawn devices (lines,
  terminals, channels) are fixed: changing the number in the program
  changes nothing on insert until the macro is redrawn or a variant added.

**Critical limitation, today:** no parameter reaches the macro on insert.
`IEplanMacroHost` has no placeholder/value-set assignment API and
`MacroPlanExecutor` passes only file, variant, page and insertion point
(window/symbol macros at x = 20 + slot·80 mm, y = 0). Placeholders are
therefore authored now so Sprint 8 can wire assignment against something
real, and so the macro is correct when inserted by hand with the values
typed in. Do not claim a parameter "works" until Sprint 8 proves it.

Two more gaps to keep in mind while drawing:

- `Insert.PageMacro` takes **no variant index**, so Distribution variant
  0 vs 1 is recorded in the plan but never delivered to EPLAN today.
  Drawing both variants is still the contract (hand insertion and a future
  fix both need them), but which one a programmatic insert gets is
  unresolved — Sprint 8 finding, possibly two files instead of variants.
- Only `MotorStarter` operations carry a structure (`=MOTOR{n}+CAB`), so
  idempotent regeneration (skip if structure exists) covers motors only.
  Tags/structures are not passed to any insert call: they must come from
  the macro's placeholders or from Sprint 8 wiring.

## Step by step

### 0. Before drawing

1. Create a dedicated **macro project** in EPLAN 2026 (a scratch project
   whose only job is authoring these five macros). Never author them inside
   a client project.
2. Create the `Olmeca` folder under `$(MD_MACROS)`.
3. Decide the drawing standards once: symbol library, text sizes,
   cross-reference format, potential naming (`L1/L2/L3`, `PE`, `+24V`,
   `DI`/`DO`), and where the insertion point (handle) of each window/symbol
   macro sits — the executor inserts at 80 mm column slots, so a consistent
   handle (e.g. top-left of the circuit) matters.
4. Draw each circuit first as a normal schematic page, check it as a
   circuit, then create the macro from it (page/window/symbol macro as per
   the table) and save it under the exact contract name. Add variants in
   the macro, in contract order — variant order is the API.
5. Add a placeholder object per macro with variables for the placeholder
   parameters below, named after the parameter (`kw`, `amps`, …) so the
   Sprint 8 wiring has obvious targets. Record the variable names you
   actually used; if they differ from the parameter names, update the
   manifest descriptions.
6. After each file: run the validator, then tick the per-variant checklist
   at the end of this guide by opening the macro in EPLAN. A file existing
   is not a variant matching.

### 1. `DISTRIBUTION.emp` — page macro, variants 0/1

Builder: `Page.Distribution(amps, lines = 1, powerMeter = false)`.
Variant = 1 if `powerMeter`, else 0.

Both variants contain:

- `-Q0` main breaker (kind `main_breaker`)
- `-Q{i}` line breaker for i = 1..lines (kind `line_breaker`), each wired
  `L1/L2/L3` from `-Q0`
- `-X0` earth bar (kind `earth_bar`), `PE` from `-Q0`

Variant 1 additionally contains `-P1` power meter (kind `power_meter`).
Variant 0 must not contain it.

Parameters:

| Parameter | Class | Notes |
|---|---|---|
| `amps` | placeholder | Incomer rating; text on `-Q0` and on each `-Q{i}` (builder sets the same value on both). |
| `lines` | fixed | Number of `-Q{i}` drawn. Draw the line count the reference panel needs (the example uses 2); other counts need a redraw or extra variants. |
| `powerMeter` | value-set (variant) | Selects variant 1. Not delivered to EPLAN today (PageMacro has no variant argument). |

Draw it as a full page: this is the one page macro, and the executor calls
`EnsurePage` for the target page before inserting, so during the Sprint 8
proof the page must already exist even though a page macro normally
creates one. Whether that stance survives is a Sprint 8 decision; draw the
macro as a normal distribution page either way.

### 2. `MOTOR_STARTER.ema` — window macro, variants 0–3

Builder: `Page.MotorStarter(n, kw, amps, start, control, protection,
cableMm2)`. Variant = `(int)start`. Structure `=MOTOR{n}+CAB`; the motor
itself is `+FLD-M{n}` (field). All device tags below are prefixed
`=MOTOR{n}` except the motor.

Start devices per variant:

| Variant | Name | Devices |
|---|---|---|
| 0 | Direct | `-KM1` contactor |
| 1 | Reversing | `-KM1`, `-KM2` contactors |
| 2 | StarDelta | `-KM1` line, `-KM2` star, `-KM3` delta contactors, `-KT1` timer |
| 3 | Vfd | `-U1` drive, **no contactor** |

Every variant also contains:

- Protection, one of two alternatives (the variant does not encode it):
  `-Q1` motor breaker (`ProtectionKind.MotorBreaker`), **or** `-F1` fuses
  + `-F2` thermal relay (`ProtectionKind.FusesAndThermal`)
- `-X1` field terminal strip; phases `U1/V1/W1` and `PE` through it to the
  motor
- `+FLD-M{n}` motor
- Control devices, one of three alternatives (also not in the variant):
  - `ControlKind.Plc`: `-DO` (run, function text `Motor {n} run`),
    `-DI` (fault, function text `Motor {n} fault`)
  - `ControlKind.Pushbuttons`: `-S1` start, `-S0` stop pushbuttons
  - `ControlKind.SelectorMan0Auto`: `-S1` selector, `-S2` start,
    `-S0` stop (note `-S1` is the selector here, the start button under
    Pushbuttons — the macro must not confuse them)

Parameters:

| Parameter | Class | Notes |
|---|---|---|
| `kw` | placeholder | Text on contactor(s), drive (variant 3) and motor. |
| `amps` | placeholder | Protection setting / motor rated current; text on `-Q1` or `-F2` and motor. |
| `control` | value-set | Changes the control device set in every variant. Decide: value sets, 4×3 variants, or a separate control macro. Record the decision. |
| `protection` | value-set | `-Q1` vs `-F1`+`-F2` in every variant. Same decision as `control`. |
| `cable_mm2` | placeholder | Motor cable cross-section text (builder defaults it from `amps`). |
| `structure` | placeholder | `=MOTOR{n}+CAB` and every `=MOTOR{n}` tag. Not passed to the insert call today. |

Practical drawing order: variant 0 with motor-breaker protection and PLC
control first (the builder defaults), prove it by hand-insertion, then
derive the other variants. Whichever protection/control combination is
drawn as the "base" of each variant is what a programmatic insert will
produce until value-set assignment exists — write down which combination
that is, per variant, in the checklist below.

### 3. `PLC_IO.ema` — window macro, variant 0

Builder: `Page.PlcIo(cardTag, kind, signals)`. One operation per card;
the example inserts it twice on one page (`-A2` DI, `-A3` DO), in 80 mm
slots, so the macro must fit that column pitch or the executor's placement
must change in Sprint 8.

Contains:

- `{card}` the card itself (kind as passed, e.g. `plc_di16`, `plc_do16`)
- `{card}:{address}` one `plc_channel` per signal (address `I0.0`,
  `Q1.3`, …; function text per signal), potential `DI` for inputs, `DO`
  for `Q…` addresses
- `-XPLC` terminal strip the channels wire to

Parameters:

| Parameter | Class | Notes |
|---|---|---|
| `card` | placeholder | Card tag, e.g. `-A2`; drives card and channel tags. |
| `kind` | value-set | Card type (`plc_di16`/`plc_do16`/…): symbol/article choice. Value set or a variant per card type — decide and record. |
| `signals` | placeholder | Per-channel address + function text. Device properties in the plan, not operation parameters today. |
| signal count | fixed | Channels drawn (e.g. 16). The builder lists only used signals; what unused drawn channels look like is the author's call. |

### 4. `TERMINALS.ema` — window macro, variant 0

Builder: `Page.Terminals(stripTag, count, cableMm2 = 2.5, start = 1)`.
One operation per strip; the example inserts `-X1` ×24 and `-X2` ×12 on
one page.

Contains:

- `{strip}` terminal strip (kind `terminal_strip`)
- `{strip}:{number}` one `terminal` per number, `start` .. `start+count-1`

Parameters:

| Parameter | Class | Notes |
|---|---|---|
| `strip` | placeholder | Strip tag, e.g. `-X1`. |
| `count` | fixed | Terminals drawn. Draw the largest strip needed or add variants per count (e.g. 12/24); the emitted parameter alone changes nothing. |
| `cable_mm2` | placeholder | Cross-section text. Device property, not an operation parameter today. |
| `start` | placeholder | First terminal number (default 1). Not an operation parameter today; placeholder or fixed at 1 — decide and record. |

Strip accessories (end brackets, bridges, markers) belong to the macro;
the builder does not model them.

### 5. `SIGNALLING.ems` — symbol macro, variants 0/1

Builders: `Page.Signalling(running, fault, power)` → variant 0;
`Page.SelectorMan0Auto(tag, emergencyStop)` → builder `Signalling`,
variant 1. The example puts both on the Door page.

Variant 0 (lamps) contains:

- `-H0` power lamp, `-H1` running lamp, `-H2` fault lamp, each on `+24V`
- `-XPLC` terminal strip they wire to

Variant 1 (selector) contains:

- `{selector}` MAN-0-AUTO selector (default tag `-S1`)
- `-S2` start pushbutton, `-S0` stop pushbutton
- `-S9` emergency stop
- `-XPLC` terminal strip

Parameters:

| Parameter | Class | Notes |
|---|---|---|
| `selector` | placeholder | Selector tag (variant 1 only). |
| `running`/`fault`/`power` | fixed | Variant 0 is drawn with all three lamps; omitting one is not supported by the contract. |
| `emergencyStop` | fixed | Variant 1 is drawn with `-S9`; the builder can omit it in the plan, the macro cannot. |

## Per-variant checklist (in EPLAN, by eye)

For each file, open every variant and confirm, device by device, against
the lists above (or `MacroContract.Files()` in code):

- [ ] `DISTRIBUTION.emp` v0: `-Q0`, `-Q{i}`…, `-X0`; no `-P1`
- [ ] `DISTRIBUTION.emp` v1: as v0 plus `-P1`
- [ ] `MOTOR_STARTER.ema` v0/v1/v2/v3: contactor/drive/timer set per table;
      protection and control combination actually drawn recorded here:
      v0 ____ v1 ____ v2 ____ v3 ____
- [ ] `PLC_IO.ema` v0: card, channels with addresses/texts, `-XPLC`
- [ ] `TERMINALS.ema` v0: strip + numbered terminals; count drawn: ____
- [ ] `SIGNALLING.ems` v0: `-H0/-H1/-H2`, `-XPLC`
- [ ] `SIGNALLING.ems` v1: selector, `-S2`, `-S0`, `-S9`, `-XPLC`
- [ ] Placeholder objects exist with variables named as recorded in step 0.5
- [ ] Validator reports the folder complete (names only — not a substitute
      for the boxes above)
- [ ] Macro files versioned somewhere durable (this repo if licence/size
      allow, otherwise the location + version noted in `ROADMAP.md`)

Where reality disagrees with this contract (variant order, page vs window
macro, a parameter that cannot be a placeholder), change one side on
purpose — macro or code — and record the decision in `ROADMAP.md`. Never
let the two drift silently.

## What this guide does not claim

- That any macro exists, matches its variant list, or inserts correctly.
- That placeholders/value sets can be assigned from Olmeca today (they
  cannot; Sprint 8).
- That Distribution variant selection works programmatically (it does not;
  `PageMacro` has no variant argument).
- That regeneration is idempotent beyond motor structures (it is not).

Next step after authoring: `docs/EPLAN2026-PROOF.md`.
