using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TwinAutoClicker;

/// <summary>Shows the version of the program and who wrote it.</summary>
internal sealed class AboutForm : Form
{
    private const string Author = "Szymon Bluma";
    private const string ProjectUrl = "https://github.com/bluemanos/TwinAutoClicker";

    public AboutForm()
    {
        SuspendLayout();
        Text = "About TwinAutoClicker";
        Font = new Font("Segoe UI", 9);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16);

        var name = Line("TwinAutoClicker");
        name.Font = new Font("Segoe UI", 14, FontStyle.Bold);

        var link = new LinkLabel { Text = ProjectUrl, AutoSize = true, Margin = new Padding(3, 3, 3, 12) };
        link.LinkClicked += (_, _) => OpenProjectPage();

        var ok = new Button { Text = "OK", AutoSize = true, Anchor = AnchorStyles.Right, DialogResult = DialogResult.OK };
        AcceptButton = ok;
        CancelButton = ok;

        var content = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        content.Controls.Add(name);
        content.Controls.Add(Line($"Version {Application.ProductVersion}"));
        content.Controls.Add(Line($"Author: {Author}"));
        content.Controls.Add(link);
        content.Controls.Add(ok);
        Controls.Add(content);

        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
        PerformLayout();
    }

    private static Label Line(string text) => new() { Text = text, AutoSize = true };

    private void OpenProjectPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo(ProjectUrl) { UseShellExecute = true });
        }
        catch (Win32Exception e)
        {
            MessageBox.Show(this, $"The page could not be opened: {e.Message}", Text);
        }
    }
}
