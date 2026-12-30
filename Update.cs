// Copyright (C) 2026 Ahmed Almalki (agmmf45). Licensed under GPL-3.0.
// Updates by itself, without weight: the program in the background only starts itself once more, once a day. That one asks GitHub for the
// number of the latest release, which is a few hundred bytes, and ends. Only when there is a newer one does it fetch the setup and start it.
// It takes no file without a signature by the key of tools/sign.ps1: what somebody else puts on the page is not run.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Updater
{
#if TRIAL  // for a test on this computer
    private const string Page = "http://127.0.0.1:8765/releases";
#else
    private const string Page = "https://github.com/agmmf45/WinDrKeeper/releases";
#endif
    private const string File = "WinDrKeeper-Setup.exe";
    private const string Key = "7ATYgG3UcRqjnNz2PxELIxcJa90fOrg4FpwbHM5mjkrojDYOQ0DMYxDbct4mjpKP6NurvtsemayyFKh/SWXYd3Vs0LhHJK5FpKIDEvac+23Q3XCKdYhD+1atP7cVm9bnrF9ZdDDS0SQgx+I8kkaBv37EtcMpZxCMsHVhu5LnHpJBTEMYRf/qWU7G3QhwkeyTQFC2232AhKrjkYYJ0jruCSlVXYa1e2X7QIT+WUFWb0w7A6cfl2OqNwa93vBFk1P1Tt4nFqoSmkiKg4xQDfk4V0s3Rlcpem9TDutAVldDXp2dxfk9Wv4sqTfzSGIAlWFuldb4HaRHowzJKmdKILl6MubQUvREMzKVmGa/698d37n4alnzcnWz25i8li3b9pEex/wG9sgH9EVBis7pb35+Zy8B75QFdUlrR6OfKIZnZX40WagymCFCpyhHHsr9SWHGVzUK5oQatOJx60Eoz9MMaGRFIBd675j37hdIEKWCPVQjwKrcfRBnXF5Liq/DFIYR";
    public const int Current = 0, Failed = 1, Coming = 2;
    private const int Most = 8 << 20;  // bytes; the setup has about 100 KB

    private static readonly string Fetched = Path.Combine(Path.GetDirectoryName(Setup.Exe), Setup.Name + "-update.exe");
    public static bool Here { get { return string.Equals(Path.GetFullPath(Application.ExecutablePath), Fetched, StringComparison.OrdinalIgnoreCase); } }

    // In the background program.
    public static bool Start()
    {
        try
        {
            using (Process.Start(Setup.Exe, "--update")) return true;
        }
        catch (Win32Exception e) { Log.Add("could not look for an update: " + e.Message); }  // PocketNT may have as many processes as it takes
        return false;
    }

    public static void Clear()  // what an update left
    {
        try { System.IO.File.Delete(Fetched); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // In the short-lived one.
    public static void Look()
    {
        int result = Failed;
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;  // TLS 1.2
        for (int left = 1; ; --left)
        {
            try
            {
                Version own = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version, there = Latest();
                if (there > own) Fetch(there);
                result = there > own ? Coming : Current;
                Settings.Looked = DateTime.UtcNow;
                break;
            }
            catch (Exception e)
            {
                if (left == 0 || !(e is WebException || e is IOException))
                {
                    Log.Add("no update: " + e.Message);
                    break;
                }
            }
            Thread.Sleep(2000);  // a phone's network may be gone for a moment
        }
        IntPtr keeper = Native.FindWindow(null, Keeper.Title);
        if (keeper == IntPtr.Zero) return;  // it was stopped meanwhile, and stays so
        if (result == Coming)
        {
            try
            {
                using (Process.Start(Fetched, "--renew")) { }
            }
            catch (Win32Exception e)
            {
                result = Failed;
                Log.Add("the update could not start: " + e.Message);
            }
        }
        Native.PostMessage(keeper, Native.WM_LOOKED, new IntPtr(result), IntPtr.Zero);
    }

    private static HttpWebRequest Ask(string address)
    {
        HttpWebRequest ask = (HttpWebRequest)WebRequest.Create(address);
        ask.UserAgent = Setup.Name;
        ask.Timeout = ask.ReadWriteTimeout = 30000;
        return ask;
    }

    private static Version Latest()  // the address of the latest release leads to that of its number
    {
        HttpWebRequest ask = Ask(Page + "/latest");
        ask.Method = "HEAD";
        ask.AllowAutoRedirect = false;
        using (WebResponse answer = ask.GetResponse())
        {
            Match m = Regex.Match(answer.Headers["Location"] ?? "", @"/releases/tag/v(\d{1,4})\.(\d{1,4})(?:\.(\d{1,4}))?$");
            if (!m.Success) throw new InvalidDataException("the page names no release");
            return new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0, 0);
        }
    }

    private static void Fetch(Version there)
    {
        string from = Page + "/download/v" + Setup.Short(there.Major, there.Minor, there.Build) + "/" + File;
        byte[] setup = Read(from), signature = Read(from + ".sig");
        using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
        {
            rsa.PersistKeyInCsp = false;
            rsa.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(Key), Exponent = new byte[] { 1, 0, 1 } });
            if (!rsa.VerifyData(setup, "SHA256", signature)) throw new InvalidDataException("the signature of " + there + " is not right");
        }
        System.IO.File.WriteAllBytes(Fetched, setup);
        FileVersionInfo v = FileVersionInfo.GetVersionInfo(Fetched);
        if (new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart, 0) == there) return;
        Clear();
        throw new InvalidDataException("the file is not version " + there);  // an older one with a right signature, say
    }

    private static byte[] Read(string address)
    {
        using (WebResponse answer = Ask(address).GetResponse())
        using (Stream from = answer.GetResponseStream())
        using (MemoryStream to = new MemoryStream())
        {
            byte[] part = new byte[16384];
            for (int n; (n = from.Read(part, 0, part.Length)) > 0; )
            {
                to.Write(part, 0, n);
                if (to.Length > Most) throw new InvalidDataException("the file is too large");
            }
            return to.ToArray();
        }
    }

    private static bool Open()  // whether the settings are on the screen; a folder may have the same title
    {
        int keeper, owner;
        Native.GetWindowThreadProcessId(Native.FindWindow(null, Keeper.Title), out keeper);
        for (IntPtr w = IntPtr.Zero; (w = Native.FindWindowEx(IntPtr.Zero, w, null, Setup.Name)) != IntPtr.Zero; )
        {
            Native.GetWindowThreadProcessId(w, out owner);
            if (owner == keeper && keeper != 0 && Native.IsWindowVisible(w)) return true;
        }
        return false;
    }

    private static void Show()  // them again, now of the new version
    {
        for (int i = 0; i < 50; ++i, Thread.Sleep(200))
        {
            IntPtr keeper = Native.FindWindow(null, Keeper.Title);
            if (keeper == IntPtr.Zero) continue;
            Native.AllowSetForegroundWindow(-1);
            Native.PostMessage(keeper, Native.WM_SHOW_WINDOW, new IntPtr(1), IntPtr.Zero);
            return;
        }
    }

    // In the setup that was fetched: like Install, but the buttons come back in any case.
    public static void Renew()
    {
        try
        {
            bool open = Open();
            Setup.Install();
            Log.Add("updated to " + Setup.Version);
            if (open) Show();
            return;
        }
        catch (Exception e) { Log.Add("the update did not finish: " + e.Message); }
        for (int i = 0; i < 5 && Native.FindWindow(null, Keeper.Title) == IntPtr.Zero; ++i)
        {
            try
            {
                using (Process.Start(Setup.Exe)) { }
            }
            catch (Win32Exception) { }
            Thread.Sleep(2000);
        }
    }
}
