using System.Diagnostics;
using System.Runtime.InteropServices;
using M2MaxRemap.Models;
using M2MaxRemap.Native;

namespace M2MaxRemap.Services;

public sealed class RemapEngine : IDisposable
{
    private IntPtr _mouseHook = IntPtr.Zero;
    private IntPtr _keyboardHook = IntPtr.Zero;
    private Win32Interop.LowLevelHookProc? _mouseProc;
    private Win32Interop.LowLevelHookProc? _keyboardProc;

    private readonly HashSet<MouseControlId> _suppressedDown = new();
    private readonly MediaMonitorService _mediaMonitor = new();

    public AppConfig Config { get; private set; }
    public bool IsRecordingShortcut { get; set; }
    public Func<Win32Interop.POINT, bool>? IsPointOverTrayIcon { get; set; }

    public event Action<MouseControlId, string, string>? ControlTriggered;
    public event Action<bool>? CopyPasteTriggered; // true = Copy, false = Paste
    public event Action<string, MouseProfile>? ActiveProfileEvaluated;
    public event Action<MouseProfile>? ManualProfileChanged;
    public event Action<MouseProfile>? TrayWheelSwitched;

    public RemapEngine(AppConfig config)
    {
        Config = config;
    }

    public void Start()
    {
        if (_mouseHook != IntPtr.Zero) return;

        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        IntPtr hMod = Win32Interop.GetModuleHandle(curModule?.ModuleName);

        _mouseProc = MouseHookCallback;
        _mouseHook = Win32Interop.SetWindowsHookEx(Win32Interop.WH_MOUSE_LL, _mouseProc, hMod, 0);

        _keyboardProc = KeyboardHookCallback;
        _keyboardHook = Win32Interop.SetWindowsHookEx(Win32Interop.WH_KEYBOARD_LL, _keyboardProc, hMod, 0);
    }

    public void Stop()
    {
        if (_mouseHook != IntPtr.Zero)
        {
            Win32Interop.UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
        }

        if (_keyboardHook != IntPtr.Zero)
        {
            Win32Interop.UnhookWindowsHookEx(_keyboardHook);
            _keyboardHook = IntPtr.Zero;
        }
    }

    public (string processName, MouseProfile profile) ResolveCurrentProfile()
    {
        string proc = Win32Interop.GetForegroundProcessName() ?? "desktop";

        if (Config.AutoSwitchByApp)
        {
            string title = Win32Interop.GetForegroundWindowTitle();
            bool playing = _mediaMonitor.IsMediaPlaying;
            var playingTitles = _mediaMonitor.PlayingMediaTitles;

            var appProfile = Config.Profiles
                .Where(p => p.IsAppSpecific)
                .Select(p => new { Profile = p, Score = p.MatchScore(proc, title, playing, playingTitles) })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .Select(x => x.Profile)
                .FirstOrDefault();

            if (appProfile is not null)
                return (proc, appProfile);
        }

        var manual = Config.Profiles.FirstOrDefault(p => p.Id == Config.ActiveManualProfileId)
                     ?? Config.Profiles.FirstOrDefault(p => !p.IsAppSpecific)
                     ?? Config.Profiles[0];

        return (proc, manual);
    }

    public MouseProfile CycleManualProfile(int direction = 1)
    {
        var manualProfiles = Config.Profiles.Where(p => !p.IsAppSpecific).ToList();
        if (manualProfiles.Count == 0)
            manualProfiles = Config.Profiles;

        int idx = manualProfiles.FindIndex(p => p.Id == Config.ActiveManualProfileId);
        if (idx < 0) idx = 0;

        int nextIdx = (idx + direction) % manualProfiles.Count;
        if (nextIdx < 0) nextIdx += manualProfiles.Count;

        var next = manualProfiles[nextIdx];
        Config.ActiveManualProfileId = next.Id;
        ProfileStore.Save(Config);
        ManualProfileChanged?.Invoke(next);
        return next;
    }

