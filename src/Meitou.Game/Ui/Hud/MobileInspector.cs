using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Building;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui.Kit;
using Meitou.Localisation;
using Meitou.Simulation;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The left half of the phone layout (<see cref="MobileHud"/>): instead of the <see cref="InspectorDock"/>, a small card at the bottom left with the
/// lead character's name, health word and State/Goal/Encumbrance rows, and a rail on the left edge: on top the launcher's keys Esc, Shift, Alt,
/// Ctrl and X, with F5 beside Esc (<see cref="MobileKeys"/>; all but Esc and F5 are down while a finger is on them), then buttons that open the inspector's
/// parts larger,
/// one at a time: Body (the medical column) and Stats (the stat rows with the Stats &amp; Vitals drawer's content). A focused building shows the
/// regular inspector's panel, its content larger. A panel closes with its cross, its rail button again, or Esc.
/// </summary>
internal sealed class MobileInspector(MobileIcons icons)
{
    #region Constants & Fields

    /// <summary>
    /// The card's width in logical units, the inspector's medical column's.
    /// </summary>
    const float CardWidth = InspectorDock.LogicalWidth - InspectorDock.LeftColumnWidth;

    /// <summary>
    /// The card's header height in logical units, the inspector's.
    /// </summary>
    const float CardHead = 38f;

    /// <summary>
    /// The card's body height in logical units: three rows of 15 and their padding.
    /// </summary>
    const float CardBody = 57f;

    /// <summary>
    /// The Body panel's width and body height in logical units: the inspector's medical column.
    /// </summary>
    const float BodyWidth = InspectorDock.LogicalWidth - InspectorDock.LeftColumnWidth, BodyHeight = 204f;

    /// <summary>
    /// The Stats panel's width, its stat rows' height and its vitals' height (the inspector's drawer), in logical units.
    /// </summary>
    const float StatsWidth = 320f, StatsRows = 130f, StatsVitals = 114f;

    /// <summary>
    /// The space between the card's header and its body, in logical units.
    /// </summary>
    const float CardGap = 6f;

    /// <summary>
    /// How far the katana on the card's header reaches above it, in logical units (<see cref="InspectorDock.DrawHeaderCard"/>).
    /// </summary>
    const float KatanaRise = 18f;

    /// <summary>
    /// The space between build mode's rail and the plate of its turn keys, in logical units.
    /// </summary>
    const float KeysGap = 12f;

    /// <summary>
    /// The focused building's panel in the HUD's logical units: as high as the inspector's in the Compact layout.
    /// </summary>
    const float BuildingHeight = InspectorDock.LogicalHeight * 0.88f;

    /// <summary>
    /// How much larger than the HUD the building panel's content is drawn, and with it how wide the panel is: 1.275 times the Compact layout's.
    /// Larger, the panel took over two fifths of a phone's width from the portraits.
    /// </summary>
    const float BuildingContent = 0.88f * 1.275f;

    /// <summary>
    /// The panels the left rail opens.
    /// </summary>
    enum Panel
    {
        /// <summary>
        /// No panel open.
        /// </summary>
        None,

        /// <summary>
        /// The medical column.
        /// </summary>
        Body,

        /// <summary>
        /// The stat rows and the Stats &amp; Vitals content.
        /// </summary>
        Stats,
    }

    /// <summary>
    /// The open panel.
    /// </summary>
    Panel _open;

    /// <summary>
    /// The card's or the building panel's screen rectangle this frame, empty without either, so the squad dock keeps clear of it.
    /// </summary>
    public UiRect CardBounds { get; private set; }

    #endregion

    #region Entry Points

    /// <summary>
    /// Esc: closes the open panel; false when none is open.
    /// </summary>
    public bool CloseOnEscape()
    {
        if (_open == Panel.None) return false;

        _open = Panel.None;
        return true;
    }

