using System;
using System.Diagnostics;
using System.Threading;

namespace TwinAutoClicker.Core;

public interface IMouse
{
    ScreenPoint CursorPosition { get; }

    void Click(ClickRequest request);

    /// <summary>Presses a button and keeps it down, after moving to the target if there is one.</summary>
    void Press(ClickButton button, ScreenPoint? target);

    void Release(ClickButton button);
}

/// <summary>Repeats one profile's click on a background thread, or holds its button down.</summary>
public sealed class ClickRunner
{
    private readonly IMouse _mouse;
    private readonly object _gate;
    private Run? _run;

    /// <param name="mouse">The mouse to click with.</param>
    /// <param name="gate">Lock shared by all runners, so that their clicks never interleave.</param>
    public ClickRunner(IMouse mouse, object gate)
    {
        _mouse = mouse;
        _gate = gate;
    }

    /// <summary>Raised on any thread when Windows rejects the input; the runner has already stopped.</summary>
    public event Action<Exception>? Faulted;

    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _run != null;
            }
        }
    }

    /// <param name="settings">Must not be modified while the runner is active.</param>
    public void Start(ProfileSettings settings)
    {
        lock (_gate)
        {
            if (_run != null)
            {
                return;
            }

            var run = new Run();
            _run = run;
            new Thread(() => Loop(run, settings)) { IsBackground = true, Name = "Clicker" }.Start();
        }
    }

    /// <summary>Stops clicking and releases a held button. No click happens after this method returns.</summary>
    public void Stop()
    {
        Exception? failure = null;
        lock (_gate)
        {
            if (_run == null)
            {
                return;
            }

            _run.Cancelled = true;
            _run.Wake.Set();
            if (_run.Held is { } button)
            {
                try
                {
                    _mouse.Release(button);
                }
                catch (Exception e)
                {
                    failure = e;
                }
            }

            _run = null;
        }

        if (failure != null)
        {
            Faulted?.Invoke(failure);
        }
    }

    private void Loop(Run run, ProfileSettings settings)
    {
        // Seeded explicitly: two default Randoms created in the same tick would be identical.
        var random = new Random(Guid.NewGuid().GetHashCode());
        var clock = Stopwatch.StartNew();
        double next = 0;
        while (true)
        {
            Exception? failure = null;
            lock (_gate)
            {
                if (run.Cancelled)
                {
                    return;
                }

                try
                {
                    var request = ClickPlanner.Plan(settings, _mouse.CursorPosition, random);
                    if (settings.IsHold)
                    {
                        _mouse.Press(request.Button, request.Target);
                        run.Held = request.Button;
                        return;
                    }

                    _mouse.Click(request);
                }
                catch (Exception e)
                {
                    failure = e;
                    _run = null;
                }
            }

            if (failure != null)
            {
                Faulted?.Invoke(failure);
                return;
            }

            // Pace against the clock instead of sleeping a full interval, so waits do not accumulate error.
            next = Math.Max(next + ClickPlanner.NextDelayMs(settings, random), clock.Elapsed.TotalMilliseconds);
            if (!WaitUntil(next, clock, run))
            {
                return;
            }
        }
    }

    private static bool WaitUntil(double next, Stopwatch clock, Run run)
    {
        while (true)
        {
            var remaining = next - clock.Elapsed.TotalMilliseconds;
            if (remaining <= 0)
            {
                return true;
            }

            if (run.Wake.WaitOne((int)Math.Min(Math.Ceiling(remaining), int.MaxValue)))
            {
                return false;
            }
        }
    }

    private sealed class Run
    {
        public readonly ManualResetEvent Wake = new(false);
        public bool Cancelled;
        public ClickButton? Held;
    }
}
