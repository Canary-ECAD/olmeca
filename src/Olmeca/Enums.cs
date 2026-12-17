namespace Olmeca
{
    /// <summary>Tipo de arranque de una salida de motor.</summary>
    public enum StartKind
    {
        Direct = 0,     // directo
        Reversing = 1,  // inversión de giro
        StarDelta = 2,  // estrella-triángulo
        Vfd = 3         // variador de frecuencia
    }

    /// <summary>Cómo se manda una salida.</summary>
    public enum ControlKind
    {
        Plc = 0,
        Pushbuttons = 1,
        SelectorMan0Auto = 2
    }

    /// <summary>Protección de una salida de motor.</summary>
    public enum ProtectionKind
    {
        MotorBreaker = 0,      // guardamotor
        FusesAndThermal = 1    // fusibles + relé térmico
    }

    /// <summary>Rol de una página dentro del proyecto.</summary>
    public enum PageRole
    {
        Schematic = 0,
        PowerDistribution = 1,
        MotorOutput = 2,
        PlcIo = 3,
        Terminals = 4,
        PanelLayout = 5
    }

    /// <summary>Severidad de un problema detectado por Check().</summary>
    public enum IssueSeverity
    {
        Warning = 0,
        Error = 1
    }

    /// <summary>Tipo de operación del plan.</summary>
    public enum OperationKind
    {
        InsertWindowMacro = 0,
        InsertPageMacro = 1,
        InsertSymbolMacro = 2,
        PlaceSymbol = 3
    }
}
