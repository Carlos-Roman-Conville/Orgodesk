using System.Windows.Forms;
using Orgodesk.App.UI;
using Orgodesk.Core.Persistence;

namespace Orgodesk.Commands.Tests;

/// <summary>Opening Orgodesk's settings window on a test <see cref="Desk"/>, off screen, on an STA thread (as Orgodupe's WindowTests).</summary>
internal static class Windows
{
    internal static void OnSta(Action a)
    {
        Exception? error = null;
        var t = new Thread(() => { try { a(); } catch (Exception e) { error = e; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (error is not null) throw new Exception(error.Message, error);
    }

    internal static void Wait(Task t)
    {
        var until = DateTime.UtcNow.AddSeconds(30);
        while (!t.IsCompleted && DateTime.UtcNow < until) { Application.DoEvents(); Thread.Sleep(5); }
        Assert.True(t.IsCompleted, "finished");
        t.GetAwaiter().GetResult();
    }

    internal static void Until(Func<bool> done, string what)
    {
        var end = DateTime.UtcNow.AddSeconds(30);
        while (!done())
        {
            Assert.True(DateTime.UtcNow < end, "waited for " + what);
            Application.DoEvents();
            Thread.Sleep(5);
        }
    }

    /// <summary>The settings window as the tray opens it, on the desk's data folder and lock. The surface is never attached
    /// to the real desktop; <see cref="SettingsForm.Reload"/> loads layout.json into the model without reading the shell.</summary>
    internal static SettingsForm Settings(Desk d, Crc.AppShell.Ui.ICompanionAgent? agent = null, bool commands = true)
    {
        var shared = new SharedLayout(d.Store, d.Lock);
        var model = new DesktopModel(shared.Load(), d.Store.LoadSettings());
        var surface = new DesktopSurface(model, shared);
        var f = new SettingsForm(model, d.Store, surface, agent, commands ? d.Host : null)
        {
            StartPosition = FormStartPosition.Manual,
            Location = new System.Drawing.Point(-20000, -20000),
            ShowInTaskbar = false,
        };
        f.Reload = () => { if (shared.Changed() is { } l) model.Layout = l; };
        f.Disposed += (_, _) => { surface.Shutdown(); surface.Dispose(); model.Dispose(); };
        f.Show();
        return f;
    }

    internal static IEnumerable<Control> All(Control c) => c.Controls.Cast<Control>().SelectMany(x => All(x).Prepend(x));
}
