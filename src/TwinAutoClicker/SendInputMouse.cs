using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TwinAutoClicker.Core;

namespace TwinAutoClicker;

internal sealed class SendInputMouse : IMouse
{
    public ScreenPoint CursorPosition
    {
        get
        {
            var position = Cursor.Position;
            return new ScreenPoint(position.X, position.Y);
        }
    }

    public void Click(ClickRequest request)
    {
        var (down, up) = request.Button switch
        {
            ClickButton.Right => (NativeMethods.MouseRightDown, NativeMethods.MouseRightUp),
            ClickButton.Middle => (NativeMethods.MouseMiddleDown, NativeMethods.MouseMiddleUp),
            _ => (NativeMethods.MouseLeftDown, NativeMethods.MouseLeftUp),
        };

        // Sent as one batch: Windows guarantees that no other input lands between these events.
        var inputs = new List<NativeMethods.Input>();
        if (request.Target is { } target)
        {
            inputs.Add(MoveTo(target));
        }

        for (var i = 0; i < request.Count; i++)
        {
            inputs.Add(Create(down));
            inputs.Add(Create(up));
        }

        if (request.ReturnTo is { } returnTo)
        {
            inputs.Add(MoveTo(returnTo));
        }

        var batch = inputs.ToArray();
        var sent = NativeMethods.SendInput((uint)batch.Length, batch, Marshal.SizeOf(typeof(NativeMethods.Input)));
        if (sent != batch.Length)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    private static NativeMethods.Input MoveTo(ScreenPoint point)
    {
        var screen = SystemInformation.VirtualScreen;
        return Create(
            NativeMethods.MouseMove | NativeMethods.MouseAbsolute | NativeMethods.MouseVirtualDesk,
            AbsoluteCoordinates.FromPixel(point.X, screen.Left, screen.Width),
            AbsoluteCoordinates.FromPixel(point.Y, screen.Top, screen.Height));
    }

    private static NativeMethods.Input Create(uint flags, int x = 0, int y = 0) => new()
    {
        Type = NativeMethods.InputMouse,
        Mouse = new NativeMethods.MouseInput { Flags = flags, X = x, Y = y },
    };
}
