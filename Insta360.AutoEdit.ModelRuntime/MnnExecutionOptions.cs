namespace Insta360.AutoEdit.ModelRuntime;

public enum MnnExecutionBackend { Cpu = 0, OpenCl = 3 }
public enum MnnExecutionPrecision { Normal = 0, High = 1, Low = 2 }

/// <summary>Explicit runtime options for diagnostic backend comparisons.</summary>
public sealed record MnnExecutionOptions(MnnExecutionBackend Backend,
    MnnExecutionPrecision Precision = MnnExecutionPrecision.Normal, int OpenClPlatformId = 0);
