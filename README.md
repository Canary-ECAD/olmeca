# Olmeca

Framework de **programación** en C# para que una IA genere esquemas de
EPLAN Electric P8 escribiendo un programa corto contra builders tipados,
en vez de contra la API cruda de EPLAN.

```csharp
var p = new Project("SmartPanel", voltage: 400, controlVoltage: 24);
p.Page("Alimentacion").Distribution(amps: 63);

foreach (var m in motores)
    p.Page($"Motor {m.N}").MotorStarter(m.Kw, m.Amps, start: m.Start);
```

- Variantes como parámetros tipados (directo, inversión,
  estrella-triángulo, variador); repetición con bucles.
- Nada de coordenadas a mano: el layout es del framework.
- Errores al compilar, no dentro del proyecto EPLAN.
- Backend de macros primero; símbolo a símbolo después.
- Objetivo estable: EPLAN 2026. Núcleo sin dependencia de runtime para
  portar a 2027 cambiando solo el adaptador.

Estado: diseño. Ver `ROADMAP.md` (sprints) y `ANALISIS.md` (viabilidad).

> Proyecto independiente, sin afiliación ni soporte de EPLAN GmbH & Co. KG.
> EPLAN es marca de su propietario; se menciona solo para indicar
> compatibilidad.
