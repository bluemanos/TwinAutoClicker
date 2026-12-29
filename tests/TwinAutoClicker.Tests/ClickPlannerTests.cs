using System;
using System.Linq;
using TwinAutoClicker.Core;
using Xunit;

namespace TwinAutoClicker.Tests;

public class ClickPlannerTests
{
    private static readonly ScreenPoint Cursor = new(500, 400);

    [Fact]
    public void Interval_combines_all_units()
    {
        var settings = new ProfileSettings { Hours = 1, Minutes = 2, Seconds = 3, Milliseconds = 4 };
        Assert.Equal(3_723_004, ClickPlanner.NextDelayMs(settings, new Random(1)));
    }

    [Fact]
    public void Longest_interval_does_not_overflow()
    {
        var settings = new ProfileSettings { Hours = 999, Minutes = 59, Seconds = 59, Milliseconds = 999 };
        Assert.Equal(3_599_999_999L, ClickPlanner.NextDelayMs(settings, new Random(1)));
    }

    [Fact]
    public void Only_a_zero_interval_means_hold()
    {
        Assert.True(new ProfileSettings { Milliseconds = 0, RandomIntervalMs = 5 }.IsHold);
        Assert.False(new ProfileSettings { Milliseconds = 1 }.IsHold);
        Assert.False(new ProfileSettings { Milliseconds = 0, Hours = 1 }.IsHold);
    }

    [Fact]
    public void Random_interval_covers_the_whole_range_and_nothing_else()
    {
        var settings = new ProfileSettings { Milliseconds = 100, RandomIntervalMs = 5 };
        var random = new Random(1);
        var delays = Enumerable.Range(0, 2000).Select(_ => ClickPlanner.NextDelayMs(settings, random)).Distinct();
        Assert.Equal(Enumerable.Range(95, 11).Select(x => (long)x), delays.OrderBy(x => x));
    }

    [Fact]
    public void Random_interval_larger_than_the_interval_never_goes_below_the_minimum()
    {
        var settings = new ProfileSettings { Milliseconds = 10, RandomIntervalMs = 1000 };
        var random = new Random(1);
        Assert.All(Enumerable.Range(0, 1000), _ => Assert.InRange(ClickPlanner.NextDelayMs(settings, random), 1, 1010));
    }

    [Fact]
    public void Current_position_without_offset_does_not_move_the_cursor()
    {
        var request = ClickPlanner.Plan(new ProfileSettings(), Cursor, new Random(1));
        Assert.Null(request.Target);
        Assert.Null(request.ReturnTo);
        Assert.Equal(1, request.Count);
    }

    [Fact]
    public void Current_position_with_offset_returns_to_where_it_started()
    {
        var settings = new ProfileSettings { RandomPositionPx = 10 };
        var random = new Random(1);
        for (var i = 0; i < 500; i++)
        {
            var request = ClickPlanner.Plan(settings, Cursor, random);
            Assert.InRange(request.Target!.Value.X, 490, 510);
            Assert.InRange(request.Target!.Value.Y, 390, 410);
            Assert.Equal(Cursor, request.ReturnTo);
        }
    }

    [Fact]
    public void Fixed_position_ignores_the_cursor()
    {
        var settings = new ProfileSettings
        {
            PositionMode = PositionMode.Fixed,
            X = -20,
            Y = 30,
            Button = ClickButton.Right,
            ClickType = ClickType.Double,
        };
        var request = ClickPlanner.Plan(settings, Cursor, new Random(1));
        Assert.Equal(new ScreenPoint(-20, 30), request.Target);
        Assert.Null(request.ReturnTo);
        Assert.Equal(ClickButton.Right, request.Button);
        Assert.Equal(2, request.Count);
    }

    [Theory]
    [InlineData(0, 1024)]
    [InlineData(0, 1920)]
    [InlineData(-1920, 4480)]
    [InlineData(-2560, 7680)]
    public void Absolute_coordinates_map_back_to_the_same_pixel(int start, int length)
    {
        for (var pixel = start; pixel < start + length; pixel++)
        {
            long absolute = AbsoluteCoordinates.FromPixel(pixel, start, length);
            Assert.InRange(absolute, 0, 65535);
            Assert.Equal(pixel, start + (int)(absolute * length / 65536));
            Assert.Equal(pixel, start + (int)(absolute * length / 65535));
        }
    }

    [Fact]
    public void Coordinates_outside_the_screen_are_clamped_to_its_edge()
    {
        Assert.Equal(AbsoluteCoordinates.FromPixel(0, 0, 1920), AbsoluteCoordinates.FromPixel(-5, 0, 1920));
        Assert.Equal(AbsoluteCoordinates.FromPixel(1919, 0, 1920), AbsoluteCoordinates.FromPixel(9999, 0, 1920));
    }
}
