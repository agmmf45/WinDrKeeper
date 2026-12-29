// Keeps windows on the screen, also after the phone was turned, and below the camera, and lets Windows go on while the phone's
// screen is off.
// It runs inside Windows and changes nothing of PocketNT.
//
// At the camera there is a black bar as wide as the screen, above everything: programs begin below it, and what fills the screen
// is covered by it. A program's own buttons cannot be moved around the camera from outside.
//
// Above the taskbar there are Android's three buttons: back (Alt+Left), home (the desktop) and the open windows (PocketNT's switcher).
// Beside them is one for PocketNT's own menu, with its keyboard and mouse: nothing can be added to that menu from inside Windows.
// They stay when a program fills the screen. An arrow beside them puts them away, for a video; then a handle at the edge brings them back.
//
// Going on with the screen off: Android keeps the processor awake while sound plays, so a silent one does. WindowKeeper.log says
// when everything stood still for a while all the same.
//
// One file is the program and its setup: started from anywhere but its own folder, it offers to install itself there, or to
// update what is there. The settings stay. build.ps1 makes it.
//
//   WindowKeeper.exe --install            the same without asking
//   WindowKeeper.exe --uninstall [--quiet]
//   WindowKeeper.exe                      stays in the background; started once more, it shows its window. An icon beside the clock
//                                         would be nicer, but PocketNT takes none from any program (Shell_NotifyIcon fails).
//   WindowKeeper.exe --screen-off on|off  whether to go on with the screen off, as in its window
//   WindowKeeper.exe --top on|off|PIXELS  how high the bar at the camera is, on an upright screen; as in its window
//   WindowKeeper.exe --buttons on|off     whether the three buttons are there, as in its window
//   WindowKeeper.exe --stop               ends the one in the background
// For tests, as if the screen had been that large before:
//   WindowKeeper.exe --from 3120x1440        stays in the background, too
//   WindowKeeper.exe --once 3120x1440 [pid]  acts once; the exit code says how many windows moved
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("WindowKeeper")]
[assembly: AssemblyProduct("WindowKeeper")]
[assembly: AssemblyDescription("Keeps windows on the phone's screen and below its camera")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

static class Native
{
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern bool MoveFileEx(string from, string to, int flags);
    public delegate bool EnumProc(IntPtr window, IntPtr data);
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32")] public static extern bool EnumWindows(EnumProc proc, IntPtr data);
    [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32")] public static extern bool GetWindowRect(IntPtr window, out RECT rect);
    [DllImport("user32")] public static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32")] public static extern int GetWindowThreadProcessId(IntPtr window, out int process);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32")] public static extern bool PostMessage(IntPtr window, int message, IntPtr wide, IntPtr low);
    [DllImport("user32")] public static extern bool SystemParametersInfo(int action, int param, out RECT rect, int flags);
    [DllImport("user32", EntryPoint = "SystemParametersInfoW")] public static extern bool SetSystemParameter(int action, int param, ref RECT rect, int flags);
    [DllImport("user32")] public static extern int GetSystemMetrics(int index);
    [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }
    [DllImport("user32")] public static extern IntPtr WindowFromPoint(POINT at);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32")] public static extern IntPtr SendMessageTimeout(IntPtr window, int message, IntPtr wide, IntPtr low, int flags, int ms, out IntPtr result);
    [DllImport("kernel32")] public static extern IntPtr OpenProcess(int access, bool inherit, int process);
    [DllImport("kernel32")] public static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32")] public static extern IntPtr VirtualAllocEx(IntPtr process, IntPtr at, IntPtr size, int type, int protection);
    [DllImport("kernel32")] public static extern bool VirtualFreeEx(IntPtr process, IntPtr at, IntPtr size, int type);
    [DllImport("kernel32")] public static extern bool ReadProcessMemory(IntPtr process, IntPtr at, out POINT to, IntPtr size, out IntPtr read);
    [DllImport("user32")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] public static extern void keybd_event(byte key, byte scan, int flags, IntPtr extra);
    [DllImport("user32")] public static extern int MapVirtualKey(int code, int how);
    [DllImport("user32")] public static extern IntPtr GetWindow(IntPtr window, int which);
    [DllImport("user32")] public static extern int GetWindowTextLength(IntPtr window);
    [DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32", SetLastError = true)]
    public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, int flags);

    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name, uint access, int share, IntPtr security, int how, int flags, IntPtr like);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle device, int code, string given, int givenSize, IntPtr result, int resultSize, out int got, IntPtr overlapped);
    [DllImport("winmm")] public static extern bool PlaySound(IntPtr sound, IntPtr module, int flags);
    [DllImport("user32")] public static extern bool AllowSetForegroundWindow(int process);

    public const int WM_CLOSE = 0x10, WM_DISPLAYCHANGE = 0x7E, WM_SCREEN_OFF = 0x8001, WM_SHOW_WINDOW = 0x8002, WM_TOP = 0x8003, WM_BUTTONS = 0x8004;
    public const int WS_CAPTION = 0xC00000, WS_THICKFRAME = 0x40000, WS_MINIMIZE = 0x20000000, WS_MAXIMIZE = 0x1000000, WS_CHILD = 0x40000000;
}

// Silence, over and over.
static class Silence
{
    private static IntPtr wave;  // not of the garbage collector, which would move it while it plays

