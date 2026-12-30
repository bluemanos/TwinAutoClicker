using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Forms;
using TwinAutoClicker.Core;

namespace TwinAutoClicker.SmokeTest;

/// <summary>
/// Drives the real program with real input: presses its hotkeys and counts the clicks that reach a window.
/// Usage: TwinAutoClicker.SmokeTest.exe path-to-program output-directory
/// </summary>
internal static class Program
{
    private const byte F6 = Hotkey.F6;
    private const byte F7 = Hotkey.F7;
    private const byte F8 = 0x77;
    private const byte Escape = 0x1B;
    private const uint KeyUp = 0x0002;
    private const uint LeftDown = 0x0002;
    private const uint LeftUp = 0x0004;

    private static readonly List<MouseEventArgs> Clicks = new();
    private static int _releases;
    private static string _output = string.Empty;

    [STAThread]
    private static int Main(string[] args)
    {
        _output = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(_output);
        try
        {
            Run(Path.GetFullPath(args[0]));
            Console.WriteLine("Smoke test passed.");
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine($"Smoke test FAILED: {e}");
            Screenshot("failure");
            return 1;
        }
    }

    private static void Run(string program)
    {
        using (var icon = Icon.ExtractAssociatedIcon(program))
        using (var bitmap = icon.ToBitmap())
        {
            var left = bitmap.GetPixel(bitmap.Width / 10, bitmap.Height / 2);
            var right = bitmap.GetPixel(bitmap.Width * 9 / 10, bitmap.Height / 2);
            Check(left.B > left.R && right.R > right.B, "the .exe has the blue and orange icon");
        }

        var settingsPath = Path.Combine(_output, "settings.json");
        var store = new SettingsStore(settingsPath);

        using var target = new Form
        {
            Text = "Click target",
            FormBorderStyle = FormBorderStyle.None,
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(0, 0, 200, 100),
            BackColor = Color.LightSteelBlue,
            TopMost = true,
        };
        target.MouseDown += (_, e) => Clicks.Add(e);
        target.MouseUp += (_, _) => _releases++;

        store.Save(new AppSettings
        {
            ProfileA = new ProfileSettings { Milliseconds = 50, RandomPositionPx = 5, Hotkey = new Hotkey(F6) },
            ProfileB = new ProfileSettings
            {
                Milliseconds = 200,
                PositionMode = PositionMode.Fixed,
                X = 150,
                Y = 60,
                Button = ClickButton.Right,
                ClickType = ClickType.Double,
                Hotkey = new Hotkey(F7),
            },
        });

        using var process = Launch(program, settingsPath);
        try
        {
            Screenshot("1-started");

            var version = FileVersionInfo.GetVersionInfo(program).ProductVersion;
            Check(process.MainWindowTitle == $"TwinAutoClicker {version}", "the window title shows the version");

            target.Show();
            SetCursorPos(50, 50);
            Pump(300);

            // Profile A: single left clicks around the current cursor position.
            Press(F6);
            Pump(1500);
            Screenshot("2-running");
            Press(F6);
            Pump(200);
            var a = TakeClicks();
            Check(a.Count is >= 10 and <= 45, $"F6 clicks about every 50 ms (got {a.Count} clicks in 1.5 s)");
            Check(
                a.All(c => c.Button == MouseButtons.Left && Math.Abs(c.X - 50) <= 5 && Math.Abs(c.Y - 50) <= 5),
                "A clicks left within 5 px of the cursor");
            Check(a.Select(c => c.Location).Distinct().Count() > 1, "the random offset varies");
            Check(Cursor.Position == new Point(50, 50), "the cursor is back where it started");
            Pump(500);
            Check(TakeClicks().Count == 0, "the second F6 stops clicking");

            // Profile B: double right clicks at a fixed position, regardless of the cursor.
            SetCursorPos(10, 10);
            Press(F7);
            Pump(1500);
            Press(F7);
            Pump(200);
            var b = TakeClicks();
            Check(b.Count >= 6 && b.Count % 2 == 0, $"F7 sends pairs of clicks (got {b.Count})");
            Check(b.All(c => c.Button == MouseButtons.Right && c.X == 150 && c.Y == 60), "B clicks right at the fixed XY");
            Check(b.Any(c => c.Clicks == 2), "Windows recognises them as double clicks");
            Pump(500);
            Check(TakeClicks().Count == 0, "the second F7 stops clicking");

            // Starting one profile stops the other, in both directions.
            Press(F6);
            Pump(500);
            Press(F7);
            Pump(100);
            Check(TakeClicks().Any(c => c.Button == MouseButtons.Left), "A runs first");
            Pump(700);
            var afterB = TakeClicks();
            Check(afterB.Count > 0 && afterB.All(c => c.Button == MouseButtons.Right), "starting B stops A");
            Press(F6);
            Pump(100);
            TakeClicks();
            Pump(700);
            var afterA = TakeClicks();
            Check(afterA.Count > 0 && afterA.All(c => c.Button == MouseButtons.Left), "starting A stops B");
            Press(F6);
            Pump(200);
            TakeClicks();
            Pump(500);
            Check(TakeClicks().Count == 0, "a single key press then stops everything");

            // The About window names the version and the author, and hotkeys wait while it is open.
            ClickButtonNamed(process, "About");
            Pump(500);
            Screenshot("11-about");
            FindNamed(process, $"Version {version}");
            FindNamed(process, "Author: Szymon Bluma");
            Console.WriteLine("ok: the About window shows the version and the author");
            TakeClicks();
            Press(F6);
            Pump(500);
            Check(TakeClicks().Count == 0, "F6 does nothing while the About window is open");
            Press(Escape);
            Pump(300);
            SetCursorPos(50, 50);
            Press(F6);
            Pump(500);
            Press(F6);
            Pump(200);
            Check(TakeClicks().Count > 0, "F6 works again once the About window is closed");

            // Change the key of profile A from F6 to F8.
            ClickButtonNamed(process, "Hotkey A");
            Pump(300);
            Screenshot("3-choosing-key");
            Press(F8);
            Pump(500);
            Screenshot("4-key-changed");
            TakeClicks();
            SetCursorPos(50, 50);
            Press(F6);
            Pump(500);
            Check(TakeClicks().Count == 0, "the old key no longer starts profile A");
            Press(F8);
            Pump(500);
            Press(F8);
            Pump(200);
            Check(TakeClicks().Count > 0, "the new key starts profile A");

            // A key that belongs to the other profile must be refused.
            ClickButtonNamed(process, "Hotkey A");
            Pump(300);
            Press(F7);
            Pump(500);
            Screenshot("5-key-refused");

            // Pick a new fixed position for profile B by clicking on the screen.
            ClickButtonNamed(process, "Pick position B");
            Pump(500);
            Screenshot("6-picking-position");
            SetCursorPos(120, 40);
            LeftClick();
            Pump(500);
            Screenshot("7-position-picked");
            TakeClicks();
            Press(F7);
            Pump(500);
            Press(F7);
            Pump(200);
            var picked = TakeClicks();
            Check(picked.Count > 0 && picked.All(c => c.X == 120 && c.Y == 40), "B clicks at the picked position");

            process.CloseMainWindow();
            Check(process.WaitForExit(5000), "the program closes");
            Check(process.ExitCode == 0, "the exit code is 0");
            var saved = store.Load();
            Check(saved.ProfileA!.Hotkey!.Equals(new Hotkey(F8)), "the new key is saved and the refused one is not");
            Check(saved.ProfileB!.X == 120 && saved.ProfileB.Y == 40, "the picked position is saved");
        }
        finally
        {
            KillIfRunning(process);
        }

        store.Save(new AppSettings
        {
            ProfileA = new ProfileSettings { Milliseconds = 0, Hotkey = new Hotkey(F6) },
            ProfileB = new ProfileSettings { Milliseconds = 100, Hotkey = new Hotkey(F7) },
        });
        RunHold(program, settingsPath);

        store.Save(new AppSettings
        {
            ProfileA = new ProfileSettings { Hotkey = new Hotkey(F6) },
            ProfileB = new ProfileSettings { Hotkey = new Hotkey(F7), Enabled = false },
        });
        RunDisabled(program, settingsPath, target.Handle);
        Check(store.Load().ProfileB!.Enabled, "enabling the profile is saved");
    }

