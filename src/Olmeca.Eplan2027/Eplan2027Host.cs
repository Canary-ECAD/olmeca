using Olmeca.Execution;

namespace Olmeca.Eplan2027
{
    /// <summary>
    /// Adaptador EPLAN 2027. Qué cambia respecto a 2026 (estable):
    /// - Runtime: .NET 8 en vez de .NET Framework 4.8. El script host de
    ///   eplan-mcp ya distingue net8 (2027+) de netfx (2026).
    /// - Ensamblados gestionados: Eplan.EplApi.*Netu.dll en vez de *u.dll.
    ///   Los *u.dll de 2027 son gemelos nativos: nunca referenciarlos.
    /// - La superficie que usa Olmeca (HEServices.Insert.WindowMacro /
    ///   PageMacro / SymbolMacro, DataModel.Project/Page, Base.PointD)
    ///   es la misma; por eso el núcleo y el ejecutor se comparten tal
    ///   cual y este proyecto solo aporta el host.
    ///
    /// NO VERIFICADO EN VIVO: sin EPLAN 2027 en el entorno de desarrollo.
    /// El host real se compila definiendo EPLAN_2027_REAL y referenciando
    /// los *Netu.dll del Bin de EPLAN 2027, igual que el de 2026 con
    /// EPLAN_2026_REAL. Hasta entonces, este adaptador reutiliza el
    /// ejecutor y el catálogo del núcleo contra cualquier
    /// <see cref="IEplanMacroHost"/>.
    /// </summary>
    public static class Eplan2027Info
    {
        public const string EplanVersion = "2027";
        public const string Runtime = ".NET 8 (script host net8 de eplan-mcp)";
        public const string AssemblySuffix = "Netu.dll";

        /// <summary>Ejecutor listo para un host 2027 (real o en memoria).</summary>
        public static MacroPlanExecutor CreateExecutor(MacroCatalog catalog = null)
        {
            return new MacroPlanExecutor(catalog);
        }
    }
}