    public static void Play(bool on)
    {
        if (!on)
        {
            Native.PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
            return;
        }
        if (wave == IntPtr.Zero)
        {
            const int rate = 8000, bytes = rate * 2 * 10;
            MemoryStream m = new MemoryStream();
            BinaryWriter w = new BinaryWriter(m);
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + bytes);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(rate);
            w.Write(rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(bytes);
            w.Write(new byte[bytes]);
            wave = Marshal.AllocHGlobal((int)m.Length);
            Marshal.Copy(m.ToArray(), 0, wave, (int)m.Length);
        }
        const int Async = 1, NoDefault = 2, FromMemory = 4, Loop = 8;
        if (!Native.PlaySound(wave, IntPtr.Zero, Async | NoDefault | FromMemory | Loop)) Log.Add("the silent sound could not start");
    }
}

static class Log
{
    public static void Add(string what)
    {
        try
        {
            string path = Path.ChangeExtension(Application.ExecutablePath, ".log");
            if (File.Exists(path) && new FileInfo(path).Length > 65536) File.Delete(path);
            File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss  ", System.Globalization.CultureInfo.InvariantCulture) + what + "\r\n");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

// The Android app around this Windows, over the device that its own shell uses.
static class PocketNT
{
    private static Microsoft.Win32.SafeHandles.SafeFileHandle Open() { return Native.CreateFile(@"\\.\PntAndroid", 0xC0000000 /*GENERIC_READ | GENERIC_WRITE*/, 3, IntPtr.Zero, 3 /*OPEN_EXISTING*/, 0, IntPtr.Zero); }

    public static readonly bool Here = Find();

    private static bool Find()
    {
        using (Microsoft.Win32.SafeHandles.SafeFileHandle h = Open()) return !h.IsInvalid;
    }

    public static bool ShowMenu()
    {
        const string ask = "menu\t";
        int got;
        using (Microsoft.Win32.SafeHandles.SafeFileHandle h = Open()) return !h.IsInvalid && Native.DeviceIoControl(h, 0x222000, ask, ask.Length * 2, IntPtr.Zero, 0, out got, IntPtr.Zero);
    }
}

static class Settings
{
    private const string Key = @"HKEY_CURRENT_USER\Software\WindowKeeper", ScreenOffName = "WorkWithScreenOff";

    public static bool ScreenOff
    {
        get { return Equals(Registry.GetValue(Key, ScreenOffName, 0), 1); }
        set { Registry.SetValue(Key, ScreenOffName, value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool TopFree
    {
        get { return !Equals(Registry.GetValue(Key, "TopFree", 1), 0); }
        set { Registry.SetValue(Key, "TopFree", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool Buttons
    {
        get { return !Equals(Registry.GetValue(Key, "Buttons", 1), 0); }
        set { Registry.SetValue(Key, "Buttons", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static int Top  // in the screen's pixels
    {
        get
        {
            object there = Registry.GetValue(Key, "Top", null);
            if (there is int) return Math.Max(LeastTop, Math.Min(MostTop, (int)there));
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return (int)(110 * g.DpiX / 288);  // a little more than the camera
        }
        set { Registry.SetValue(Key, "Top", Math.Max(LeastTop, Math.Min(MostTop, value)), RegistryValueKind.DWord); }
    }
    public const int LeastTop = 10, MostTop = 400;

    public static void Forget() { Registry.CurrentUser.DeleteSubKeyTree(@"Software\WindowKeeper", false); }
}

// Installing, updating and removing.
static class Setup
{
    public const string Name = "WindowKeeper";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Name;
    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Name);
    private static readonly string Exe = Path.Combine(Folder, Name + ".exe");

    public static bool Here { get { return string.Equals(Path.GetFullPath(Application.ExecutablePath), Exe, StringComparison.OrdinalIgnoreCase); } }
    public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }

    public static string Installed  // its version, or null
    {
        get
        {
            if (!File.Exists(Exe)) return null;
            FileVersionInfo v = FileVersionInfo.GetVersionInfo(Exe);
            return v.FileMajorPart + "." + v.FileMinorPart + "." + v.FileBuildPart;
        }
    }

    public static void Install()
    {
        Stop();
        Directory.CreateDirectory(Folder);
        Again(delegate { File.Copy(Application.ExecutablePath, Exe, true); });
        // With those of all users if that is allowed: they start first, and PocketNT starts no more once there are 18 processes.
        string line = "\"" + Exe + "\"";
        if (Run(Registry.LocalMachine, line)) Run(Registry.CurrentUser, null);
        else Run(Registry.CurrentUser, line);
        foreach (string link in Links()) Link(link);
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            k.SetValue("DisplayName", Name);
            k.SetValue("DisplayVersion", Version);
            k.SetValue("DisplayIcon", Exe);
            k.SetValue("InstallLocation", Folder);
            k.SetValue("UninstallString", line + " --uninstall");
            k.SetValue("QuietUninstallString", line + " --uninstall --quiet");
            k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024), RegistryValueKind.DWord);
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        Process.Start(Exe);
    }

    public static void Uninstall()
    {
        Stop();
        Run(Registry.LocalMachine, null);
        Run(Registry.CurrentUser, null);
        foreach (string link in Links()) File.Delete(link);
        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
        Settings.Forget();
        if (!Here)
        {
            Remove();
            return;
        }
        // A program that runs cannot delete itself: a copy does.
        string copy = Path.Combine(Path.GetTempPath(), Name + "-" + Guid.NewGuid().ToString("N") + ".exe");
        File.Copy(Application.ExecutablePath, copy);
        Process.Start(copy, "--remove");
    }

    public static void Remove()  // its own files only
    {
        Again(delegate { File.Delete(Exe); });
        File.Delete(Path.ChangeExtension(Exe, ".log"));
        if (Directory.Exists(Folder) && Directory.GetFileSystemEntries(Folder).Length == 0) Directory.Delete(Folder);
    }

    private static void Stop()
    {
        IntPtr there = Native.FindWindow(null, Keeper.Title);
        if (there == IntPtr.Zero) return;
        // Not for its mutex: PocketNT does not give on that of a program that ended.
        int id;
        Native.GetWindowThreadProcessId(there, out id);
        try
        {
            using (Process old = Process.GetProcessById(id))
            {
                Native.PostMessage(there, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                old.WaitForExit(10000);
            }
        }
        catch (ArgumentException) { }  // it has ended
    }

    private static void Again(Action what)  // the one that ended may have its file for a moment longer
    {
        for (int i = 0; ; ++i)
        {
            try
            {
                what();
                return;
            }
            catch (IOException) { if (i == 20) throw; }
            catch (UnauthorizedAccessException) { if (i == 20) throw; }
            Thread.Sleep(250);
        }
    }

    private static bool Run(RegistryKey root, string line)
    {
        try
        {
            using (RegistryKey k = root.CreateSubKey(RunKey))
            {
                if (line != null) k.SetValue(Name, line);
                else k.DeleteValue(Name, false);
            }
            return true;
        }
        catch (UnauthorizedAccessException) { return false; }
        catch (System.Security.SecurityException) { return false; }
    }

    private static string[] Links()
    {
        return new string[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk"),
        };
    }

    private static void Link(string at)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(at));
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        object shell = Activator.CreateInstance(t), link = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { at });
        Type l = link.GetType();
        l.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { Exe });
        l.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { Folder });
        l.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
    }
}

class Dialog : Form
{
    private readonly float scale;

    protected Dialog(string title, int width, int height)
    {
        AutoScaleMode = AutoScaleMode.None;  // it takes a label's size times the scale twice
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96;
        ClientSize = new Size((int)(width * scale), (int)(height * scale));
        Text = title;
        Font = new Font("Segoe UI", 11);
        RightToLeft = RightToLeft.Yes;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    }

    protected void Put(Control c, string text, int x, int y, int width, int height)
    {
        c.Text = text;
        c.SetBounds((int)(x * scale), (int)(y * scale), (int)(width * scale), (int)(height * scale));
        Controls.Add(c);
    }
}

sealed class Installer : Dialog
{
    private readonly Label what = new Label();
    private readonly Button go = new Button(), cancel = new Button();
    private bool turning;  // it shows how to turn the desktop

    public Installer() : base(Setup.Name + " " + Setup.Version, 360, 230)
    {
        string there = Setup.Installed;
        Put(what, !PocketNT.Here
            ? "هذا البرنامج للويندوز اللي يشتغل على الجوال داخل PocketNT، وما لقيته على هذا الجهاز."
            : there == null
            ? "يقفل مكان الكاميرا بخط أسود، ويضيف أزرار الرجوع والرئيسية والبرامج المفتوحة، ويرجّع النوافذ داخل الشاشة.\n\nيفتح تلقائياً مع ويندوز."
            : "النسخة المثبّتة: " + there + "\nالنسخة الجديدة: " + Setup.Version + "\n\nإعداداتكم تبقى مثل ما هي.", 20, 16, 320, 146);
        Put(go, there == null ? "تثبيت" : "تحديث", 190, 168, 150, 42);
        Put(cancel, "إلغاء", 20, 168, 150, 42);
        AcceptButton = go;
        CancelButton = cancel;
        cancel.Click += delegate { Close(); };
        go.Click += delegate
        {
            if (turning)
            {
                PocketNT.ShowMenu();
                return;
            }
            go.Enabled = cancel.Enabled = false;
            Update();
            try
            {
                Setup.Install();
                Done(there == null ? "تم التثبيت" : "تم التحديث", Keeper.Now());
            }
            catch (Exception e)
            {
                what.Text = "ما كمل التثبيت:\n" + e.Message;
                Only("تم");
            }
        };
        if (!PocketNT.Here) Only("إغلاق");
    }

    private void Only(string close)
    {
        turning = go.Visible = false;
        cancel.Text = close;
        cancel.Enabled = true;
    }

    // PocketNT lies on its side until it is told otherwise, and only its own menu can do that.
    public void Done(string done, Size screen)
    {
        if (screen.Width <= screen.Height)
        {
            what.Text = done + "، والبرنامج شغال الحين.\n\nإعداداته من اختصار WindowKeeper على سطح المكتب.";
            Only("تم");
            return;
        }
        what.Text = done + ". باقي توقيف الشاشة على مقاس جوالكم:\nافتحوا القائمة، ثم «العرض»، ومن «اتجاه سطح المكتب» اختاروا «عمودي»، ثم «تطبيق».";
        Only("بعدين");
        turning = go.Visible = go.Enabled = true;
        go.Text = "فتح القائمة";
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == Native.WM_DISPLAYCHANGE && turning && Keeper.Now().Width < Keeper.Now().Height) Done("تم", Keeper.Now());
    }
}
sealed class Panel : Dialog
{
    private readonly CheckBox screenOffBox = new CheckBox(), topBox = new CheckBox(), buttonsBox = new CheckBox();
    private readonly Button lower = new Button(), higher = new Button();
    private readonly Label amount = new Label();
    private int top;

    public Panel(bool screenOff, bool topFree, int top, bool buttons, Action<bool> changeScreenOff, Action<bool, int> changeTop, Action<bool> changeButtons, Action end) : base(Setup.Name, 360, 334)
    {
        Label about = new Label();
        Button close = new Button(), stop = new Button();
        Put(topBox, "قفل مكان الكاميرا بخط أسود", 20, 14, 320, 36);
        Put(lower, "أعرض", 240, 54, 100, 42);
        Put(amount, "", 130, 54, 100, 42);
        Put(higher, "أنحف", 20, 54, 100, 42);
        Put(buttonsBox, "أزرار الرجوع والرئيسية والبرامج", 20, 108, 320, 36);
        Put(screenOffBox, "متابعة العمل والشاشة مطفأة", 20, 152, 320, 36);
        Put(about, "يستهلك البطارية أكثر. أوقفوه إذا ما عندكم شغل يكمّل والشاشة مطفأة.", 20, 192, 320, 64);
        Put(close, "تم", 210, 274, 130, 42);
        Put(stop, "إيقاف البرنامج", 20, 274, 180, 42);
        amount.TextAlign = ContentAlignment.MiddleCenter;
        about.ForeColor = SystemColors.GrayText;
        MatchScreenOff(screenOff);
        MatchTop(topFree, top);
        MatchButtons(buttons);
        buttonsBox.CheckedChanged += delegate { changeButtons(buttonsBox.Checked); };
        screenOffBox.CheckedChanged += delegate { changeScreenOff(screenOffBox.Checked); };
        topBox.CheckedChanged += delegate { changeTop(topBox.Checked, this.top); };
        lower.Click += delegate { changeTop(true, this.top + 10); };
        higher.Click += delegate { changeTop(true, this.top - 10); };
        close.Click += delegate { Close(); };
        stop.Click += delegate { end(); };
        AcceptButton = CancelButton = close;
    }

    public void MatchScreenOff(bool on) { screenOffBox.Checked = on; }
    public void MatchButtons(bool on) { buttonsBox.Checked = on; }

    public void MatchTop(bool on, int pixels)
    {
        top = pixels;
        amount.Text = pixels.ToString();
        topBox.Checked = lower.Enabled = higher.Enabled = on;
    }
}

// Those on the desktop take no notice of the work area.
static class Icons
{
    private struct Place { public int Icon, X, Y; }

    public static void KeepBelow(int top, int bottom)
    {
        IntPtr list = IntPtr.Zero;
        Native.EnumWindows(delegate(IntPtr window, IntPtr data)
        {
            IntPtr view = Native.FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (view != IntPtr.Zero) list = Native.FindWindowEx(view, IntPtr.Zero, "SysListView32", null);
            return list == IntPtr.Zero;
        }, IntPtr.Zero);
        int count = (int)Send(list, 0x1004 /*LVM_GETITEMCOUNT*/, 0, IntPtr.Zero);
        if (count <= 0) return;
        List<Place> icons = Places(list, count);
        if (!icons.Exists(delegate(Place p) { return p.Y < top; })) return;
        // Down with those at the top, and with those that they would then cover, by whole rows: the list's grid begins at the very top.
        int row = (int)(Send(list, 0x1033 /*LVM_GETITEMSPACING*/, 0, IntPtr.Zero).ToInt64() >> 16 & 0xFFFF), next = 0, column = int.MinValue;
        if (row == 0) return;
        icons.Sort(delegate(Place a, Place b) { return a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y); });
        foreach (Place p in icons)
        {
            if (p.X != column) next = top;
            column = p.X;
            int y = p.Y;
            while (y < next) y += row;
            if (y != p.Y && y < bottom - row / 2) Send(list, 0x100F /*LVM_SETITEMPOSITION*/, p.Icon, new IntPtr(y << 16 | p.X & 0xFFFF));
            next = y + row;
        }
    }

    private static List<Place> Places(IntPtr list, int count)
    {
        List<Place> all = new List<Place>();
        int id;
        Native.GetWindowThreadProcessId(list, out id);
        IntPtr process = Native.OpenProcess(0x38 /*PROCESS_VM_OPERATION | READ | WRITE*/, false, id);
        if (process == IntPtr.Zero) return all;
        IntPtr there = Native.VirtualAllocEx(process, IntPtr.Zero, new IntPtr(16), 0x3000 /*MEM_RESERVE | MEM_COMMIT*/, 4 /*PAGE_READWRITE*/);
        if (there != IntPtr.Zero)
        {
            for (int i = 0; i < count; ++i)
            {
                Native.POINT at;
                IntPtr read;
                if (Send(list, 0x1010 /*LVM_GETITEMPOSITION*/, i, there) == IntPtr.Zero || !Native.ReadProcessMemory(process, there, out at, new IntPtr(8), out read)) continue;
                all.Add(new Place { Icon = i, X = at.X, Y = at.Y });
            }
            Native.VirtualFreeEx(process, there, IntPtr.Zero, 0x8000 /*MEM_RELEASE*/);
        }
        Native.CloseHandle(process);
        return all;
    }

    private static IntPtr Send(IntPtr list, int message, int wide, IntPtr low)
    {
        IntPtr result;
        return list != IntPtr.Zero && Native.SendMessageTimeout(list, message, new IntPtr(wide), low, 2 /*SMTO_ABORTIFHUNG*/, 1000, out result) != IntPtr.Zero ? result : IntPtr.Zero;
    }
}

// A bar above the programs that never becomes the window in front. The one at the camera is just that.
class Bar : Form
{
    public Bar(string title)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = Color.Black;
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.Style |= unchecked((int)0x80000000) /*WS_POPUP*/;  // others have a least height
            p.ExStyle |= 0x08000000 /*WS_EX_NOACTIVATE*/ | 0x80 /*WS_EX_TOOLWINDOW*/ | 8 /*WS_EX_TOPMOST*/;
            return p;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21 /*WM_MOUSEACTIVATE*/) m.Result = new IntPtr(3 /*MA_NOACTIVATE*/);
        else base.WndProc(ref m);
    }

