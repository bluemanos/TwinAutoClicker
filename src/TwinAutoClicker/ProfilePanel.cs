using System;
using System.Drawing;
using System.Windows.Forms;
using TwinAutoClicker.Core;

namespace TwinAutoClicker;

/// <summary>Editor for the settings of one profile.</summary>
internal sealed class ProfilePanel : GroupBox
{
    private readonly NumericUpDown _hours = Number(0, ProfileSettings.MaxHours);
    private readonly NumericUpDown _minutes = Number(0, 59);
    private readonly NumericUpDown _seconds = Number(0, 59);
    private readonly NumericUpDown _milliseconds = Number(0, 999);
    private readonly NumericUpDown _randomInterval = Number(0, ProfileSettings.MaxRandomIntervalMs, 80);
    private readonly RadioButton _currentCursor = new() { Text = "Current cursor position", AutoSize = true };
    private readonly RadioButton _fixed = new() { Text = "Fixed", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly NumericUpDown _x = Number(-ProfileSettings.MaxCoordinate, ProfileSettings.MaxCoordinate);
    private readonly NumericUpDown _y = Number(-ProfileSettings.MaxCoordinate, ProfileSettings.MaxCoordinate);
    private readonly Button _pick = new() { Text = "Pick…", AutoSize = true };
    private readonly NumericUpDown _randomPosition = Number(0, ProfileSettings.MaxRandomPositionPx, 80);
    private readonly ComboBox _button = Choice("Left", "Right", "Middle");
    private readonly ComboBox _clickType = Choice("Single", "Double");
    private readonly HotkeyButton _hotkey = new() { Width = 170, Height = 26 };
    private readonly CheckBox _enabled = new() { Text = "Enabled", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label _status = new() { AutoSize = false, Dock = DockStyle.Fill, Height = 36 };
    private readonly TableLayoutPanel _options = Stack();
    private bool _loading;

    public ProfilePanel(string name)
    {
        ProfileName = name;
        Text = $"Profile {name}";
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(8);
        _hotkey.AccessibleName = $"Hotkey {name}";
        _pick.AccessibleName = $"Pick position {name}";
        _enabled.AccessibleName = $"Enable profile {name}";

        var interval = new TableLayoutPanel { ColumnCount = 4, AutoSize = true, Dock = DockStyle.Fill };
        AddField(interval, 0, "Hours", _hours);
        AddField(interval, 1, "Minutes", _minutes);
        AddField(interval, 2, "Seconds", _seconds);
        AddField(interval, 3, "Milliseconds", _milliseconds);

        _options.Controls.Add(Section(
            "Click interval",
            interval,
            Row(Caption("Random offset ±"), _randomInterval, Caption("ms")),
            Caption("All zeros: hold the mouse button down")));

        // Radio buttons are exclusive only within one parent, so both sit directly in the same table.
        var position = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        position.Controls.Add(_currentCursor, 0, 0);
        position.SetColumnSpan(_currentCursor, 2);
        position.Controls.Add(_fixed, 0, 1);
        position.Controls.Add(Row(Caption("X"), _x, Caption("Y"), _y, _pick), 1, 1);
        _options.Controls.Add(Section(
            "Click position",
            position,
            Row(Caption("Random offset ±"), _randomPosition, Caption("px"))));

        _options.Controls.Add(Section(
            "Click options",
            Row(Caption("Mouse button"), _button, Caption("Click type"), _clickType)));

        var content = Stack();
        content.Dock = DockStyle.Fill;
        content.Controls.Add(Row(Caption("Start / stop key"), _hotkey, _enabled));
        content.Controls.Add(_options);
        content.Controls.Add(_status);
        Controls.Add(content);

        foreach (var number in new[]
        {
            _hours, _minutes, _seconds, _milliseconds, _randomInterval, _x, _y, _randomPosition,
        })
        {
            number.ValueChanged += OnSettingChanged;
        }

        _currentCursor.CheckedChanged += OnSettingChanged;
        _button.SelectedIndexChanged += OnSettingChanged;
        _clickType.SelectedIndexChanged += OnSettingChanged;
        _enabled.CheckedChanged += (_, _) =>
        {
            if (!_loading)
            {
                ProfileEnabledChanged?.Invoke(this, EventArgs.Empty);
            }
        };
        _pick.Click += (_, _) => PickRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? SettingsChanged;

    public event EventHandler? PickRequested;

    public event EventHandler? ProfileEnabledChanged;

    public string ProfileName { get; }

    public HotkeyButton HotkeyButton => _hotkey;

    public bool ProfileEnabled => _enabled.Checked;

    public void LoadSettings(ProfileSettings settings)
    {
        _loading = true;
        _enabled.Checked = settings.Enabled;
        _hours.Value = settings.Hours;
        _minutes.Value = settings.Minutes;
        _seconds.Value = settings.Seconds;
        _milliseconds.Value = settings.Milliseconds;
        _randomInterval.Value = settings.RandomIntervalMs;
        _currentCursor.Checked = settings.PositionMode == PositionMode.CurrentCursor;
        _fixed.Checked = settings.PositionMode == PositionMode.Fixed;
        _x.Value = settings.X;
        _y.Value = settings.Y;
        _randomPosition.Value = settings.RandomPositionPx;
        _button.SelectedIndex = (int)settings.Button;
        _clickType.SelectedIndex = (int)settings.ClickType;
        _hotkey.Hotkey = settings.Hotkey;
        _loading = false;
        UpdateEnabledFields();
    }

    public ProfileSettings ReadSettings() => new()
    {
        Enabled = _enabled.Checked,
        Hours = (int)_hours.Value,
        Minutes = (int)_minutes.Value,
        Seconds = (int)_seconds.Value,
        Milliseconds = (int)_milliseconds.Value,
        RandomIntervalMs = (int)_randomInterval.Value,
        PositionMode = _fixed.Checked ? PositionMode.Fixed : PositionMode.CurrentCursor,
        X = (int)_x.Value,
        Y = (int)_y.Value,
        RandomPositionPx = (int)_randomPosition.Value,
        Button = (ClickButton)_button.SelectedIndex,
        ClickType = (ClickType)_clickType.SelectedIndex,
        Hotkey = _hotkey.Hotkey,
    };

    public void SetFixedPosition(Point position)
    {
        _x.Value = position.X;
        _y.Value = position.Y;
        _fixed.Checked = true;
    }

    /// <summary>Locks the settings while clicking, so that clicks landing on this window change nothing.</summary>
    public void SetRunning(bool running)
    {
        _enabled.Enabled = !running;
        _options.Enabled = !running && ProfileEnabled;
        _hotkey.Enabled = !running && ProfileEnabled;
    }

    public void ShowStatus(string text, Color color)
    {
        _status.Text = text;
        _status.ForeColor = color;
    }

    private static NumericUpDown Number(int minimum, int maximum, int width = 66) =>
        new() { Minimum = minimum, Maximum = maximum, Width = width };

    private static ComboBox Choice(params object[] items)
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 76 };
        box.Items.AddRange(items);
        return box;
    }

    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Anchor = AnchorStyles.Left };

