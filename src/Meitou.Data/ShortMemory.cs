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
    /// <c>MEITOU_SHORT_MEMORY</c>: <c>0</c> the machine never counts as short of memory, <c>1</c> always (A/B test: whether a fault comes with what
    /// the game does differently there); null: unset, the machine's own memory decides.
    /// </summary>
    public static readonly bool? Asked = Environment.GetEnvironmentVariable("MEITOU_SHORT_MEMORY") switch { "0" => false, "1" => true, _ => null };

    /// <summary>
    /// Whether the memory the process may use is under 12 GB, or what <see cref="Asked"/> says.
    /// </summary>
    public static bool IsShort => Asked ?? GC.GetGCMemoryInfo().TotalAvailableMemoryBytes < Bytes;
}
