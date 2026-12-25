using Microsoft.Xna.Framework;
using TrebucketSiege.Settings;

namespace TrebucketSiege.Rendering;

/// <summary>
/// Colors of the menus, panels and texts. Scenes ask the <see cref="Renderer"/> for its current
/// theme instead of hard-coding colors, so switching themes is instant. The world itself is
/// painted with the colors of each fortress (<see cref="FortressPalette"/>).
/// </summary>
/// <param name="Background">Screen background (top of the menu sky).</param>
/// <param name="BackgroundLow">Bottom of the menu sky.</param>
/// <param name="Panel">Boxes drawn over everything else (HUD, briefings, results).</param>
/// <param name="Text">Main text.</param>
/// <param name="TextDim">Secondary text (hints, help).</param>
/// <param name="Accent">Highlights: selected menu row, titles, the selected machine.</param>
/// <param name="Rival">The enemy: marks, bars and warnings.</param>
/// <param name="Good">Good news: victories, records, full health.</param>
/// <param name="Bad">Bad news: defeats, damage, little time.</param>
public sealed record Theme(
    Color Background,
    Color BackgroundLow,
    Color Panel,
    Color Text,
    Color TextDim,
    Color Accent,
    Color Rival,
    Color Good,
    Color Bad);

/// <summary>The available themes, indexed by <see cref="ThemeId"/>.</summary>
public static class ThemeCatalog
{
    /// <summary>Returns the colors of a theme.</summary>
    /// <param name="id">Which theme.</param>
    public static Theme Get(ThemeId id) => id switch
    {
        ThemeId.Midnight => new Theme(
            new Color(11, 15, 26), new Color(26, 34, 58), new Color(20, 27, 45), new Color(230, 236, 245),
            new Color(128, 142, 170), new Color(255, 206, 84), new Color(255, 107, 129), new Color(120, 220, 140),
            new Color(255, 96, 96)),
        ThemeId.RetroGreen => new Theme(
            new Color(6, 18, 10), new Color(12, 36, 20), new Color(14, 34, 20), new Color(170, 255, 170),
            new Color(90, 150, 100), new Color(220, 255, 120), new Color(255, 150, 90), new Color(150, 255, 150),
            new Color(255, 120, 90)),
        ThemeId.Sunset => new Theme(
            new Color(38, 16, 46), new Color(120, 52, 70), new Color(56, 26, 66), new Color(255, 232, 220),
            new Color(190, 150, 170), new Color(255, 176, 84), new Color(255, 92, 122), new Color(150, 230, 160),
            new Color(255, 90, 90)),
        _ => new Theme(
            new Color(46, 112, 182), new Color(98, 160, 214), new Color(24, 46, 80), new Color(255, 255, 255),
            new Color(205, 224, 242), new Color(255, 214, 72), new Color(255, 128, 146), new Color(130, 235, 140),
            new Color(255, 110, 100)),
    };
}
