using System;
using System.Collections.Generic;
using System.Windows.Forms;
using TwinAutoClicker.Core;

namespace TwinAutoClicker;

/// <summary>Shows a hotkey; after a click, takes the next key press as the new one.</summary>
internal sealed class HotkeyButton : Button
{
    private const int WmKeyDown = 0x0100;
    private const int WmSysKeyDown = 0x0104;

    private bool _capturing;
    private Hotkey? _hotkey;

    public event EventHandler? CaptureStarted;

    /// <summary>Carries the chosen hotkey, or null when the user cancelled.</summary>
    public event Action<Hotkey?>? CaptureEnded;

    public Hotkey? Hotkey
    {
        get => _hotkey;
        set
        {
            _hotkey = value;
            UpdateText();
        }
    }

    public static string Format(Hotkey hotkey)
    {
        var parts = new List<string>();
        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        var key = (Keys)hotkey.KeyCode;
        parts.Add(key switch
        {
            >= Keys.D0 and <= Keys.D9 => ((char)key).ToString(),
            Keys.PageUp => "Page Up",
            Keys.PageDown => "Page Down",
            Keys.Enter => "Enter",
            Keys.CapsLock => "Caps Lock",
            Keys.Back => "Backspace",
            _ => key.ToString(),
        });
        return string.Join("+", parts);
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (!_capturing)
        {
            Focus();
            _capturing = true;
            UpdateText();
            CaptureStarted?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        EndCapture(null);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!_capturing || (msg.Msg != WmKeyDown && msg.Msg != WmSysKeyDown))
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        var key = keyData & Keys.KeyCode;
        if (key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
        {
            return true;
        }

        if (keyData == Keys.Escape)
        {
            EndCapture(null);
            return true;
        }

        var modifiers = HotkeyModifiers.None;
        if ((keyData & Keys.Control) != 0)
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if ((keyData & Keys.Alt) != 0)
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        if ((keyData & Keys.Shift) != 0)
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        var hotkey = new Hotkey((int)key, modifiers);
        if (hotkey.IsValid)
        {
            EndCapture(hotkey);
        }

        return true;
    }

    private void EndCapture(Hotkey? hotkey)
    {
        if (!_capturing)
        {
            return;
        }

        _capturing = false;
        UpdateText();
        CaptureEnded?.Invoke(hotkey);
    }

    private void UpdateText() =>
        Text = _capturing ? "Press a key (Esc cancels)" : _hotkey == null ? string.Empty : Format(_hotkey);
}