    public void Cover(Rectangle at)
    {
        if (at.Height == 0)
        {
            if (Visible) Hide();
            return;
        }
        if (Bounds != at) Bounds = at;
        if (!Visible) Show();
    }

    public void Raise()  // another one that is always on top may have come above it
    {
        const int NoSize = 1, NoMove = 2, NoActivate = 0x10;
        if (Visible && Native.WindowFromPoint(new Native.POINT { X = Left + Width / 2, Y = Top + Height / 2 }) != Handle)
            Native.SetWindowPos(Handle, new IntPtr(-1 /*HWND_TOPMOST*/), 0, 0, 0, 0, NoSize | NoMove | NoActivate);
    }
}

// Back, home and the open windows. What they do are keys, so it happens to the window in front.
sealed class Buttons : Bar
{
    private const int Escape = 0x1B, Tab = 9, Left_ = 0x25, Alt = 0x12, Win = 0x5B, Arrow = 3, Menu_ = 4;
    private readonly Action changed;
    private Color line, sign, under;
    private int pressed = -1;
    private bool? light;
    public bool Away { get; private set; }  // only the handle is there

    public Buttons(Action changed) : base("WindowKeeper buttons")
    {
        this.changed = changed;
        DoubleBuffered = ResizeRedraw = true;
        MatchTheme();
    }

