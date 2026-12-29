// Keeps windows on the screen, also after the phone was turned, and below the camera, and lets Windows go on while the phone's
// screen is off.
// It runs inside Windows and changes nothing of PocketNT.
//
// At the camera there is a black bar as wide as the screen, above everything: programs begin below it, and what fills the screen
// is covered by it. A program's own buttons cannot be moved around the camera from outside. It can have the time and the date,
// at either side of the camera; then those in PocketNT's taskbar, which cannot be turned off, are covered with its colour. The
// network and the battery can be at the other side.
//
// Above the taskbar there are Android's three buttons: back (Alt+Left), home (the desktop) and the open windows (PocketNT's switcher).
// Beside them is one for PocketNT's own menu, with its keyboard and mouse: nothing can be added to that menu from inside Windows.
// They stay when a program fills the screen. An arrow beside them puts them away, for a video; then a handle at the edge brings them back.
// Where a program fills a screen that lies on its side, they go by themselves and come back after it. The screen is turned by PocketNT alone,
// where it is told to follow the phone: one more button shows how. PocketNT lets no program inside Windows make the phone vibrate, so that
// a press is felt; instead the button lights up, and a circle shows where a finger tapped.
//
// They can also take the taskbar's place, with a button for Start. The taskbar is not hidden then, as PocketNT 0.2.10 would show it
// again and again: it lies behind them, moved down as far as they are lower. If this program is ended by force, it is there at once.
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
//   WindowKeeper.exe --buttons on|off|PERCENT  whether the three buttons are there, and how large; as in its window
//   WindowKeeper.exe --buttons above|instead  above the taskbar, or in its place; as in its window
//   WindowKeeper.exe --clock on|off|right|left  whether the time and the date are in that bar, and where; as in its window
//   WindowKeeper.exe --signs on|off       whether the network and the battery are there; as in its window
//   WindowKeeper.exe --language ar|en     what its windows speak; as in its window
//   WindowKeeper.exe --back left|right    the side of home that back is on, with the open windows on the other; as in its window
//   WindowKeeper.exe --press on|off       whether a button lights up when it is pressed; as in its window
//   WindowKeeper.exe --sideways on|off    whether the buttons go away while a program fills a screen on its side; as in its window
//   WindowKeeper.exe --touch on|off       whether a circle shows where a finger tapped; as in its window
//   WindowKeeper.exe --turn on|off        whether there is a button for turning the screen, where that for the settings is otherwise
//   WindowKeeper.exe --ask on|off         whether the button for the menu offers PocketNT's and these settings, or opens that menu
//   WindowKeeper.exe --stop               ends the one in the background
// For tests, as if the screen had been that large before:
//   WindowKeeper.exe --from 3120x1440        stays in the background, too
//   WindowKeeper.exe --once 3120x1440 [pid]  acts once; the exit code says how many windows moved
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("WindowKeeper")]
[assembly: AssemblyProduct("WindowKeeper")]
[assembly: AssemblyDescription("Keeps windows on the phone's screen and below its camera")]
[assembly: AssemblyVersion("1.5.1.0")]
[assembly: AssemblyFileVersion("1.5.1.0")]

