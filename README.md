# Olmeca

Framework de **programación** en C# para que una IA genere esquemas de
EPLAN Electric P8 escribiendo un programa corto contra builders tipados,
en vez de contra la API cruda de EPLAN.

```csharp
var p = new Project("SmartPanel", voltage: 400, controlVoltage: 24);
p.Page("Alimentacion", PageRole.PowerDistribution)
 .Distribution(amps: 63, lines: 2, powerMeter: true);

var motores = new[]
{
    (1, 0.75, 1.9, StartKind.Direct), (2, 5.5, 11.5, StartKind.StarDelta),
    (3, 7.5, 15.2, StartKind.Vfd), (4, 2.2, 5.0, StartKind.Reversing)
};
foreach (var m in motores)
    p.Page("Motor " + m.Item1, PageRole.MotorOutput)
     .MotorStarter(m.Item1, kw: m.Item2, amps: m.Item3, start: m.Item4);

p.Page("PLC", PageRole.PlcIo)
 .PlcIo("-A2", "plc_di16", new[] { new PlcSignal("I0.0", "Marcha") });
p.Page("Puerta").SelectorMan0Auto().Signalling();
p.Page("Borneros", PageRole.Terminals).Terminals("-X1", count: 24);

var plan = p.EnsureValid();              // Check() antes de tocar EPLAN
var dry = new MacroPlanExecutor()
    .Execute(plan, null, dryRun: true);  // lo que se enseñaría en dry_run
```

## Estructura

| Proyecto | Qué es |
|---|---|
| `src/Olmeca` | Núcleo netstandard2.0: `Project`, `Page`, builders (`Distribution`, `MotorStarter`, `PlcIo`, `Terminals`, señalización, selector), plan de operaciones, `Check()`, catálogo de macros, ejecutor con dry_run e idempotencia, motor de layout símbolo a símbolo |
| `src/Olmeca.Eplan2026` | Adaptador EPLAN 2026 (estable, netfx / `*u.dll`). Host real tras `EPLAN_2026_REAL` |
| `src/Olmeca.Eplan2027` | Adaptador EPLAN 2027 (net8 / `*Netu.dll`), mismo núcleo |
| `tests/Olmeca.Tests` | Tests xUnit sin EPLAN (un archivo por sprint) |
| `examples/SmartPanel` | Cuadro completo en menos de 30 líneas |

## Estado

Los cinco sprints del `ROADMAP.md` están implementados. Honestidad sobre
la verificación:

- El núcleo, el ejecutor, el layout y los tests están escritos para
  compilar y pasar sin EPLAN; la CI de GitHub (`.github/workflows/ci.yml`)
  los compila y ejecuta en cada push.
- El host real contra EPLAN (`Eplan2026Host` tras `EPLAN_2026_REAL`) usa
  firmas verificadas en la documentación 2026
  (`HEServices.Insert.WindowMacro/PageMacro/SymbolMacro`), pero **no está
  verificado contra un EPLAN real**: hace falta compilarlo con las DLL del
  Bin de EPLAN 2026 y probarlo en un proyecto scratch.
- El catálogo de macros por defecto apunta a
  `$(MD_MACROS)\Olmeca\*.ema|emp|ems`: son los nombres de contrato; el
  proyecto de macros con esas variantes es trabajo del usuario.

> Proyecto independiente, sin afiliación ni soporte de EPLAN GmbH & Co. KG.
> EPLAN es marca de su propietario; se menciona solo para indicar
> compatibilidad.
