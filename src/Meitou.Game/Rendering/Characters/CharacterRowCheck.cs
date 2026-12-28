namespace Meitou.Game.Rendering.Characters;

/// <summary>
/// Diagnostic: counts the draw rows whose material or bone index names nothing in its table. The shaders index their tables with these numbers
/// unchecked (<c>materials.items[vMaterial]</c>, <c>skin.bones[...]</c>), so a slot of -1 reads four billion records past the table: most GPUs
/// answer zeros, a Mali reads memory that is not there and gives the frame up. The first row of each kind is logged at once, the totals every
/// <see cref="ReportUpdates"/> updates while there are any (always with <c>MEITOU_DIAG_PARTS</c>). Any thread (the views are gathered on workers).
/// </summary>
internal sealed class CharacterRowCheck
{
    /// <summary>
    /// Updates between two lines of totals (ten seconds at 30 a second).
    /// </summary>
    const int ReportUpdates = 300;

    /// <summary>
    /// The rows checked since the last line of totals.
    /// </summary>
    long _rows;

    /// <summary>
    /// Since the last line of totals: rows whose material has no slot, a slot past the table's last, a slot another material holds, and rows
    /// without a place in the bone palette.
    /// </summary>
    int _noSlot, _pastTable, _notOwn, _noBones;

    /// <summary>
    /// The kinds already logged with their first row (bits, in the order of the counters).
    /// </summary>
    int _logged;

    /// <summary>
    /// Checks the completed <paramref name="row"/> of <paramref name="part"/> with <paramref name="material"/> against
    /// <paramref name="table"/>; <paramref name="stamp"/> is the renderer's update stamp, <paramref name="pass"/> names the draw.
    /// </summary>
    public void Check(in CharInstance row, AssetPart part, PartMaterial material, CharacterMaterialTable table, long stamp, string pass)
    {
        Interlocked.Increment(ref _rows);
        if (material.Slot < 0) Note(ref _noSlot, 1, "no material slot", part, material, table, stamp, pass);
        else if (material.Slot >= table.Placed) Note(ref _pastTable, 2, "a material slot past the table", part, material, table, stamp, pass);
        else if (!table.Owns(material)) Note(ref _notOwn, 4, "a material slot another material holds", part, material, table, stamp, pass);

        if ((int)row.BoneBase < 0) Note(ref _noBones, 8, $"bone base {(int)row.BoneBase}", part, material, table, stamp, pass);
    }

    /// <summary>
    /// Counts one row of a kind and logs the kind's first.
    /// </summary>
    void Note(ref int count, int bit, string what, AssetPart part, PartMaterial material, CharacterMaterialTable table, long stamp, string pass)
    {
        Interlocked.Increment(ref count);
        int before;
        do before = Volatile.Read(ref _logged);
        while ((before & bit) == 0 && Interlocked.CompareExchange(ref _logged, before | bit, before) != before);
        if ((before & bit) != 0) return;

        Console.WriteLine($"diagnostic rows: {pass} draws character part '{part.Label}' ({material.Description}) with {what}: slot "
            + $"{material.Slot} of {table.Placed} placed, material used in update {material.SlotUsed}, part collected in update "
            + $"{part.MaterialFrame} of {stamp}");
    }

    /// <summary>
    /// Once an update (render thread): writes the totals every <see cref="ReportUpdates"/> updates when a row failed, or
    /// <paramref name="always"/>.
    /// </summary>
    public void Report(long stamp, bool always)
    {
        if (stamp % ReportUpdates != 0) return;

        long rows = Interlocked.Exchange(ref _rows, 0);
        int noSlot = Interlocked.Exchange(ref _noSlot, 0), pastTable = Interlocked.Exchange(ref _pastTable, 0);
        int notOwn = Interlocked.Exchange(ref _notOwn, 0), noBones = Interlocked.Exchange(ref _noBones, 0);
        if (!always && noSlot + pastTable + notOwn + noBones == 0) return;

        Console.WriteLine($"diagnostic rows: {rows} character rows in {ReportUpdates} updates: {noSlot} without a material slot, {pastTable} past "
            + $"the table, {notOwn} with a slot another material holds, {noBones} without bones");
    }
}
