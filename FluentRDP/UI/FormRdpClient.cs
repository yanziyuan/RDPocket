using FluentRDP.CommandLine;
using FluentRDP.Configuration;
using FluentRDP.Configuration.Enums;
using FluentRDP.Events;
using FluentRDP.Extensions;
using FluentRDP.Platform;
using FluentRDP.Services;
using FluentRDP.UI.Services;
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FluentRDP.UI;

public partial class FormRdpClient : Form
{
    private readonly RdpClientService _rdpService;
    private ApplicationSettings _appSettings;
    private Rectangle _nonFullScreenBounds;
    private FormWindowState _nonFullScreenState;

    // Ambient services for window message handling
    private readonly FormSizeEnforcementService _formSizeEnforcementService;
    private readonly FormResizeDetectionService _formResizeDetectionService;
    private readonly FormSystemMenuService _formSystemMenuService;

    // Cancellation token source for delayed connection message display
    private CancellationTokenSource? _connectionDelayCts;

    // True when a connection was supplied explicitly on the command line.
    // Only then do we auto-connect on startup; a plain double-click stops at the picker.
    private readonly bool _hasCommandLineConnection;

    // The connection currently highlighted in the startup card list.
    private ConnectionSettings? _selectedConnection;
    private ConnectionCard? _selectedCard;

    // Which window the current bounds belong to: null means the startup picker,
    // otherwise the hostname of the connected machine. Each machine keeps its
    // own size/position in the vault.
    private string? _activeWindowHostname;

    // A temporary connection (started from Settings -> 连接 without pressing
    // 保存) must not be persisted into the vault. Saved/known connections do
    // update their LastConnected timestamp after a successful connect.
    private bool _persistOnConnect = true;

    public FormRdpClient(string[] args)
    {
        InitializeComponent();

        Icon = Properties.Resources.AppIcon;

        _appSettings = CommandLineOptions.Parse(args);
        _hasCommandLineConnection = _appSettings.Connection.IsValid();

        _formSizeEnforcementService = new FormSizeEnforcementService();
        _formSizeEnforcementService.IsActive = _appSettings.Connection.AutoResize == true;

        _formResizeDetectionService = new FormResizeDetectionService();
        _formResizeDetectionService.ResizeDetected += ResizeDetected;

        _formSystemMenuService = new FormSystemMenuService();
        _formSystemMenuService.ConnectRequested += (_, _) => Connect();
        _formSystemMenuService.DisconnectRequested += (_, _) => Disconnect();
        _formSystemMenuService.FullScreenRequested += (_, _) => ToggleFullScreen();
        _formSystemMenuService.SettingsRequested += (_, _) => ShowSettingsFromMenu();
        _formSystemMenuService.ZoomLevelRequested += (_, e) => SetZoomLevel(e.ZoomLevel);

        _rdpService = new RdpClientService(panelRdp);
        _rdpService.Connected += RdpService_Connected;
        _rdpService.Disconnected += RdpService_Disconnected;
        _rdpService.FullScreenChanged += RdpService_FullScreenChanged;
        _rdpService.Minimized += RdpService_Minimized;

        LocalizationService.LanguageChanged += LocalizationService_LanguageChanged;
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        btnConnect.Text = L.Connect;
        btnNew.Text = L.New;
        btnSettings.Text = L.Settings;
        btnCancel.Text = L.Cancel;
        lbConnecting.Text = L.Connecting;
        lbRdp.Text = L.RemoteDesktopClient;
        lblVersion.Text = L.VersionLabel(AppInfo.Version);
    }

    private void LocalizationService_LanguageChanged(object? sender, EventArgs e)
    {
        ApplyLanguage();
        if (panelStartup.Visible)
            LoadRecentConnections();
    }

    private enum SettingsResult
    {
        Cancelled,
        Saved,
        Connect
    }