    /// <summary>Profile B is disabled, so this test can take F7 the way any other program would.</summary>
    private static void RunDisabled(string program, string settingsPath, IntPtr otherWindow)
    {
        const int id = 1;
        using var process = Launch(program, settingsPath);
        try
        {
            Screenshot("9-disabled");
            SetCursorPos(50, 50);
            Pump(200);
            TakeClicks();

            Check(!RegisterHotKey(otherWindow, id, 0, F6), "F6 of the enabled profile is reserved");
            Check(RegisterHotKey(otherWindow, id, 0, F7), "F7 of the disabled profile is free for other programs");
            Press(F7);
            Pump(400);
            Check(TakeClicks().Count == 0, "F7 does not start the disabled profile");
            Press(F6);
            Pump(500);
            Press(F6);
            Pump(200);
            Check(TakeClicks().Count > 0, "the other profile still works");

            ClickButtonNamed(process, "Enable profile B");
            Pump(300);
            Screenshot("10-key-taken");
            FindNamed(process, "F7 is used by another program. Choose a different key.");
            Console.WriteLine("ok: enabling a profile whose key is taken shows a warning");

            ClickButtonNamed(process, "Enable profile B");
            Pump(200);
            Check(UnregisterHotKey(otherWindow, id), "the other program gives F7 back");
            ClickButtonNamed(process, "Enable profile B");
            Pump(300);
            SetCursorPos(50, 50);
            TakeClicks();
            Press(F7);
            Pump(500);
            Press(F7);
            Pump(200);
            Check(TakeClicks().Count > 0, "F7 works once profile B is enabled");

            process.CloseMainWindow();
            Check(process.WaitForExit(5000), "the program closes");
        }
        finally
        {
            KillIfRunning(process);
        }
    }