static class Native
{
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern bool MoveFileEx(string from, string to, int flags);
    public delegate bool EnumProc(IntPtr window, IntPtr data);
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    public struct WINDOWPLACEMENT { public int Length, Flags, Show, MinX, MinY, MaxX, MaxY; public RECT Normal; }
    [DllImport("user32")] public static extern bool GetWindowPlacement(IntPtr window, ref WINDOWPLACEMENT placement);
    [DllImport("user32")] public static extern bool SetWindowPlacement(IntPtr window, ref WINDOWPLACEMENT placement);
    [DllImport("user32")] public static extern bool IsWindow(IntPtr window);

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
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern int GetTimeFormatEx(string locale, int flags, IntPtr time, string format, StringBuilder text, int size);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern int GetDateFormatEx(string locale, int flags, IntPtr date, string format, StringBuilder text, int size, string calendar);
    [DllImport("gdi32")] public static extern int GetPixel(IntPtr dc, int x, int y);
    [DllImport("winmm")] public static extern bool PlaySound(IntPtr sound, IntPtr module, int flags);
    [DllImport("user32")] public static extern bool AllowSetForegroundWindow(int process);
    [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32")] public static extern IntPtr CreatePopupMenu();
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern bool AppendMenu(IntPtr menu, int flags, IntPtr id, string text);
    [DllImport("user32")] public static extern int TrackPopupMenu(IntPtr menu, int flags, int x, int y, int reserved, IntPtr window, IntPtr rect);
    [DllImport("user32")] public static extern bool DestroyMenu(IntPtr menu);
    [StructLayout(LayoutKind.Sequential)]
    public struct POWER { public byte Plugged, Flags, Percent, Saver; public int Left, Full; }
    [DllImport("kernel32")] public static extern bool GetSystemPowerStatus(out POWER power);
    [DllImport("iphlpapi")] public static extern int GetBestInterface(uint to, out int index);
    [DllImport("iphlpapi")] public static extern int GetIfEntry([In, Out] byte[] row);
    [StructLayout(LayoutKind.Sequential)]
    public struct RAWDEVICE { public short Page, Usage; public int Flags; public IntPtr Window; }
    [DllImport("user32")] public static extern bool RegisterRawInputDevices(ref RAWDEVICE device, int count, int size);
    [DllImport("user32")] public static extern int GetRawInputData(IntPtr input, int what, [Out] byte[] data, ref int size, int header);
    [DllImport("user32")] public static extern int GetMessageTime();
    [DllImport("user32")] public static extern int GetMessagePos();
    [StructLayout(LayoutKind.Sequential)]
    public struct BLEND { public byte Operation, Flags, Alpha, Format; }
    [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, ref POINT at, ref POINT size, IntPtr picture, ref POINT from, int key, ref BLEND blend, int flags);
    [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr like);
    [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr thing);
    [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr thing);

    public const int WM_INPUT = 0xFF, WM_TOUCH = 0x8008, WM_SIDEWAYS = 0x8009, WM_BACK = 0x800A, WM_PRESS = 0x800B, WM_TURN = 0x800C, WM_ASK = 0x800D;
    public const int WM_CLOSE = 0x10, WM_DISPLAYCHANGE = 0x7E, WM_SCREEN_OFF = 0x8001, WM_SHOW_WINDOW = 0x8002, WM_TOP = 0x8003, WM_BUTTONS = 0x8004, WM_CLOCK = 0x8005, WM_SIGNS = 0x8006, WM_LANGUAGE = 0x8007;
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

    public static bool Clock  // the time and the date in the bar at the camera
    {
        get { return Equals(Registry.GetValue(Key, "Clock", 0), 1); }
        set { Registry.SetValue(Key, "Clock", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool ClockLeft  // of the camera
    {
        get { return Equals(Registry.GetValue(Key, "ClockLeft", 0), 1); }
        set { Registry.SetValue(Key, "ClockLeft", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool Signs  // the network and the battery there
    {
        get { return Equals(Registry.GetValue(Key, "Signs", 0), 1); }
        set { Registry.SetValue(Key, "Signs", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool Instead  // the buttons in the taskbar's place, not above it
    {
        get { return Equals(Registry.GetValue(Key, "Instead", 0), 1); }
        set { Registry.SetValue(Key, "Instead", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool Sideways  // the buttons go away while a program fills a screen that lies on its side
    {
        get { return !Equals(Registry.GetValue(Key, "Sideways", 1), 0); }
        set { Registry.SetValue(Key, "Sideways", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool BackRight  // of home, where the open windows are otherwise
    {
        get { return Equals(Registry.GetValue(Key, "BackRight", 0), 1); }
        set { Registry.SetValue(Key, "BackRight", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool Press  // a button lights up when it is pressed
    {
        get { return !Equals(Registry.GetValue(Key, "Press", 1), 0); }
        set { Registry.SetValue(Key, "Press", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool TurnButton
    {
        get { return !Equals(Registry.GetValue(Key, "TurnButton", 1), 0); }
        set { Registry.SetValue(Key, "TurnButton", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool Ask  // which settings, at the button for the menu
    {
        get { return !Equals(Registry.GetValue(Key, "Ask", 1), 0); }
        set { Registry.SetValue(Key, "Ask", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool Touch  // a circle where a finger tapped
    {
        get { return !Equals(Registry.GetValue(Key, "Touch", 1), 0); }
        set { Registry.SetValue(Key, "Touch", value ? 1 : 0, RegistryValueKind.DWord); }
    }

    public static bool? English  // what the windows speak; nothing if it was never said
    {
        get
        {
            string there = Registry.GetValue(Key, "Language", null) as string;
            return there == null ? (bool?)null : there == "en";
        }
        set { Registry.SetValue(Key, "Language", value == true ? "en" : "ar"); }
    }

    // In percent of their usual row above the taskbar, or of the taskbar in its place: each has a size of its own.
    public static int ButtonSize(bool instead)
    {
        object there = Registry.GetValue(Key, instead ? "InsteadSize" : "ButtonSize", null);
        return there is int ? InSize((int)there) : 100;
    }
    public static void SetButtonSize(bool instead, int percent) { Registry.SetValue(Key, instead ? "InsteadSize" : "ButtonSize", InSize(percent), RegistryValueKind.DWord); }
    public static int InSize(int percent) { return Math.Max(60, Math.Min(200, percent)); }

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

    // What the work area has from here, for the next start: Android may end this program before it can give it back.
    public static int TakenTop { get { return Taken("TakenTop"); } set { Registry.SetValue(Key, "TakenTop", value, RegistryValueKind.DWord); } }
    public static int TakenBottom { get { return Taken("TakenBottom"); } set { Registry.SetValue(Key, "TakenBottom", value, RegistryValueKind.DWord); } }
    private static int Taken(string name)
    {
        object there = Registry.GetValue(Key, name, null);
        return there is int ? (int)there : 0;
    }

    public static void Forget() { Registry.CurrentUser.DeleteSubKeyTree(@"Software\WindowKeeper", false); }
}

// Arabic or English: as chosen in the window or the setup. Before that it is as in Windows, but Arabic where a version is that knew
// nothing else.
static class Words
{
    public static bool English = Settings.English ?? (Setup.Installed == null && System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "ar");

    public static string Of(string arabic, string english) { return English ? english : arabic; }
    public static string Other { get { return English ? "العربية" : "English"; } }  // in its own words, for who cannot read these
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
        Settings.English = Words.English;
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
    private readonly int width;

    protected Dialog(string title, int width, int height)
    {
        AutoScaleMode = AutoScaleMode.None;  // it takes a label's size times the scale twice
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96;
        this.width = width;
        ClientSize = new Size((int)(width * scale), (int)(height * scale));
        Text = title;
        Font = new Font("Segoe UI", 11);
        RightToLeft = Words.English ? RightToLeft.No : RightToLeft.Yes;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    }

    // The places are those for Arabic; in English what is at the right goes to the left.
    protected void Put(Control c, string text, int x, int y, int width, int height)
    {
        c.Text = text;
        c.RightToLeft = Words.English ? RightToLeft.No : RightToLeft.Yes;
        if (Words.English) x = this.width - x - width;
        c.SetBounds((int)(x * scale), (int)(y * scale), (int)(width * scale), (int)(height * scale));
        Controls.Add(c);
    }
}

sealed class Installer : Dialog
{
    private readonly Label what = new Label();
    private readonly Button go = new Button(), cancel = new Button(), other = new Button();
    private readonly string there = Setup.Installed;
    private bool turning;  // it shows how to turn the desktop

    public Installer() : base(Setup.Name + " " + Setup.Version, 360, 278)
    {
        Ask();
        AcceptButton = go;
        CancelButton = cancel;
        cancel.Click += delegate { Close(); };
        other.Click += delegate
        {
            Words.English = !Words.English;
            Ask();
        };
        go.Click += delegate
        {
            if (turning)
            {
                PocketNT.ShowMenu();
                return;
            }
            go.Enabled = cancel.Enabled = other.Enabled = false;
            Update();
            try
            {
                Setup.Install();
                Done(there == null ? Words.Of("تم التثبيت", "Installed") : Words.Of("تم التحديث", "Updated"), Keeper.Now());
            }
            catch (Exception e)
            {
                what.Text = Words.Of("ما كمل التثبيت:\n", "The setup did not finish:\n") + e.Message;
                Only(Words.Of("تم", "Close"));
            }
        };
    }

    private void Ask()
    {
        Put(what, !PocketNT.Here
            ? Words.Of("هذا البرنامج للويندوز اللي يشتغل على الجوال داخل PocketNT، وما لقيته على هذا الجهاز.",
                "This program is for Windows running on a phone in PocketNT, which was not found on this device.")
            : there == null
            ? Words.Of("يقفل مكان الكاميرا بخط أسود، ويضيف أزرار الرجوع والرئيسية والبرامج المفتوحة، ويرجّع النوافذ داخل الشاشة.\n\nيفتح تلقائياً مع ويندوز.",
                "Closes the camera's place with a black bar, adds buttons for Back, Home and the open windows, and keeps windows on the screen.\n\nIt starts with Windows.")
            : Words.Of("النسخة المثبّتة: " + there + "\nالنسخة الجديدة: " + Setup.Version + "\n\nإعداداتكم تبقى مثل ما هي.",
                "Installed version: " + there + "\nNew version: " + Setup.Version + "\n\nYour settings stay as they are."), 20, 16, 320, 146);
        Put(go, there == null ? Words.Of("تثبيت", "Install") : Words.Of("تحديث", "Update"), 190, 168, 150, 42);
        Put(cancel, Words.Of("إلغاء", "Cancel"), 20, 168, 150, 42);
        Put(other, Words.Other, 20, 220, 320, 42);
        if (!PocketNT.Here) Only(Words.Of("إغلاق", "Close"));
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
        other.Visible = false;  // from here it is in the settings
        if (screen.Width <= screen.Height)
        {
            what.Text = done + Words.Of("، والبرنامج شغال الحين.\n\nإعداداته من الترس في صف الأزرار، أو من اختصار WindowKeeper على سطح المكتب.",
                ". WindowKeeper is running now.\n\nIts settings open from the gear in the row of buttons, or from the WindowKeeper shortcut on the desktop.");
            Only(Words.Of("تم", "Done"));
            return;
        }
        what.Text = done + Words.Of(". باقي توقيف الشاشة على مقاس جوالكم:\nافتحوا القائمة، ثم «العرض»، ومن «اتجاه سطح المكتب» اختاروا «عمودي»، ثم «تطبيق».",
            ". Now make the desktop fit your phone held upright:\nopen the menu, then Display. Under \"How the desktop lies\" choose Portrait, then Apply.");
        Only(Words.Of("بعدين", "Later"));
        turning = go.Visible = go.Enabled = true;
        go.Text = Words.Of("فتح القائمة", "Open the menu");
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == Native.WM_DISPLAYCHANGE && turning && Keeper.Now().Width < Keeper.Now().Height) Done(Words.Of("تم", "Done"), Keeper.Now());
    }
}

// How to have the desktop turn with the phone, or stay as it is: PocketNT does that, and only its own menu can tell it to. A program in a window
// of its own is an app of Android's for that, with Android's own lock.
sealed class Turning : Dialog
{
    public Turning() : base(Words.Of("قلب الشاشة وقفلها", "Turn or lock the screen"), 360, 384)
    {
        Label what = new Label();
        Button go = new Button(), close = new Button();
        Put(what, Words.Of("افتحوا القائمة، ثم «العرض»، واختاروا من «اتجاه سطح المكتب»، ثم «تطبيق»:\n\n«حسب وضعية الهاتف»: تنقلب مع الجوال.\n\n«أفقي»: قفل بالعرض، وما تنقلب لو وقّفتوا الجوال.\n\n«عمودي»: قفل بالطول.\n\nأو لبرنامج واحد، مثل فيديو: افتحوه، ومن القائمة اختاروا «نافذة مستقلة». وقفل أندرويد يمشي عليها.",
            "Open the menu, then Display. Choose under \"How the desktop lies\", then Apply:\n\n\"As the phone is held\": it turns with the phone.\n\n\"Landscape\": locked on its side, also when you hold the phone upright.\n\n\"Portrait\": locked upright.\n\nOr for one program, such as a video: open it and choose \"Window of its own\" in the menu. Android's own lock works for that."), 20, 14, 320, 304);
        Put(go, Words.Of("فتح القائمة", "Open the menu"), 190, 326, 150, 42);
        Put(close, Words.Of("إغلاق", "Close"), 20, 326, 150, 42);
        go.Click += delegate { PocketNT.ShowMenu(); };
        close.Click += delegate { Close(); };
        AcceptButton = go;
        CancelButton = close;
    }
}

sealed class Panel : Dialog
{
    private readonly Keeper keeper;
    private readonly CheckBox turnBox = new CheckBox(), askBox = new CheckBox(), pressBox = new CheckBox(), sidewaysBox = new CheckBox(), touchBox = new CheckBox();
    private readonly CheckBox screenOffBox = new CheckBox(), topBox = new CheckBox(), clockBox = new CheckBox(), signsBox = new CheckBox(), buttonsBox = new CheckBox();
    // Not checked by a click but by what the keeper does then; those of one window would otherwise all be one choice.
    private readonly RadioButton right = Choice(), left = Choice(), above = Choice(), instead = Choice(), backLeft = Choice(), backRight = Choice();
    private readonly Button lower = new Button(), higher = new Button(), larger = new Button(), smaller = new Button();
    private readonly Label amount = new Label(), size = new Label();

    private static RadioButton Choice() { return new RadioButton { AutoCheck = false }; }

    public Panel(Keeper keeper) : base(Setup.Name, 360, 818)
    {
        this.keeper = keeper;
        Label about = new Label();
        Button close = new Button(), stop = new Button(), other = new Button(), turn = new Button();
        Put(topBox, Words.Of("قفل مكان الكاميرا بخط أسود", "Black bar at the camera"), 20, 12, 320, 36);
        Put(lower, Words.Of("أعرض", "Taller"), 240, 50, 100, 42);
        Put(amount, "", 130, 50, 100, 42);
        Put(higher, Words.Of("أنحف", "Shorter"), 20, 50, 100, 42);
        Put(clockBox, Words.Of("الساعة والتاريخ في الخط الأسود", "Time and date in the black bar"), 20, 100, 320, 36);
        // These two stay on the side that they are about.
        Put(right, Words.Of("يمين الكاميرا", "Right of it"), Words.English ? 34 : 180, 136, 136, 36);
        Put(left, Words.Of("يسار الكاميرا", "Left of it"), Words.English ? 180 : 34, 136, 136, 36);
        Put(signsBox, Words.Of("الواي فاي والبطارية جنبها", "Wi-Fi and battery beside them"), 20, 176, 320, 36);
        Put(buttonsBox, Words.Of("أزرار الرجوع والرئيسية والبرامج", "Back, Home and Recents buttons"), 20, 220, 320, 36);
        Put(above, Words.Of("فوق الشريط", "Above taskbar"), 180, 256, 136, 36);
        Put(instead, Words.Of("بدل الشريط", "Instead of it"), 34, 256, 136, 36);
        Put(larger, Words.Of("أكبر", "Larger"), 240, 298, 100, 42);
        Put(size, "", 130, 298, 100, 42);
        Put(smaller, Words.Of("أصغر", "Smaller"), 20, 298, 100, 42);
        Put(backRight, Words.Of("الرجوع يمين", "Back at right"), Words.English ? 34 : 180, 344, 136, 36);
        Put(backLeft, Words.Of("الرجوع يسار", "Back at left"), Words.English ? 180 : 34, 344, 136, 36);
        Put(pressBox, Words.Of("تأثير عند ضغط الأزرار", "Buttons light up when pressed"), 20, 384, 320, 36);
        Put(turnBox, Words.Of("زر قلب الشاشة", "Button to turn the screen"), 20, 424, 320, 36);
        Put(askBox, Words.Of("زر القائمة يعطي خيارين", "Menu button offers both settings"), 20, 464, 320, 36);
        Put(sidewaysBox, Words.Of("إخفاء الأزرار مع الفيديو بالعرض", "Hide buttons for sideways video"), 20, 504, 320, 36);
        Put(touchBox, Words.Of("دائرة مكان كل لمسة", "Circle where you tap"), 20, 544, 320, 36);
        Put(screenOffBox, Words.Of("متابعة العمل والشاشة مطفأة", "Keep working with the screen off"), 20, 588, 320, 36);
        Put(about, Words.Of("يستهلك البطارية أكثر. أوقفوه إذا ما عندكم شغل يكمّل والشاشة مطفأة.", "Uses more battery. Turn it off when nothing has to go on while the screen is off."), 20, 628, 320, 68);
        Put(turn, Words.Of("قلب الشاشة", "Turn the screen"), 190, 706, 150, 42);
        Put(other, Words.Other, 20, 706, 150, 42);
        Put(close, Words.Of("تم", "Done"), 210, 758, 130, 42);
        Put(stop, Words.Of("إيقاف البرنامج", "Stop WindowKeeper"), 20, 758, 180, 42);
        turn.Enabled = PocketNT.Here;
        amount.TextAlign = size.TextAlign = ContentAlignment.MiddleCenter;
        about.ForeColor = SystemColors.GrayText;
        Match();
        topBox.CheckedChanged += delegate { keeper.SetTop(topBox.Checked, keeper.Top); };
        lower.Click += delegate { keeper.SetTop(true, keeper.Top + 10); };
        higher.Click += delegate { keeper.SetTop(true, keeper.Top - 10); };
        clockBox.CheckedChanged += delegate { keeper.SetClock(clockBox.Checked, keeper.ClockLeft); };
        right.Click += delegate { keeper.SetClock(keeper.ClockOn, false); };
        left.Click += delegate { keeper.SetClock(keeper.ClockOn, true); };
        signsBox.CheckedChanged += delegate { keeper.SetSigns(signsBox.Checked); };
        buttonsBox.CheckedChanged += delegate { keeper.SetButtons(buttonsBox.Checked, keeper.ButtonSize); };
        above.Click += delegate { keeper.SetInstead(false); };
        instead.Click += delegate { keeper.SetInstead(true); };
        larger.Click += delegate { keeper.SetButtons(true, keeper.ButtonSize + 10); };
        smaller.Click += delegate { keeper.SetButtons(true, keeper.ButtonSize - 10); };
        backLeft.Click += delegate { keeper.SetBack(false); };
        backRight.Click += delegate { keeper.SetBack(true); };
        pressBox.CheckedChanged += delegate { keeper.SetPress(pressBox.Checked); };
        sidewaysBox.CheckedChanged += delegate { keeper.SetSideways(sidewaysBox.Checked); };
        touchBox.CheckedChanged += delegate { keeper.SetTouch(touchBox.Checked); };
        turnBox.CheckedChanged += delegate { keeper.SetTurnButton(turnBox.Checked); };
        askBox.CheckedChanged += delegate { keeper.SetAsk(askBox.Checked); };
        turn.Click += delegate { keeper.ShowTurning(); };
        screenOffBox.CheckedChanged += delegate { keeper.SetScreenOff(screenOffBox.Checked); };
        close.Click += delegate { Close(); };
        stop.Click += delegate { keeper.End(); };
        other.Click += delegate { Native.PostMessage(keeper.Handle, Native.WM_LANGUAGE, new IntPtr(Words.English ? 0 : 1), IntPtr.Zero); };  // this window goes then
        AcceptButton = CancelButton = close;
        // On its side the screen may be too low for all of it.
        int room = Keeper.WorkArea().Height - SizeFromClientSize(Size.Empty).Height;  // not by Height: Windows Forms cuts that to the screen's
        if (ClientSize.Height <= room) return;
        AutoScroll = true;
        AutoScrollMargin = new Size(0, close.Height / 3);
        ClientSize = new Size(ClientSize.Width + SystemInformation.VerticalScrollBarWidth, room);
    }

    public void Match()  // to what the keeper does
    {
        topBox.Checked = lower.Enabled = higher.Enabled = keeper.TopFree;
        amount.Text = keeper.Top.ToString();
        clockBox.Enabled = signsBox.Enabled = keeper.TopFree || (keeper.ButtonsOn && keeper.Instead);
        clockBox.Checked = keeper.ClockOn;
        signsBox.Checked = keeper.SignsOn;
        right.Enabled = left.Enabled = keeper.TopFree && (keeper.ClockOn || keeper.SignsOn);
        left.Checked = keeper.ClockLeft;
        right.Checked = !keeper.ClockLeft;
        buttonsBox.Checked = larger.Enabled = smaller.Enabled = above.Enabled = instead.Enabled = sidewaysBox.Enabled = pressBox.Enabled = backLeft.Enabled = backRight.Enabled = keeper.ButtonsOn;
        backRight.Checked = keeper.BackRight;
        backLeft.Checked = !keeper.BackRight;
        pressBox.Checked = keeper.PressOn;
        turnBox.Enabled = askBox.Enabled = keeper.ButtonsOn && PocketNT.Here;
        turnBox.Checked = keeper.TurnButton;
        askBox.Checked = keeper.AskOn;
        sidewaysBox.Checked = keeper.Sideways;
        touchBox.Checked = keeper.TouchOn;
        instead.Checked = keeper.Instead;
        above.Checked = !keeper.Instead;
        size.Text = keeper.ButtonSize + "%";
        screenOffBox.Checked = keeper.ScreenOff;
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

// A bar above the programs that never becomes the window in front.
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

// The time and the date as in the taskbar, and the network and the battery, of which PocketNT tells Windows. How strong the Wi-Fi is
// it does not tell.
static class Status
{
    private const int Wifi = 1, Mobile = 2;
    private static string time = "", date = "";
    private static int network, battery = -1;  // in percent, if it is known
    private static bool charging;

    public static bool Look(bool alsoNetwork)  // whether something changed
    {
        string before = time + date + network + " " + battery + charging;
        StringBuilder text = new StringBuilder(80);
        Native.GetTimeFormatEx(null, 2 /*TIME_NOSECONDS*/, IntPtr.Zero, null, text, text.Capacity);
        time = text.ToString();
        Native.GetDateFormatEx(null, 1 /*DATE_SHORTDATE*/, IntPtr.Zero, null, text, text.Capacity, null);
        date = text.ToString();
        Native.POWER power;
        bool known = Native.GetSystemPowerStatus(out power) && power.Percent <= 100;
        battery = known ? power.Percent : -1;
        charging = known && power.Plugged == 1;
        if (alsoNetwork) network = Network();
        return before != time + date + network + " " + battery + charging;
    }

    private static int Network()
    {
        // The interface that the way out goes through. To ask for all of them takes PocketNT some 20 ms, and this less than one.
        int index;
        if (Native.GetBestInterface(0x08080808, out index) == 0)  // nothing is sent there
        {
            byte[] row = new byte[860];  // MIB_IFROW
            BitConverter.GetBytes(index).CopyTo(row, 512);
            int type = Native.GetIfEntry(row) == 0 ? BitConverter.ToInt32(row, 516) : 0;
            if (type == (int)NetworkInterfaceType.Wireless80211) return Wifi;
            if (type == (int)NetworkInterfaceType.Wwanpp || type == (int)NetworkInterfaceType.Wwanpp2) return Mobile;
        }
        bool mobile = false;
        try
        {
            foreach (NetworkInterface i in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (i.OperationalStatus != OperationalStatus.Up) continue;
                if (i.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 && i.GetIPProperties().GatewayAddresses.Count > 0) return Wifi;
                mobile |= i.NetworkInterfaceType == NetworkInterfaceType.Wwanpp || i.NetworkInterfaceType == NetworkInterfaceType.Wwanpp2;
            }
        }
        catch (NetworkInformationException) { }
        return mobile ? Mobile : 0;
    }

    // At the left or the right end of the room, smaller if it would not fit.
    public static void Draw(Graphics g, RectangleF room, bool right, bool clock, bool signs, float size, Color strong, Color faint)
    {
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float middle = room.Top + room.Height / 2, all;
        while ((all = Run(g, 0, middle, clock, signs, size, strong, faint, false)) > room.Width && size > 8) size *= 0.9f;
        Run(g, right ? room.Right - all : room.Left, middle, clock, signs, size, strong, faint, true);
    }

    private static float Run(Graphics g, float from, float middle, bool clock, bool signs, float size, Color strong, Color faint, bool paint)  // its width
    {
        float x = from;
        using (Font bold = new Font("Segoe UI Semibold", size, GraphicsUnit.Pixel))
        using (Font plain = new Font("Segoe UI", size, GraphicsUnit.Pixel))
        using (StringFormat tight = new StringFormat(StringFormat.GenericTypographic))
        using (Brush first = new SolidBrush(strong))
        using (Brush second = new SolidBrush(faint))
        {
            float y = middle - bold.GetHeight(g) / 2;
            if (signs)
            {
                if (paint) DrawNetwork(g, x, middle, size, strong, faint);
                x += size * 1.2f;
                if (battery >= 0)
                {
                    x += size * 0.5f;
                    if (paint) DrawBattery(g, x, middle, size, strong, faint);
                    x += size * (charging ? 2.2f : 1.7f);
                    string percent = battery + "%";
                    if (paint) g.DrawString(percent, plain, first, x, y, tight);
                    x += g.MeasureString(percent, plain, PointF.Empty, tight).Width;
                }
                if (clock) x += size;
            }
            if (clock)
            {
                if (paint) g.DrawString(time, bold, first, x, y, tight);
                x += g.MeasureString(time, bold, PointF.Empty, tight).Width + size * 0.6f;
                if (paint) g.DrawString(date, plain, second, x, y, tight);
                x += g.MeasureString(date, plain, PointF.Empty, tight).Width;
            }
        }
        return x - from;
    }

    private static void DrawNetwork(Graphics g, float x, float middle, float size, Color strong, Color faint)
    {
        float low = middle + size * 0.4f, centre = x + size * 0.6f;
        using (Brush fill = new SolidBrush(strong))
        using (Pen pen = new Pen(network == 0 ? faint : strong, size * 0.12f))
        using (Pen slash = new Pen(strong, size * 0.1f))
        {
            if (network == Mobile)
            {
                for (int i = 0; i < 4; ++i) g.FillRectangle(fill, x + size * (0.08f + 0.28f * i), low - size * (0.25f + 0.2f * i), size * 0.19f, size * (0.25f + 0.2f * i));
                return;
            }
            pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
            using (Brush dot = new SolidBrush(pen.Color)) g.FillEllipse(dot, centre - size * 0.13f, low - size * 0.21f, size * 0.26f, size * 0.26f);
            for (int i = 1; i < 3; ++i)
            {
                float r = size * (0.08f + 0.26f * i);
                g.DrawArc(pen, centre - r, low - size * 0.08f - r, 2 * r, 2 * r, 225, 90);
            }
            if (network == 0) g.DrawLine(slash, x + size * 0.15f, middle - size * 0.4f, x + size * 1.05f, middle + size * 0.45f);
        }
    }

    private static void DrawBattery(Graphics g, float x, float middle, float size, Color strong, Color faint)
    {
        float line = size * 0.09f, wide = size * 1.25f, high = size * 0.66f, inner = wide - 4 * line;
        Color level = charging ? Color.FromArgb(72, 190, 110) : battery <= 15 ? Color.FromArgb(232, 72, 72) : strong;
        using (Pen pen = new Pen(faint, line))
        using (Brush tip = new SolidBrush(faint))
        using (Brush fill = new SolidBrush(level))
        using (Brush bolt = new SolidBrush(strong))
        {
            g.DrawRectangle(pen, x + line / 2, middle - high / 2, wide - line, high);
            g.FillRectangle(tip, x + wide, middle - high * 0.2f, size * 0.12f, high * 0.4f);
            g.FillRectangle(fill, x + 2 * line, middle - high / 2 + 1.5f * line, Math.Max(line, inner * battery / 100), high - 3 * line);
            if (!charging) return;
            float a = x + size * 1.55f, b = middle - size * 0.42f, w = size * 0.46f, h = size * 0.84f;
            g.FillPolygon(bolt, new PointF[]
            {
                new PointF(a + w * 0.62f, b), new PointF(a, b + h * 0.58f), new PointF(a + w * 0.44f, b + h * 0.58f),
                new PointF(a + w * 0.34f, b + h), new PointF(a + w, b + h * 0.4f), new PointF(a + w * 0.56f, b + h * 0.4f),
            });
        }
    }
}

// The one at the camera, with the time and the date and the signs if they are asked for.
sealed class TopBar : Bar
{
    private readonly Action settings;
    private bool clock, left, signs, pressed;

    public TopBar(Action settings) : base("WindowKeeper bar")
    {
        this.settings = settings;
        DoubleBuffered = ResizeRedraw = true;
    }

    public void Shows(bool clock, bool left, bool signs)
    {
        if (clock == this.clock && left == this.left && signs == this.signs) return;
        this.clock = clock;
        this.left = left;
        this.signs = signs;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Color faint = Color.FromArgb(190, 190, 190);
        float size = Math.Min(Height * 0.5f, 13 * g.DpiX / 96), edge = Height * 0.7f, room = Width / 2f - Height - edge;  // the screen's corners are round
        RectangleF atLeft = new RectangleF(edge, 0, room, Height), atRight = new RectangleF(Width - edge - room, 0, room, Height);
        if (clock) Status.Draw(g, left ? atLeft : atRight, !left, true, false, size, Color.White, faint);
        if (signs) Status.Draw(g, left ? atRight : atLeft, left, false, true, size, Color.White, faint);
    }

    private bool On(Point p) { return ClientRectangle.Contains(p) && (p.X < Width / 2 == left ? clock : signs); }

    protected override void OnMouseDown(MouseEventArgs e) { pressed = On(e.Location); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (pressed && On(e.Location)) settings();
        pressed = false;
    }
}
// Over the time and the date in PocketNT's taskbar, when they are at the camera. A tap does what it does there: it opens the messages.
sealed class Cap : Bar
{
    private Rectangle taskbar;

    public Cap() : base("WindowKeeper cap") { }

    private static int Dip(int size, float dpi) { return (int)Math.Round(size * dpi / 96); }

    public void Place(Rectangle taskbar, Color color)
    {
        if (taskbar.IsEmpty)
        {
            Cover(Rectangle.Empty);
            return;
        }
        BackColor = color;
        if (Visible && taskbar == this.taskbar)
        {
            Raise();
            return;
        }
        // Only where the line between the clock and the corner is as this knows it, so that nothing else is ever covered.
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
        {
            int corner = Dip(10, g.DpiX), line = taskbar.Right - corner, middle = taskbar.Top + taskbar.Height / 2, bar = ColorTranslator.ToWin32(color);
            IntPtr dc = g.GetHdc();
            bool there = Native.GetPixel(dc, line, middle) != bar && Native.GetPixel(dc, line - 1, middle) == bar && Native.GetPixel(dc, line + 1, middle) == bar;
            g.ReleaseHdc(dc);
            this.taskbar = taskbar;
            // The taskbar's own upper line stays, and the dot for new messages beside the clock.
            Cover(there ? Rectangle.FromLTRB(line - Dip(88, g.DpiX), taskbar.Top + 1, line - Dip(9, g.DpiX), taskbar.Bottom) : Rectangle.Empty);
        }
        Raise();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) Buttons.Keys(0x5B /*VK_LWIN*/, 'N');
    }
}

// How strong the sign of a press still is. PocketNT tells Windows of a finger's tap when it is over, and as down and up at once: what only looks
// pressed until the button comes up is never seen. So this begins with the tap, stays for a moment, and fades.
sealed class Fading
{
    private const int Stays = 120, Goes = 280;  // milliseconds
    private readonly System.Diagnostics.Stopwatch since = new System.Diagnostics.Stopwatch();
    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

    public Fading(Action step)
    {
        timer.Interval = 30;
        timer.Tick += delegate
        {
            if (Strength == 0) timer.Stop();
            step();
        };
    }

    public float Strength { get { return since.IsRunning ? Math.Max(0, Math.Min(1, 1 - (since.ElapsedMilliseconds - Stays) / (float)Goes)) : 0; } }

    public void Begin()
    {
        since.Restart();
        timer.Start();
    }

    public void End()
    {
        timer.Dispose();
    }
}

// The circle where a finger tapped. Every tap goes through it to what is below.
sealed class Touch : Bar
{
    private readonly Fading fading;
    private IntPtr dc, picture, before;
    private Native.POINT at, size;

    public Touch() : base("WindowKeeper touch")
    {
        fading = new Fading(Look);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ExStyle |= 0x80000 /*WS_EX_LAYERED*/ | 0x20 /*WS_EX_TRANSPARENT*/;
            return p;
        }
    }

    // Seen on what is light and on what is dark.
    private void Draw()
    {
        using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero)) size.X = size.Y = (int)(54 * screen.DpiX / 96);
        using (Bitmap b = new Bitmap(size.X, size.Y, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
        {
            float line = size.X / 22f, edge = line * 1.5f, wide = size.X - 2 * edge;
            using (Graphics g = Graphics.FromImage(b))
            using (Brush inside = new SolidBrush(Color.FromArgb(110, 0, 120, 215)))
            using (Pen dark = new Pen(Color.FromArgb(120, 0, 50, 100), line * 2))
            using (Pen light = new Pen(Color.FromArgb(235, 255, 255, 255), line))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillEllipse(inside, edge, edge, wide, wide);
                g.DrawEllipse(dark, edge, edge, wide, wide);
                g.DrawEllipse(light, edge, edge, wide, wide);
            }
            picture = b.GetHbitmap(Color.FromArgb(0));
        }
        dc = Native.CreateCompatibleDC(IntPtr.Zero);
        before = Native.SelectObject(dc, picture);
    }

    public void Tap(Point p)
    {
        if (dc == IntPtr.Zero) Draw();
        at = new Native.POINT { X = p.X - size.X / 2, Y = p.Y - size.Y / 2 };
        fading.Begin();
        Cover(new Rectangle(at.X, at.Y, size.X, size.Y));
        Look();
        Raise();
    }

    private void Look()
    {
        float strength = fading.Strength;
        if (strength == 0)
        {
            Hide();
            return;
        }
        Native.POINT from = new Native.POINT();
        Native.BLEND blend = new Native.BLEND { Alpha = (byte)(255 * strength), Format = 1 /*AC_SRC_ALPHA*/ };
        Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref at, ref size, dc, ref from, 0, ref blend, 2 /*ULW_ALPHA*/);
    }

    protected override void Dispose(bool all)
    {
        if (all) fading.End();
        if (dc != IntPtr.Zero)
        {
            Native.SelectObject(dc, before);
            Native.DeleteDC(dc);
            Native.DeleteObject(picture);
            dc = IntPtr.Zero;
        }
        base.Dispose(all);
    }
}

// Back, home and the open windows. What they do are keys, so it happens to the window in front.
sealed class Buttons : Bar
{
    private readonly Fading fading;
    private int tapped = -1;  // the one that shows it
    private const int Escape = 0x1B, Tab = 9, Left_ = 0x25, Alt = 0x12, Win = 0x5B, Control_ = 0x11, Shift_ = 0x10, Arrow = 3, Menu_ = 4, Gear = 5, Start = 6, Info = 7, Turn = 8;
    private readonly Action changed, settings, turning;
    private Color line, sign, faint, strong, accent;
    private int pressed = -1;
    private bool? light;
    private bool instead, clock, signs;  // the last two only where there is no bar at the camera for them
    private bool backRight, lights, turns, asks;
    public bool Away { get; private set; }  // only the handle is there
    public bool Aside { get; private set; }  // that is so for a program with the whole screen, and only as long as it has that

    public Buttons(Action changed, Action settings, Action turning) : base("WindowKeeper buttons")
    {
        this.turning = turning;
        this.changed = changed;
        this.settings = settings;
        DoubleBuffered = ResizeRedraw = true;
        fading = new Fading(DrawTapped);
        MatchTheme();
    }

    protected override void Dispose(bool all)
    {
        if (all) fading.End();
        base.Dispose(all);
    }

    // With the lower edge of what they are for; row is their height, handle that of the handle, which is as large with any of them.
    public void Place(int width, int bottom, int row, int handle)
    {
        MatchTheme();
        if (row == 0) Cover(Rectangle.Empty);
        else if (Away) Cover(new Rectangle((width - 5 * handle) / 2, bottom - handle, 5 * handle, handle));
        else Cover(new Rectangle(0, bottom - row, width, row));
    }

    public void Shows(bool instead, bool clock, bool signs)
    {
        if (instead == this.instead && clock == this.clock && signs == this.signs) return;
        this.instead = instead;
        this.clock = clock;
        this.signs = signs;
        Invalidate();
    }

    public void Does(bool backRight, bool lights, bool turns, bool asks)
    {
        if (backRight == this.backRight && lights == this.lights && turns == this.turns && asks == this.asks) return;
        this.turns = turns && PocketNT.Here;
        this.asks = asks;
        this.backRight = backRight;
        this.lights = lights;
        Invalidate();
    }

    public void MatchTheme()  // as PocketNT's taskbar
    {
        bool now = Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\PocketNT\Shell", "Theme", null), "light");
        if (now == light) return;
        light = now;
        BackColor = now ? Color.FromArgb(243, 243, 243) : Color.FromArgb(28, 28, 28);
        line = now ? Color.FromArgb(200, 200, 200) : Color.FromArgb(66, 66, 66);
        strong = now ? Color.FromArgb(140, 198, 250) : Color.FromArgb(0, 103, 192);
        sign = now ? Color.FromArgb(27, 27, 27) : Color.FromArgb(242, 242, 242);
        faint = now ? Color.FromArgb(96, 96, 96) : Color.FromArgb(160, 160, 160);
        accent = now ? Color.FromArgb(0, 103, 192) : Color.FromArgb(76, 194, 255);
        Invalidate();
    }

    private void PutAway(bool away)
    {
        Away = away;
        Aside = false;
        changed();
        Invalidate();
    }

    // Once when a program begins to fill the screen, and once when it no longer does: in between the handle brings them back as ever.
    private bool filled;
    public void StepAside(bool fills)
    {
        if (fills == filled) return;
        filled = fills;
        if (fills ? Away : !Aside) return;
        Away = Aside = fills;
        Invalidate();
    }

    private void Tapped(int button)
    {
        if (!lights) return;
        if (tapped >= 0) DrawTapped();  // that one shows it no longer
        tapped = button;
        fading.Begin();
        DrawTapped();
        Update();  // before what the button does, which may take a moment
    }

    private void DrawTapped()
    {
        if (tapped < 0) return;
        if (Away || tapped == Info) Invalidate();
        else Invalidate(new Rectangle((int)Middle(tapped) - Height, 0, 2 * Height, Height));
    }

    private Color Shade(Color from, Color to, float part)
    {
        return Color.FromArgb((int)(from.R + (to.R - from.R) * part), (int)(from.G + (to.G - from.G) * part), (int)(from.B + (to.B - from.B) * part));
    }

    // Home is in the middle, with back and the open windows beside it. Turning, or else the settings, and the arrow are at the right end; at the left
    // one is Start, if they are in the taskbar's place, and the menu, with an arrow where it offers these settings, too.
    private int Side { get { return Math.Min(instead ? Height : Height * 5 / 4, Width / 8); } }
    private float Third { get { return Math.Min((Width - 4 * Side) / 3f, 5 * Height); } }
    private float Middle(int button)
    {
        if (button == Arrow) return Width - Side / 2f;
        if (button == Gear || button == Turn) return Width - Side * 1.5f;
        if (button == Start) return Side / 2f;
        if (button == Menu_) return instead ? Side * 1.5f : Side / 2f;
        return Width / 2f + (backRight ? 1 - button : button - 1) * Third;
    }

    private RectangleF InfoRoom  // empty if there is not enough
    {
        get
        {
            float from = Width / 2f + Third + Height, to = Width - 2 * Side - Height * 0.1f;
            return instead && (clock || signs) && to - from > 3 * Height ? new RectangleF(from, 0, to - from, Height) : RectangleF.Empty;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float h = Height, y = h / 2, r = h * 0.2f, still = fading.Strength;
        using (Pen pen = new Pen(Away ? Shade(sign, accent, pressed >= 0 && lights ? 1 : still) : sign, Away ? h / 7 : h / 22))
        using (Pen edge = new Pen(line))
        using (Brush held = new SolidBrush(strong))
        using (Brush fades = new SolidBrush(Shade(BackColor, strong, still)))
        using (Brush blue = new SolidBrush(accent))
        {
            pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
            pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
            if (Away)
            {
                g.DrawLine(pen, Width * 0.25f, y, Width * 0.75f, y);
                return;
            }
            g.DrawLine(edge, 0, 0, Width, 0);
            for (int i = 0; i <= Turn; ++i)
            {
                if (i == Info || i == (turns ? Gear : Turn) || (i == Menu_ && !PocketNT.Here) || (i == Start && !instead)) continue;
                float x = Middle(i);
                if ((i == pressed && lights) || (i == tapped && still > 0)) g.FillEllipse(i == pressed ? held : fades, x - y + 2, 2, h - 4, h - 4);
                if (i == 0) g.DrawPolygon(pen, new PointF[] { new PointF(x - r, y), new PointF(x + r * 0.75f, y - r), new PointF(x + r * 0.75f, y + r) });
                if (i == 1) g.DrawEllipse(pen, x - r, y - r, 2 * r, 2 * r);
                if (i == 2) g.DrawRectangle(pen, x - r * 0.9f, y - r * 0.9f, 1.8f * r, 1.8f * r);
                if (i == Menu_)
                {
                    float at = asks ? x - r * 0.45f : x, up = x + r * 1.2f;
                    for (int k = -1; k <= 1; ++k) g.DrawLine(pen, at - r * 0.9f, y + k * r * 0.7f, at + r * 0.9f, y + k * r * 0.7f);
                    if (asks) g.DrawLines(pen, new PointF[] { new PointF(up - r * 0.4f, y + r * 0.2f), new PointF(up, y - r * 0.2f), new PointF(up + r * 0.4f, y + r * 0.2f) });
                }
                if (i == Turn) DrawTurn(g, pen, x, y, r);
                if (i == Arrow) g.DrawLines(pen, new PointF[] { new PointF(x - r * 0.8f, y - r * 0.4f), new PointF(x, y + r * 0.4f), new PointF(x + r * 0.8f, y - r * 0.4f) });
                if (i == Gear)
                {
                    g.DrawEllipse(pen, x - r * 0.62f, y - r * 0.62f, r * 1.24f, r * 1.24f);
                    for (int k = 0; k < 8; ++k)
                    {
                        float a = (float)(Math.PI * k / 4), c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                        g.DrawLine(pen, x + c * r * 0.75f, y + s * r * 0.75f, x + c * r, y + s * r);
                    }
                }
                if (i == Start)
                    for (int k = 0; k < 4; ++k) g.FillRectangle(blue, k % 2 == 0 ? x - r * 1.06f : x + r * 0.06f, k < 2 ? y - r * 1.06f : y + r * 0.06f, r, r);
            }
        }
        RectangleF room = InfoRoom;
        if (room.IsEmpty) return;
        float lit = pressed == Info && lights ? 1 : tapped == Info ? still : 0;
        Status.Draw(g, room, true, clock, signs, Math.Min(h * 0.4f, 13 * g.DpiX / 96), Shade(sign, accent, lit), Shade(faint, accent, lit));
    }

    // A phone between upright and on its side, with an arrow at two of its corners.
    private static void DrawTurn(Graphics g, Pen pen, float x, float y, float r)
    {
        System.Drawing.Drawing2D.GraphicsState before = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(-45);
        g.DrawRectangle(pen, -r * 0.5f, -r * 0.95f, r, r * 1.9f);
        for (int i = 0; i < 2; ++i)
        {
            float far = r * 1.3f, tip = r * 0.35f;
            g.DrawArc(pen, -far, -far, 2 * far, 2 * far, 15, 60);  // which is below the phone, to the right
            float a = (float)(Math.PI * 15 / 180), ax = far * (float)Math.Cos(a), ay = far * (float)Math.Sin(a);
            g.DrawLines(pen, new PointF[] { new PointF(ax - tip, ay + tip * 0.5f), new PointF(ax, ay), new PointF(ax + tip * 0.5f, ay + tip) });
            g.RotateTransform(180);
        }
        g.Restore(before);
    }

    private int At(Point p)
    {
        if (!ClientRectangle.Contains(p)) return -1;
        if (Away || p.X >= Width - Side) return Arrow;
        if (p.X >= Width - 2 * Side) return turns ? Turn : Gear;
        if (instead && p.X < Side) return Start;
        if (p.X < (instead ? 2 * Side : Side) && PocketNT.Here) return Menu_;
        RectangleF room = InfoRoom;
        if (!room.IsEmpty && p.X >= room.Left) return Info;
        int at = Math.Max(0, Math.Min(2, (int)Math.Floor((p.X - Width / 2f) / Third + 1.5f)));
        return backRight ? 2 - at : at;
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
        int button = pressed, here = At(e.Location);
        Press(-1);
        if (e.Button == MouseButtons.Right && (here == Menu_ || here == Start))  // a long press in PocketNT
        {
            Tapped(here);
            if (here == Menu_) settings();
            else Options();
        }
        if (button < 0 || here != button) return;
        Tapped(button);
        if (button == Arrow)
        {
            PutAway(!Away);
            return;
        }
        if (button == Menu_)
        {
            if (asks) Choose();
            else PocketNT.ShowMenu();
            return;
        }
        if (button == Turn)
        {
            turning();
            return;
        }
        if (button == Start)
        {
            Keys(Win);
            return;
        }
        if (button == Info || button == Gear)
        {
            settings();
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

    // The two menus.
    private static IntPtr Both()
    {
        IntPtr menu = Native.CreatePopupMenu();
        if (PocketNT.Here) Native.AppendMenu(menu, 0, new IntPtr(1), Words.Of("إعدادات PocketNT", "PocketNT settings"));
        Native.AppendMenu(menu, 0, new IntPtr(2), Words.Of("إعدادات WindowKeeper", "WindowKeeper settings"));
        return menu;
    }

    private void Choose()
    {
        Offer(Both(), Left + (int)(Middle(Menu_) - Side / 2f));
    }

    // Those and what the taskbar has besides.
    private void Options()
    {
        const int Separator = 0x800;
        IntPtr menu = Both();
        Native.AppendMenu(menu, Separator, IntPtr.Zero, null);
        Native.AppendMenu(menu, 0, new IntPtr(3), Words.Of("الإشعارات", "Notifications"));
        Native.AppendMenu(menu, 0, new IntPtr(4), Words.Of("مستكشف الملفات", "File Explorer"));
        Native.AppendMenu(menu, 0, new IntPtr(5), Words.Of("إدارة المهام", "Task Manager"));
        Native.AppendMenu(menu, 0, new IntPtr(6), Words.Of("تشغيل برنامج", "Run"));
        Offer(menu, Left);
    }

    private void Offer(IntPtr menu, int x)
    {
        const int ReturnCommand = 0x100, Above = 0x20, ReadsFromRight = 0x8000, MenuFromRight = 8;
        IntPtr before = Native.GetForegroundWindow();
        Native.SetForegroundWindow(Handle);  // else a tap elsewhere would not close it
        int chosen = Native.TrackPopupMenu(menu, ReturnCommand | Above | (Words.English ? 0 : ReadsFromRight | MenuFromRight), x, Top, 0, Handle, IntPtr.Zero);
        Native.DestroyMenu(menu);
        if (Native.GetForegroundWindow() == Handle && Native.IsWindowVisible(before)) Native.SetForegroundWindow(before);
        if (chosen == 1) PocketNT.ShowMenu();
        if (chosen == 2) settings();
        if (chosen == 3) Keys(Win, 'N');
        if (chosen == 4) Keys(Win, 'E');
        if (chosen == 5) Keys(Control_, Shift_, Escape);
        if (chosen == 6) Keys(Win, 'R');
    }
    public static void Keys(params int[] keys)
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
    private readonly TopBar bar;
    private readonly Cap cap = new Cap();
    private readonly Buttons buttons;
    private Rectangle taskbar;  // where it was last seen
    private Panel panel;
    private int topSet, bottomSet;  // what the work area has from here
    public bool ScreenOff { get; private set; }
    public bool TopFree { get; private set; }
    public int Top { get; private set; }
    public bool ClockOn { get; private set; }
    public bool ClockLeft { get; private set; }
    public bool SignsOn { get; private set; }
    public bool ButtonsOn { get; private set; }
    public bool Instead { get; private set; }  // of the taskbar
    public int ButtonSize { get; private set; }
    public bool Sideways { get; private set; }  // the buttons step aside there
    public bool TouchOn { get; private set; }
    public bool BackRight { get; private set; }
    public bool PressOn { get; private set; }
    public bool TurnButton { get; private set; }
    public bool AskOn { get; private set; }
    private Turning how;
    private readonly Touch touch = new Touch();
    private readonly byte[] input = new byte[64];  // RAWINPUT
    private Point downAt;
    private int downTime;
    private readonly System.Windows.Forms.Timer look = new System.Windows.Forms.Timer(), sweep = new System.Windows.Forms.Timer();
    private int sweeps;
    private IntPtr front, corrected;         // the window in front, and the last one that was put back
    private Rectangle frontAt, correctedAt;  // where they were
    private readonly System.Windows.Forms.Timer watch = new System.Windows.Forms.Timer();
    private DateTime seen = DateTime.UtcNow;
    public const string Title = "WindowKeeper background window", Single = @"Local\WindowKeeper";
    private readonly System.Windows.Forms.Timer settle = new System.Windows.Forms.Timer();
    private Size screen = Now();  // before the next turn
    private int turned = Environment.TickCount - 2000;
    private readonly Dictionary<Size, Dictionary<IntPtr, Rectangle>> places = new Dictionary<Size, Dictionary<IntPtr, Rectangle>>();  // of windows, for each way that the screen lies
    public Size Screen { set { screen = value; } }

    public Keeper()
    {
        TopFree = Settings.TopFree;
        Top = Settings.Top;
        ClockOn = Settings.Clock;
        ClockLeft = Settings.ClockLeft;
        ButtonsOn = Settings.Buttons;
        SignsOn = Settings.Signs;
        Instead = Settings.Instead;
        ButtonSize = Settings.ButtonSize(Instead);
        ScreenOff = Settings.ScreenOff;
        Sideways = Settings.Sideways;
        TouchOn = Settings.Touch;
        BackRight = Settings.BackRight;
        PressOn = Settings.Press;
        TurnButton = Settings.TurnButton;
        AskOn = Settings.Ask;
        topSet = Settings.TakenTop;
        bottomSet = Settings.TakenBottom;
        bar = new TopBar(ShowPanel);
        buttons = new Buttons(KeepEdges, ShowPanel, ShowTurning);
        buttons.Does(BackRight, PressOn, TurnButton, AskOn);
        // Not message-only: those are not told of a new screen size.
        CreateHandle(new CreateParams { Caption = Title, Style = unchecked((int)0x80000000), ExStyle = 0x80 });
        if (TouchOn) Listen(true);
        settle.Interval = 500;  // programs place their own windows first
        settle.Tick += delegate
        {
            settle.Stop();
            Size before = screen;
            screen = Now();
            KeepEdges();
            FitMaximized(WorkArea());
            Return(before);  // also after a turn there and back at once
            FitLists(before);
            turned = Environment.TickCount;
        };

        sweep.Interval = 120;
        sweep.Tick += delegate
        {
            if (--sweeps <= 0) sweep.Stop();
            HideMinimized();
        };

        look.Interval = 1000;
        look.Tick += delegate
        {
            KeepEdges();  // PocketNT's taskbar takes it back when the screen or its colours change
            KeepFront();
            HideMinimized();
            Remember();
        };
        look.Start();
        LookAtStatus(true);
        KeepEdges();

        watch.Interval = 10000;
        watch.Tick += delegate
        {
            DateTime now = DateTime.UtcNow;
            double still = (now - seen).TotalSeconds;
            seen = now;
            LookAtStatus(true);
            if (topSet > 0 && Native.GetAsyncKeyState(1 /*VK_LBUTTON*/) >= 0) Icons.KeepBelow(topSet, WorkArea().Bottom);  // one may have come, or been dragged there
            if (still > 30) Log.Add("stood still for " + (int)still + " s, going on with the screen off: " + (ScreenOff ? "on" : "off"));
        };
        watch.Start();
        if (ScreenOff) Silence.Play(true);
        Log.Add("started, going on with the screen off: " + (ScreenOff ? "on" : "off"));
    }

    public void SetScreenOff(bool on)
    {
        if (on == ScreenOff) return;
        Settings.ScreenOff = ScreenOff = on;
        Silence.Play(on);
        Log.Add("going on with the screen off: " + (on ? "on" : "off"));
        if (panel != null) panel.Match();
    }

    public void SetTop(bool on, int pixels)
    {
        pixels = Math.Max(Settings.LeastTop, Math.Min(Settings.MostTop, pixels));
        if (on == TopFree && pixels == Top) return;
        Settings.TopFree = TopFree = on;
        Settings.Top = Top = pixels;
        KeepEdges();
        if (panel != null) panel.Match();
    }

    public void SetClock(bool on, bool left)
    {
        if (on == ClockOn && left == ClockLeft) return;
        Settings.Clock = ClockOn = on;
        Settings.ClockLeft = ClockLeft = left;
        KeepEdges();
        if (panel != null) panel.Match();
    }

    public void SetSigns(bool on)
    {
        if (on == SignsOn) return;
        Settings.Signs = SignsOn = on;
        LookAtStatus(true);
        KeepEdges();
        if (panel != null) panel.Match();
    }

    private void LookAtStatus(bool alsoNetwork)
    {
        if (!Status.Look(alsoNetwork && SignsOn)) return;
        bar.Invalidate();
        buttons.Invalidate();
    }

    public void SetButtons(bool on, int percent)
    {
        percent = Settings.InSize(percent);
        if (on == ButtonsOn && percent == ButtonSize) return;
        Settings.Buttons = ButtonsOn = on;
        ButtonSize = percent;
        Settings.SetButtonSize(Instead, percent);
        KeepEdges();
        if (panel != null) panel.Match();
    }

    public void SetInstead(bool on)
    {
        if (on == Instead) return;
        Settings.Instead = Instead = on;
        ButtonSize = Settings.ButtonSize(on);
        Settings.Buttons = ButtonsOn = true;
        if (on)  // what the taskbar had goes up; it can be turned off there
        {
            Settings.Clock = ClockOn = true;
            Settings.Signs = SignsOn = true;
            LookAtStatus(true);
        }
        KeepEdges();
        if (panel != null) panel.Match();
    }

    public void SetSideways(bool on)
    {
        if (on == Sideways) return;
        Settings.Sideways = Sideways = on;
        KeepEdges();
        if (panel != null) panel.Match();
    }

    public void SetBack(bool right)
    {
        if (right == BackRight) return;
        Settings.BackRight = BackRight = right;
        TellButtons();
    }

    public void SetPress(bool on)
    {
        if (on == PressOn) return;
        Settings.Press = PressOn = on;
        TellButtons();
    }

    public void SetTurnButton(bool on)
    {
        if (on == TurnButton) return;
        Settings.TurnButton = TurnButton = on;
        TellButtons();
    }

    public void SetAsk(bool on)
    {
        if (on == AskOn) return;
        Settings.Ask = AskOn = on;
        TellButtons();
    }

    private void TellButtons()
    {
        buttons.Does(BackRight, PressOn, TurnButton, AskOn);
        if (panel != null) panel.Match();
    }

    public void SetTouch(bool on)
    {
        if (on == TouchOn) return;
        Settings.Touch = TouchOn = on;
        Listen(on);
        if (panel != null) panel.Match();
    }

    // To what the pointer does anywhere. It comes besides the usual way of those messages, so that nothing waits for it.
    private void Listen(bool on)
    {
        const int Sink = 0x100, Remove = 1;
        Native.RAWDEVICE mouse = new Native.RAWDEVICE { Page = 1, Usage = 2, Flags = on ? Sink : Remove, Window = on ? Handle : IntPtr.Zero };
        if (!Native.RegisterRawInputDevices(ref mouse, 1, Marshal.SizeOf(mouse))) Log.Add("no word of what the pointer does");
    }

    // A finger's tap, or its long press, is down and up at once; what a mouse does takes longer.
    private void Feel(IntPtr handle)
    {
        const int Down = 1 | 4, Up = 2 | 8, AtOnce = 25;
        int header = 8 + 2 * IntPtr.Size, size = input.Length;
        if (Native.GetRawInputData(handle, 0x10000003 /*RID_INPUT*/, input, ref size, header) <= 0) return;
        int buttons = BitConverter.ToUInt16(input, header + 4), now = Native.GetMessageTime();
        if ((buttons & Down) != 0)
        {
            int at = Native.GetMessagePos();
            downAt = new Point((short)at, (short)(at >> 16));
            downTime = now;
        }
        if ((buttons & Up) == 0 || now - downTime > AtOnce) return;
        if (!this.buttons.Visible || !this.buttons.Bounds.Contains(downAt)) touch.Tap(downAt);  // those show it themselves
    }

    private void Speak(bool english)
    {
        if (english == Words.English) return;
        Settings.English = Words.English = english;
        if (how != null) how.Close();
        if (panel == null) return;
        Point at = panel.Location;
        panel.Close();
        ShowPanel();
        panel.Location = at;
    }

    public void End() { Native.PostMessage(Handle, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero); }
    // Upright, the camera is at the top. When the phone lies on its side it is at the left or the right: Windows is not told which.
    private void KeepEdges()
    {
        int before = topSet;
        Size now = Now();
        IntPtr there = Native.FindWindow("Shell_TrayWnd", null);
        Rectangle at = Rectangle.Empty;
        // At the lower edge, or further down where this has put it.
        bool known = there != IntPtr.Zero && Bounds(there, out at) && at.Width == now.Width && at.Height > 0 && at.Height < now.Height / 2 && at.Top >= now.Height - at.Height && at.Top <= now.Height;
        bool shows = known && Native.IsWindowVisible(there);
        if (shows) taskbar = new Rectangle(at.Left, now.Height - at.Height, at.Width, at.Height);  // its own place
        float scale;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96;
        int usual = (int)(32 * scale), tall = !Instead ? usual : taskbar.IsEmpty ? (int)(44 * scale) : taskbar.Height;
        bool instead = ButtonsOn && Instead;
        int row = ButtonsOn ? tall * ButtonSize / 100 : 0;
        buttons.MatchTheme();
        LookSideways(now);
        KeepWorkArea(now, instead, buttons.Away && !buttons.Aside ? 0 : row);  // for a while only: the others stay as they are
        if (known)
        {
            int to = !instead ? now.Height - at.Height : buttons.Away ? now.Height : Math.Max(now.Height - at.Height, now.Height - row);
            if (to != at.Top) Move(there, new Rectangle(at.Left, to, at.Width, at.Height));
        }
        bar.Cover(new Rectangle(0, 0, now.Width, topSet));
        bar.Raise();
        bool readable = topSet >= usual / 2;
        LookAtStatus(false);
        bar.Shows(ClockOn && readable, ClockLeft, SignsOn && readable);
        cap.Place(ClockOn && readable && shows && !instead ? taskbar : Rectangle.Empty, buttons.BackColor);
        buttons.Shows(instead, ClockOn && !readable, SignsOn && !readable);
        buttons.Place(now.Width, shows && !instead ? taskbar.Top : now.Height, row, usual / 2);  // a program with the whole screen has no taskbar
        if (!shows || instead) buttons.Raise();
        if (topSet > before) Icons.KeepBelow(topSet, WorkArea().Bottom);
    }

    // A program that fills a screen on its side, as a video does once the phone was turned, has it without the buttons.
    private void LookSideways(Size now)
    {
        bool fills = false;
        if (Sideways && ButtonsOn && now.Width > now.Height)
        {
            IntPtr window = Native.GetForegroundWindow();
            Rectangle at;
            if (window == IntPtr.Zero || Class(window).StartsWith("Pnt", StringComparison.Ordinal)) return;  // Start, say, over that program
            fills = !Desktop(window) && (Native.GetWindowLong(window, -16) & Native.WS_CAPTION) != Native.WS_CAPTION && Bounds(window, out at) && at.Contains(new Rectangle(Point.Empty, now));
        }
        buttons.StepAside(fills);
    }

    private void KeepWorkArea(Size now, bool instead, int row)
    {
        Rectangle work = WorkArea();
        if (work.IsEmpty) return;
        // What another program's bar takes stays as it is.
        int top = TopFree && now.Height > now.Width ? Top : 0, bottom = work.Bottom;
        bool topOurs = work.Top <= top || work.Top == topSet, bottomOurs = taskbar.Bottom == now.Height && (work.Bottom == taskbar.Top || work.Bottom == bottomSet);
        if (!topOurs) top = work.Top;
        if (bottomOurs) bottom = (instead ? now.Height : taskbar.Top) - row;
        if (top != work.Top || bottom != work.Bottom)
        {
            Native.RECT r = new Native.RECT { Left = work.Left, Top = top, Right = work.Right, Bottom = bottom };
            if (!Native.SetSystemParameter(0x2F /*SPI_SETWORKAREA*/, 0, ref r, 2 /*SPIF_SENDCHANGE*/)) return;
        }
        if (topOurs && topSet != top) Settings.TakenTop = topSet = top;
        if (bottomOurs && bottomSet != bottom) Settings.TakenBottom = bottomSet = bottom;
        if (top == work.Top && bottom == work.Bottom) return;
        FitMaximized(Rectangle.FromLTRB(work.Left, top, work.Right, bottom));
        if (top > 0 || row > 0) Fit(now, 0);
    }

    // PocketNT leaves maximized windows as they are when the work area changes: they would reach under the bars, or not as far as them.
    private static void FitMaximized(Rectangle work)
    {
        Native.EnumWindows(delegate(IntPtr window, IntPtr data)
        {
            Rectangle at, to;
            if (Captioned(window, Native.WS_MAXIMIZE) && Bounds(window, out at) && !Whole(window, at) && Misfits(window, at, work, out to)) Move(window, to);
            return true;
        }, IntPtr.Zero);
    }

    // Whether a maximized window is not where it belongs. One that is not as wide as the work area has a size of its own.
    private static bool Misfits(IntPtr window, Rectangle at, Rectangle work, out Rectangle to)
    {
        int f = Frame(window);
        to = Rectangle.Inflate(work, f, f);
        return Math.Abs(at.Left - to.Left) <= 2 && Math.Abs(at.Right - to.Right) <= 2 && (Math.Abs(at.Top - to.Top) > 2 || Math.Abs(at.Bottom - to.Bottom) > 2);
    }

    // Whether it has all of an upright screen, which PocketNT gives to a program in a window of its own among Android's.
    private static bool Whole(IntPtr window, Rectangle at)
    {
        int f = Frame(window) - 2;
        return at.Top <= -f && at.Bottom >= Now().Height + f;
    }

    // Whether the desktop is not what is to be seen, but such a window: then even what is above everything is not found.
    private bool Elsewhere()
    {
        Bar one = buttons.Visible ? (Bar)buttons : bar;
        return one.Visible && Native.WindowFromPoint(new Native.POINT { X = one.Left + one.Width / 2, Y = one.Top + one.Height / 2 }) != one.Handle;
    }

    // The window in front, wherever its program or the user has put it, but not while it is being moved.
    private void KeepFront()
    {
        IntPtr window = Native.GetForegroundWindow();
        Rectangle at, to;
        bool maximized = Captioned(window, Native.WS_MAXIMIZE);
        if (Native.GetAsyncKeyState(1 /*VK_LBUTTON*/) < 0 || !(maximized || Captioned(window, 0)) || !Bounds(window, out at))
        {
            front = IntPtr.Zero;
            return;
        }
        bool rests = window == front && at == frontAt;
        front = window;
        frontAt = at;
        if (!rests) return;
        if (!at.IntersectsWith(new Rectangle(Point.Empty, Now())))  // on purpose, or since the screen lay the other way
        {
            int most = Math.Max(Now().Width, Now().Height);
            foreach (Size one in places.Keys) most = Math.Max(most, Math.Max(one.Width, one.Height));
            if (maximized || !at.IntersectsWith(new Rectangle(0, 0, most, most))) return;
            to = Middle(at, WorkArea(), Frame(window), Sizable(window));
        }
        else if (!maximized) to = Place(at, WorkArea(), Frame(window), Sizable(window));
        else if (!Misfits(window, at, WorkArea(), out to)) return;
        if (to == at || (window == corrected && at == correctedAt) || Elsewhere()) return;  // one that goes back there means it
        corrected = window;
        correctedAt = at;
        Move(window, to);
    }

    private void ShowPanel()
    {
        if (panel == null)
        {
            panel = new Panel(this);
            panel.FormClosed += delegate { panel.Dispose(); panel = null; };
            panel.Show();
        }
        panel.Activate();
    }

    public void ShowTurning()
    {
        if (how == null)
        {
            how = new Turning();
            how.FormClosed += delegate { how.Dispose(); how = null; };
            how.Show();
        }
        how.Activate();
    }

    public static Size Now()
    {
        return new Size(Native.GetSystemMetrics(0), Native.GetSystemMetrics(1));
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_DISPLAYCHANGE || (m.Msg == 0x1A /*WM_SETTINGCHANGE*/ && m.WParam == new IntPtr(0x2F /*SPI_SETWORKAREA*/)))
        {
            sweeps = 25;  // three seconds
            sweep.Start();
        }
        if (m.Msg == Native.WM_DISPLAYCHANGE)
        {
            turned = Environment.TickCount;
            settle.Stop();
            settle.Start();
        }
        else if (m.Msg == Native.WM_INPUT) Feel(m.LParam);
        else if (m.Msg == Native.WM_TOUCH)
        {
            SetTouch(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_BACK)
        {
            SetBack(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_PRESS)
        {
            SetPress(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_TURN)
        {
            SetTurnButton(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_ASK)
        {
            SetAsk(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_SIDEWAYS)
        {
            SetSideways(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_SCREEN_OFF)
        {
            SetScreenOff(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_TOP)
        {
            SetTop(m.WParam != IntPtr.Zero, m.LParam != IntPtr.Zero ? (int)m.LParam : Top);
            return;
        }
        else if (m.Msg == Native.WM_BUTTONS)
        {
            if ((int)m.WParam > 1) SetInstead((int)m.WParam == 3);
            else SetButtons(m.WParam != IntPtr.Zero, m.LParam != IntPtr.Zero ? (int)m.LParam : ButtonSize);
            return;
        }
        else if (m.Msg == Native.WM_SIGNS)
        {
            SetSigns(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_LANGUAGE)
        {
            Speak(m.WParam != IntPtr.Zero);
            return;
        }
        else if (m.Msg == Native.WM_CLOCK)
        {
            SetClock(m.WParam != IntPtr.Zero, m.LParam != IntPtr.Zero ? (int)m.LParam == 2 : ClockLeft);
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
            sweep.Dispose();
            TopFree = ButtonsOn = false;
            KeepEdges();
            if (TouchOn) Listen(false);
            touch.Dispose();
            bar.Dispose();
            cap.Dispose();
            buttons.Dispose();
            if (how != null) how.Close();
            if (panel != null) panel.Close();
            Silence.Play(false);
            DestroyHandle();
            Application.ExitThread();
            return;
        }
        base.WndProc(ref m);
    }

    public static Rectangle WorkArea()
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

    // Where a program's window is on the screen, or would be if it was neither maximized nor minimized.
    private static bool Placed(IntPtr window, out Native.WINDOWPLACEMENT placement, out Rectangle at)
    {
        placement = new Native.WINDOWPLACEMENT { Length = Marshal.SizeOf(typeof(Native.WINDOWPLACEMENT)) };
        at = Rectangle.Empty;
        if (!Captioned(window, Native.GetWindowLong(window, -16) & (Native.WS_MINIMIZE | Native.WS_MAXIMIZE)) || !Native.GetWindowPlacement(window, ref placement)) return false;
        at = Rectangle.FromLTRB(placement.Normal.Left, placement.Normal.Top, placement.Normal.Right, placement.Normal.Bottom);
        at.Offset(Origin(window));
        return at.Width > 0 && at.Height > 0;
    }

    // Placements are counted from the work area, but those of tool windows from the screen.
    private static Point Origin(IntPtr window) { return (Native.GetWindowLong(window, -20) & 0x80 /*WS_EX_TOOLWINDOW*/) != 0 ? Point.Empty : WorkArea().Location; }

    private static bool Free(IntPtr window) { return (Native.GetWindowLong(window, -16) & (Native.WS_MINIMIZE | Native.WS_MAXIMIZE)) == 0; }

    private void Remember()
    {
        if (settle.Enabled || screen != Now() || unchecked(Environment.TickCount - turned) < 2000 || Native.GetAsyncKeyState(1 /*VK_LBUTTON*/) < 0) return;
        Rectangle all = new Rectangle(Point.Empty, screen);
        Dictionary<IntPtr, Rectangle> now = new Dictionary<IntPtr, Rectangle>(), old;
        Native.EnumWindows(delegate(IntPtr window, IntPtr data)
        {
            Native.WINDOWPLACEMENT placement;
            Rectangle at;
            if (!Placed(window, out placement, out at)) return true;
            if (at.IntersectsWith(all)) now[window] = at;
            else if (Free(window)) now[window] = Rectangle.Empty;  // out of sight on purpose: it stays there
            return true;
        }, IntPtr.Zero);
        if (places.TryGetValue(screen, out old))
            foreach (KeyValuePair<IntPtr, Rectangle> one in old)
                if (!now.ContainsKey(one.Key) && Native.IsWindow(one.Key)) now.Add(one.Key, one.Value);
        if (screen == Now()) places[screen] = now;
    }

    // PocketNT moves and shrinks windows to fit a screen that has turned, and leaves them so when it turns back. The place that a maximized or minimized one goes back to
    // it does not change at all, so that may be off the screen. Here each gets the place that it had when the screen last lay like this, or the middle.
    private void Return(Size before)
    {
        Rectangle work = WorkArea(), old = new Rectangle(Point.Empty, before);
        if (work.IsEmpty) return;
        Dictionary<IntPtr, Rectangle> here, there;
        places.TryGetValue(screen, out here);
        places.TryGetValue(before, out there);
        Native.EnumWindows(delegate(IntPtr window, IntPtr data)
        {
            Native.WINDOWPLACEMENT placement;
            Rectangle at, was, to;
            if (!Placed(window, out placement, out at)) return true;
            int frame = Frame(window);
            bool sizable = Sizable(window), free = Free(window), known = here != null && here.TryGetValue(window, out was);
            if (known) was = here[window];
            else if (there == null || !there.TryGetValue(window, out was))
            {
                if (free && !at.IntersectsWith(old)) return true;
                was = at;
                known = at.IntersectsWith(work);
            }
            if (was.IsEmpty) return true;
            to = known ? Place(was, work, frame, sizable) : Middle(was, work, frame, sizable);
            if (to == at) return true;
            if (free) Move(window, to);
            else
            {
                to.Offset(-Origin(window).X, -Origin(window).Y);
                placement.Normal = new Native.RECT { Left = to.Left, Top = to.Top, Right = to.Right, Bottom = to.Bottom };
                placement.Show = 8;  // SW_SHOWNA: it stays maximized or minimized, and does not come to the front
                Native.SetWindowPlacement(window, ref placement);
            }
            return true;
        }, IntPtr.Zero);
    }

    // PocketNT's own lists stay where they were drawn for the screen before. The one of open windows is drawn again, in the middle, for an arrow key.
    private static void FitLists(Size before)
    {
        const int Gap = 12;
        Rectangle work = WorkArea(), at;
        Size now = Now();
        IntPtr list = Native.FindWindow("PntSwitcher", null);
        if (list != IntPtr.Zero && Native.IsWindowVisible(list) && Native.GetAsyncKeyState(0x12 /*VK_MENU*/) >= 0) Native.PostMessage(list, 0x100 /*WM_KEYDOWN*/, new IntPtr(0x26 /*VK_UP*/), IntPtr.Zero);
        int gap;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) gap = (int)(Gap * g.DpiX / 96);
        foreach (string name in new string[] { "PntStart", "PntNotifications" })
        {
            list = Native.FindWindow(name, null);
            if (list == IntPtr.Zero || !Native.IsWindowVisible(list) || !Bounds(list, out at)) continue;
            if (at.Width + 2 * gap > work.Width || at.Height + 2 * gap > work.Height) Native.PostMessage(list, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            else Move(list, new Rectangle(at.Left <= before.Width - at.Right ? at.Left : at.Left + now.Width - before.Width, work.Bottom - gap - at.Height, at.Width, at.Height));
        }
    }

    // PocketNT 0.2.10 has minimized windows as captions behind the taskbar. But when the work area changes, as it does with every turn, Chromium (Chrome, Edge, Claude) takes its own
    // into it, minimized or not, and PocketNT draws it there: a dark area above the taskbar. So it goes back. Where it is restored to is kept apart.
    private static void HideMinimized()
    {
        const int Far = -32000, NoSize = 1, NoZOrder = 4, NoActivate = 0x10, Async = 0x4000;
        if (Native.FindWindow("Shell_TrayWnd", null) == IntPtr.Zero) return;  // without a taskbar their captions are to be seen
        Rectangle all = new Rectangle(Point.Empty, Now());
        Native.EnumWindows(delegate(IntPtr window, IntPtr data)
        {
            Rectangle at;
            if ((Native.GetWindowLong(window, -16) & (Native.WS_CHILD | Native.WS_MINIMIZE)) != Native.WS_MINIMIZE) return true;
            if (Native.IsWindowVisible(window) && Bounds(window, out at) && at.IntersectsWith(all)) Native.SetWindowPos(window, IntPtr.Zero, Far, Far, 0, 0, NoSize | NoZOrder | NoActivate | Async);
            return true;
        }, IntPtr.Zero);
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

    public static Rectangle Middle(Rectangle now, Rectangle work, int frame, bool sizable)
    {
        Size size = Place(now, work, frame, sizable).Size;
        return Place(new Rectangle(work.Left + (work.Width - size.Width) / 2, work.Top + (work.Height + frame - size.Height) / 2, size.Width, size.Height), work, frame, sizable);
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
            int percent = 0;
            bool place = args[1] == "above" || args[1] == "instead", on = place || args[1] == "on" || int.TryParse(args[1], out percent);
            IntPtr there = Native.FindWindow(null, Keeper.Title);
            if (there != IntPtr.Zero) return Native.PostMessage(there, Native.WM_BUTTONS, new IntPtr(place ? (args[1] == "above" ? 2 : 3) : on ? 1 : 0), new IntPtr(percent)) ? 0 : 1;
            Settings.Buttons = on;
            if (place) Settings.Instead = args[1] == "instead";
            if (percent > 0) Settings.SetButtonSize(Settings.Instead, percent);
            return 0;
        }
        if (args.Length > 1 && args[0] == "--signs")
        {
            IntPtr there = Native.FindWindow(null, Keeper.Title);
            if (there != IntPtr.Zero) return Native.PostMessage(there, Native.WM_SIGNS, new IntPtr(args[1] == "on" ? 1 : 0), IntPtr.Zero) ? 0 : 1;
            Settings.Signs = args[1] == "on";
            return 0;
        }
        int message = args.Length < 2 ? 0 : args[0] == "--touch" ? Native.WM_TOUCH : args[0] == "--sideways" ? Native.WM_SIDEWAYS : args[0] == "--back" ? Native.WM_BACK : args[0] == "--press" ? Native.WM_PRESS : args[0] == "--turn" ? Native.WM_TURN : args[0] == "--ask" ? Native.WM_ASK : 0;
        if (message != 0)
        {
            bool on = args[1] == "on" || args[1] == "right";
            IntPtr there = Native.FindWindow(null, Keeper.Title);
            if (there != IntPtr.Zero) return Native.PostMessage(there, message, new IntPtr(on ? 1 : 0), IntPtr.Zero) ? 0 : 1;
            if (message == Native.WM_TOUCH) Settings.Touch = on;
            if (message == Native.WM_SIDEWAYS) Settings.Sideways = on;
            if (message == Native.WM_BACK) Settings.BackRight = on;
            if (message == Native.WM_PRESS) Settings.Press = on;
            if (message == Native.WM_TURN) Settings.TurnButton = on;
            if (message == Native.WM_ASK) Settings.Ask = on;
            return 0;
        }
        if (args.Length > 1 && args[0] == "--language")
        {
            IntPtr there = Native.FindWindow(null, Keeper.Title);
            if (there != IntPtr.Zero) return Native.PostMessage(there, Native.WM_LANGUAGE, new IntPtr(args[1] == "en" ? 1 : 0), IntPtr.Zero) ? 0 : 1;
            Settings.English = args[1] == "en";
            return 0;
        }
        if (args.Length > 1 && args[0] == "--clock")
        {
            bool on = args[1] != "off";
            int side = args[1] == "left" ? 2 : args[1] == "right" ? 1 : 0;
            IntPtr there = Native.FindWindow(null, Keeper.Title);
            if (there != IntPtr.Zero) return Native.PostMessage(there, Native.WM_CLOCK, new IntPtr(on ? 1 : 0), new IntPtr(side)) ? 0 : 1;
            Settings.Clock = on;
            if (side > 0) Settings.ClockLeft = side == 2;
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
            MessageBoxOptions reading = Words.English ? 0 : MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;
            bool quiet = args.Length > 1 && args[1] == "--quiet";
            if (!quiet && MessageBox.Show(Words.Of("إزالة WindowKeeper وإعداداته؟", "Remove WindowKeeper and its settings?"), Setup.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, reading) != DialogResult.Yes) return 1;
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
