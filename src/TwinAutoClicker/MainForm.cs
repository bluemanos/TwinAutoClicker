using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using TwinAutoClicker.Core;

namespace TwinAutoClicker;

internal sealed class MainForm : Form
{
    private readonly SettingsStore _store;
    private readonly Slot[] _slots;
    private readonly Timer _saveTimer = new() { Interval = 500 };
    private readonly Label _message = new() { AutoSize = true, ForeColor = Color.Firebrick, Margin = new Padding(6) };
    private readonly Button _about = new() { Text = "About", AutoSize = true, Anchor = AnchorStyles.Right };
    private bool _hotkeysSuspended;

    public MainForm(SettingsStore store)
    {
        _store = store;
        var mouse = new SendInputMouse();
        _slots = new[]
        {
            new Slot(1, new ProfilePanel("A"), new ClickRunner(mouse)),
            new Slot(2, new ProfilePanel("B"), new ClickRunner(mouse)),
        };

        SuspendLayout();
        Text = $"TwinAutoClicker {Application.ProductVersion}";
        Font = new Font("Segoe UI", 9);
        using (var icon = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico"))
        {
            Icon = new Icon(icon!);
        }

        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(8);

        var layout = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };
        for (var i = 0; i < _slots.Length; i++)
        {
            layout.Controls.Add(_slots[i].Panel, i, 0);
        }

        layout.Controls.Add(_message, 0, 1);
        layout.SetColumnSpan(_message, 2);
        layout.Controls.Add(_about, 1, 2);
        Controls.Add(layout);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
        PerformLayout();

        var settings = store.Load();
        _slots[0].Panel.LoadSettings(settings.ProfileA!);
        _slots[1].Panel.LoadSettings(settings.ProfileB!);

        foreach (var slot in _slots)
        {
            slot.Panel.SettingsChanged += (_, _) => ScheduleSave();
            slot.Panel.ProfileEnabledChanged += (_, _) => OnProfileEnabledChanged(slot);
            slot.Panel.PickRequested += (_, _) => PickPosition(slot);
            slot.Panel.HotkeyButton.CaptureStarted += (_, _) => SuspendHotkeys();
            slot.Panel.HotkeyButton.CaptureEnded += hotkey => ChangeHotkey(slot, hotkey);
            slot.Runner.Faulted += error => OnFaulted(slot, error);
        }

        _saveTimer.Tick += (_, _) => Save();
        _about.Click += (_, _) => ShowAbout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!_hotkeysSuspended)
        {
            RegisterHotkeys();
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        UnregisterHotkeys();
        base.OnHandleDestroyed(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel)
        {
            StopAll();
            Save();
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WmHotkey && !_hotkeysSuspended)
        {
            var id = m.WParam.ToInt32();
            var slot = _slots.FirstOrDefault(s => s.Id == id && s.IsRegistered);
            if (slot != null)
            {
                Toggle(slot);
            }
        }

        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _saveTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Toggle(Slot slot)
    {
        if (slot.Runner.IsRunning)
        {
            slot.Runner.Stop();
        }
        else
        {
            // Only one profile runs at a time, so starting one takes over from the other.
            StopAll();
            _message.Text = string.Empty;
            slot.Runner.Start(slot.Panel.ReadSettings());
        }

        UpdateStatus(slot);
    }

    private void StopAll()
    {
        foreach (var slot in _slots)
        {
            slot.Runner.Stop();
            UpdateStatus(slot);
        }
    }

    private void OnFaulted(Slot slot, Exception error)
    {
        try
        {
            BeginInvoke(new Action(() =>
            {
                UpdateStatus(slot);
                _message.Text = $"Profile {slot.Panel.ProfileName} stopped, Windows blocked the mouse input: {error.Message}";
            }));
        }
        catch (InvalidOperationException)
        {
            // The window closed in the meantime, so there is nowhere left to show the message.
        }
    }

    private void UpdateStatus(Slot slot)
    {
        var running = slot.Runner.IsRunning;
        var key = HotkeyButton.Format(slot.Hotkey);
        slot.Panel.SetRunning(running);
        // Locked like the settings, so that clicks landing on this window open nothing.
        _about.Enabled = _slots.All(s => !s.Runner.IsRunning);
        if (running)
        {
            var action = slot.Panel.ReadSettings().IsHold ? "Holding the button" : "Running";
            slot.Panel.ShowStatus($"{action}. Press {key} to stop.", Color.ForestGreen);
        }
        else if (!slot.Panel.ProfileEnabled)
        {
            slot.Panel.ShowStatus($"Disabled. {key} is free for other programs.", SystemColors.GrayText);
        }
        else if (slot.IsRegistered)
        {
            slot.Panel.ShowStatus($"Stopped. Press {key} to start.", SystemColors.ControlText);
        }
        else
        {
            var other = Other(slot);
            var owner = other.IsRegistered && other.Hotkey.Equals(slot.Hotkey)
                ? $"profile {other.Panel.ProfileName}"
                : "another program";
            slot.Panel.ShowStatus($"{key} is used by {owner}. Choose a different key.", Color.Firebrick);
        }
    }

    private void OnProfileEnabledChanged(Slot slot)
    {
        _message.Text = string.Empty;
        if (!slot.Panel.ProfileEnabled)
        {
            slot.Runner.Stop();
            Unregister(slot);
        }

        RegisterHotkeys();
        ScheduleSave();
    }

    private Slot Other(Slot slot) => _slots.First(s => s != slot);

    // While a key is being chosen, registered hotkeys would be swallowed by Windows before reaching the button.
    private void SuspendHotkeys()
    {
        StopAll();
        _message.Text = string.Empty;
        _hotkeysSuspended = true;
        UnregisterHotkeys();
    }

    private void ChangeHotkey(Slot slot, Hotkey? hotkey)
    {
        if (hotkey != null && !hotkey.Equals(slot.Hotkey))
        {
            var other = Other(slot);
            if (other.Panel.ProfileEnabled && hotkey.Equals(other.Hotkey))
            {
                _message.Text = $"{HotkeyButton.Format(hotkey)} is already used by profile {other.Panel.ProfileName}.";
            }
            else if (!IsHandleCreated || !TryRegister(slot, hotkey))
            {
                _message.Text = $"{HotkeyButton.Format(hotkey)} is used by another program. The key was not changed.";
            }
            else
            {
                slot.Hotkey = hotkey;
                ScheduleSave();
            }
        }

        _hotkeysSuspended = false;
        RegisterHotkeys();
    }

    private void RegisterHotkeys()
    {
        // Closing the window ends a pending key capture; asking for Handle then would recreate the window.
        if (!IsHandleCreated || Disposing || IsDisposed)
        {
            return;
        }

        foreach (var slot in _slots)
        {
            if (slot.Panel.ProfileEnabled && !slot.IsRegistered)
            {
                TryRegister(slot, slot.Hotkey);
            }
        }

        foreach (var slot in _slots)
        {
            UpdateStatus(slot);
        }
    }

    private bool TryRegister(Slot slot, Hotkey hotkey)
    {
        slot.IsRegistered = NativeMethods.RegisterHotKey(
            Handle,
            slot.Id,
            (uint)hotkey.Modifiers | NativeMethods.ModNoRepeat,
            (uint)hotkey.KeyCode);
        return slot.IsRegistered;
    }

    private void UnregisterHotkeys()
    {
        foreach (var slot in _slots)
        {
            Unregister(slot);
        }
    }

    private void Unregister(Slot slot)
    {
        if (slot.IsRegistered)
        {
            NativeMethods.UnregisterHotKey(Handle, slot.Id);
            slot.IsRegistered = false;
        }
    }

    private void PickPosition(Slot slot)
    {
        SuspendHotkeys();
        using (var picker = new PickPositionForm())
        {
            if (picker.ShowDialog(this) == DialogResult.OK)
            {
                slot.Panel.SetFixedPosition(picker.PickedPosition);
            }
        }

        _hotkeysSuspended = false;
        RegisterHotkeys();
    }

    // A profile started from behind the dialog would click on it.
    private void ShowAbout()
    {
        SuspendHotkeys();
        using (var about = new AboutForm())
        {
            about.ShowDialog(this);
        }

        _hotkeysSuspended = false;
        RegisterHotkeys();
    }

    private void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void Save()
    {
        _saveTimer.Stop();
        try
        {
            _store.Save(new AppSettings
            {
                ProfileA = _slots[0].Panel.ReadSettings(),
                ProfileB = _slots[1].Panel.ReadSettings(),
            });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _message.Text = $"Settings could not be saved: {e.Message}";
        }
    }

    private sealed class Slot
    {
        public Slot(int id, ProfilePanel panel, ClickRunner runner)
        {
            Id = id;
            Panel = panel;
            Runner = runner;
        }

        public int Id { get; }

        public ProfilePanel Panel { get; }

        public ClickRunner Runner { get; }

        public bool IsRegistered { get; set; }

        public Hotkey Hotkey
        {
            get => Panel.HotkeyButton.Hotkey!;
            set => Panel.HotkeyButton.Hotkey = value;
        }
    }
}
