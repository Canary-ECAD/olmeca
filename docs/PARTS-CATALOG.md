# Parts catalog: device kind → article

Sprint 10. `PartsCatalog` maps a generated device (its kind plus its
kW / amps parameters) to a part number — an article in **your** parts
database — so the parts list / BOM comes out of generation instead of
being typed afterwards.

Olmeca ships no article database and never creates articles. The
built-in `PartsCatalog.Default()` is **PLACEHOLDER example data**
(every part number starts with `PLACEHOLDER-`): it exists so the
mechanism can be tested end to end, not so it can be generated from.
Replace it wholesale, or override entries, with articles from your own
database before generating anything real. No entry in this repo is a
verified manufacturer reference.

## Workflow

```csharp
var project = new Project("SmartPanel");
project.Page("Motors", PageRole.MotorOutput)
       .MotorStarter(1, kw: 5.5, amps: 11.5);

var plan = project.EnsureValid();              // Project.Check(), OLM001…
var catalog = PartsCatalog.LoadFile("parts.txt"); // or Default() / built in code

var issues = catalog.Check(plan);              // OLM050 warnings, no mutation
var report = catalog.Apply(plan);              // fills empty PartNumber fields
foreach (var line in report.Assignments)       // dry_run material
    Console.WriteLine(line);
foreach (var missing in report.Unresolved)     // visible, never guessed
    Console.WriteLine("no article: " + missing);
```

- `Apply` fills `DevicePlan.PartNumber` only where it is empty. A part
  number set by hand via `Page.Device(tag, kind, partNumber)` is never
  overwritten. It mutates the plan's devices, which are the same
  objects the `Project` holds, so a later `BuildPlan()` shows the
  articles.
- `Check(plan)` is pure and complementary to `Project.Check()`: it
  returns `OLM050` warnings (see below) and does not replace the
  project-level validation. A device the catalog *can* resolve does
  not warn, even before `Apply` has run.
- Parameters come from the device properties the builders already set:
  kW from `kw`; amps from `amps`, falling back to `rated_a` then
  `setting_a` (motor breakers and thermal relays carry those instead
  of `amps`).

## Resolution rules

An entry is `(kind, optional kW range, optional amps range) → part
number`. Bounds are inclusive; a missing bound is unbounded on that
side; an entry with no bounds matches every device of its kind; an
entry whose min equals its max is an exact-value match. A constrained
dimension only matches a device that actually carries that parameter —
a kW-ranged contactor entry never claims a contactor with no kW.

Among the matching entries of the device's kind (kind comparison is
case-insensitive), the winner is decided in this order:

1. more constrained dimensions (kW **and** amps beats kW only);
2. more exact-value dimensions (exact beats range);
3. smaller maximum — the smallest adequate frame, so at a shared
   boundary (7.5 kW in both `4–7.5` and `7.5–11`) the `4–7.5` entry
   wins;
4. narrower range;
5. added last — this is the override mechanism: adding an entry of
   equal specificity replaces the earlier one, which is how you patch
   `Default()` or a loaded file in code:

```csharp
var catalog = PartsCatalog.Default()
    .Add("lamp_running", "MY-REAL-ARTICLE")          // overrides the placeholder
    .AddExact("contactor", "MY-SPECIAL", kw: 5.5);   // exact beats the range
```

No match is never a guess: the device stays without a part number,
appears in `Apply`'s unresolved report, and raises `OLM050`.

### OLM050 and exempt kinds

`OLM050` (warning): *device has no article and the catalog cannot
resolve one*, one warning per tag (a tag shared across pages warns
once). It is a warning, not an error — a panel can be generated with a
visible blank, but never with a silent one.

