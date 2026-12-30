using System;
using System.Threading;
using TwinAutoClicker.Core;
using Xunit;

namespace TwinAutoClicker.Tests;

public class ClickRunnerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public void Clicks_repeatedly_until_stopped()
    {
        var mouse = new FakeMouse();
        var runner = new ClickRunner(mouse);

        runner.Start(new ProfileSettings { Milliseconds = 1 });
        Assert.True(runner.IsRunning);
        Assert.True(SpinWait.SpinUntil(() => mouse.Clicks >= 5, Timeout));

        runner.Stop();
        var clicks = mouse.Clicks;
        Assert.False(runner.IsRunning);
        Thread.Sleep(50);
        Assert.Equal(clicks, mouse.Clicks);
    }

    [Fact]
    public void Can_be_restarted_while_a_long_wait_is_pending()
    {
        var mouse = new FakeMouse();
        var runner = new ClickRunner(mouse);
        var settings = new ProfileSettings { Hours = 999 };

        runner.Start(settings);
        Assert.True(SpinWait.SpinUntil(() => mouse.Clicks == 1, Timeout));
        runner.Stop();
        runner.Start(settings);
        Assert.True(SpinWait.SpinUntil(() => mouse.Clicks == 2, Timeout));
        runner.Stop();
    }

    [Fact]
    public void Failed_click_stops_the_runner_and_is_reported()
    {
        var expected = new InvalidOperationException("blocked");
        var runner = new ClickRunner(new FakeMouse { Failure = expected });
        using var reported = new ManualResetEventSlim();
        Exception? actual = null;
        runner.Faulted += e =>
        {
            actual = e;
            reported.Set();
        };

        runner.Start(new ProfileSettings());

        Assert.True(reported.Wait(Timeout));
        Assert.Same(expected, actual);
        Assert.False(runner.IsRunning);
    }

    [Fact]
    public void Zero_interval_holds_the_button_until_stopped()
    {
        var mouse = new FakeMouse();
        var runner = new ClickRunner(mouse);

        runner.Start(new ProfileSettings { Milliseconds = 0, Button = ClickButton.Right });
        Assert.True(SpinWait.SpinUntil(() => mouse.Log == "+Right", Timeout));
        Thread.Sleep(50);
        Assert.True(runner.IsRunning);
        Assert.Equal("+Right", mouse.Log);

        runner.Stop();
        runner.Stop();
        Assert.False(runner.IsRunning);
        Assert.Equal("+Right-Right", mouse.Log);
        Assert.Equal(0, mouse.Clicks);
    }

    [Fact]
    public void Failed_press_stops_the_runner_and_releases_nothing()
    {
        var mouse = new FakeMouse { Failure = new InvalidOperationException("blocked") };
        var runner = new ClickRunner(mouse);
        using var reported = new ManualResetEventSlim();
        runner.Faulted += _ => reported.Set();

        runner.Start(new ProfileSettings { Milliseconds = 0 });

        Assert.True(reported.Wait(Timeout));
        Assert.False(runner.IsRunning);
        runner.Stop();
        Assert.Equal(string.Empty, mouse.Log);
    }

    private sealed class FakeMouse : IMouse
    {
        private int _clicks;
        private volatile string _log = string.Empty;

        public Exception? Failure { get; set; }

        /// <summary>Presses as "+Button" and releases as "-Button", in order.</summary>
        public string Log => _log;

        public int Clicks => Volatile.Read(ref _clicks);

        public ScreenPoint CursorPosition => new(1, 2);

        public void Click(ClickRequest request)
        {
            if (Failure != null)
            {
                throw Failure;
            }

            Interlocked.Increment(ref _clicks);
        }

        public void Press(ClickButton button, ScreenPoint? target)
        {
            if (Failure != null)
            {
                throw Failure;
            }

            _log += "+" + button;
        }

        public void Release(ClickButton button) => _log += "-" + button;
    }
}
