namespace Meitou.Data;

/// <summary>
/// Whether the machine is short of memory (phones), where the game trades some loading speed for a smaller peak.
/// </summary>
public static class ShortMemory
{
    /// <summary>
    /// Machines with less memory than this are short of it.
    /// </summary>
    const long Bytes = 12L << 30;

    /// <summary>
    /// Whether the memory the process may use is under 12 GB.
    /// </summary>
    public static bool IsShort => GC.GetGCMemoryInfo().TotalAvailableMemoryBytes < Bytes;
}
