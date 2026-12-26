using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using M2MaxRemap.Models;

namespace M2MaxRemap.Native;

public static class Win32Interop
{
    public const int WH_MOUSE_LL = 14;
    public const int WH_KEYBOARD_LL = 13;

    public const int WM_MBUTTONDOWN = 0x0207;
    public const int WM_MBUTTONUP = 0x0208;
    public const int WM_XBUTTONDOWN = 0x020B;
    public const int WM_XBUTTONUP = 0x020C;
    public const int WM_MOUSEWHEEL = 0x020A;
    public const int WM_MOUSEHWHEEL = 0x020E;

    public const int WM_KEYDOWN = 0x0100;
    public const int WM_SYSKEYDOWN = 0x0104;

    public const uint LLMHF_INJECTED = 0x00000001;
    public const uint LLKHF_INJECTED = 0x00000010;

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    public const ushort VK_CONTROL = 0x11;
    public const ushort VK_MENU = 0x12; // Alt
    public const ushort VK_SHIFT = 0x10;
    public const ushort VK_LWIN = 0x5B;

    public delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NOTIFYICONIDENTIFIER
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public Guid guidItem;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion u;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelHookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("shell32.dll", SetLastError = true)]
    private static extern int Shell_NotifyIconGetRect([In] ref NOTIFYICONIDENTIFIER identifier, [Out] out RECT iconLocation);

    public static bool TryGetTrayIconRect(IntPtr hWnd, uint uId, out RECT rect)
    {
        var id = new NOTIFYICONIDENTIFIER
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONIDENTIFIER>(),
            hWnd = hWnd,
            uID = uId,
            guidItem = Guid.Empty
        };
        return Shell_NotifyIconGetRect(ref id, out rect) == 0;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr hObject);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

    public static string? GetForegroundProcessName()
    {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return null;

        _ = GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == 0) return null;

        IntPtr hProcess = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (hProcess == IntPtr.Zero) return null;

        try
        {
            var sb = new StringBuilder(512);
            uint size = (uint)sb.Capacity;
            if (QueryFullProcessImageName(hProcess, 0, sb, ref size))
            {
                return Path.GetFileName(sb.ToString());
            }
        }
        finally
        {
            CloseHandle(hProcess);
        }

        return null;
    }

    public static string GetForegroundWindowTitle()
    {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return string.Empty;

        var sb = new StringBuilder(512);
        int len = GetWindowText(hwnd, sb, sb.Capacity);
        return len > 0 ? sb.ToString() : string.Empty;
    }

    public static void SendKeyCombo(KeyModifiers modifiers, ushort virtualKey)
    {
        if (virtualKey == 0) return;

        // Single keys (←, →, Space, Enter) work most reliably in browsers when sent together in one batch
        if (modifiers == KeyModifiers.None)
        {
            var singleDown = new List<INPUT>(1);
            var singleUp = new List<INPUT>(1);
            AddKey(virtualKey, singleDown, singleUp, includeScanCode: false);
            singleDown.AddRange(singleUp);
            var arr = singleDown.ToArray();
            SendInput((uint)arr.Length, arr, Marshal.SizeOf<INPUT>());
            return;
        }

        var modDown = new List<INPUT>(4);
        var modUp = new List<INPUT>(4);

        if (modifiers.HasFlag(KeyModifiers.Ctrl)) AddKey(VK_CONTROL, modDown, modUp, includeScanCode: true);
        if (modifiers.HasFlag(KeyModifiers.Alt)) AddKey(VK_MENU, modDown, modUp, includeScanCode: true);
        if (modifiers.HasFlag(KeyModifiers.Shift)) AddKey(VK_SHIFT, modDown, modUp, includeScanCode: true);
        if (modifiers.HasFlag(KeyModifiers.Win)) AddKey(VK_LWIN, modDown, modUp, includeScanCode: true);

        var keyDown = new List<INPUT>(1);
        var keyUp = new List<INPUT>(1);
        AddKey(virtualKey, keyDown, keyUp, includeScanCode: true);

        if (modDown.Count > 0)
        {
            var md = modDown.ToArray();
            SendInput((uint)md.Length, md, Marshal.SizeOf<INPUT>());
            Thread.Sleep(12);
        }

        var kd = keyDown.ToArray();
        SendInput((uint)kd.Length, kd, Marshal.SizeOf<INPUT>());
        Thread.Sleep(8);
        var ku = keyUp.ToArray();
        SendInput((uint)ku.Length, ku, Marshal.SizeOf<INPUT>());

        if (modUp.Count > 0)
        {
            Thread.Sleep(12);
            modUp.Reverse();
            var mu = modUp.ToArray();
            SendInput((uint)mu.Length, mu, Marshal.SizeOf<INPUT>());
        }
    }

    private static void AddKey(ushort vk, List<INPUT> down, List<INPUT> up, bool includeScanCode)
    {
        uint ext = IsExtendedKey(vk) ? KEYEVENTF_EXTENDEDKEY : 0;
        ushort scan = includeScanCode ? (ushort)MapVirtualKey(vk, 0) : (ushort)0;

        down.Add(new INPUT
        {
            type = INPUT_KEYBOARD,
            u = new InputUnion
            {
                ki = new KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = ext }
            }
        });

        up.Add(new INPUT
        {
            type = INPUT_KEYBOARD,
            u = new InputUnion
            {
                ki = new KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = ext | KEYEVENTF_KEYUP }
            }
        });
    }

    private static bool IsExtendedKey(ushort vk) => vk is
        >= 0x21 and <= 0x28 or // PageUp, PageDown, End, Home, Left, Up, Right, Down
        0x2D or 0x2E or        // Insert, Delete
        0x5B or 0x5C or        // LWin, RWin
        >= 0xA6 and <= 0xB7;   // Browser / Media keys
}
