using Microsoft.Xna.Framework;
using TrebucketSiege.Core.Campaign;

namespace TrebucketSiege.Rendering;

/// <summary>Colors of the landscape around a fortress.</summary>
/// <param name="SkyTop">Top of the sky.</param>
/// <param name="SkyBottom">Sky at the horizon.</param>
/// <param name="Sun">Sun or moon.</param>
/// <param name="FarHills">Hills in the distance.</param>
/// <param name="NearHills">Closer hills.</param>
/// <param name="Grass">Surface of the ground.</param>
/// <param name="Soil">Ground under the surface.</param>
/// <param name="Wood">Wooden blocks.</param>
/// <param name="Stone">Stone blocks.</param>
public sealed record FortressPalette(
    Color SkyTop,
    Color SkyBottom,
    Color Sun,
    Color FarHills,
    Color NearHills,
    Color Grass,
    Color Soil,
    Color Wood,
    Color Stone)
{
    /// <summary>Colors of a fortress. The day goes by along the campaign: from morning to night.</summary>
    /// <param name="fortress">Which fortress.</param>
    public static FortressPalette Of(FortressId fortress) => fortress switch
    {
        FortressId.RiverFort => new FortressPalette(
            new Color(74, 144, 206), new Color(196, 226, 236), new Color(255, 244, 200), new Color(140, 178, 190),
            new Color(98, 146, 126), new Color(92, 150, 76), new Color(96, 76, 54), new Color(158, 110, 66), new Color(150, 152, 158)),
        FortressId.HillCastle => new FortressPalette(
            new Color(92, 124, 178), new Color(244, 208, 160), new Color(255, 224, 150), new Color(158, 150, 164),
            new Color(122, 128, 106), new Color(134, 146, 74), new Color(104, 82, 56), new Color(150, 104, 64), new Color(168, 160, 148)),
        FortressId.WindyPass => new FortressPalette(
            new Color(84, 98, 122), new Color(178, 186, 194), new Color(226, 230, 232), new Color(132, 142, 156),
            new Color(100, 112, 120), new Color(112, 128, 104), new Color(82, 78, 72), new Color(132, 98, 70), new Color(138, 144, 154)),
        FortressId.RoyalCitadel => new FortressPalette(
            new Color(30, 26, 62), new Color(196, 96, 84), new Color(255, 214, 180), new Color(84, 56, 92),
            new Color(60, 44, 74), new Color(74, 78, 62), new Color(52, 44, 50), new Color(124, 84, 60), new Color(140, 130, 144)),
        _ => new FortressPalette(
            new Color(96, 172, 226), new Color(224, 240, 232), new Color(255, 246, 190), new Color(158, 200, 184),
            new Color(118, 172, 118), new Color(108, 172, 82), new Color(112, 84, 56), new Color(172, 122, 72), new Color(158, 160, 164)),
    };
}
