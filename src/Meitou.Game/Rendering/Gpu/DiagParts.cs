using System.Diagnostics;
using System.Globalization;

namespace Meitou.Game.Rendering.Gpu;

/// <summary>
/// Diagnostic, <c>MEITOU_DIAG_PARTS=1</c>: the world is drawn without one of its parts at a time (<see cref="Part"/>, <see cref="PartSeconds"/> each,
/// over and over), and the log counts per part the frames the GPU gave up and the pass it was in: by the pass markers
/// (<see cref="Core.PassMarkers"/>) and, apart, by the frame's last timestamp, either of which a driver may fill in differently. Each stretch's
/// first line carries the clock, so the driver's own messages in the system log can be counted per part as well. For drivers that hide a lost
/// device (MediaTek's Mali driver makes a new queue and reports success), where nothing else in the engine notices. Every frame waits for the one
/// before (<see cref="GpuContext.DiagIdle"/>), with which such a game goes on running. With a part's name instead of <c>1</c>
/// (<c>MEITOU_DIAG_PARTS=NoObjects</c>) that part stays away from the first frame on: after a fault such a driver makes its queue anew, and what
/// that leaves behind could keep the faults coming whatever is drawn, so a part that looks guilty in the round is confirmed by a run that never
/// drew it. <c>2</c> goes through the parts of the objects' drawing instead (<see cref="ObjectsRound"/>), for faults that end with
/// <see cref="Part.NoObjects"/>. Render thread only.
/// </summary>
static class DiagParts
{
    /// <summary>
    /// What a stretch of frames is drawn without.
    /// </summary>
    public enum Part
    {
        /// <summary>
        /// Everything is drawn.
        /// </summary>
        Everything,
        /// <summary>
        /// No buildings, map features and items.
        /// </summary>
        NoObjects,
        /// <summary>
        /// No pixel records the texture detail it wants (<see cref="Frame.TextureFeedback"/>).
        /// </summary>
        NoTextureFeedback,
        /// <summary>
        /// The CPU picks the visible plants, rocks and grass instead of the compute kernels.
        /// </summary>
        CpuFoliageCull,
        /// <summary>
        /// No plants, rocks and grass.
        /// </summary>
        NoFoliage,
        /// <summary>
        /// No characters in any view: they are gathered, not drawn (<c>CharacterRenderer.DiagHidden</c>).
        /// </summary>
        NoCharacters,
        /// <summary>
        /// The characters without their depth prepass (<c>CharacterPrepass.Enabled</c>): one colour pass.
        /// </summary>
        NoCharacterPrepass,
        /// <summary>
        /// None of them: no objects, no foliage, no characters and no texture feedback. Faults that stay come from what is left (terrain, sky,
        /// water, particles, the post chain, the interface).
        /// </summary>
        Bare,
        /// <summary>
        /// Of the objects: no map features drawn with the terrain's shader (rocks, ridges).
        /// </summary>
        NoMapFeatures,
        /// <summary>
        /// Of the objects: none drawn with the objects' own programs (buildings, furniture, items, and the map features that are not
        /// <see cref="NoMapFeatures"/>'s).
        /// </summary>
        NoBuildings,
        /// <summary>
        /// Those objects in one colour: their vertex shader, instances and levels, a fragment shader that reads nothing, and neither the ground band
        /// nor the see-through pass. Faults that stay are the geometry's, faults that go the shading's.
        /// </summary>
        FlatObjects,
        /// <summary>
        /// Those objects with their diffuse texture and cut-outs, without lights, weather and fog, the ground band and the see-through pass.
        /// </summary>
        UnlitObjects,
        /// <summary>
        /// The objects without the pass that blends their foot into the ground (<c>objects band</c>).
        /// </summary>
        NoGroundBand,
        /// <summary>
        /// No interior masks: neither recorded nor cut with.
        /// </summary>
        NoInteriorMasks,
        /// <summary>
        /// The objects drawn plain, reading no texture of their own.
        /// </summary>
        PlainObjects,
        /// <summary>
        /// The objects drawn at the levels their files have, not the generated ones (<see cref="Objects.ObjectLodGen"/>; the meshes keep both). A
        /// mesh held without its finer levels still draws a generated one until it is remade: <see cref="Drawn.GeneratedLevels"/> counts them.
        /// </summary>
        NoGeneratedLods,
        /// <summary>
        /// The objects' draws addressed the other way: a level's indices by the draw's first index, not the index buffer's offset, and a batch's
        /// matrices by the row buffers' offset, not the draw's first instance.
        /// </summary>
        OtherAddressing,
    }