    // With the lower edge of what they are for; row is their height.
    public void Place(int width, int bottom, int row)
    {
        MatchTheme();
        if (row == 0) Cover(Rectangle.Empty);
        else if (Away) Cover(new Rectangle((width - 5 * row / 2) / 2, bottom - row / 2, 5 * row / 2, row / 2));
        else Cover(new Rectangle(0, bottom - row, width, row));
    }

    private void MatchTheme()  // as PocketNT's taskbar
    {
        bool now = Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\PocketNT\Shell", "Theme", null), "light");
        if (now == light) return;
        light = now;
        BackColor = now ? Color.FromArgb(243, 243, 243) : Color.FromArgb(28, 28, 28);
        line = now ? Color.FromArgb(200, 200, 200) : Color.FromArgb(66, 66, 66);
        under = now ? Color.FromArgb(212, 212, 212) : Color.FromArgb(66, 66, 66);
        sign = now ? Color.FromArgb(27, 27, 27) : Color.FromArgb(242, 242, 242);
        Invalidate();
    }

    private void PutAway(bool away)
    {
        Away = away;
        changed();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float h = Height, y = h / 2, r = h * 0.2f;
        using (Pen pen = new Pen(sign, Away ? h / 7 : h / 22))
        using (Pen edge = new Pen(line))
        using (Brush round = new SolidBrush(under))
        {
            pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
            pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
            if (Away)
            {
                g.DrawLine(pen, Width * 0.25f, y, Width * 0.75f, y);
                return;
            }
            g.DrawLine(edge, 0, 0, Width, 0);
            for (int i = 0; i <= (PocketNT.Here ? Menu_ : Arrow); ++i)
            {
                float x = i == Arrow ? Width - Side / 2f : i == Menu_ ? Side / 2f : Side + (Width - 2 * Side) * (2 * i + 1) / 6f;
                if (i == pressed) g.FillEllipse(round, x - y + 2, 2, h - 4, h - 4);
                if (i == 0) g.DrawPolygon(pen, new PointF[] { new PointF(x - r, y), new PointF(x + r * 0.75f, y - r), new PointF(x + r * 0.75f, y + r) });
                if (i == 1) g.DrawEllipse(pen, x - r, y - r, 2 * r, 2 * r);
                if (i == 2) g.DrawRectangle(pen, x - r * 0.9f, y - r * 0.9f, 1.8f * r, 1.8f * r);
                if (i == Menu_)
                    for (int k = -1; k <= 1; ++k) g.DrawLine(pen, x - r * 0.9f, y + k * r * 0.7f, x + r * 0.9f, y + k * r * 0.7f);
                if (i == Arrow) g.DrawLines(pen, new PointF[] { new PointF(x - r * 0.8f, y - r * 0.4f), new PointF(x, y + r * 0.4f), new PointF(x + r * 0.8f, y - r * 0.4f) });
            }
        }
    }