    /// <summary>
    /// Draws the rail, the card and the open panel for the lead character, or the focused building's panel. Without
    /// <paramref name="drawRail"/> the rail is left out: build mode has its own (<see cref="DrawBuildRail"/>).
    /// </summary>
    public void Draw(KitCanvas canvas, PlayerInterface player, InspectorDock inspector, HudDockPlacement placement, float viewportW,
        float viewportH, float baseScale, bool cleanBars, bool colourBars, bool katanaDecor, bool statHairlines, bool effectiveStats,
        bool skillColours, Action<UiRect, bool>? modSections, bool drawRail)
    {
        CardBounds = default;
        var building = player.BuildingSelection.BuildingFocus();
        var lead = building is null ? player.Lead() : null;
        if (lead is null) _open = Panel.None;

        float prevScale = canvas.Scale;
        float s = baseScale * MobileHud.Enlarge;
        canvas.Scale = s;

        var (railR, buttonH) = RailLayout(MobileHud.TopLine(player), viewportH, s);
        if (drawRail) DrawRail(canvas, player, railR, buttonH, s, player.Lead() is not null);
        if (lead is not null)
        {
            DrawCard(canvas, player, lead, viewportH, s, katanaDecor);
            DrawOpenPanel(canvas, player, inspector, lead, railR, s, cleanBars, colourBars, statHairlines, effectiveStats, skillColours, modSections);
        }

        canvas.Scale = prevScale;

        if (building is not null)
        {
            DrawBuilding(canvas, player, inspector, building, viewportH, baseScale, modSections);
        }
        else if (lead is null)
        {
            // Nothing to show: the dock forgets what it showed.
            inspector.Draw(canvas, player, placement, viewportW, viewportH, baseScale, cleanBars, katanaDecor, statHairlines, modSections,
                colourBars: colourBars, effectiveStats: effectiveStats, skillColours: skillColours);
        }
    }

    #endregion

    #region Rail

    /// <summary>
    /// The left rail's rectangle and its buttons' height: from <paramref name="top"/> down, clear of the card and the building panel below it;
    /// the keys on top only where they can be sent.
    /// </summary>
    static (UiRect Rail, float ButtonHeight) RailLayout(float top, float viewportH, float s)
    {
        float cardTop = viewportH - (MobileHud.Margin + CardHead + CardGap + CardBody) * s;
        float buildingTop = viewportH - MobileHud.Margin * s - BuildingHeight * s / MobileHud.Enlarge;
        float bottom = MathF.Min(cardTop - KatanaRise * s, buildingTop) - MobileHud.Margin * s;
        return MobileKeys.Available
            ? MobileHud.RailLayout(MobileHud.Margin * s, top, bottom, 7, 0f, s)
            : MobileHud.RailLayout(MobileHud.Margin * s, top, bottom, 2, 0f, s);
    }

    /// <summary>
    /// The right edge of what the rail has at the top of the screen, F5 with the keys, in pixels: the floor stepper stands beside it.
    /// </summary>
    internal static float TopRowRight(float s) =>
        (MobileHud.Margin + MobileHud.RailWidth + (MobileKeys.Available ? MobileHud.RailGap + MobileHud.RailWidth : 0f)) * s;

    /// <summary>
    /// Build mode's rail, where the rest of the HUD is away: the keys, and under them, side by side, the two that turn the building held,
    /// clear of the build window's selector (<paramref name="selector"/>) below. Without the keys there is nothing to show.
    /// </summary>
    public static void DrawBuildRail(KitCanvas canvas, PlayerInterface player, UiRect selector, float viewportH, float baseScale)
    {
        if (!MobileKeys.Available) return;

        float prevScale = canvas.Scale;
        float s = baseScale * MobileHud.Enlarge;
        canvas.Scale = s;

        float bottom = (selector.Height > 0f ? selector.Y : viewportH) - MobileHud.Margin * s;
        float margin = MobileHud.Margin * s, gap = MobileHud.RailGap * s;
        // Five rows: the four keys on the rail, the turn keys on a plate of their own below it (one more gap, and the space between).
        var (area, buttonH) = MobileHud.RailLayout(margin, MobileHud.TopLine(player), bottom, 5, MobileHud.RailGap + KeysGap, s);
        float turnH = buttonH + gap * 2f;
        DrawRailPlate(canvas, player, area with { Height = area.Height - turnH - KeysGap * s }, buttonH, s, attackKey: false);

        float width = MobileHud.RailButton * s;
        var turnR = new UiRect(area.X, area.Y + area.Height - turnH, width * 2f + gap * 3f, turnH);
        canvas.Plate(turnR);
        canvas.Input.RegisterHitArea(turnR);
        canvas.Input.Reach = (gap * 0.5f, gap * 0.5f, gap * 0.5f);
        var r = new UiRect(turnR.X + gap, turnR.Y + gap, width, buttonH);
        DrawTurnKey(canvas, 5, r, MobileKeys.Comma, player.Build.TurnHeld(right: false), s, DrawTurnLeftGlyph,
            ",", Loc.Tr("While building: turn the held building left."));
        DrawTurnKey(canvas, 6, r with { X = r.X + width + gap }, MobileKeys.Period, player.Build.TurnHeld(right: true), s, DrawTurnRightGlyph,
            ".", Loc.Tr("While building: turn the held building right."));
        MobileHud.EndRail(canvas);

        canvas.Scale = prevScale;
    }

