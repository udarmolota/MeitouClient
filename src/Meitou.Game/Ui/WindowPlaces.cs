using System.Numerics;

namespace Meitou.Game.Ui;

/// <summary>
/// Where the player left a window, kept between restarts (<see cref="Host.UserConfig.WindowPlaces"/>).
/// </summary>
/// <param name="Window">The window that was dragged: of windows placed side by side, the one the others line up with.</param>
/// <param name="X">Its left edge as a share of the screen's width, or a native Meitou window's drag offset across in logical pixels.</param>
/// <param name="Y">Its top edge as a share of the screen's height, or a native Meitou window's drag offset down in logical pixels.</param>
public sealed record WindowPlace(string Window, float X, float Y);

/// <summary>
/// The places of the windows the player has dragged, by what was open: the inventory alone, a trade, a looting, a linked building.
/// </summary>
sealed class WindowPlaces
{
    /// <summary>
    /// The places by key: the config's own dictionary once the host has connected it.
    /// </summary>
    public Dictionary<string, WindowPlace> Stored { get; set; } = [];

    /// <summary>
    /// Writes the config; null without a host.
    /// </summary>
    public Action? Save { get; set; }

    /// <summary>
    /// The place kept under <paramref name="key"/>; null when that window was never dragged, or its place is not a number.
    /// </summary>
    public WindowPlace? Find(string key) =>
        Stored.GetValueOrDefault(key) is { } place && float.IsFinite(place.X) && float.IsFinite(place.Y) ? place : null;

    /// <summary>
    /// Keeps <paramref name="place"/> under <paramref name="key"/> and writes it at once, so a game the system closes keeps it.
    /// </summary>
    public void Remember(string key, WindowPlace place)
    {
        if (Stored.GetValueOrDefault(key) == place) return;

        Stored[key] = place;
        Save?.Invoke();
    }

    /// <summary>
    /// A native Meitou window's drag offset in logical pixels; zero (its own place) when it was never dragged.
    /// </summary>
    public Vector2 Offset(string key) => Find(key) is { } place ? new(place.X, place.Y) : Vector2.Zero;

    /// <summary>
    /// Forgets every place.
    /// </summary>
    public void Clear()
    {
        Stored.Clear();
        Save?.Invoke();
    }
}
