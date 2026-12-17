# Olmeca — roadmap

Framework de **programación** en C# para que una IA genere esquemas EPLAN
escribiendo un programa corto contra builders tipados, en vez de contra la
API cruda de EPLAN. No es una skill, no es un lenguaje nuevo y no es un
clon de EEC Pro.

Decisión (2026-12-17): nombre **Olmeca** (precolombino, como Bochica; sin
la marca EPLAN en el nombre) y **repositorio nuevo** `Canary-ECAD/olmeca`,
no dentro de eplan-mcp: el MCP será un consumidor más, junto a Bochica.
**EPLAN 2026 es la versión estable y objetivo principal**. El núcleo se diseña sin depender del runtime (nada solo-netfx
ni solo-net8) para que portar a 2027 sea cambiar el adaptador y recompilar.
Análisis previo: `ANALISIS.md` en esta carpeta.

## Estado (2026-12-17)

Implementados los cinco sprints en código, un commit por sprint:

- Sprint 1: núcleo, builders Distribution/MotorStarter, plan, Check(),
  ejemplo y tests. Sin compilar en el pod de desarrollo (no había SDK
  .NET utilizable); la CI de GitHub compila y testea en cada push.
- Sprint 2: catálogo, ejecutor con dry_run e idempotencia, adaptador
  2026 con host real tras EPLAN_2026_REAL. **Sin verificar contra EPLAN
  real**: falta compilar con las DLL del Bin 2026 y probar en scratch.
- Sprint 3: PlcIo, Terminals, señalización, selector MAN-0-AUTO,
  variantes de mando/protección y reglas en Check(). Ejemplo < 30 líneas.
- Sprint 4: motor de layout (rejilla, columnas, potenciales, referencias
  cruzadas) como plan comprobable sin EPLAN, con tests de no-solape.
- Sprint 5: adaptador 2027 net8 sobre el mismo núcleo; sin verificar
  contra EPLAN 2027 real.

Pendiente de verdad: primera compilación en CI, proyecto de macros con
las variantes del catálogo, y prueba en EPLAN 2026 real.

## Principios

- La IA escribe ~1 línea por dispositivo o salida; bucles para repetir
  (salidas de motor ×N) y parámetros tipados para variantes (directo,
  inversión, estrella-triángulo, variador).
- Nada de coordenadas a mano en el programa de la IA: el layout es del
  framework.
- Errores al compilar en el script host de eplan-mcp (Roslyn, compile_only,
  dry_run, write gate), no dentro del proyecto EPLAN.
- Primero backend de macros (`HEServices.Insert` con variante: la
  geometría ya viene resuelta). Símbolo a símbolo, después.
- Todo plan se puede enseñar y comprobar (`Check()`) antes de escribir.

## Sprint 1 — esqueleto y plan sin EPLAN

- Librería C# `Olmeca` compilable sin EPLAN instalado: `Project`, `Page`,
  potenciales y builders `Distribution` y `MotorStarter` (variantes
  directo / inversión / estrella-triángulo / variador).
- Salida: plan de operaciones inspeccionable (qué páginas, dispositivos,
  variantes y parámetros), con `Check()` que valide parámetros y
  duplicados antes de tocar EPLAN.
- Ejemplo ejecutable: cuadro con alimentación + 4 salidas de motor con
  variantes distintas en un bucle.
- Tests del plan y de `Check()` corriendo en CI sin Windows ni EPLAN.

Aceptación: el ejemplo genera el plan esperado y los tests pasan; un
parámetro inválido falla al compilar o en `Check()`, nunca en EPLAN.

## Sprint 2 — backend de macros en EPLAN 2026

- Adaptador 2026 (netfx) que ejecuta el plan insertando macros con
  `HEServices.Insert.WindowMacro/PageMacro/SymbolMacro` y su variante.
- Integración con el script host de eplan-mcp: framework precargado,
  dry_run enseña el plan, write gate antes de aplicar.
- Catálogo mínimo: qué macro/variante toca por builder y variante de
  arranque. Sin catálogo no hay builder.

Aceptación: desde un script corto se genera en EPLAN 2026 un proyecto con
alimentación y salidas de motor repetidas, y regenerar no duplica.

## Sprint 3 — builders que faltan

- `PlcIo` (entradas/salidas con direcciones), `Terminals` (borneros de
  campo), señalización y selectores MAN-0-AUTO.
- Variantes de mando: pulsadores, PLC, selector. Variante de protección:
  guardamotor o fusibles + relé térmico.
- Reglas de comprobación eléctricas básicas en `Check()` (ajuste de
  térmico coherente con intensidad nominal, secciones, potenciales).

Aceptación: el cuadro de ejemplo completo (potencia + mando + borneros)
sale de un programa de menos de 30 líneas.

## Sprint 4 — símbolo a símbolo (solo si las macros se quedan cortas)

- Motor de layout: rejilla, columnas, potenciales rectos, referencias
  cruzadas. Es el 60 % del trabajo; no empezar hasta que el backend de
  macros esté validado con uso real.
- Conexiones provocadas por alineación + regeneración, nunca dibujadas.

## Sprint 5 — validación 2027

- Adaptador net8, mismo núcleo, mismo ejemplo del Sprint 3 compilando y
  generando en 2027. Si algo del núcleo depende del runtime, se corrige
  aquí, no antes.

## No-objetivos

- Ni skill, ni DSL/lenguaje nuevo: el formato es C#, que es lo que la IA
  mejor escribe.
- No competir con EEC Pro: si el cliente lo tiene, Bochica/framework lo
  pilota; el generador propio es para quien usa P8 a secas.
- No abrir frentes nuevos en OpenECraft mientras tanto: cerrar #1022
  (cambios pedidos) y la review de #616 van antes que PRs nuevos.

## Prompt listo para Claude (Sprint 1)

> Implementa el Sprint 1 de Olmeca: librería C# compilable sin EPLAN,
> con `Project`, `Page`, potenciales y builders `Distribution` y
> `MotorStarter` (variantes directo, inversión, estrella-triángulo y
> variador). La salida es un plan de operaciones inspeccionable con
> `Check()` que valide parámetros y duplicados. Incluye un ejemplo
> (alimentación + 4 salidas de motor en bucle) y tests del plan y de
> `Check()` que pasen sin Windows ni EPLAN. Objetivo estable: EPLAN 2026;
> núcleo sin dependencias de runtime para portar a 2027 cambiando solo el
> adaptador. No es una skill ni un lenguaje nuevo: es una librería contra
> la que una IA escribe C# corto.