    /// <summary>
    /// Draws the rail with its keys and its Body and Stats buttons, greyed only with no character to show: a focused building leaves them on.
    /// </summary>
    void DrawRail(KitCanvas canvas, PlayerInterface player, UiRect railR, float buttonH, float s, bool hasLead)
    {
        var r = DrawRailPlate(canvas, player, railR, buttonH, s, attackKey: true);
        DrawPanelButton(canvas, player, 0, r, Panel.Body, Loc.Tr("Body"), MobileIcons.Icon.Body, s, !hasLead);
        r = r with { Y = r.Y + buttonH + MobileHud.RailGap * s };
        DrawPanelButton(canvas, player, 1, r, Panel.Stats, Loc.Tr("Stats"), MobileIcons.Icon.Stats, s, !hasLead);
        MobileHud.EndRail(canvas);
    }

    /// <summary>
    /// Draws the rail's plate and, where they can be sent, its keys, X among them with <paramref name="attackKey"/>; returns the place of the first
    /// button under them. The rail stays begun (<see cref="MobileHud.BeginRail"/>).
    /// </summary>
    static UiRect DrawRailPlate(KitCanvas canvas, PlayerInterface player, UiRect railR, float buttonH, float s, bool attackKey)
    {
        MobileKeys.BeginZones();
        if (MobileKeys.Available) DrawSaveKey(canvas, player, railR, buttonH, s);
        MobileHud.BeginRail(canvas, railR, 0f, railR.X + railR.Width, s);

        float width = MobileHud.RailButton * s;
        var r = new UiRect(railR.X + (railR.Width - width) * 0.5f, railR.Y + MobileHud.RailGap * s, width, buttonH);
        if (!MobileKeys.Available) return r;

        float step = buttonH + MobileHud.RailGap * s;
        r = DrawKeys(canvas, player.HeldModifiers, r, step);
        if (!attackKey) return r;

        // Held, a right click on the ground is an attack move.
        DrawHoldKey(canvas, 7, r, "X", MobileKeys.X, player.AttackMoveHeld, Loc.Tr("Attack move"),
            Loc.Tr("Hold and right click the ground: the selected characters walk there and attack the nearest enemy to that spot."));
        return r with { Y = r.Y + step };
    }

    /// <summary>
    /// Draws the keys from <paramref name="r"/> down, one a <paramref name="step"/>; returns the place under them. Esc is pressed and released;
    /// Shift, Alt and Ctrl are down, lit, while a finger is on them.
    /// </summary>
    static UiRect DrawKeys(KitCanvas canvas, KeyModifiers held, UiRect r, float step)
    {
        string escTip = MobileKeyTips.Text(Loc.Tr("Close"), Loc.Tr("Closes the open windows. With none open, opens the game menu."));
        if (canvas.ForgedButton(KitMotion.Id(0x3F5u, 0), r, "Esc", tooltip: escTip)) MobileKeys.Tap(MobileKeys.Escape);
        r = r with { Y = r.Y + step };

        DrawHoldKey(canvas, 1, r, "Shift", MobileKeys.LeftShift, held.HasFlag(KeyModifiers.Shift), "Shift",
            Loc.Tr("Hold and right click to queue orders one after another. Hold and click a character to add them to the selection."));
        r = r with { Y = r.Y + step };

        DrawHoldKey(canvas, 3, r, "Alt", MobileKeys.LeftAlt, held.HasFlag(KeyModifiers.Alt), "Alt",
            Loc.Tr("Hold to show the names of the items on the ground, highlight building signs and outline the characters about."));
        r = r with { Y = r.Y + step };

        string ctrlTip =
            Loc.Tr("Hold and move the pointer to turn the camera. Hold and right click a fallen character to pick them up or put them down.");
        DrawHoldKey(canvas, 4, r, "Ctrl", MobileKeys.LeftControl, held.HasFlag(KeyModifiers.Ctrl), "Ctrl", ctrlTip);
        return r with { Y = r.Y + step };
    }

