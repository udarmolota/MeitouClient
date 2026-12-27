using System.Numerics;
using System.Runtime.InteropServices;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Kit;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The keys the phone layout's left rail presses: sent into KenshiDroid's GLFW (<c>libglfw.so</c>), as the launcher's on-screen keys are, so
/// the game takes them as a keyboard's. Esc and F5 are pressed by the game (<c>rd_key</c>). Shift, Alt, Ctrl and the building's turn keys are
/// held by a finger while another moves the pointer, which the game's one pointer cannot tell apart: it gives the launcher their rectangles
/// each frame (<c>rd_hold_zones</c>), and the launcher holds the key while a finger is on one. Only where that library is (KenshiDroid on
/// Android).
/// </summary>
internal static partial class MobileKeys
{
    /// <summary>
    /// GLFW's key code of Escape.
    /// </summary>
    public const int Escape = 256;

    /// <summary>
    /// GLFW's key code of F5.
    /// </summary>
    public const int F5 = 294;

    /// <summary>
    /// GLFW's key code of the left Shift.
    /// </summary>
    public const int LeftShift = 340;

    /// <summary>
    /// GLFW's key code of the left Ctrl.
    /// </summary>
    public const int LeftControl = 341;

    /// <summary>
    /// GLFW's key code of the left Alt.
    /// </summary>
    public const int LeftAlt = 342;

    /// <summary>
    /// GLFW's key code of X, the attack move's.
    /// </summary>
    public const int X = 88;

    /// <summary>
    /// GLFW's key codes of the comma and the period, the build map's rotate left and right.
    /// </summary>
    public const int Comma = 44, Period = 46;

    /// <summary>
    /// This frame's hold-down keys: the rectangle, the key, and how many hit areas the interface had by then (later ones lie above it).
    /// </summary>
    static readonly List<(UiRect Rect, int Key, int HitAreas)> Zones = [];

    /// <summary>
    /// Whether <c>rd_key</c>, <c>rd_hold_zones</c> and <c>rd_keep_pointer</c> were found, once looked up.
    /// </summary>
    static bool? s_available;

    /// <summary>
    /// Whether the keys can be sent: on Android, with KenshiDroid's GLFW.
    /// </summary>
    public static bool Available => s_available ??= FindKeys();

    /// <summary>
    /// Presses (<paramref name="down"/>) or releases <paramref name="key"/>.
    /// </summary>
    public static void Send(int key, bool down)
    {
        if (Available) RdKey(key, down ? 1 : 0);
    }

    /// <summary>
    /// Presses and releases <paramref name="key"/>.
    /// </summary>
    public static void Tap(int key)
    {
        Send(key, true);
        Send(key, false);
    }

    /// <summary>
    /// Forgets the hold-down keys collected so far: the rail is about to be drawn.
    /// </summary>
    public static void BeginZones() => Zones.Clear();

    /// <summary>
    /// Adds a hold-down key drawn at <paramref name="rect"/>, held within the rail's <see cref="KitInput.Reach"/> around it; its rail's hit area
    /// is registered already.
    /// </summary>
    public static void AddZone(KitInput input, UiRect rect, int key) => Zones.Add((input.Reached(rect), key, input.HitRects.Count));

    /// <summary>
    /// Gives the launcher this frame's hold-down keys, without those a window or the right-click menu (among <paramref name="controls"/>)
    /// covers; none while <paramref name="blocked"/>.
    /// </summary>
    public static void PublishZones(KitInput input, MyGuiScreenHost screens, IReadOnlyList<UiControl> controls, bool blocked)
    {
        if (!Available) return;

        Span<int> packed = stackalloc int[Zones.Count * 5];
        int count = 0;
        foreach (var (rect, key, hitAreas) in Zones)
        {
            var centre = new Vector2(rect.X + rect.Width * 0.5f, rect.Y + rect.Height * 0.5f);
            if (blocked || screens.Contains(centre) || CoveredSince(input, centre, hitAreas) || MeitouContextMenu.Covers(controls, rect)) continue;

            var zone = packed.Slice(count++ * 5, 5);
            zone[0] = (int)rect.X;
            zone[1] = (int)rect.Y;
            zone[2] = (int)rect.Width;
            zone[3] = (int)rect.Height;
            zone[4] = key;
        }

        RdHoldZones(packed, count);
        Zones.Clear();
    }

    /// <summary>
    /// This frame, the launcher leaves the pointer where a finger lifted, which the building's ghost follows; otherwise it returns the pointer
    /// to where the cursor stick left it.
    /// </summary>
    public static void KeepPointer()
    {
        if (Available) RdKeepPointer();
    }

    /// <summary>
    /// Whether a hit area registered after the first <paramref name="hitAreas"/> holds <paramref name="p"/>.
    /// </summary>
    static bool CoveredSince(KitInput input, Vector2 p, int hitAreas)
    {
        for (int i = hitAreas; i < input.HitRects.Count; i++)
            if (input.HitRects[i].Contains(p.X, p.Y)) return true;

        return false;
    }

    /// <summary>
    /// Looks the functions up in <c>libglfw.so</c>.
    /// </summary>
    static bool FindKeys() =>
        OperatingSystem.IsAndroid() && NativeLibrary.TryLoad("libglfw.so", out nint lib) && NativeLibrary.TryGetExport(lib, "rd_key", out _)
        && NativeLibrary.TryGetExport(lib, "rd_hold_zones", out _) && NativeLibrary.TryGetExport(lib, "rd_keep_pointer", out _);

    /// <summary>
    /// KenshiDroid's <c>rd_hold_zones</c>: the hold-down keys on screen, five ints each (x, y, width, height, GLFW key).
    /// </summary>
    [LibraryImport("glfw", EntryPoint = "rd_hold_zones")]
    private static partial void RdHoldZones(ReadOnlySpan<int> zones, int count);

    /// <summary>
    /// KenshiDroid's <c>rd_keep_pointer</c>: the pointer stays where it is, for as long as this keeps coming.
    /// </summary>
    [LibraryImport("glfw", EntryPoint = "rd_keep_pointer")]
    private static partial void RdKeepPointer();

    /// <summary>
    /// KenshiDroid's <c>rd_key</c>: queues a GLFW key event.
    /// </summary>
    [LibraryImport("glfw", EntryPoint = "rd_key")]
    private static partial void RdKey(int key, int pressed);
}