    /// <summary>Profile A has a zero interval and holds the left button; profile B clicks with it.</summary>
    private static void RunHold(string program, string settingsPath)
    {
        using var process = Launch(program, settingsPath);
        try
        {
            SetCursorPos(50, 50);
            Pump(200);
            TakeClicks();
            _releases = 0;

            Press(F6);
            Pump(1000);
            Screenshot("8-holding");
            Check(TakeClicks().Count == 1 && _releases == 0, "a zero interval presses the button once");
            Check(IsLeftButtonDown(), "the button stays down");
            Press(F6);
            Pump(200);
            Check(_releases == 1 && !IsLeftButtonDown(), "the second F6 releases the button");

            Press(F6);
            Pump(200);
            Check(IsLeftButtonDown(), "A holds the button again");
            TakeClicks();
            Press(F7);
            Pump(500);
            Press(F7);
            Pump(200);
            Check(TakeClicks().Count > 3, "B takes over from A and clicks");
            Check(!IsLeftButtonDown(), "the button held by A was released");

            Press(F6);
            Pump(200);
            Check(IsLeftButtonDown(), "A holds the button before closing");
            process.CloseMainWindow();
            Check(process.WaitForExit(5000), "the program closes while holding");
            Pump(200);
            Check(!IsLeftButtonDown(), "closing the program releases the button");
        }
        finally
        {
            KillIfRunning(process);
        }
    }

    private static Process Launch(string program, string settingsPath)
    {
        var process = Process.Start(new ProcessStartInfo(program, $"--settings \"{settingsPath}\"")
        {
            UseShellExecute = false,
        })!;
        WaitFor("the main window", () =>
        {
            process.Refresh();
            return process.HasExited || process.MainWindowHandle != IntPtr.Zero;
        });
        Check(!process.HasExited, "the program keeps running after start");
        Pump(1500);
        return process;
    }

    private static void KillIfRunning(Process process)
    {
        if (!process.HasExited)
        {
            process.Kill();
        }
    }

    private static bool IsLeftButtonDown() => (GetAsyncKeyState(0x01) & 0x8000) != 0;

    private static AutomationElement FindNamed(Process process, string name) =>
        AutomationElement.FromHandle(process.MainWindowHandle).FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.NameProperty, name))
        ?? throw new InvalidOperationException($"No control named '{name}'.");

    private static void ClickButtonNamed(Process process, string name)
    {
        var bounds = FindNamed(process, name).Current.BoundingRectangle;
        SetCursorPos((int)(bounds.X + (bounds.Width / 2)), (int)(bounds.Y + (bounds.Height / 2)));
        Pump(100);
        LeftClick();
    }

    private static void LeftClick()
    {
        mouse_event(LeftDown, 0, 0, 0, UIntPtr.Zero);
        mouse_event(LeftUp, 0, 0, 0, UIntPtr.Zero);
    }

    private static void Press(byte key)
    {
        keybd_event(key, 0, 0, UIntPtr.Zero);
        Pump(30);
        keybd_event(key, 0, KeyUp, UIntPtr.Zero);
    }

    private static List<MouseEventArgs> TakeClicks()
    {
        var clicks = Clicks.ToList();
        Clicks.Clear();
        return clicks;
    }

    private static void Check(bool condition, string description)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"Expected: {description}.");
        }

        Console.WriteLine($"ok: {description}");
    }

    private static void WaitFor(string what, Func<bool> condition)
    {
        var clock = Stopwatch.StartNew();
        while (!condition())
        {
            if (clock.ElapsedMilliseconds > 20_000)
            {
                throw new TimeoutException($"Timed out waiting for {what}.");
            }

            Pump(100);
        }
    }

    /// <summary>Waits while letting the target window receive its clicks.</summary>
    private static void Pump(int milliseconds)
    {
        var clock = Stopwatch.StartNew();
        do
        {
            Application.DoEvents();
            System.Threading.Thread.Sleep(5);
        }
        while (clock.ElapsedMilliseconds < milliseconds);
    }

    private static void Screenshot(string name)
    {
        try
        {
            var screen = SystemInformation.VirtualScreen;
            using var bitmap = new Bitmap(screen.Width, screen.Height);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.CopyFromScreen(screen.Location, Point.Empty, screen.Size);
            }

            bitmap.Save(Path.Combine(_output, name + ".png"), ImageFormat.Png);
        }
        catch (Exception e)
        {
            Console.WriteLine($"warning: no screenshot '{name}': {e.Message}");
        }
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extraInfo);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, int x, int y, uint data, UIntPtr extraInfo);
}
