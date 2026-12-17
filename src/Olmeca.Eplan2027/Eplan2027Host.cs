using Olmeca.Execution;

namespace Olmeca.Eplan2027
{
    /// <summary>
    /// EPLAN 2027 adapter. What changes versus 2026 (stable):
    /// - Runtime: .NET 8 instead of .NET Framework 4.8. The eplan-mcp script
    ///   host already distinguishes net8 (2027+) from netfx (2026).
    /// - Managed assemblies: Eplan.EplApi.*Netu.dll instead of *u.dll.
    ///   The 2027 *u.dll files are native twins: never reference them.
    /// - The surface Olmeca uses (HEServices.Insert.WindowMacro /
    ///   PageMacro / SymbolMacro, DataModel.Project/Page, Base.PointD)
    ///   is the same; that is why the core and the executor are shared as
    ///   they are and this project only supplies the host.
    ///
    /// NOT VERIFIED LIVE: no EPLAN 2027 in the development environment.
    /// The real host compiles with EPLAN_2027_REAL defined and references to
    /// the *Netu.dll files from the EPLAN 2027 Bin, just like 2026 with
    /// EPLAN_2026_REAL. Until then, this adapter reuses the core
    /// executor and catalog against any
    /// <see cref="IEplanMacroHost"/>.
    /// </summary>
    public static class Eplan2027Info
    {
        public const string EplanVersion = "2027";
        public const string Runtime = ".NET 8 (eplan-mcp net8 script host)";
        public const string AssemblySuffix = "Netu.dll";

        /// <summary>Executor ready for a 2027 host (real or in-memory).</summary>
        public static MacroPlanExecutor CreateExecutor(MacroCatalog catalog = null)
        {
            return new MacroPlanExecutor(catalog);
        }
    }
}
