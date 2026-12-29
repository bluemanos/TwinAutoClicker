using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TwinAutoClicker.Core;

namespace TwinAutoClicker;

internal sealed class SendInputMouse : IMouse
{
    // How many profiles hold each button. Calls are already serialized by the lock the runners share.
    private readonly int[] _holds = new int[3];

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
        var (down, up) = Flags(request.Button);
        var isHeld = _holds[(int)request.Button] > 0;

        // Sent as one batch: Windows guarantees that no other input lands between these events.
        var inputs = new List<NativeMethods.Input>();
        // The other profile may be holding this button: let go for the click, then press it again.
        if (isHeld)
        {
            inputs.Add(Create(up));
        }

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

        if (isHeld)
        {
            inputs.Add(Create(down));
        }

        Send(inputs.ToArray());
    }

    public void Press(ClickButton button, ScreenPoint? target)
    {
        var down = Create(Flags(button).Down);
        Send(target is { } point ? new[] { MoveTo(point), down } : new[] { down });
        _holds[(int)button]++;
    }

    public void Release(ClickButton button)
    {
        if (--_holds[(int)button] == 0)
        {
            Send(Create(Flags(button).Up));
        }
    }

    private static (uint Down, uint Up) Flags(ClickButton button) => button switch
    {
        ClickButton.Right => (NativeMethods.MouseRightDown, NativeMethods.MouseRightUp),
        ClickButton.Middle => (NativeMethods.MouseMiddleDown, NativeMethods.MouseMiddleUp),
        _ => (NativeMethods.MouseLeftDown, NativeMethods.MouseLeftUp),
    };

    private static void Send(params NativeMethods.Input[] batch)
    {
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