    private int Side { get { return Height * 3 / 2; } }  // the arrow's width, and the menu's at the left, so that home is in the middle

    private int At(Point p)
    {
        if (!ClientRectangle.Contains(p)) return -1;
        if (!Away && p.X < Side && PocketNT.Here) return Menu_;
        return Away || p.X >= Width - Side ? Arrow : Math.Max(0, Math.Min(2, (p.X - Side) * 3 / (Width - 2 * Side)));
    }

    private void Press(int button)
    {
        if (button == pressed) return;
        pressed = button;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) Press(At(e.Location));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        int button = pressed;
        Press(-1);
        if (button < 0 || At(e.Location) != button) return;
        if (button == Arrow)
        {
            PutAway(!Away);
            return;
        }
        if (button == Menu_)
        {
            PocketNT.ShowMenu();
            return;
        }
        bool popup = ShellPopup();
        if (button == 2) Keys(Win, Tab);
        else if (popup) Keys(Escape);
        else if (button == 0) Keys(Alt, Left_);
        if (button == 1 && AnyOpen()) Keys(Win, 'D');  // with none it would bring back those that it put away
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture) Press(-1);
    }
    private static void Keys(params int[] keys)
    {
        const int Extended = 1, Up = 2;
        for (int i = 0; i < 2 * keys.Length; ++i)
        {
            bool up = i >= keys.Length;
            int key = keys[up ? 2 * keys.Length - 1 - i : i];
            Native.keybd_event((byte)key, (byte)Native.MapVirtualKey(key, 0), (key == Left_ || key == Win ? Extended : 0) | (up ? Up : 0), IntPtr.Zero);
        }
    }

    // Whether the Start menu or the switcher is in front.
    private static bool ShellPopup()
    {
        IntPtr front = Native.GetForegroundWindow(), taskbar = Native.FindWindow("Shell_TrayWnd", null);
        int mine, its;
        Native.GetWindowThreadProcessId(front, out mine);
        Native.GetWindowThreadProcessId(taskbar, out its);
        return front != IntPtr.Zero && front != taskbar && mine == its && !Keeper.Desktop(front);
    }

    // Whether one that the taskbar has is not minimized.
    private static bool AnyOpen()
    {
        bool any = false;
        Native.EnumWindows(delegate(IntPtr window, IntPtr data)
        {
            const int AppWindow = 0x40000, ToolWindow = 0x80, NoActivate = 0x08000000, Owner = 4;
            if (!Native.IsWindowVisible(window) || (Native.GetWindowLong(window, -16) & Native.WS_MINIMIZE) != 0 || Keeper.Desktop(window)) return true;
            int ex = Native.GetWindowLong(window, -20);
            any = (ex & AppWindow) != 0 || ((ex & (ToolWindow | NoActivate)) == 0 && Native.GetWindow(window, Owner) == IntPtr.Zero && Native.GetWindowTextLength(window) > 0);
            return !any;
        }, IntPtr.Zero);
        return any;
    }
}
sealed class Keeper : NativeWindow
{
    private readonly Bar bar = new Bar("WindowKeeper bar");
    private readonly Buttons buttons;
    private bool buttonsOn = Settings.Buttons;
    private Rectangle taskbar;  // where it was last seen
    private Panel panel;
    private bool screenOff, topFree = Settings.TopFree;
    private int top = Settings.Top, topSet, bottomSet;  // set: what the work area has from here
    private readonly System.Windows.Forms.Timer look = new System.Windows.Forms.Timer();
    private IntPtr front, corrected;         // the window in front, and the last one that was put back
    private Rectangle frontAt, correctedAt;  // where they were
    private readonly System.Windows.Forms.Timer watch = new System.Windows.Forms.Timer();
    private DateTime seen = DateTime.UtcNow;
    public const string Title = "WindowKeeper background window", Single = @"Local\WindowKeeper";
    private readonly System.Windows.Forms.Timer settle = new System.Windows.Forms.Timer();
    private Size screen = Now();  // before the next turn
    public Size Screen { set { screen = value; } }