    /// <summary>
    /// F5 on a plate of its own beside Esc, the rail's first button, so that the rail's own buttons are higher: pressed and released with Shift, as
    /// the launcher's save key (the game's quicksave chord).
    /// </summary>
    static void DrawSaveKey(KitCanvas canvas, PlayerInterface player, UiRect railR, float buttonH, float s)
    {
        float gap = MobileHud.RailGap * s, railRight = railR.X + railR.Width;
        var plate = new UiRect(railRight + gap, railR.Y, railR.Width, buttonH + gap * 2f);
        MobileHud.BeginRail(canvas, plate, railRight, plate.X + plate.Width, s);

        float width = MobileHud.RailButton * s;
        var r = new UiRect(plate.X + (plate.Width - width) * 0.5f, plate.Y + gap, width, buttonH);
        string tip = MobileKeyTips.Text(Loc.Tr("Quick save"),
            Loc.Tr("Saves over the save you are playing, or into the quick save slot if it has none of its own."));
        if (canvas.ForgedButton(KitMotion.Id(0x3F5u, 2), r, "F5", tooltip: tip)) QuickSave(player.HeldModifiers.HasFlag(KeyModifiers.Shift));
        MobileHud.EndRail(canvas);
    }

    /// <summary>
    /// A key with its name, down and lit while a finger is on it: the launcher holds it (<see cref="MobileKeys.AddZone"/>).
    /// Its tooltip is <paramref name="title"/> over <paramref name="hint"/>.
    /// </summary>
    static void DrawHoldKey(KitCanvas canvas, int index, UiRect r, string name, int key, bool held, string title, string hint)
    {
        canvas.ForgedButton(KitMotion.Id(0x3F5u, index), r, name, selected: held);
        MobileKeys.AddZone(canvas.Input, r, key);
        MobileKeyTips.Show(canvas, r, key, held, title, hint);
    }

    /// <summary>
    /// One of the keys that turn the building, with its glyph; held as <see cref="DrawHoldKey"/>'s are.
    /// </summary>
    static void DrawTurnKey(KitCanvas canvas, int index, UiRect r, int key, bool held, float s, Action<KitCanvas, UiRect, Vector4, float> glyph,
        string title, string hint)
    {
        var (_, _, _, inner, ink) = canvas.ForgedButtonFrame(KitMotion.Id(0x3F5u, index), r, selected: held);
        MobileKeys.AddZone(canvas.Input, r, key);
        MobileKeyTips.Show(canvas, r, key, held, title, hint);
        glyph(canvas, inner, ink, s);
    }

    /// <summary>
    /// Shift+F5, the game's quicksave: Shift goes down before F5 and up after it, unless a finger holds it.
    /// </summary>
    static void QuickSave(bool shiftHeld)
    {
        if (!shiftHeld) MobileKeys.Send(MobileKeys.LeftShift, true);
        MobileKeys.Tap(MobileKeys.F5);
        if (!shiftHeld) MobileKeys.Send(MobileKeys.LeftShift, false);
    }

    /// <summary>
    /// A rail button that opens <paramref name="panel"/>, or closes it when it is open, with its icon and its title as the tooltip. The character's
    /// card and panels take the focused building's place, so a press ends the building's selection.
    /// </summary>
    void DrawPanelButton(KitCanvas canvas, PlayerInterface player, int index, UiRect r, Panel panel, string title, MobileIcons.Icon icon,
        float s, bool disabled)
    {
        string? tip = canvas.Input.Hovers(r) ? TooltipRuntime.TitleTag + title : null;
        var (clicked, _, _, inner, ink) = canvas.ForgedButtonFrame(KitMotion.Id(0x3F4u, index), r, selected: _open == panel,
            disabled: disabled, tooltip: tip);
        if (clicked)
        {
            _open = _open == panel ? Panel.None : panel;
            player.BuildingSelection.SetBuilding(null);
        }

        icons.Draw(canvas, inner, icon, ink, s);
    }

    /// <summary>
    /// The glyph of the key that turns the building left: an arrow round to the left.
    /// </summary>
    static void DrawTurnLeftGlyph(KitCanvas canvas, UiRect r, Vector4 ink, float s) => DrawTurnGlyph(canvas, r, ink, s, -1f);

    /// <summary>
    /// The glyph of the key that turns the building right: an arrow round to the right.
    /// </summary>
    static void DrawTurnRightGlyph(KitCanvas canvas, UiRect r, Vector4 ink, float s) => DrawTurnGlyph(canvas, r, ink, s, 1f);

