using System.Globalization;
using Meitou.Game.Rendering.Frame;

namespace Meitou.Game.Host;

/// <summary>
/// Android: every change of a graphics setting (a slider, a switch, a technique choice of the settings menu) written to the log as it is made
/// (<c>setting   &lt;label&gt;: before -&gt; after</c>), whoever made it (the player, a preset, the look), so that a phone's bug report shows what was
/// changed before a crash (the KenshiDroid launcher lists the last lines). Read once a second; other platforms write nothing.
/// </summary>
sealed class SettingsChangeLog
{
    /// <summary>
    /// The seconds between two reads.
    /// </summary>
    const double Interval = 1;

    /// <summary>
    /// When the values were last read, in the frame clock's seconds; NaN before the first read.
    /// </summary>
    double _last = double.NaN;

    /// <summary>
    /// The values of the last read, by label (a switch's as 0 or 1, under <c>switch </c> and its label); null before the first.
    /// </summary>
    Dictionary<string, float>? _values;

    /// <summary>
    /// Once a frame, at <paramref name="now"/> seconds of the frame clock: reads the menu's values when <see cref="Interval"/> has passed and logs
    /// the ones that changed since the last read.
    /// </summary>
    internal void Tick(SettingsMenu? menu, double now)
    {
        if (!OperatingSystem.IsAndroid() || menu is null) return;
        if (!double.IsNaN(_last) && now - _last < Interval) return;

        _last = now;
        var values = Read(menu);
        if (_values is not null) LogChanges(_values, values);
        _values = values;
    }

    /// <summary>
    /// The menu's sliders and switches as they are now, but the session's rows (the time of day moves with the clock).
    /// </summary>
    static Dictionary<string, float> Read(SettingsMenu menu)
    {
        var values = new Dictionary<string, float>();
        foreach (Slider slider in menu.Sliders)
        {
            if (!RunOnlySettings.SessionSliders.Contains(slider.Label)) values[slider.Label] = slider.Get();
        }
        foreach (Toggle toggle in menu.Toggles) values["switch " + toggle.Label] = toggle.Get() ? 1 : 0;
        return values;
    }

    /// <summary>
    /// Writes a line for each value of <paramref name="now"/> that differs from <paramref name="before"/>.
    /// </summary>
    static void LogChanges(Dictionary<string, float> before, Dictionary<string, float> now)
    {
        foreach (var (label, value) in now)
        {
            if (!before.TryGetValue(label, out float old)) continue;

            string from = old.ToString("0.###", CultureInfo.InvariantCulture);
            string to = value.ToString("0.###", CultureInfo.InvariantCulture);
            if (from == to) continue;

            Console.WriteLine($"setting   {label}: {from} -> {to}");
        }
    }
}
