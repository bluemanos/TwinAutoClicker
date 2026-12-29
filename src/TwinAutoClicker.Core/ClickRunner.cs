using System;
using System.Diagnostics;
using System.Threading;

namespace TwinAutoClicker.Core;

public interface IMouse
{
    ScreenPoint CursorPosition { get; }

    void Click(ClickRequest request);
}

/// <summary>Repeats one profile's click on a background thread.</summary>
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

    /// <summary>Raised on the background thread when a click fails; the runner has already stopped.</summary>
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

    /// <summary>Stops clicking. No click happens after this method returns.</summary>
    public void Stop()
    {
        lock (_gate)
        {
            if (_run == null)
            {
                return;
            }

            _run.Cancelled = true;
            _run.Wake.Set();
            _run = null;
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
                    _mouse.Click(ClickPlanner.Plan(settings, _mouse.CursorPosition, random));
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
    }
}
