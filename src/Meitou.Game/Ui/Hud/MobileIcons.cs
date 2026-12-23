using System.Numerics;
using Meitou.Data.Textures;
using Meitou.Data.Ui;
using Meitou.Game.Rendering.Gpu;
using Meitou.Game.Ui.Kit;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The pictures on the phone layout's rail buttons (<see cref="MobileHud"/>, <see cref="MobileInspector"/>): <c>assets/mobile-hud/rail-icons.png</c>, embedded, white on
/// transparent and tinted with the button's ink. Uploaded when first drawn, so the desktop layout never loads them.
/// </summary>
internal sealed class MobileIcons : IDisposable
{
    /// <summary>
    /// The icons, in the order of the strip's square cells.
    /// </summary>
    internal enum Icon
    {
        /// <summary>
        /// The windows' menu: three bars.
        /// </summary>
        Menus,

        /// <summary>
        /// The squad's orders: three arrows parting.
        /// </summary>
        Orders,

        /// <summary>
        /// The outpost: a house.
        /// </summary>
        House,

        /// <summary>
        /// Build mode: two crossed hammers.
        /// </summary>
        Hammer,

        /// <summary>
        /// Zoom in: a magnifier with a plus.
        /// </summary>
        ZoomIn,

        /// <summary>
        /// Zoom out: a magnifier with a minus.
        /// </summary>
        ZoomOut,

        /// <summary>
        /// The Body panel: a standing figure.
        /// </summary>
        Body,

        /// <summary>
        /// The Stats panel: a character's card.
        /// </summary>
        Stats,
    }

    /// <summary>
    /// The strip's embedded resource name.
    /// </summary>
    const string Resource = "mobile-rail-icons.png";

    /// <summary>
    /// How many cells the strip has.
    /// </summary>
    const int Cells = 8;

    /// <summary>
    /// The largest side an icon's cell is drawn at, in logical units: a lower button shrinks it to its height.
    /// </summary>
    const float Side = 36f;

    /// <summary>
    /// The uploaded strip (null until first drawn).
    /// </summary>
    GpuTexture? _texture;

    /// <summary>
    /// The sampled view of <see cref="_texture"/>.
    /// </summary>
    SampledTexture _strip;

    /// <summary>
    /// Draws <paramref name="icon"/> in the middle of <paramref name="r"/>, tinted <paramref name="ink"/>.
    /// </summary>
    public void Draw(KitCanvas canvas, UiRect r, Icon icon, Vector4 ink, float s)
    {
        if (_texture is null) (_texture, _strip) = canvas.Renderer.CreateRgbaTexture(Load(), "MobileRailIcons");

        float side = MathF.Min(Side * s, r.Height);
        var cell = new UiRect(r.X + (r.Width - side) * 0.5f, r.Y + (r.Height - side) * 0.5f, side, side);
        canvas.Renderer.Texture(_strip, cell, new Vector4((float)icon / Cells, 0f, ((float)icon + 1f) / Cells, 1f), ink);
    }

    /// <summary>
    /// The embedded strip as straight-alpha RGBA.
    /// </summary>
    static RgbaImage Load()
    {
        using var stream = typeof(MobileIcons).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException($"{Resource} is not embedded.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return TextureLoader.LoadImage(bytes.ToArray());
    }

    /// <summary>
    /// Releases the uploaded strip.
    /// </summary>
    public void Dispose() => _texture?.Dispose();
}