    /// <summary>
    /// Three quarters of a ring with an arrow head at its end, clockwise for a <paramref name="direction"/> of 1, mirrored for -1.
    /// </summary>
    static void DrawTurnGlyph(KitCanvas canvas, UiRect r, Vector4 ink, float s, float direction)
    {
        const int segments = 14;
        var centre = new Vector2(r.X + r.Width * 0.5f, r.Y + r.Height * 0.5f);
        float radius = 8.5f * s;
        Vector2 At(float angle, float distance) => centre + new Vector2(MathF.Cos(angle) * direction, MathF.Sin(angle)) * distance;

        // From the lower left over the top to the right, in the screen's downward y.
        float start = MathF.PI * 0.75f, sweep = MathF.PI * 1.25f;
        for (int i = 0; i < segments; i++)
            canvas.Renderer.Line(At(start + sweep * i / segments, radius), At(start + sweep * (i + 1) / segments, radius), 2.5f * s, ink);

        var tip = At(start + sweep, radius) + new Vector2(0f, 7f * s);
        canvas.Renderer.Triangle(At(start + sweep, radius - 5.5f * s), At(start + sweep, radius + 5.5f * s), tip, ink);
    }

    #endregion

    #region Card and panels

    /// <summary>
    /// Draws the small card at the bottom left.
    /// </summary>
    void DrawCard(KitCanvas canvas, PlayerInterface player, CharacterSnapshot lead, float viewportH, float s, bool katanaDecor)
    {
        float margin = MobileHud.Margin * s;
        float gap = CardGap * s;
        float height = (CardHead + CardBody) * s + gap;
        var bounds = new UiRect(margin, viewportH - margin - height, CardWidth * s, height);
        CardBounds = bounds;
        canvas.Input.RegisterHitArea(bounds);

        var headR = bounds with { Height = CardHead * s };
        var bodyR = new UiRect(bounds.X, headR.Y + headR.Height + gap, bounds.Width, CardBody * s);
        InspectorDock.DrawMobileCard(canvas, player, lead, headR, bodyR, s, katanaDecor);
    }

    /// <summary>
    /// Draws the focused building's panel at the bottom left, in the card's place.
    /// </summary>
    void DrawBuilding(KitCanvas canvas, PlayerInterface player, InspectorDock inspector, BuildingSelection.SelectedBuilding building,
        float viewportH, float baseScale, Action<UiRect, bool>? modSections)
    {
        float prevScale = canvas.Scale;
        float s = baseScale * BuildingContent;
        float margin = MobileHud.Margin * MobileHud.Enlarge * baseScale;
        float height = BuildingHeight * baseScale;
        CardBounds = new UiRect(margin, viewportH - margin - height, InspectorDock.LogicalWidth * s, height);

        canvas.Scale = s;
        inspector.DrawMobileBuilding(canvas, player, building, CardBounds, s, modSections);
        canvas.Scale = prevScale;
    }

    /// <summary>
    /// Draws the open panel right of the rail, under the floor stepper.
    /// </summary>
    void DrawOpenPanel(KitCanvas canvas, PlayerInterface player, InspectorDock inspector, CharacterSnapshot lead, UiRect railR, float s,
        bool cleanBars, bool colourBars, bool statHairlines, bool effectiveStats, bool skillColours, Action<UiRect, bool>? modSections)
    {
        if (_open == Panel.None) return;

        var (width, bodyHeight) = _open == Panel.Body ? (BodyWidth, BodyHeight) : (StatsWidth, StatsRows + StatsVitals);
        float header = MobileHud.PanelHeader * s;
        var panelR = new UiRect(railR.X + railR.Width + MobileHud.Margin * s, MobileHud.UnderStrip(player, s), width * s,
            header + bodyHeight * s);
        canvas.Plate(panelR);
        canvas.Input.RegisterHitArea(panelR);
        if (MobileHud.DrawPanelCross(canvas, panelR, s)) _open = Panel.None;

        var bodyR = new UiRect(panelR.X, panelR.Y + header, panelR.Width, bodyHeight * s);
        if (_open == Panel.Body)
        {
            inspector.DrawMobileBody(canvas, player, lead, bodyR, s, cleanBars, colourBars);
            return;
        }

        var statsR = bodyR with { Height = StatsRows * s };
        var vitalsR = new UiRect(bodyR.X, statsR.Y + statsR.Height, bodyR.Width, StatsVitals * s);
        canvas.Rule(bodyR.X + 12f * s, vitalsR.Y, bodyR.Width - 24f * s, soft: true);
        inspector.DrawMobileStats(canvas, player, lead, statsR, vitalsR, s, statHairlines, effectiveStats, skillColours, modSections);
    }

    #endregion
}
