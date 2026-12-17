namespace Meitou.Game.Host;

/// <summary>
/// Android: where the camera looks in the world, written to the log every 30 s of play (<c>place     &lt;region&gt; at x, z</c>), so that a
/// phone's bug report shows where a crash came (the KenshiDroid launcher reads the last line). Other platforms write nothing.
/// </summary>
sealed class PlaceLog
{
    /// <summary>
    /// The seconds between two lines.
    /// </summary>
    const double Interval = 30;

    /// <summary>
    /// When the last line was written, in the frame clock's seconds; NaN before the first frame.
    /// </summary>
    double _last = double.NaN;

    /// <summary>
    /// Once a frame, at <paramref name="now"/> seconds of the frame clock: the line, when <see cref="Interval"/> has passed since the last.
    /// </summary>
    internal void Tick(GameHost host, double now)
    {
        if (!OperatingSystem.IsAndroid()) return;

        if (double.IsNaN(_last))
        {
            _last = now;
            return;
        }
        if (now - _last < Interval) return;

        _last = now;
        var target = host.Camera.Target;
        string region = host.ActiveWeather?.World.RegionAt(target.X, target.Z).Def.Name ?? "unknown region";
        Console.WriteLine($"place     {region} at {target.X:0}, {target.Z:0}");
    }
}