    public Keeper()
    {
        buttons = new Buttons(KeepEdges);
        // Not message-only: those are not told of a new screen size.
        CreateHandle(new CreateParams { Caption = Title, Style = unchecked((int)0x80000000), ExStyle = 0x80 });
        settle.Interval = 500;  // programs place their own windows first
        settle.Tick += delegate
        {
            settle.Stop();
            Size before = screen;
            screen = Now();
            KeepEdges();
            if (before != screen) Fit(before, 0);
        };

        look.Interval = 1000;
        look.Tick += delegate
        {
            KeepEdges();  // PocketNT's taskbar takes it back when the screen or its colours change
            KeepFront();
        };
        look.Start();
        KeepEdges();

        watch.Interval = 10000;
        watch.Tick += delegate
        {
            DateTime now = DateTime.UtcNow;
            double still = (now - seen).TotalSeconds;
            seen = now;
            if (topSet > 0 && Native.GetAsyncKeyState(1 /*VK_LBUTTON*/) >= 0) Icons.KeepBelow(topSet, WorkArea().Bottom);  // one may have come, or been dragged there
            if (still > 30) Log.Add("stood still for " + (int)still + " s, going on with the screen off: " + (screenOff ? "on" : "off"));
        };
        watch.Start();
        screenOff = Settings.ScreenOff;
        if (screenOff) Silence.Play(true);
        Log.Add("started, going on with the screen off: " + (screenOff ? "on" : "off"));
    }

    private void SetScreenOff(bool on)
    {
        if (on == screenOff) return;
        Settings.ScreenOff = screenOff = on;
        Silence.Play(on);
        Log.Add("going on with the screen off: " + (on ? "on" : "off"));
        if (panel != null) panel.MatchScreenOff(on);
    }

    private void SetTop(bool on, int pixels)
    {
        pixels = Math.Max(Settings.LeastTop, Math.Min(Settings.MostTop, pixels));
        if (on == topFree && pixels == top) return;
        Settings.TopFree = topFree = on;
        Settings.Top = top = pixels;
        KeepEdges();
        if (panel != null) panel.MatchTop(on, pixels);
    }

    private void SetButtons(bool on)
    {
        if (on == buttonsOn) return;
        Settings.Buttons = buttonsOn = on;
        KeepEdges();
        if (panel != null) panel.MatchButtons(on);
    }

