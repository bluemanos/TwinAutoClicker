using System;

namespace TwinAutoClicker.Core;

public static class AbsoluteCoordinates
{
    private const long Range = 65536;

    /// <summary>
    /// Converts a pixel to the 0..65535 scale used by SendInput. Aims at the middle of the pixel,
    /// so that rounding inside Windows cannot land on its neighbour.
    /// </summary>
    public static int FromPixel(int pixel, int screenStart, int screenLength)
    {
        var offset = Math.Min(Math.Max((long)pixel - screenStart, 0), screenLength - 1L);
        return (int)(((offset * Range) + (Range / 2)) / screenLength);
    }
}
