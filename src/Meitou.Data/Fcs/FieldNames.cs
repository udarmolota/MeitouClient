using System.Collections.Concurrent;
using System.Text;
using System.Text.Unicode;

namespace Meitou.Data.Fcs;

/// <summary>
/// One string for each field and reference list name of the FCS files. Records repeat a few thousand names millions of times (the base game's
/// database and levels), and a string for each held well over 100 MB for the whole session. Any thread may use it.
/// </summary>
static class FieldNames
{
    /// <summary>
    /// The most names kept: files that use ids as field names (saves) have no end of them, and names past this many are not shared.
    /// </summary>
    const int MaxNames = 32768;

    /// <summary>
    /// Longer names (in bytes) are not shared.
    /// </summary>
    const int MaxBytes = 128;

    /// <summary>
    /// The names met so far, each its own key.
    /// </summary>
    static readonly ConcurrentDictionary<string, string> Names = new(StringComparer.Ordinal);

    /// <summary>
    /// The names met so far by their characters.
    /// </summary>
    static readonly ConcurrentDictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> ByChars =
        Names.GetAlternateLookup<ReadOnlySpan<char>>();

    /// <summary>
    /// How many names <see cref="Names"/> holds (its own count takes every lock).
    /// </summary>
    static int s_count;

    /// <summary>
    /// The name of <paramref name="bytes"/>, equal to <see cref="LosslessUtf8.GetString"/>'s string: the one met before when there is one.
    /// </summary>
    public static string Get(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty) return "";
        if (bytes.Length > MaxBytes || !Utf8.IsValid(bytes)) return LosslessUtf8.GetString(bytes);

        Span<char> buffer = stackalloc char[MaxBytes];
        ReadOnlySpan<char> name = buffer[..Encoding.UTF8.GetChars(bytes, buffer)];
        if (ByChars.TryGetValue(name, out var known)) return known;

        string made = new(name);
        if (Volatile.Read(ref s_count) >= MaxNames) return made;
        if (!Names.TryAdd(made, made)) return Names[made];

        Interlocked.Increment(ref s_count);
        return made;
    }
}