    // Upright, the camera is at the top. When the phone lies on its side it is at the left or the right: Windows is not told which.
    private void KeepEdges()
    {
        int before = topSet;
        Size now = Now();
        IntPtr there = Native.FindWindow("Shell_TrayWnd", null);
        Rectangle at;
        bool shows = there != IntPtr.Zero && Native.IsWindowVisible(there) && Bounds(there, out at) && at.Bottom == now.Height && at.Width == now.Width && !(taskbar = at).IsEmpty;
        int row = 0;
        if (buttonsOn)
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) row = (int)(32 * g.DpiX / 96);
        KeepWorkArea(now, buttons.Away ? 0 : row);
        bar.Cover(new Rectangle(0, 0, now.Width, topSet));
        bar.Raise();
        buttons.Place(now.Width, shows ? taskbar.Top : now.Height, row);  // a program with the whole screen has no taskbar
        if (!shows) buttons.Raise();
        if (topSet > before) Icons.KeepBelow(topSet, WorkArea().Bottom);
    }

    private void KeepWorkArea(Size now, int row)
    {
        Rectangle work = WorkArea();
        if (work.IsEmpty) return;
        // What another program's bar takes stays as it is.
        int top = topFree && now.Height > now.Width ? this.top : 0, bottom = work.Bottom;
        bool topOurs = work.Top <= top || work.Top == topSet, bottomOurs = taskbar.Bottom == now.Height && (work.Bottom == taskbar.Top || work.Bottom == bottomSet);
        if (!topOurs) top = work.Top;
        if (bottomOurs) bottom = taskbar.Top - row;
        if (top != work.Top || bottom != work.Bottom)
        {
            Native.RECT r = new Native.RECT { Left = work.Left, Top = top, Right = work.Right, Bottom = bottom };
            if (!Native.SetSystemParameter(0x2F /*SPI_SETWORKAREA*/, 0, ref r, 2 /*SPIF_SENDCHANGE*/)) return;
        }
        if (topOurs) topSet = top;
        if (bottomOurs) bottomSet = bottom;
        if (top == work.Top && bottom == work.Bottom) return;
        Rectangle area = Rectangle.FromLTRB(work.Left, top, work.Right, bottom);
        Native.EnumWindows(delegate(IntPtr window, IntPtr data)
        {
            Rectangle at;
            if (!Captioned(window, Native.WS_MAXIMIZE) || !Bounds(window, out at)) return true;
            int f = Frame(window);
            Rectangle was = Rectangle.Inflate(work, f, f);
            if (Math.Abs(at.Top - was.Top) <= 2 && Math.Abs(at.Bottom - was.Bottom) <= 2) Move(window, Rectangle.Inflate(area, f, f));
            return true;
        }, IntPtr.Zero);
        if (top > 0 || row > 0) Fit(now, 0);
    }

    // The window in front, wherever its program or the user has put it, but not while it is being moved.
    private void KeepFront()
    {
        IntPtr window = Native.GetForegroundWindow();
        Rectangle at;
        if (Native.GetAsyncKeyState(1 /*VK_LBUTTON*/) < 0 || !Captioned(window, 0) || !Bounds(window, out at))
        {
            front = IntPtr.Zero;
            return;
        }
        bool rests = window == front && at == frontAt;
        front = window;
        frontAt = at;
        if (!rests || !at.IntersectsWith(new Rectangle(Point.Empty, Now()))) return;
        Rectangle to = Place(at, WorkArea(), Frame(window), Sizable(window));
        if (to == at || (window == corrected && at == correctedAt)) return;  // one that goes back there means it
        corrected = window;
        correctedAt = at;
        Move(window, to);
    }

    private void ShowPanel()
    {
        if (panel == null)
        {
            panel = new Panel(screenOff, topFree, top, buttonsOn, SetScreenOff, SetTop, SetButtons, delegate { Native.PostMessage(Handle, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero); });
            panel.FormClosed += delegate { panel.Dispose(); panel = null; };
            panel.Show();
        }
        panel.Activate();
    }

    public static Size Now()
    {
        return new Size(Native.GetSystemMetrics(0), Native.GetSystemMetrics(1));
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_DISPLAYCHANGE)
        {
            settle.Stop();
            settle.Start();
        }
        else if (m.Msg == Native.WM_SCREEN_OFF)
        {
            SetScreenOff(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_TOP)
        {
            SetTop(m.WParam != IntPtr.Zero, m.LParam != IntPtr.Zero ? (int)m.LParam : top);
            return;
        }
        else if (m.Msg == Native.WM_BUTTONS)
        {
            SetButtons(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_SHOW_WINDOW)
        {
            ShowPanel();
            return;
        }
        else if (m.Msg == Native.WM_CLOSE)
        {
            settle.Dispose();
            watch.Dispose();
            look.Dispose();
            topFree = buttonsOn = false;
            KeepEdges();
            bar.Dispose();
            buttons.Dispose();
            if (panel != null) panel.Close();
            Silence.Play(false);
            DestroyHandle();
            Application.ExitThread();
            return;
        }
        base.WndProc(ref m);
    }

    private static Rectangle WorkArea()
    {
        Native.RECT w;
        return Native.SystemParametersInfo(0x30 /*SPI_GETWORKAREA*/, 0, out w, 0) ? Rectangle.FromLTRB(w.Left, w.Top, w.Right, w.Bottom) : Rectangle.Empty;
    }

    private static bool Bounds(IntPtr window, out Rectangle at)
    {
        Native.RECT r;
        bool ok = Native.GetWindowRect(window, out r);
        at = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        return ok;
    }

    private static bool Move(IntPtr window, Rectangle to)
    {
        const int NoZOrder = 4, NoActivate = 0x10, Async = 0x4000;
        return Native.SetWindowPos(window, IntPtr.Zero, to.X, to.Y, to.Width, to.Height, NoZOrder | NoActivate | Async);
    }

    public static int Fit(Size before, int onlyProcess)
    {
        Rectangle work = WorkArea(), old = new Rectangle(Point.Empty, before);
        if (work.IsEmpty) return 0;
        int moved = 0;
        Native.EnumWindows(delegate(IntPtr window, IntPtr data)
        {
            int process;
            Native.GetWindowThreadProcessId(window, out process);
            if (onlyProcess != 0 && process != onlyProcess) return true;
            Rectangle now;
            if (!Captioned(window, 0) || !Bounds(window, out now)) return true;
            if (!now.IntersectsWith(old)) return true;  // it was out of sight before, so on purpose
            Rectangle to = Place(now, work, Frame(window), Sizable(window));
            if (to != now && Move(window, to)) ++moved;
            return true;
        }, IntPtr.Zero);
        return moved;
    }

    // Whether it is a program's window with a caption that shows, and is maximized (state: WS_MAXIMIZE) or neither that nor minimized (0).
    private static bool Captioned(IntPtr window, int state)
    {
        int style = Native.GetWindowLong(window, -16);
        if (!Native.IsWindowVisible(window) || (style & (Native.WS_CHILD | Native.WS_MINIMIZE | Native.WS_MAXIMIZE)) != state) return false;
        if ((style & Native.WS_CAPTION) != Native.WS_CAPTION) return false;
        return !Desktop(window) && !Class(window).StartsWith("Pnt", StringComparison.Ordinal);
    }

    private static string Class(IntPtr window)
    {
        StringBuilder name = new StringBuilder(128);
        Native.GetClassName(window, name, name.Capacity);
        return name.ToString();
    }

    public static bool Desktop(IntPtr window)  // or the taskbar
    {
        string cls = Class(window);
        return cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd";
    }

    private static bool Sizable(IntPtr window) { return (Native.GetWindowLong(window, -16) & Native.WS_THICKFRAME) != 0; }

    // A window that can be sized has a frame around its contents that cannot be seen, except at the top.
    private static int Frame(IntPtr window) { return Sizable(window) ? Native.GetSystemMetrics(32) + Native.GetSystemMetrics(92) : 0; }

    public static Rectangle Place(Rectangle now, Rectangle work, int frame, bool sizable)
    {
        Rectangle area = Rectangle.FromLTRB(work.Left - frame, work.Top, work.Right + frame, work.Bottom + frame);
        int width = sizable ? Math.Min(now.Width, area.Width) : now.Width, height = sizable ? Math.Min(now.Height, area.Height) : now.Height;
        return new Rectangle(Math.Max(area.Left, Math.Min(now.Left, area.Right - width)), Math.Max(area.Top, Math.Min(now.Top, area.Bottom - height)), width, height);
    }
}

