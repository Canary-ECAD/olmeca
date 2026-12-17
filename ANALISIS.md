# ¿Se puede hacer el framework? Análisis

Fuentes: skill eplan-scripting (Canary-ECAD), código C# de eplan-mcp
(EplanMcp.Eplan + Scripting), documentación scrapeada en
~/workspace/eplan-docs-2027/Eplan_DOCS (17.288 .md, URLs de origen api/2026;
de 2027 solo queda el RAG, sin .md en repo).

## Conclusión

Sí, y la mayor parte de la infraestructura ya existe. El framework es una
librería C# fina sobre la API de EPLAN, pensada para que una IA escriba
programas cortos contra builders tipados en vez de contra la API cruda.

## Por qué es viable

1. **El host ya existe.** eplan-mcp tiene script host con Roslyn
   (net8 en 2027+, netfx en 2026), compile_only, dry_run, write gate y
   analizador de seguridad. El framework se precarga en ese contexto: la IA
   escribe un script usando sus tipos y los errores salen al compilar.
2. **La API completa es alcanzable.** Los scripts llegan a todo
   Eplan.EplApi.* (26 namespaces, 606 tipos medidos en 2025.0.3) aunque el
   `using` de DataModel/HEServices no compile: reflexión o DLL del host.
   Sin licencia API extra.
3. **Hay dos rutas de generación, ambas documentadas:**
   - Macros: `HEServices.Insert.WindowMacro/PageMacro/SymbolMacro` con
     variante y punto de inserción. La geometría ya viene resuelta en la
     macro. Es la ruta fácil y la primera.
   - Símbolo a símbolo: `Function.Create(Page, SymbolVariant, PointD, PointD)`,
     propiedades vía FunctionPropertyList, conexiones que EPLAN regenera
     (Generate / connection update). Más control, exige motor de layout
     (rejilla, columnas, potenciales) dentro del framework.
4. **La lectura ya está envuelta.** EplanMcp.Eplan (2.642 líneas: Functions,
   Pages, Parts, MacroBoxes, SymbolLibraries, Safe...) resuelve los nulos y
   las propiedades opacas al leer. Falta el espejo de escritura.

## Lo difícil, sin humo

- **Layout**: colocar símbolos sin solapar, con potenciales rectos y
  referencias cruzadas legibles. Con macros no hay problema; símbolo a
  símbolo es el 60 % del trabajo del framework.
- **Conexiones**: no se dibujan, se provocan (autoconnect por alineación +
  regeneración). El framework debe colocar pensando en eso.
- **Dos runtimes**: netfx (2026, *u.dll) y net8 (2027, *Netu.dll). La
  librería debe compilar para ambos o ir por reflexión.
- **Símbolos y artículos reales**: el builder necesita saber qué símbolo y
  qué artículo usar por tipo de dispositivo; eso es catálogo, no código.

## Forma propuesta

- `Olmeca` (C#, netstandard/netfx+net8): `Project`, `Page`, builders
  (`MotorStarter`, `Distribution`, `PlcIo`, `Terminals`...), potenciales,
  rejilla de layout, y `Check()` antes de escribir.
- Backend macros primero (Insert), símbolo a símbolo después.
- La IA escribe ~1 línea por dispositivo o salida; bucles para repetir,
  parámetros para variantes. Nada de coordenadas a mano.

## Decisión 2026-12-17

EPLAN 2026 es la versión estable y objetivo principal; núcleo sin
dependencias de runtime para portar a 2027 cambiando el adaptador.
Roadmap por sprints en `ROADMAP.md`. El prototipo Python de esta carpeta
(`eplanfw/`, `examples/smart_panel.py`) queda superado: el framework es
una librería C#, no Python ni una skill.