    /// <summary>
    /// What the objects' drawing did in a stretch, so that one without faults is known to have drawn the part in question.
    /// </summary>
    public enum Drawn
    {
        /// <summary>
        /// Draws with the objects' own programs.
        /// </summary>
        Objects,
        /// <summary>
        /// Of those, draws at a generated level.
        /// </summary>
        GeneratedLevels,
        /// <summary>
        /// Draws of the ground band.
        /// </summary>
        GroundBand,
        /// <summary>
        /// Map features drawn with the terrain's shader.
        /// </summary>
        MapFeatures,
        /// <summary>
        /// Draws of the see-through pass.
        /// </summary>
        SeeThrough,
        /// <summary>
        /// Interior masks.
        /// </summary>
        InteriorMasks,
    }

    /// <summary>
    /// <c>MEITOU_DIAG_PARTS=1</c>: the parts of the whole scene, in turn.
    /// </summary>
    static readonly Part[] SceneRound =
    [
        Part.Everything, Part.NoObjects, Part.NoTextureFeedback, Part.CpuFoliageCull, Part.NoFoliage, Part.NoCharacters, Part.NoCharacterPrepass,
        Part.Bare,
    ];

    /// <summary>
    /// <c>MEITOU_DIAG_PARTS=2</c>: the parts of the objects' drawing, in turn.
    /// </summary>
    static readonly Part[] ObjectsRound =
    [
        Part.Everything, Part.NoMapFeatures, Part.NoBuildings, Part.FlatObjects, Part.UnlitObjects, Part.PlainObjects, Part.NoGroundBand,
        Part.NoInteriorMasks, Part.NoGeneratedLods, Part.OtherAddressing,
    ];

    /// <summary>
    /// <c>MEITOU_DIAG_PARTS</c> as given (null: unset).
    /// </summary>
    static readonly string? Asked = Environment.GetEnvironmentVariable("MEITOU_DIAG_PARTS");

    /// <summary>
    /// The part that stays away for the whole run (<c>MEITOU_DIAG_PARTS</c> names it); null: unset, or a round (<c>1</c>, <c>2</c>).
    /// </summary>
    static readonly Part? Held =
        Asked is { Length: > 0 } && !char.IsAsciiDigit(Asked[0]) && Enum.TryParse(Asked, ignoreCase: true, out Part held) ? held : null;

    /// <summary>
    /// The parts gone through in turn, unless one is held.
    /// </summary>
    static readonly Part[] Round = Asked == "2" ? ObjectsRound : SceneRound;

    /// <summary>
    /// The diagnostic is on: a round (<c>1</c>, <c>2</c>) or one part held.
    /// </summary>
    public static readonly bool Enabled = Asked is "1" or "2" || Held is not null;

    /// <summary>
    /// What the frame being recorded is drawn without (<see cref="BeginWorld"/>); <see cref="Part.Everything"/> while the diagnostic is off.
    /// </summary>
    public static Part Current { get; private set; }

    /// <summary>
    /// What is in effect, for the start of the log.
    /// </summary>
    public static string Describe => Held is { } part
        ? $"{part} for the whole run"
        : $"the world is drawn without one of its parts at a time, {PartSeconds:0} s each: {string.Join(", ", Round)}";

    /// <summary>
    /// How long each part stays away in the round, in seconds; a held part's counts are written as often.
    /// </summary>
    const double PartSeconds = 10;

    /// <summary>
    /// Per frame slot: the part its world frame was drawn without (null: the frame drew no world).
    /// </summary>
    static readonly Dictionary<int, Part?> Slots = [];

    /// <summary>
    /// Of the stretch being counted: the frames given up, by the pass the GPU was in.
    /// </summary>
    static readonly SortedDictionary<string, int> LostIn = [];

    /// <summary>
    /// When the first world frame was drawn (<see cref="Stopwatch"/> ticks; 0: none yet).
    /// </summary>
    static long s_start;

