using System;
using System.Windows.Forms;
using TwinAutoClicker.Core;

namespace TwinAutoClicker;

internal static class Program
{
    /// <param name="args">Optional: <c>--settings path</c> to use a different settings file.</param>
    [STAThread]
    private static void Main(string[] args)
    {
        var path = args.Length == 2 && args[0] == "--settings" ? args[1] : SettingsStore.DefaultPath;

        // The default timer resolution of about 15 ms would limit clicking to some 64 clicks per second.
        NativeMethods.TimeBeginPeriod(1);
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(new SettingsStore(path)));
        }
        finally
        {
            NativeMethods.TimeEndPeriod(1);
        }
    }
}
