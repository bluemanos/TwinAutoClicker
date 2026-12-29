using System;

namespace TwinAutoClicker.Core;

public readonly struct ScreenPoint : IEquatable<ScreenPoint>
{
    public ScreenPoint(int x, int y)
    {
        X = x;
        Y = y;
    }

    public int X { get; }

    public int Y { get; }

    public bool Equals(ScreenPoint other) => X == other.X && Y == other.Y;

    public override bool Equals(object? obj) => obj is ScreenPoint other && Equals(other);

    public override int GetHashCode() => (X * 397) ^ Y;

    public override string ToString() => $"({X}, {Y})";
}

public sealed class ClickRequest
{
    public ClickRequest(ClickButton button, int count, ScreenPoint? target, ScreenPoint? returnTo)
    {
        Button = button;
        Count = count;
        Target = target;
        ReturnTo = returnTo;
    }

    public ClickButton Button { get; }

    public int Count { get; }

    /// <summary>Where to move before clicking; null clicks without moving the cursor.</summary>
    public ScreenPoint? Target { get; }

    /// <summary>Where to move after clicking; null leaves the cursor at the target.</summary>
    public ScreenPoint? ReturnTo { get; }
}

public static class ClickPlanner
{
    public const int MinIntervalMs = 1;

    public static long NextDelayMs(ProfileSettings settings, Random random) =>
        Math.Max(MinIntervalMs, settings.IntervalMs + Offset(settings.RandomIntervalMs, random));

    public static ClickRequest Plan(ProfileSettings settings, ScreenPoint cursor, Random random)
    {
        var count = settings.ClickType == ClickType.Double ? 2 : 1;
        var isFixed = settings.PositionMode == PositionMode.Fixed;
        if (!isFixed && settings.RandomPositionPx == 0)
        {
            return new ClickRequest(settings.Button, count, null, null);
        }

        var origin = isFixed ? new ScreenPoint(settings.X, settings.Y) : cursor;
        var target = new ScreenPoint(
            origin.X + Offset(settings.RandomPositionPx, random),
            origin.Y + Offset(settings.RandomPositionPx, random));

        // Without going back, each offset would add to the previous one and the cursor would drift away.
        return new ClickRequest(settings.Button, count, target, isFixed ? null : cursor);
    }

    private static int Offset(int range, Random random) => range == 0 ? 0 : random.Next(-range, range + 1);
}