    private static TableLayoutPanel Stack() => new()
    {
        ColumnCount = 1,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Dock = DockStyle.Fill,
        Margin = Padding.Empty,
    };

    private static TableLayoutPanel Row(params Control[] controls)
    {
        var row = new TableLayoutPanel
        {
            ColumnCount = controls.Length,
            RowCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = Padding.Empty,
        };
        for (var i = 0; i < controls.Length; i++)
        {
            row.Controls.Add(controls[i], i, 0);
        }

        return row;
    }

    private static GroupBox Section(string title, params Control[] rows)
    {
        var stack = Stack();
        foreach (var row in rows)
        {
            stack.Controls.Add(row);
        }

        var section = new GroupBox
        {
            Text = title,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };
        section.Controls.Add(stack);
        return section;
    }

    private static void AddField(TableLayoutPanel table, int column, string caption, Control field)
    {
        table.Controls.Add(Caption(caption), column, 0);
        table.Controls.Add(field, column, 1);
    }

    private void OnSettingChanged(object? sender, EventArgs e)
    {
        if (!_loading)
        {
            UpdateEnabledFields();
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void UpdateEnabledFields()
    {
        _x.Enabled = _fixed.Checked;
        _y.Enabled = _fixed.Checked;

        // Neither applies while the button is simply held down.
        var isHold = ReadSettings().IsHold;
        _randomInterval.Enabled = !isHold;
        _clickType.Enabled = !isHold;
    }
}