Some kinds are not purchasable articles: by default `motor` (usually
the customer's), `plc_channel`, `plc_di` and `plc_do` are **exempt** —
no `OLM050`, not in the unresolved report. `Apply` still fills them if
an entry matches. `catalog.Exempt(kind)` adds an exemption;
`catalog.Require(kind)` removes one (including the built-ins, e.g. if
you supply the motors and want them checked).

## Catalog file format

Plain text, pipe-delimited, parsed by Olmeca itself — no JSON or
other dependency, so the core stays `netstandard2.0` / C# 7.3.
`PartsCatalog.LoadFile(path)`, `Load(TextReader)` and `Parse(string)`
all read it; `catalog.ToText()` writes it back (round-trips).

```
# kind | part_number | min_kw | max_kw | min_amps | max_amps
contactor     | MY-CONTACTOR-7.5KW | 4   | 7.5 |     |
contactor     | MY-CONTACTOR-11KW  | 7.5 | 11  |     |
motor_breaker | MY-BREAKER-16A     |     |     | 10  | 16
lamp_running  | MY-LAMP-GREEN      |     |     |     |
exempt        | mystery_device
```

- One entry per line; trailing empty fields may be omitted.
- Empty bound = unbounded. For the smallest frame of a kind, leave
  the lower bound empty so nothing falls below it; for the largest,
  a closed upper bound is deliberate — anything above it warns
  instead of silently taking the biggest article.
- Exact value: repeat it as min and max (`| 5.5 | 5.5 |`).
- `#` starts a comment line; blank lines are ignored; the header line
  above is recognised and skipped.
- Numbers accept `.` or `,` as the decimal separator (`7,5` works).
- `exempt | kind` exempts a kind from `OLM050`.
- Part numbers are trimmed at the ends and must not contain `|` or a
  newline. Everything else (spaces, dashes, slashes) is kept verbatim:
  the part number must match your database exactly.
- A malformed line throws `FormatException` naming the line number.
  Nothing is half-loaded silently.

In code, the same catalog is `new PartsCatalog().Add(...)` /
`.AddExact(...)` / `.Exempt(...)`, all fluent.

## Mapping to your parts database

The catalog is a *view* over your existing article database, not a
second database. To build the file:

1. For each device kind the builders emit (`main_breaker`,
   `line_breaker`, `power_meter`, `earth_bar`, `motor_breaker`,
   `thermal_relay`, `fuses`, `contactor`, `vfd`, `timer`,
   `terminal_strip`, `terminal`, `lamp_power`, `lamp_running`,
   `lamp_fault`, `selector_man_0_auto`, `pushbutton_start`,
   `pushbutton_stop`, `emergency_stop`, plus whatever kind strings
   your program passes to `PlcIo` / `Page.Device`), pick the articles
   you actually stock or standardise on.
2. Write one line per frame size, with the kW or amps range that frame
   covers in your standard. Ranges may overlap at boundaries; the
   smallest-adequate rule resolves them (see above).
3. Copy each part number **exactly** as it exists in your database.
   Olmeca does not check existence against the database — a typo here
   is a part number that resolves in the plan and fails (or worse,
   silently mismatches) at assignment time in EPLAN. Read/assign,
   never invent: if the article is not in your database, add it there
   first, through your normal process.
4. Keep the file with the project or the company standard, versioned
   like the macro project. Different clients/standards = different
   catalog files; the program does not change.

Out of scope, deliberately: pricing, availability, supplier data,
quantities beyond one article per device, and article variants /
accessory assemblies (a contactor plus its auxiliary-contact block is
currently one part number — if that proves insufficient in real use,
it is a new sprint, not a silent extension).

## Not yet verified in real EPLAN

Everything above is plan-level and unit-tested without EPLAN. The
following is **unverified** and gates Sprint 10's second half; none of
it is claimed working:

- **Article assignment on an inserted device.** The plan now carries
  part numbers, but no backend writes them into EPLAN yet. Which API
  route assigns an article to a device that arrived via macro
  insertion (which property / call, main function vs. auxiliary
  functions, quantity handling) must be verified against the 2026
  documentation and live in a scratch project before coding — the
  assignment mechanics are not guessed here. eplan-mcp's read layer
  already wraps the parts database, which is the natural place to
  confirm how articles are represented on existing devices.
- **Interaction with articles already inside the macros.** If the
  Sprint 7 macros carry articles of their own, assignment must
  reconcile (replace, keep, or report) rather than duplicate; the
  behaviour is a decision to record once seen live.
- **Regeneration.** Changing a parameter (e.g. motor kW) and
  regenerating must update the article or report why not, consistent
  with the Sprint 8 idempotence contract.
- **Parts list proof.** The scratch project's parts list / BOM must be
  inspected against the plan's assignments, including that every
  `PLACEHOLDER-` entry has been replaced by a real article first.
