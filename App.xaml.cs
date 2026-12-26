using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using M2MaxRemap.Models;
using M2MaxRemap.Native;
using M2MaxRemap.Services;
using M2MaxRemap.UI;
using WinForms = System.Windows.Forms;

namespace M2MaxRemap;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstanceMutex;
    private WinForms.NotifyIcon? _trayIcon;
    private MainWindow? _mainWindow;
    private TrayPopupWindow? _trayPopup;

    public AppConfig Config { get; private set; } = null!;
    public RemapEngine Engine { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "M2MaxRemap_SingleInstance_Mutex", out bool createdNew);
        if (!createdNew)
        {
            System.Windows.MessageBox.Show(
                "O M2MaxRemap já está em execução na bandeja do sistema (perto do relógio).",
                "M2MaxRemap",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        Config = ProfileStore.Load();
        Engine = new RemapEngine(Config);
        Engine.ManualProfileChanged += _ => Dispatcher.Invoke(RefreshTrayMenu);
        Engine.TrayWheelSwitched += _ => Dispatcher.BeginInvoke(ShowTrayPopup);
        Engine.IsPointOverTrayIcon = IsCursorOverTrayIcon;
        Engine.Start();

        SetupTrayIcon();

        _mainWindow = new MainWindow(this);
        bool startMinimized = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));
        if (!startMinimized)
        {
            _mainWindow.Show();
        }
    }

    public void ShowMainWindow()
    {
        if (_mainWindow is null)
            _mainWindow = new MainWindow(this);

        if (!_mainWindow.IsVisible)
            _mainWindow.Show();

        if (_mainWindow.WindowState == WindowState.Minimized)
            _mainWindow.WindowState = WindowState.Normal;

        _mainWindow.Activate();
    }

    public void RefreshTrayMenu()
    {
        if (_trayIcon is null) return;

        var active = Config.Profiles.FirstOrDefault(p => p.Id == Config.ActiveManualProfileId)
                     ?? Config.Profiles.FirstOrDefault();

        _trayIcon.Text = active is not null
            ? $"M2MaxRemap — {active.Name}"
            : "M2MaxRemap";

        var manualList = Config.Profiles.Where(p => !p.IsAppSpecific).ToList();
        int profileIdx = manualList.FindIndex(p => p.Id == Config.ActiveManualProfileId);
        int badgeNum = profileIdx >= 0 ? profileIdx + 1 : 1;

        var oldIcon = _trayIcon.Icon;
        _trayIcon.Icon = CreateAppIcon(badgeNum);
        if (oldIcon is not null)
        {
            DestroyIcon(oldIcon.Handle);
            oldIcon.Dispose();
        }

        var menu = new WinForms.ContextMenuStrip();

        var openItem = new WinForms.ToolStripMenuItem("Abrir M2MaxRemap");
        openItem.Font = new Font(openItem.Font, System.Drawing.FontStyle.Bold);
        openItem.Click += (_, _) => ShowMainWindow();
        menu.Items.Add(openItem);

        var toggleItem = new WinForms.ToolStripMenuItem("Remapeamento ativo")
        {
            Checked = Config.RemappingEnabled,
            CheckOnClick = true
        };
        toggleItem.CheckedChanged += (_, _) =>
        {
            Config.RemappingEnabled = toggleItem.Checked;
            ProfileStore.Save(Config);
            _mainWindow?.SyncFromConfig();
        };
        menu.Items.Add(toggleItem);

        menu.Items.Add(new WinForms.ToolStripSeparator());

        foreach (var profile in Config.Profiles.Where(p => !p.IsAppSpecific))
        {
            var item = new WinForms.ToolStripMenuItem(profile.Name)
            {
                Checked = profile.Id == Config.ActiveManualProfileId
            };
            string pid = profile.Id;
            item.Click += (_, _) =>
            {
                Engine.SelectManualProfile(pid);
                _mainWindow?.SyncFromConfig();
                ShowTrayPopup();
            };
            menu.Items.Add(item);
        }

        menu.Items.Add(new WinForms.ToolStripSeparator());

        var exitItem = new WinForms.ToolStripMenuItem("Sair");
        exitItem.Click += (_, _) => ExitApp();
        menu.Items.Add(exitItem);

        _trayIcon.ContextMenuStrip = menu;
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new WinForms.NotifyIcon
        {
            Icon = CreateAppIcon(1),
            Visible = true
        };

        _trayIcon.MouseClick += (_, args) =>
        {
            if (args.Button == WinForms.MouseButtons.Left)
            {
                Engine.CycleManualProfile(1);
                _mainWindow?.SyncFromConfig();
                ShowTrayPopup();
            }
        };

        _trayIcon.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == WinForms.MouseButtons.Left)
            {
                ShowMainWindow();
            }
        };

        RefreshTrayMenu();
    }

    private void ShowTrayPopup()
    {
        if (_trayPopup is null || !_trayPopup.IsLoaded)
        {
            _trayPopup = new TrayPopupWindow(this);
        }
        _trayPopup.ShowAndRefresh();
    }

    public void ExitApp()
    {
        Engine.Dispose();
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _trayPopup?.Close();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        Shutdown();
    }

    private bool IsCursorOverTrayIcon(Win32Interop.POINT pt)
    {
        if (_trayIcon is null) return false;
        try
        {
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var windowObj = typeof(WinForms.NotifyIcon).GetField("_window", flags)?.GetValue(_trayIcon)
                         ?? typeof(WinForms.NotifyIcon).GetField("window", flags)?.GetValue(_trayIcon);
            var idObj = typeof(WinForms.NotifyIcon).GetField("_id", flags)?.GetValue(_trayIcon)
                     ?? typeof(WinForms.NotifyIcon).GetField("id", flags)?.GetValue(_trayIcon);

            if (windowObj is WinForms.NativeWindow nw && idObj is int id && nw.Handle != IntPtr.Zero)
            {
                if (Win32Interop.TryGetTrayIconRect(nw.Handle, (uint)id, out var rect))
                {
                    return pt.x >= rect.Left - 4 && pt.x <= rect.Right + 4 &&
                           pt.y >= rect.Top - 4 && pt.y <= rect.Bottom + 4;
                }
            }
        }
        catch
        {
            // Ignore reflection/rect lookup errors
        }
        return false;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private static Icon CreateAppIcon(int profileNumber)
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.Clear(Color.Transparent);

        using var bgBrush = new SolidBrush(Color.FromArgb(217, 83, 30));
        using var path = new GraphicsPath();
        int r = 6;
        path.AddArc(2, 2, r * 2, r * 2, 180, 90);
        path.AddArc(30 - r * 2, 2, r * 2, r * 2, 270, 90);
        path.AddArc(30 - r * 2, 30 - r * 2, r * 2, r * 2, 0, 90);
        path.AddArc(2, 30 - r * 2, r * 2, r * 2, 90, 90);
        path.CloseFigure();
        g.FillPath(bgBrush, path);

        using var font = new Font("Segoe UI", 13.5f, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("M2", font, Brushes.White, new RectangleF(1, 2, 30, 28), sf);

        // Subtle dark dot badge with active profile number at bottom-right
        using var badgeBg = new SolidBrush(Color.FromArgb(31, 41, 55));
        g.FillEllipse(badgeBg, 19, 19, 12, 12);
        using var numFont = new Font("Segoe UI", 8.5f, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
        g.DrawString(profileNumber.ToString(), numFont, Brushes.White, new RectangleF(19, 19, 12, 12), sf);

        return Icon.FromHandle(bmp.GetHicon());
    }
}