    /// <summary>
    /// The number of the stretch being drawn, counting on through the rounds.
    /// </summary>
    static int s_stretch;

    /// <summary>
    /// Of the stretch being counted: the frames drawn, those the GPU gave up by the pass markers, and those whose last timestamp was not written.
    /// </summary>
    static int s_frames, s_lost, s_unstamped;

    /// <summary>
    /// Of the stretch being counted: what the objects' drawing did, by <see cref="Drawn"/>.
    /// </summary>
    static readonly long[] Draws = new long[Enum.GetValues<Drawn>().Length];

    /// <summary>
    /// The frame's objects are drawn by a stand-in program (<see cref="Part.FlatObjects"/>, <see cref="Part.UnlitObjects"/>): one opaque pass.
    /// </summary>
    public static bool StandInProgram => Current is Part.FlatObjects or Part.UnlitObjects;

    /// <summary>
    /// The objects' drawing did <paramref name="count"/> more of <paramref name="what"/>.
    /// </summary>
    public static void Drew(Drawn what, int count)
    {
        if (Enabled) Draws[(int)what] += count;
    }

    /// <summary>
    /// The part the frame in <paramref name="slot"/> is drawn without; called once per world frame. Writes the last stretch's counts when a new one
    /// begins.
    /// </summary>
    public static Part BeginWorld(int slot)
    {
        long now = Stopwatch.GetTimestamp();
        if (s_start == 0)
        {
            s_start = now;
            Announce(0);
        }

        int stretch = (int)(Stopwatch.GetElapsedTime(s_start, now).TotalSeconds / PartSeconds);
        if (stretch != s_stretch)
        {
            WriteCounts();
            s_stretch = stretch;
            Announce(stretch);
        }

        Current = PartOf(stretch);
        Slots[slot] = Current;
        return Current;
    }

    /// <summary>
    /// The frame drawn last in <paramref name="slot"/> has ended: <paramref name="complete"/> when the GPU finished its last pass, else it was given
    /// up in the pass <paramref name="pass"/>; <paramref name="stamped"/> when its last timestamp was written. A frame of the stretch before counts
    /// for nothing.
    /// </summary>
    public static void Count(int slot, bool complete, bool stamped, string pass)
    {
        if (Slots.GetValueOrDefault(slot) is not { } part) return;

        Slots[slot] = null;
        if (part != PartOf(s_stretch)) return;

        s_frames++;
        if (!stamped) s_unstamped++;
        if (complete) return;

        s_lost++;
        LostIn[pass] = LostIn.GetValueOrDefault(pass) + 1;
    }

    /// <summary>
    /// The part away in stretch number <paramref name="stretch"/>.
    /// </summary>
    static Part PartOf(int stretch) => Held ?? Round[stretch % Round.Length];

    /// <summary>
    /// Says which stretch begins, with the clock and the monotonic seconds (the system log's and the driver's messages carry one of them each).
    /// </summary>
    static void Announce(int stretch)
    {
        double monotonic = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        string round = Held is null ? $"round {stretch / Round.Length + 1}" : "held";
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"diagnostic parts: {PartOf(stretch)} begins ({round}) at {DateTime.Now:HH:mm:ss.fff}, monotonic {monotonic:0.000} s"));
    }

    /// <summary>
    /// Writes the counts of the stretch that ended and starts them over.
    /// </summary>
    static void WriteCounts()
    {
        string where = string.Join(", ", LostIn.OrderByDescending(p => p.Value).Select(p => $"{p.Value} in {p.Key}"));
        if (where.Length > 0) where = ": " + where;
        Console.WriteLine($"diagnostic parts: {PartOf(s_stretch)}: {s_lost} of {s_frames} frames given up by the GPU{where}; "
            + $"{s_unstamped} without their last timestamp");
        int frames = Math.Max(s_frames, 1);
        string drawn = string.Join(", ", Enum.GetValues<Drawn>().Select(d => $"{d} {Draws[(int)d] / frames}"));
        Console.WriteLine($"diagnostic parts: {PartOf(s_stretch)} drew a frame: {drawn}");
        Array.Clear(Draws);
        (s_frames, s_lost, s_unstamped) = (0, 0, 0);
        LostIn.Clear();
    }
}