static class Program
{
    private static Size Parse(string size)
    {
        string[] parts = size.Split('x');
        return new Size(int.Parse(parts[0]), int.Parse(parts[1]));
    }

    [STAThread]
    static int Main(string[] args)
    {
        Native.SetProcessDpiAwarenessContext(new IntPtr(-4));  // real pixels, for every window
        if (args.Length > 0 && args[0] == "--stop")
        {
            IntPtr there = Native.FindWindow(null, Keeper.Title);
            return there != IntPtr.Zero && Native.PostMessage(there, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero) ? 0 : 1;
        }
        if (args.Length > 1 && args[0] == "--screen-off")
        {
            IntPtr there = Native.FindWindow(null, Keeper.Title);
            if (there != IntPtr.Zero) return Native.PostMessage(there, Native.WM_SCREEN_OFF, new IntPtr(args[1] == "on" ? 1 : 0), IntPtr.Zero) ? 0 : 1;
            Settings.ScreenOff = args[1] == "on";
            return 0;
        }
        if (args.Length > 1 && args[0] == "--buttons")
        {
            IntPtr there = Native.FindWindow(null, Keeper.Title);
            if (there != IntPtr.Zero) return Native.PostMessage(there, Native.WM_BUTTONS, new IntPtr(args[1] == "on" ? 1 : 0), IntPtr.Zero) ? 0 : 1;
            Settings.Buttons = args[1] == "on";
            return 0;
        }
        if (args.Length > 1 && args[0] == "--top")
        {
            int pixels = 0;
            bool on = args[1] == "on" || int.TryParse(args[1], out pixels);
            IntPtr there = Native.FindWindow(null, Keeper.Title);
            if (there != IntPtr.Zero) return Native.PostMessage(there, Native.WM_TOP, new IntPtr(on ? 1 : 0), new IntPtr(pixels)) ? 0 : 1;
            Settings.TopFree = on;
            if (pixels > 0) Settings.Top = pixels;
            return 0;
        }
        if (args.Length > 1 && args[0] == "--once")
        {
            return Keeper.Fit(Parse(args[1]), args.Length > 2 ? int.Parse(args[2]) : 0);
        }
        Application.EnableVisualStyles();
        string asked = args.Length > 0 ? args[0] : "";
        if (asked == "--install" || asked == "--remove")
        {
            if (asked == "--install" && !Setup.Here) Setup.Install();
            if (asked == "--remove")
            {
                Setup.Remove();
                Native.MoveFileEx(Application.ExecutablePath, null, 4 /*MOVEFILE_DELAY_UNTIL_REBOOT*/);
            }
            return 0;
        }
        if (asked == "--uninstall")
        {
            const MessageBoxOptions arabic = MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;
            bool quiet = args.Length > 1 && args[1] == "--quiet";
            if (!quiet && MessageBox.Show("إزالة WindowKeeper وإعداداته؟", Setup.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, arabic) != DialogResult.Yes) return 1;
            Setup.Uninstall();
            return 0;
        }
        if (asked == "" && !Setup.Here)
        {
            Application.Run(new Installer());
            return 0;
        }
        bool first;
        using (new Mutex(true, Keeper.Single, out first))
        {
            if (!first)
            {
                Native.AllowSetForegroundWindow(-1);  // the one in the background shows its window for this one
                return Native.PostMessage(Native.FindWindow(null, Keeper.Title), Native.WM_SHOW_WINDOW, IntPtr.Zero, IntPtr.Zero) ? 0 : 1;
            }
            Keeper keeper = new Keeper();
            if (args.Length > 1 && args[0] == "--from") keeper.Screen = Parse(args[1]);
            Application.Run();
            GC.KeepAlive(keeper);
        }
        return 0;
    }
}
