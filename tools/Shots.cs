// Pictures of the real windows and bars, as on a phone of 1440 x 3120, made on any computer. Nothing is installed and nothing of the desktop changes:
// the keeper here never starts. tools/shots.ps1 builds and runs it.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Windows.Forms;

static class Shots
{
    private static string folder;

    private static void Set(object of, string name, object value)
    {
        of.GetType().GetField("<" + name + ">k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(of, value);
    }

    private static Keeper Pretend(bool instead, int size, bool backRight)
    {
        Keeper k = (Keeper)FormatterServices.GetUninitializedObject(typeof(Keeper));
        foreach (string on in new[] { "TopFree", "ClockOn", "SignsOn", "ButtonsOn", "Sideways", "TouchOn", "PressOn", "TurnButton", "AskOn", "UpdateOn" }) Set(k, on, true);
        Set(k, "Top", 110);
        Set(k, "Instead", instead);
        Set(k, "ButtonSize", size);
        Set(k, "BackRight", backRight);
        return k;
    }

    private static void Save(Bitmap b, string name)
    {
        b.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
        b.Dispose();
    }

    private static void Shoot(Dialog f, string name)
    {
        // Without the version, so that the pictures stay right after an update.
        typeof(Dialog).GetField("aside", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, null);
        // Far off the screen: its controls are drawn only once they are there.
        f.StartPosition = FormStartPosition.Manual;
        f.Location = new Point(-20000, -20000);
        f.ShowInTaskbar = false;
        f.Show();
        Native.SetWindowPos(f.Handle, IntPtr.Zero, -20000, -20000, f.Whole.Width, f.Whole.Height, 0x400 /*SWP_NOSENDCHANGING*/ | 0x10 | 4);  // also higher than this screen
        Application.DoEvents();
        Bitmap b = new Bitmap(f.Width, f.Height);
        b.SetResolution(96 * Ui.Scale, 96 * Ui.Scale);
        f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size));
        Save(b, name);
        f.Dispose();
    }

    private delegate void Draws(Graphics g);
    private static void Strip(string name, int width, int height, Draws draw)
    {
        Bitmap b = new Bitmap(width, height);
        b.SetResolution(96 * Ui.Scale, 96 * Ui.Scale);
        using (Graphics g = Graphics.FromImage(b)) draw(g);
        Save(b, name);
    }

    private static void Row(string name, int width, int height, bool instead, bool backRight)
    {
        using (Buttons row = new Buttons(delegate { }, delegate { }, delegate { }))
        {
            row.Does(backRight, true, true, true);
            row.Shows(instead, false, false);
            Strip(name, width, height, delegate(Graphics g) { row.DrawAs(g, new Size(width, height), Ui.Scale); });
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
        folder = args[0];
        Directory.CreateDirectory(folder);
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        typeof(PocketNT).GetField("Here", BindingFlags.Static | BindingFlags.Public).SetValue(null, true);
        Ui.Scale = 3;
        Ui.Pretended = new Size(1440, 3120);
        // A quiet time and a full phone, whatever this computer says.
        Type s = typeof(Status);
        foreach (object[] one in new[] { new object[] { "time", "9:41 AM" }, new object[] { "date", "12/30/2026" }, new object[] { "network", 1 }, new object[] { "battery", 82 }, new object[] { "charging", false } })
            s.GetField((string)one[0], BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, one[1]);

        string[] names = { "camera", "buttons", "screen" };
        for (int i = 0; i < 3; ++i)
        {
            Panel p = new Panel(Pretend(i != 2, 100, false));
            p.Turn(i);
            Shoot(p, "settings-" + names[i]);
        }
        Shoot(new Panel(Pretend(false, 150, true)), "settings-above-150");
        Keeper off = Pretend(false, 100, false);
        Set(off, "TopFree", false);
        Set(off, "ButtonsOn", false);
        Shoot(new Panel(off), "settings-off");
        Shoot(new Installer(), "setup");
        Installer done = new Installer();
        done.Done("Installed", new Size(1440, 3120));
        Shoot(done, "setup-done");
        done = new Installer();
        done.Done("Installed", new Size(3120, 1440));
        Shoot(done, "setup-turn");
        Shoot(new Turning(), "turning");
        Shoot(new Question("Remove WinDrKeeper?", "Its buttons, the bar at the camera and its settings go. Nothing else changes.", "Remove"), "remove");

        Row("row-replace", 1440, 132, true, false);
        Row("row-above", 1440, 96, false, false);
        Row("row-60", 1440, 58, false, false);
        Row("row-150", 1440, 144, false, false);
        Row("row-200", 1440, 192, false, false);
        Row("row-right", 1440, 132, true, true);
        Row("row-wide", 3120, 132, true, false);
        Strip("bar", 1440, 110, delegate(Graphics g) { g.Clear(Color.Black); TopBar.Draw(g, 1440, 110, 3, true, false, true); });
        Strip("tap", 162, 162, delegate(Graphics g) { Touch.Circle(g, new PointF(81, 81), 162); });

        Ui.Pretended = new Size(3120, 1440);
        Shoot(new Panel(Pretend(true, 100, false)), "settings-sideways");
    }
}
