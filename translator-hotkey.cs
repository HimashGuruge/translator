// translator-hotkey.cs — global hotkey pop-up helper for the Sinhala→English translator.
//
// Press Ctrl+Alt+T anywhere:
//   * translator window missing  -> make sure the server is running (reuse if alive,
//                                   otherwise start it hidden) and open an app window
//   * window visible and in front -> hide it
//   * window behind / minimized  -> restore + focus it
//
// Built with the Windows built-in compiler (C# 5 only — no string interpolation,
// no ?., no out-var). Single file. Runs silently at login via a Startup shortcut.
//
// Build:
//   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe ^
//     /out:E:\Apps\translator\translator-hotkey.exe E:\Apps\translator\translator-hotkey.cs

using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

static class TranslatorHotkey
{
    // ----- configuration (one-line changes) -----
    const int HOTKEY_ID = 1;
    const uint MOD_ALT = 0x0001;
    const uint MOD_CONTROL = 0x0002;
    const uint VK_T = 0x54;
    const string WINDOW_TITLE = "Sinhala \u2192 English Translator"; // the → character
    // Paths follow the exe's own folder, so the helper works from any location.
    static readonly string APP_DIR = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
    static readonly string PORT_FILE = Path.Combine(APP_DIR, "translator-port.txt");
    static readonly string SERVER_JS = Path.Combine(APP_DIR, "translator-server.js");
    const string POPUP_URL_PATH = "/popup";
    const int WIN_W = 460;
    const int WIN_H = 640;
    const int WIN_TOP = 40;

