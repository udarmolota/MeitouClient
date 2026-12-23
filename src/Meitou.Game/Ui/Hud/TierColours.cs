using System.Numerics;
using Meitou.Game.Ui.Kit;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The optional tier colours of the Meitou interface: a skill's number by its level (<see cref="UserConfig.HudSkillColours"/>) and an item's border
/// by its price (<see cref="UserConfig.HudItemPriceBorders"/>). Both climb through the same green, blue and gold.
/// </summary>
static class TierColours
{
    /// <summary>
    /// The three colours above the plain ones, low to high.
    /// </summary>
    static readonly Vector4 Green = UiTokens.Hex(0x8cc46a), Blue = UiTokens.Hex(0x68aee0), Gold = UiTokens.Hex(0xffb428);

    /// <summary>
    /// The number's colour of a skill at <paramref name="level"/>: grey below 20, the panels' own to 39, then green, blue from 60 and gold from 80.
    /// </summary>
    public static Vector4 Skill(int level, UiTokens tokens) => level switch
    {
        < 20 => tokens.GreyedBright,
        < 40 => tokens.PaperLight,
        < 60 => Green,
        < 80 => Blue,
        _ => Gold,
    };

    /// <summary>
    /// The border colour of an item worth <paramref name="price"/> cats a piece, null (no border) below 500; blue from 2,000, gold from 8,000.
    /// </summary>
    public static Vector4? Price(int price) => price switch
    {
        < 500 => null,
        < 2000 => Green,
        < 8000 => Blue,
        _ => Gold,
    };
}
