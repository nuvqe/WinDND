using WinDND.Core.Models;
using WinDND.Core.Scheduling;
using WinDND.UI;

namespace WinDND.Audio.Tests;

[TestClass]
public sealed class SettingsFormTests
{
    [STATestMethod]
    public void CancelClosesModelessSettingsWithoutSaving()
    {
        using SettingsForm form = CreateForm();
        bool closed = false;
        form.FormClosed += (_, _) => closed = true;
        form.Show();

        FindControls(form).OfType<Button>().Single(button => button.Text == "Cancel").PerformClick();

        Assert.IsTrue(closed);
        Assert.AreEqual(DialogResult.Cancel, form.DialogResult);
    }

    [STATestMethod]
    public void CancelButtonShortcutClosesModelessSettings()
    {
        using SettingsForm form = CreateForm();
        bool closed = false;
        form.FormClosed += (_, _) => closed = true;
        form.Show();

        bool handled = (bool)typeof(Form)
            .GetMethod("ProcessDialogKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(form, [Keys.Escape])!;

        Assert.IsTrue(handled);
        Assert.IsTrue(closed);
        Assert.AreEqual(DialogResult.Cancel, form.DialogResult);
    }

    [STATestMethod]
    public void SpeakerColorsAreValidatedAndSaved()
    {
        using SettingsForm form = CreateForm();
        form.Show();
        FindControls(form).OfType<TabControl>().Single().SelectedIndex = 1;
        Label label = FindControls(form).OfType<Label>().Single(control => control.Text == "Speaker colors");
        TableLayoutPanel parent = (TableLayoutPanel)label.Parent!;
        TableLayoutPanel colors = (TableLayoutPanel)parent.GetControlFromPosition(1, parent.GetRow(label))!;
        TextBox muted = (TextBox)colors.GetControlFromPosition(1, 0)!;
        TextBox unmuted = (TextBox)colors.GetControlFromPosition(3, 0)!;
        Button save = FindControls(form).OfType<Button>().Single(button => button.Text == "Save");

        muted.Text = "invalid";
        save.PerformClick();
        Assert.IsTrue(form.Visible);
        Assert.IsTrue(FindControls(form).OfType<Label>().Any(control => control.Text.Contains("Speaker silent color must use")));

        muted.Text = "#123456";
        unmuted.Text = "#abcdef";
        save.PerformClick();

        Assert.AreEqual(DialogResult.OK, form.DialogResult);
        Assert.AreEqual("#123456", form.Result.Hardware.OutputMutedColor);
        Assert.AreEqual("#ABCDEF", form.Result.Hardware.OutputUnmutedColor);
    }

    [STATestMethod]
    public void HardwareSettingsRemainAccessibleAtMinimumWindowSize()
    {
        using SettingsForm form = CreateForm();
        form.Size = form.MinimumSize;
        form.Show();
        TabControl tabs = FindControls(form).OfType<TabControl>().Single();
        tabs.SelectedIndex = 1;
        TabPage page = tabs.TabPages[1];
        Label status = FindControls(page).OfType<Label>().Single(control => control.Text == "Current status");

        page.ScrollControlIntoView(status);
        Application.DoEvents();

        Rectangle bounds = new(page.PointToClient(status.PointToScreen(Point.Empty)), status.Size);
        Assert.IsTrue(page.ClientRectangle.Contains(bounds), $"Status bounds {bounds}, page {page.ClientRectangle}");
    }

    private static SettingsForm CreateForm() => new(new AppSettings(), new CronScheduleService())
    {
        ShowInTaskbar = false,
        StartPosition = FormStartPosition.Manual,
        Location = new Point(-3000, -3000)
    };

    private static IEnumerable<Control> FindControls(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (Control descendant in FindControls(child))
            {
                yield return descendant;
            }
        }
    }
}
