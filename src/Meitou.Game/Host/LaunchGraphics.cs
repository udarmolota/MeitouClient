using System.Text.Json;
using Meitou.Content;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Settings;

namespace Meitou.Game.Host;

/// <summary>
/// <c>--save-graphics</c>: this run's graphics options become the saved settings, once, instead of overriding them for the run. A launcher passes it
/// with the options of a preset the player has just chosen, and starts the game without graphics options from then on, so whatever the player changes
/// in the settings stays.
/// </summary>
/// <param name="Preset">
/// The options are a whole preset: every row a preset sets (<see cref="PresetRows"/>) takes this run's value, given or default. Otherwise only the rows
/// of the options given do.
/// </param>
/// <param name="Id">The launcher's name for the request, written to <see cref="FileName"/> once it is done.</param>
sealed record LaunchGraphics(bool Preset, string Id)
{
    /// <summary>
    /// The file beside meitou.user.json that tells the launcher the request is done, and with which values.
    /// </summary>
    internal const string FileName = "launcher-graphics.json";

    /// <summary>
    /// The Faithful / Meitou switches a launcher's preset sets besides the quality tiers' own, by id.
    /// </summary>
    static readonly string[] PresetSwitches =
        ["gi", "interiorgi", "gihybrid", "ao", "aa", "shadows", "water", "parallax", "displace", "particles", "shafts"];

    /// <summary>
    /// The texture rows: a quality tier sets them, a launcher's preset does not (the texture level is a choice of its own).
    /// </summary>
    static readonly string[] TextureRows =
    [
        WorldFrame.TextureQualitySlider, WorldFrame.CharacterTextureQualitySlider, WorldFrame.TerrainTextureQualitySlider,
        WorldFrame.ObjectTextureQualitySlider,
    ];

    /// <summary>
    /// How <see cref="FileName"/> is written.
    /// </summary>
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>
    /// What <see cref="FileName"/> holds: the last request done, and the saved <c>graphics</c> as they were then. Any that differs later was changed
    /// in the game.
    /// </summary>
    sealed record Done(string Id, Dictionary<string, float> Graphics);

    /// <summary>
    /// The option's two values: <c>preset</c> or <c>options</c>, then the request's id.
    /// </summary>
    internal static LaunchGraphics Parse(string kind, string id) => kind switch
    {
        "preset" => new(true, id),
        "options" => new(false, id),
        _ => throw new ArgumentException($"--save-graphics takes preset or options, not '{kind}'"),
    };

    /// <summary>
    /// The <c>graphics</c> keys a preset sets: the quality tiers' rows without the textures, the anti-aliasing, the render scale, the wave resolution
    /// and the switches of <see cref="PresetSwitches"/>. The rest (haze, clouds, bloom, ...) stays as the player has it.
    /// </summary>
    internal static HashSet<string> PresetRows(IReadOnlyList<Enhancement> switches)
    {
        var rows = new HashSet<string>(QualityTiers.PresetKeys())
        {
            WorldFrame.UpscalerSliders[0], WorldFrame.UpscalerSliders[1], WorldFrame.ParticleSliders[0], WorldFrame.WaterOceanSlider,
        };
        rows.UnionWith(switches.Where(e => PresetSwitches.Contains(e.Id)).Select(e => SettingsMenu.SwitchKey(e.Name)));
        rows.ExceptWith(TextureRows);
        return rows;
    }

    /// <summary>
    /// The first request with <c>--low-end</c>: the title screen starts as the original's picture, not the live scene. Later requests leave it as the
    /// player has it.
    /// </summary>
    internal static void StartWithPlainMenu(UserConfig config)
    {
        if (!File.Exists(FileBeside(config))) config.MeitouMainMenu = false;
    }

    /// <summary>
    /// <see cref="FileName"/> beside <paramref name="config"/>'s file.
    /// </summary>
    static string FileBeside(UserConfig config) => Path.Combine(Path.GetDirectoryName(config.Path) ?? "", FileName);

    /// <summary>
    /// Writes <see cref="FileName"/> beside <paramref name="config"/>'s file: the request is done and gave <paramref name="keys"/> the values saved in
    /// <paramref name="config"/>. A preset notes all of the saved graphics; single options change only their own values in the list there is.
    /// </summary>
    internal void WriteDone(UserConfig config, IEnumerable<string> keys)
    {
        string file = FileBeside(config);
        var values = Preset ? null : Read(file)?.Graphics;
        if (values is null) values = new Dictionary<string, float>(config.Graphics);
        else
        {
            foreach (var key in keys)
            {
                if (config.Graphics.TryGetValue(key, out float value)) values[key] = value;
            }
        }

        try
        {
            AtomicFile.WriteAllText(file, JsonSerializer.Serialize(new Done(Id, values), Json));
            Console.WriteLine($"settings  the launcher's graphics are saved ({(Preset ? "preset" : "options")}, request {Id}, {values.Count} values)");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"settings  could not write {file}: {e.Message}");
        }
    }

    /// <summary>
    /// The file an earlier request left; null without a readable one.
    /// </summary>
    static Done? Read(string file)
    {
        try
        {
            return File.Exists(file) ? JsonSerializer.Deserialize<Done>(File.ReadAllText(file), Json) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
