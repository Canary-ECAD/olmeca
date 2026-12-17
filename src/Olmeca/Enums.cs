namespace Olmeca
{
    /// <summary>Motor output start type.</summary>
    public enum StartKind
    {
        Direct = 0,     // direct-on-line
        Reversing = 1,  // reversing
        StarDelta = 2,  // star-delta
        Vfd = 3         // variable-frequency drive
    }

    /// <summary>How an output is controlled.</summary>
    public enum ControlKind
    {
        Plc = 0,
        Pushbuttons = 1,
        SelectorMan0Auto = 2
    }

    /// <summary>Motor output protection.</summary>
    public enum ProtectionKind
    {
        MotorBreaker = 0,      // motor protection breaker
        FusesAndThermal = 1    // fuses + thermal relay
    }

    /// <summary>Role of a page inside the project.</summary>
    public enum PageRole
    {
        Schematic = 0,
        PowerDistribution = 1,
        MotorOutput = 2,
        PlcIo = 3,
        Terminals = 4,
        PanelLayout = 5
    }

    /// <summary>Severity of an issue found by Check().</summary>
    public enum IssueSeverity
    {
        Warning = 0,
        Error = 1
    }

    /// <summary>Plan operation kind.</summary>
    public enum OperationKind
    {
        InsertWindowMacro = 0,
        InsertPageMacro = 1,
        InsertSymbolMacro = 2,
        PlaceSymbol = 3
    }
}