    /// <summary>
    /// Opens the settings dialog. "保存" persists and returns Saved (no connect);
    /// "连接" applies the settings in memory and returns Connect (no save);
    /// "取消" returns Cancelled.
    /// </summary>
    private SettingsResult ShowSettings(bool newConnection = false)
    {
        // For a brand-new connection start from defaults instead of the current
        // selection; otherwise edit a clone so Cancel leaves everything intact.
        var initialConnection = newConnection
            ? ConnectionSettings.Default.Clone()
            : _appSettings.Connection.Clone();
        var dialogSettings = new ApplicationSettings
        {
            Connection = initialConnection,
            NoAutoConnect = _appSettings.NoAutoConnect,
            NoCloseOnDisconnect = _appSettings.NoCloseOnDisconnect,
        };

        using var settingsDialog = new FormSettings(dialogSettings, Icon, panelRdp.Size);
        var dialogResult = settingsDialog.ShowDialog(this);

        if (dialogResult == DialogResult.Cancel)
            return SettingsResult.Cancelled;

        _appSettings.Connection = settingsDialog.UpdatedSettings.Connection;
        _formSystemMenuService.UpdateZoomCheckmarks(_appSettings.Connection.ScaleFactor);
        _formSizeEnforcementService.IsActive = _appSettings.Connection.AutoResize == true;
        UpdateWindowTitle();
        UpdateBadgeIcon();

        if (dialogResult == DialogResult.Yes)
        {
            // Saved: refresh the picker so the new/edited machine shows up, but
            // do not connect.
            if (panelStartup.Visible)
                LoadRecentConnections();
            return SettingsResult.Saved;
        }

        // DialogResult.OK = 连接: apply in memory and connect without saving.
        return SettingsResult.Connect;
    }

    private void ApplyDialogSettingsAndConnect()
    {
        _rdpService.FullScreen = _appSettings.Connection.ScreenMode == ScreenMode.FullScreen;
        // Temporary connection from the settings dialog: do not write to vault.
        _persistOnConnect = false;
        Connect();
    }

    private void ShowSettingsFromMenu()
    {
        var result = ShowSettings();
        if (result == SettingsResult.Connect)
        {
            if (_rdpService.IsConnected)
            {
                _rdpService.Reconnect(_appSettings.Connection);
                _persistOnConnect = true;
            }
            else
            {
                ApplyDialogSettingsAndConnect();
            }
        }
    }

    private void Connect()
    {
        // If no valid connection is configured, stay on the startup panel and let
        // the user pick (or type) a recent connection instead of forcing the editor.
        if (!_appSettings.Connection.IsValid())
        {
            panelStartup.Visible = true;
            LoadRecentConnections();
            return;
        }

        // Remember the picker's own size before switching, then restore this
        // machine's previously saved window size/position (if any).
        SaveWindowSettingsFor(null);
        _activeWindowHostname = _appSettings.Connection.Hostname;
        ApplyWindowSettingsFor(_activeWindowHostname);

        panelStartup.Visible = false;
        ShowConnectingMessage(L.ConnectingTo(_appSettings.Connection.Hostname));
        _rdpService.Connect(_appSettings.Connection);
    }

    private void AutoStartup()
    {
        // Only show the settings editor when the user explicitly asked to edit an
        // .rdp file. A plain double-click now lands on the startup panel where the
        // recent-connection picker is available.
        var editMode = _appSettings.EditRdpFile == true;
        if (editMode)
        {
            var result = ShowSettings();
            if (result == SettingsResult.Cancelled)
                return;
            if (result == SettingsResult.Connect)
            {
                ApplyDialogSettingsAndConnect();
                return;
            }
            // Saved: fall through to the normal startup flow below.
        }

        // A plain double-click (no command-line host/rdp) must NOT auto-connect:
        // stop at the picker so the user can choose which machine to open.
        // Auto-connect is kept only when a connection was given explicitly on the
        // command line, which is the documented behaviour.
        var autoConnectConfigured = _appSettings.NoAutoConnect != true;
        var autoConnectSuppressed = ModifierKeys.HasFlag(Keys.Shift) || ModifierKeys.HasFlag(Keys.Control);
        if (_hasCommandLineConnection && autoConnectConfigured && !autoConnectSuppressed)
        {
            _persistOnConnect = true;
            Connect();
        }
        else
        {
            panelStartup.Visible = true;
            LoadRecentConnections();
        }
    }

    private void Disconnect()
    {
        HideConnectingMessage();
        _rdpService.Disconnect();
    }