    public void SelectManualProfile(string profileId)
    {
        var target = Config.Profiles.FirstOrDefault(p => p.Id == profileId);
        if (target is null) return;

        Config.ActiveManualProfileId = target.Id;
        ProfileStore.Save(Config);
        ManualProfileChanged?.Invoke(target);
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !IsRecordingShortcut)
        {
            var info = Marshal.PtrToStructure<Win32Interop.MSLLHOOKSTRUCT>(lParam);

            // Ignore our own or other injected events
            if ((info.flags & Win32Interop.LLMHF_INJECTED) == 0)
            {
                int msg = wParam.ToInt32();

                if (msg == Win32Interop.WM_MOUSEWHEEL && IsPointOverTrayIcon?.Invoke(info.pt) == true)
                {
                    short delta = (short)(info.mouseData >> 16);
                    int dir = delta > 0 ? -1 : 1;
                    var next = CycleManualProfile(dir);
                    TrayWheelSwitched?.Invoke(next);
                    return (IntPtr)1;
                }

                (MouseControlId? control, bool isDown, bool isUp, bool isWheel) = ParseMouseMessage(msg, info.mouseData);

                if (control is MouseControlId ctrl)
                {
                    var (procName, profile) = ResolveCurrentProfile();
                    ActiveProfileEvaluated?.Invoke(procName, profile);
                    var action = profile.GetAction(ctrl);

                    if (isDown || isWheel)
                        ControlTriggered?.Invoke(ctrl, profile.Name, Config.RemappingEnabled ? action.Label : "Desativado");

                    if (Config.RemappingEnabled)
                    {
                        if (action.Kind != ActionKind.Default)
                        {
                            if (isWheel)
                            {
                                if (action.Kind == ActionKind.KeyCombo)
                                {
                                    var mods = action.Modifiers;
                                    var vk = action.VirtualKey;
                                    ThreadPool.QueueUserWorkItem(_ => Win32Interop.SendKeyCombo(mods, vk));
                                }
                                return (IntPtr)1;
                            }

                            if (isDown)
                            {
                                _suppressedDown.Add(ctrl);
                                if (action.Kind == ActionKind.KeyCombo)
                                {
                                    var mods = action.Modifiers;
                                    var vk = action.VirtualKey;
                                    ThreadPool.QueueUserWorkItem(_ => Win32Interop.SendKeyCombo(mods, vk));
                                }
                                return (IntPtr)1;
                            }

                            if (isUp && _suppressedDown.Remove(ctrl))
                            {
                                return (IntPtr)1;
                            }
                        }
                    }
                }
            }
        }

        return Win32Interop.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !IsRecordingShortcut)
        {
            int msg = wParam.ToInt32();
            if (msg is Win32Interop.WM_KEYDOWN or Win32Interop.WM_SYSKEYDOWN)
            {
                var info = Marshal.PtrToStructure<Win32Interop.KBDLLHOOKSTRUCT>(lParam);
                if ((info.flags & Win32Interop.LLKHF_INJECTED) == 0)
                {
                    bool ctrlDown = (Win32Interop.GetAsyncKeyState(Win32Interop.VK_CONTROL) & 0x8000) != 0;
                    if (ctrlDown)
                    {
                        if (info.vkCode == 0x43) // C
                            CopyPasteTriggered?.Invoke(true);
                        else if (info.vkCode == 0x56) // V
                            CopyPasteTriggered?.Invoke(false);
                    }
                }
            }
        }

        return Win32Interop.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private static (MouseControlId? control, bool isDown, bool isUp, bool isWheel) ParseMouseMessage(int msg, uint mouseData)
    {
        switch (msg)
        {
            case Win32Interop.WM_MBUTTONDOWN:
                return (MouseControlId.MiddleClick, true, false, false);
            case Win32Interop.WM_MBUTTONUP:
                return (MouseControlId.MiddleClick, false, true, false);
            case Win32Interop.WM_XBUTTONDOWN:
            {
                ushort xbtn = (ushort)(mouseData >> 16);
                if (xbtn == 1) return (MouseControlId.BackButton, true, false, false);
                if (xbtn == 2) return (MouseControlId.ForwardButton, true, false, false);
                return (null, false, false, false);
            }
            case Win32Interop.WM_XBUTTONUP:
            {
                ushort xbtn = (ushort)(mouseData >> 16);
                if (xbtn == 1) return (MouseControlId.BackButton, false, true, false);
                if (xbtn == 2) return (MouseControlId.ForwardButton, false, true, false);
                return (null, false, false, false);
            }
            case Win32Interop.WM_MOUSEHWHEEL:
            {
                short delta = (short)(mouseData >> 16);
                if (delta > 0) return (MouseControlId.ThumbWheelUp, false, false, true);
                if (delta < 0) return (MouseControlId.ThumbWheelDown, false, false, true);
                return (null, false, false, false);
            }
            default:
                return (null, false, false, false);
        }
    }

    public void Dispose()
    {
        Stop();
        _mediaMonitor.Dispose();
        GC.SuppressFinalize(this);
    }
}