    // ----- Win32 -----
    const int WM_HOTKEY = 0x0312;
    const int SW_HIDE = 0;
    const int SW_RESTORE = 9;
    const uint SPI_GETWORKAREA = 0x0030;

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")]
    static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);
    [DllImport("user32.dll")]
    static extern bool TranslateMessage(ref MSG lpMsg);
    [DllImport("user32.dll")]
    static extern IntPtr DispatchMessage(ref MSG lpMsg);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")]
    static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref RECT pvParam, uint fWinIni);

    delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam; public IntPtr lParam; public uint time; public int x; public int y; }
    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int left; public int top; public int right; public int bottom; }

    // ----- entry point -----
    static void Main()
    {
        bool createdNew;
        using (Mutex mutex = new Mutex(true, "TranslatorHotkeyMutex", out createdNew))
        {
            if (!createdNew) return; // another copy already running
            Run();
        }
    }

    static void Run()
    {
        bool reg = RegisterHotKey(IntPtr.Zero, HOTKEY_ID, MOD_CONTROL | MOD_ALT, VK_T);
        if (!reg)
            return; // hotkey already taken by something else — exit quietly

        try
        {
            MSG msg;
            int r;
            while ((r = GetMessage(out msg, IntPtr.Zero, 0, 0)) != 0)
            {
                if (r == -1) break;
                if (msg.message == WM_HOTKEY && (int)msg.wParam == HOTKEY_ID)
                {
                    try { ToggleWindow(); }
                    catch { /* keep the message loop alive */ }
                }
                TranslateMessage(ref msg);
                DispatchMessage(ref msg);
            }
        }
        finally
        {
            UnregisterHotKey(IntPtr.Zero, HOTKEY_ID);
        }
    }

    // ----- window lookup -----
    static IntPtr s_found = IntPtr.Zero;

    static bool EnumCallback(IntPtr hWnd, IntPtr lParam)
    {
        StringBuilder sb = new StringBuilder(512);
        GetWindowText(hWnd, sb, sb.Capacity);
        if (sb.ToString() == WINDOW_TITLE)
        {
            s_found = hWnd;
            return false; // stop enumerating
        }
        return true;
    }

    static IntPtr FindTranslatorWindow()
    {
        s_found = IntPtr.Zero;
        EnumWindows(EnumCallback, IntPtr.Zero);
        return s_found;
    }

    // ----- toggle logic -----
    static void ToggleWindow()
    {
        IntPtr hwnd = FindTranslatorWindow();
        if (hwnd == IntPtr.Zero)
        {
            int port = GetServerPort();
            if (port > 0) OpenAppWindow(port);
            return;
        }
        // Only hide when the window is BOTH visible AND in front. A hidden window
        // can still be the foreground handle, so checking foreground alone would
        // make the toggle hide it again instead of showing it.
        if (GetForegroundWindow() == hwnd && IsWindowVisible(hwnd))
        {
            ShowWindow(hwnd, SW_HIDE);
        }
        else
        {
            ShowWindow(hwnd, SW_RESTORE);
            SetForegroundWindow(hwnd);
        }
    }

    // ----- server management -----
    static bool IsPortOpen(int port)
    {
        try
        {
            TcpClient client = new TcpClient();
            IAsyncResult ar = client.BeginConnect("127.0.0.1", port, null, null);
            bool ok = ar.AsyncWaitHandle.WaitOne(300);
            client.Close();
            return ok;
        }
        catch
        {
            return false;
        }
    }

    static int ReadPortFile()
    {
        try
        {
            if (!File.Exists(PORT_FILE)) return -1;
            string text = File.ReadAllText(PORT_FILE).Trim();
            int port;
            if (int.TryParse(text, out port) && port > 0) return port;
        }
        catch { }
        return -1;
    }

    static int GetServerPort()
    {
        // 1. reuse a live server
        int port = ReadPortFile();
        if (port > 0 && IsPortOpen(port)) return port;

        // 2. stale port file — remove it so the new server writes a fresh one
        try { if (File.Exists(PORT_FILE)) File.Delete(PORT_FILE); } catch { }

        // 3. start the server hidden (same command the VBS launcher uses)
        try
        {
            Process p = new Process();
            p.StartInfo.FileName = "node";
            p.StartInfo.Arguments = "\"" + SERVER_JS + "\"";
            p.StartInfo.WorkingDirectory = APP_DIR;
            p.StartInfo.CreateNoWindow = true;
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            p.OutputDataReceived += new DataReceivedEventHandler(Discard);
            p.ErrorDataReceived += new DataReceivedEventHandler(Discard);
            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
        }
        catch
        {
            // node not found / could not start — fall through to the last-resort probe
        }

        // 4. wait up to 5s for a fresh, live port file
        for (int i = 0; i < 50; i++)
        {
            Thread.Sleep(100);
            int fresh = ReadPortFile();
            if (fresh > 0 && IsPortOpen(fresh)) return fresh;
        }

        // 5. last resort: probe the default port
        if (IsPortOpen(8899)) return 8899;
        return -1;
    }

    static void Discard(object sender, DataReceivedEventArgs e) { /* discard server output */ }

    // ----- browser launch -----
    static string FindBrowser()
    {
        string[] candidates = new string[] {
            @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
            @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
            @"C:\Program Files (x86)\Microsoft\EdgeCore\Optimized\msedge.exe",
        };
        foreach (string c in candidates)
            if (File.Exists(c)) return c;

        // EdgeCore versioned folders (this machine's unusual layout)
        string edgeCore = @"C:\Program Files (x86)\Microsoft\EdgeCore";
        try
        {
            if (Directory.Exists(edgeCore))
            {
                string[] dirs = Directory.GetDirectories(edgeCore);
                Array.Sort(dirs);
                for (int i = dirs.Length - 1; i >= 0; i--) // highest version first
                {
                    string exe = Path.Combine(dirs[i], "msedge.exe");
                    if (File.Exists(exe)) return exe;
                }
            }
        }
        catch { }

        // Chrome fallback (separate dictionary/history — last resort only)
        string[] chrome = new string[] {
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
        };
        foreach (string c in chrome)
            if (File.Exists(c)) return c;

        return null;
    }

    static void OpenAppWindow(int port)
    {
        string browser = FindBrowser();
        if (browser == null) return;

        RECT wa = new RECT();
        int x = 0;
        if (SystemParametersInfo(SPI_GETWORKAREA, 0, ref wa, 0))
            x = wa.right - (WIN_W + 20);
        if (x < 0) x = 0;

        string args = string.Format(
            "--app=http://localhost:{0}{1} --window-size={2},{3} --window-position={4},{5}",
            port, POPUP_URL_PATH, WIN_W, WIN_H, x, WIN_TOP);

        try
        {
            Process p = new Process();
            p.StartInfo.FileName = browser;
            p.StartInfo.Arguments = args;
            // UseShellExecute=true: the EdgeCore "Optimized" stub must be launched
            // via the shell (like Start-Process); with UseShellExecute=false it
            // exits immediately without opening a window.
            p.StartInfo.UseShellExecute = true;
            p.Start();
            // Windows stops a window launched by a background process from stealing
            // focus from the user's current window, so the pop-up may open behind
            // it. The user asked for it with the hotkey, so bring it to the front
            // as soon as it appears.
            Thread focus = new Thread(BringToFrontWhenReady);
            focus.IsBackground = true;
            focus.Start();
        }
        catch
        {
            // launch failed — nothing more we can do quietly
        }
    }

    // Wait for the pop-up window to appear, then bring it to the foreground.
    // Runs on a background thread so the hotkey message loop stays responsive.
    static void BringToFrontWhenReady()
    {
        for (int i = 0; i < 60; i++)   // give the browser up to ~12s to show the window
        {
            Thread.Sleep(200);
            IntPtr hwnd = FindTranslatorWindow();
            if (hwnd != IntPtr.Zero)
            {
                SetForegroundWindow(hwnd);
                return;
            }
        }
    }
}