    private void ShowConnectingMessage(string message)
    {
        _connectionDelayCts?.Cancel();
        _connectionDelayCts?.Dispose();

        panelConnect.Visible = true;

        _connectionDelayCts = new CancellationTokenSource();
        var token = _connectionDelayCts.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(1000, token);
                await InvokeAsync(() =>
                {
                    lbConnecting.Text = message;
                    lbConnecting.Visible = true;
                    btnCancel.Visible = true;
                }, token);
            }
            catch (OperationCanceledException) { }
        }, token);
    }

    private void HideConnectingMessage()
    {
        panelConnect.Visible = false;
        lbConnecting.Visible = false;
        btnCancel.Visible = false;
        _connectionDelayCts?.Cancel();
        _connectionDelayCts?.Dispose();
        _connectionDelayCts = null;
    }

    private void ToggleFullScreen()
        => _rdpService.FullScreen = !_rdpService.FullScreen;

    private void ApplyWindowSettingsFor(string? hostname, bool allowMaximize = true, bool centerOnScreen = false)
    {
        // Restore to a normal window before applying size/position; setting
        // bounds while maximized is ignored by Windows.
        if (!allowMaximize && WindowState == FormWindowState.Maximized)
            WindowState = FormWindowState.Normal;

        var persisted = WindowPersistenceService.Load(hostname);
        if (persisted != null)
        {
            // The startup picker always opens as a normal (non-maximized)
            // window; a connected machine uses its own recorded window size.
            if (!allowMaximize)
                persisted.Maximized = false;

            if (centerOnScreen)
            {
                // Keep the picker's recorded size, but ignore its recorded
                // position so it can be centered every time it opens.
                this.ApplyWindowSettings(new WindowSettings
                {
                    WindowWidth = persisted.WindowWidth,
                    WindowHeight = persisted.WindowHeight,
                    Maximized = persisted.Maximized,
                });
            }
            else
            {
                this.ApplyWindowSettings(persisted);
            }
        }

        if (!allowMaximize && WindowState == FormWindowState.Maximized)
            WindowState = FormWindowState.Normal;

        if (centerOnScreen)
            this.CenterOnCurrentScreen();
    }

    private void SaveWindowSettingsFor(string? hostname)
    {
        // Don't persist geometry captured in full-screen mode.
        if (FormBorderStyle == FormBorderStyle.None)
            return;

        this.GetWindowSettings().Save(hostname);
    }

    private void UpdateWindowTitle()
    {
        var title = "RDPocket";
        if (!string.IsNullOrEmpty(_appSettings.RdpFilePath))
            title = $"({Path.GetFileNameWithoutExtension(_appSettings.RdpFilePath)}) - {title}";
        var name = _appSettings.Connection.DisplayName;
        if (!string.IsNullOrEmpty(name))
            title = $"{name} - {title}";
        Text = title;
    }

    private void SaveWindowSettings()
        => SaveWindowSettingsFor(_activeWindowHostname);

    private void SetZoomLevel(uint zoomPercent)
    {
        _appSettings.Connection.ScaleFactor = zoomPercent;
        _rdpService.Reconnect(_appSettings.Connection);
        _formSystemMenuService.UpdateZoomCheckmarks(_appSettings.Connection.ScaleFactor);
    }

    private void SetFullScreenMode(bool isFullScreen, bool isMultiMonitor)
    {
        if (isFullScreen)
        {
            _formResizeDetectionService.Enabled = false;
            _nonFullScreenState = WindowState;
            if (WindowState == FormWindowState.Maximized)
                WindowState = FormWindowState.Normal;

            _nonFullScreenBounds = Bounds;

            FormBorderStyle = FormBorderStyle.None;
            Bounds = GetTotalMonitorBounds(isMultiMonitor);
            _formResizeDetectionService.Enabled = true;
            _formResizeDetectionService.Resize();
        }
        else
        {
            _formResizeDetectionService.Enabled = false;
            FormBorderStyle = FormBorderStyle.Sizable;
            Bounds = _nonFullScreenBounds;
            WindowState = _nonFullScreenState;
            _formResizeDetectionService.Enabled = true;
            _formResizeDetectionService.Resize();
        }
    }

    private Rectangle GetTotalMonitorBounds(bool useAllMonitors)
    {
        if (!useAllMonitors)
        {
            var screen = Screen.FromControl(this);
            return screen.Bounds;
        }

        var screens = Screen.AllScreens;
        if (screens.Length == 0)
            return Screen.PrimaryScreen?.Bounds ?? new Rectangle();

        var minX = int.MaxValue;
        var minY = int.MaxValue;
        var maxX = int.MinValue;
        var maxY = int.MinValue;

        foreach (var screen in screens)
        {
            if (screen.Bounds.X < minX)
                minX = screen.Bounds.X;
            if (screen.Bounds.Y < minY)
                minY = screen.Bounds.Y;
            if (screen.Bounds.Right > maxX)
                maxX = screen.Bounds.Right;
            if (screen.Bounds.Bottom > maxY)
                maxY = screen.Bounds.Bottom;
        }

        return new Rectangle(minX, minY, maxX - minX, maxY - minY);
    }

    private void UpdateBadgeIcon()
    {
        const int size = 14;
        var x = Properties.Resources.AppIcon.Size.Width - size;
        var color = _appSettings.Connection.BadgeColor;
        Icon = _appSettings.Connection.Hostname.GenerateBadgeIcon(x, y: 0, size, size, color);
    }

    /// <summary>
    /// Called after the form handle has been created
    /// </summary>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        _formResizeDetectionService.AttachToWindow(Handle);
        _formSizeEnforcementService.AttachToWindow(this);
        _formSystemMenuService.AttachToWindow(this);
        _formSystemMenuService.UpdateZoomCheckmarks(_appSettings.Connection.ScaleFactor);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var escapeKeyPressed = keyData == Keys.Escape;
        var connectionActive = _rdpService.IsConnected;
        if (!escapeKeyPressed || connectionActive)
            return base.ProcessCmdKey(ref msg, keyData);

        Close();
        return true;
    }

    protected override void WndProc(ref Message m)
    {
        var shiftDown = ModifierKeys.HasFlag(Keys.Shift);
        var isFullScreen = _appSettings.Connection.ScreenMode == ScreenMode.FullScreen;
        var useAllMonitors = _appSettings.Connection.UseAllMonitors == true;
        var autoResizeIsActive = _appSettings.Connection.AutoResize == true;

        switch (m.Msg)
        {
            case Interop.WM_SYSCOMMAND:
                switch (m.WParam)
                {
                    case Interop.SC_MAXIMIZE when shiftDown || isFullScreen || useAllMonitors:
                        ToggleFullScreen();
                        return;
                }
                break;

            case Interop.WM_NCLBUTTONDBLCLK:
                switch (m.WParam)
                {
                    case Interop.HTCAPTION when shiftDown || isFullScreen || useAllMonitors:
                        ToggleFullScreen();
                        return;
                    case Interop.HTLEFT:
                    case Interop.HTRIGHT:
                    case Interop.HTTOP:
                    case Interop.HTTOPLEFT:
                    case Interop.HTTOPRIGHT:
                    case Interop.HTBOTTOM:
                    case Interop.HTBOTTOMLEFT:
                    case Interop.HTBOTTOMRIGHT:
                        if (autoResizeIsActive)
                            break;

                        if (_appSettings.Connection.Height.HasValue)
                            BeginInvoke(() => Height = _appSettings.Connection.Height.Value + 39);
                        if (_appSettings.Connection.Width.HasValue)
                            BeginInvoke(() => Width = _appSettings.Connection.Width.Value + 16);
                        return;
                }
                break;
        }

        base.WndProc(ref m);
    }

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connectionDelayCts?.Cancel();
            _connectionDelayCts?.Dispose();
            LocalizationService.LanguageChanged -= LocalizationService_LanguageChanged;
            _rdpService.Dispose();
            _formResizeDetectionService.Dispose();
            _formSizeEnforcementService.Dispose();
            _formSystemMenuService.Dispose();

            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void RdpService_Connected(object? sender, EventArgs e)
    {
        HideConnectingMessage();
        UpdateBadgeIcon();
        _formSystemMenuService.EnableMenuItem(Interop.SC_FULLSCREEN, true);
        if (_persistOnConnect)
            RecentConnectionsService.AddOrUpdate(_appSettings.Connection);

        // Window size is restored per machine in Connect(); no forced maximize.
    }

    private void RdpService_Disconnected(object? sender, DisconnectedEventArgs e)
    {
        if (e.IsReconnect)
            return;

        // Save this machine's current window geometry, then restore the picker's
        // own saved size/position (always non-maximized) before showing it again.
        SaveWindowSettingsFor(_activeWindowHostname);
        _activeWindowHostname = null;
        ApplyWindowSettingsFor(null, allowMaximize: false, centerOnScreen: true);

        panelStartup.Visible = true;
        LoadRecentConnections();
        _formSystemMenuService.EnableMenuItem(Interop.SC_FULLSCREEN, false);

        HideConnectingMessage();

        var originalIcon = Properties.Resources.AppIcon;
        if (Icon != originalIcon)
        {
            Icon?.Dispose();
            Icon = originalIcon;
        }

        var closeOnDisconnect = _appSettings.NoCloseOnDisconnect != true;
        var closeNotSuppressed = !(ModifierKeys.HasFlag(Keys.Shift) || ModifierKeys.HasFlag(Keys.Control));
        if (closeOnDisconnect && closeNotSuppressed && e.IsIntentionalDisconnect)
        {
            Close();
            Application.Exit();
        }
    }

    private void RdpService_FullScreenChanged(object? sender, FullScreenEventArgs e)
        => SetFullScreenMode(e.IsFullScreen, e.IsMultiMonitor);

    private void RdpService_Minimized(object? sender, EventArgs e)
        => WindowState = FormWindowState.Minimized;

    private void ResizeDetected(object? sender, EventArgs e)
    {
        if (WindowState != FormWindowState.Minimized)
            _rdpService.Reconnect();
    }

    private void FormRdpClient_Shown(object sender, EventArgs e)
    {
        // The picker owns its own window geometry; a machine's geometry is
        // applied in Connect() once the user selects it. The picker always
        // opens non-maximized.
        _activeWindowHostname = null;
        ApplyWindowSettingsFor(null, allowMaximize: false, centerOnScreen: true);
        UpdateWindowTitle();
        // Connection list is loaded by AutoStartup only when we actually stop at
        // the picker, so a command-line connection is never overwritten by item 0.
        AutoStartup();
    }

    private void FormRdpClient_FormClosing(object? sender, FormClosingEventArgs e)
        => SaveWindowSettings();

    private void btnConnect_Click(object? sender, EventArgs e)
    {
        // Connect to the highlighted machine card on the startup panel.
        if (panelStartup.Visible && ApplySelectedRecentConnection())
        {
            _persistOnConnect = true;
            Connect();
        }
    }

    /// <summary>
    /// Builds all saved connections as selectable, fully custom-drawn cards.
    /// FlowLayoutPanel handles wrapping and re-flow when the window is resized.
    /// </summary>
    private void LoadRecentConnections()
    {
        var connections = RecentConnectionsService.LoadAll()
            .Where(s => !string.IsNullOrWhiteSpace(s.Hostname))
            .OrderByDescending(s => s.LastConnected)
            .ToList();

        flowConnections.SuspendLayout();
        flowConnections.Controls.Clear();
        _selectedCard = null;
        _selectedConnection = null;

        foreach (var connection in connections)
        {
            var card = new ConnectionCard(connection);
            card.Click += ConnectionCard_Click;
            card.DoubleClick += ConnectionCard_DoubleClick;
            flowConnections.Controls.Add(card);
        }

        if (flowConnections.Controls.Count > 0)
        {
            SelectCard((ConnectionCard)flowConnections.Controls[0]);
        }
        else
        {
            var empty = new Label
            {
                Text = L.NoConnections,
                Font = new Font("Microsoft YaHei", 10F),
                ForeColor = Color.FromArgb(120, 128, 145),
                AutoSize = true,
                Margin = new Padding(12, 24, 12, 12),
            };
            flowConnections.Controls.Add(empty);
        }

        flowConnections.ResumeLayout(true);
    }

    private void ConnectionCard_Click(object? sender, EventArgs e)
    {
        if (sender is ConnectionCard card)
            SelectCard(card);
    }

    private void ConnectionCard_DoubleClick(object? sender, EventArgs e)
    {
        if (sender is ConnectionCard card)
        {
            SelectCard(card);
            if (ApplySelectedRecentConnection())
            {
                _persistOnConnect = true;
                Connect();
            }
        }
    }

    private void SelectCard(ConnectionCard card)
    {
        if (_selectedCard == card)
            return;

        if (_selectedCard != null)
            _selectedCard.Selected = false;

        _selectedCard = card;
        _selectedConnection = card.Connection;
        card.Selected = true;

        if (_selectedConnection != null)
            ApplySelectedRecentConnection();
    }

    /// <summary>
    /// Applies the highlighted card as the active settings.
    /// Returns true when a usable connection was applied.
    /// </summary>
    private bool ApplySelectedRecentConnection()
    {
        if (_selectedConnection == null)
            return false;

        _appSettings.Connection = _selectedConnection.Clone();
        _appSettings.Connection.MergeFrom(ConnectionSettings.Default);

        _appSettings.RdpFilePath = null;
        _formSizeEnforcementService.IsActive = _appSettings.Connection.AutoResize == true;
        _formSystemMenuService.UpdateZoomCheckmarks(_appSettings.Connection.ScaleFactor);
        UpdateWindowTitle();
        UpdateBadgeIcon();
        return _appSettings.Connection.IsValid();
    }

    private void btnSettings_Click(object? sender, EventArgs e)
    {
        var result = ShowSettings();
        if (result == SettingsResult.Connect)
            ApplyDialogSettingsAndConnect();
    }

    private void btnNew_Click(object? sender, EventArgs e)
    {
        var result = ShowSettings(newConnection: true);
        if (result == SettingsResult.Connect)
            ApplyDialogSettingsAndConnect();
    }

    private void btnCancel_Click(object sender, EventArgs e)
        => Disconnect();

    private void FormRdpClient_FormClosed(object sender, FormClosedEventArgs e)
        => Application.Exit();
}
