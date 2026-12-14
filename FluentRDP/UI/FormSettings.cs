using FluentRDP.Configuration;
using FluentRDP.Configuration.Enums;
using FluentRDP.Extensions;
using FluentRDP.Platform;
using FluentRDP.Services;
using FluentRDP.UI.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace FluentRDP.UI;

public partial class FormSettings : Form
{
    private readonly Size _currentRdpSize;
    private static readonly List<Size> _displayResolutions = Interop.GetAvailableDisplayResolutions();
    private bool _passwordLoaded;

    internal ApplicationSettings UpdatedSettings { get; private set; }

    internal FormSettings(ApplicationSettings settings, Icon? icon, Size currentRdpSize)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _currentRdpSize = currentRdpSize;

        InitializeComponent();
        InitializeEnumComboBoxes();

        Icon = icon;
        UpdatedSettings = settings;
        LoadConnectionSettingsToUi(UpdatedSettings.Connection);
    }

    private void InitializeEnumComboBoxes()
    {
        cmbKeyboardMode.Items.Add(new ComboBoxItem<KeyboardMode?>(KeyboardMode.OnLocalComputer, "本地计算机"));
        cmbKeyboardMode.Items.Add(new ComboBoxItem<KeyboardMode?>(KeyboardMode.OnRemoteComputer, "远程计算机"));
        cmbKeyboardMode.Items.Add(new ComboBoxItem<KeyboardMode?>(KeyboardMode.InFullScreenOnly, "仅全屏时"));
        cmbKeyboardMode.SelectedIndex = 0;

        cmbAudioMode.Items.Add(new ComboBoxItem<AudioPlaybackMode?>(AudioPlaybackMode.PlayOnLocal, "在本地播放"));
        cmbAudioMode.Items.Add(new ComboBoxItem<AudioPlaybackMode?>(AudioPlaybackMode.PlayOnRemote, "在远程播放"));
        cmbAudioMode.Items.Add(new ComboBoxItem<AudioPlaybackMode?>(AudioPlaybackMode.DoNotPlay, "不播放"));
        cmbAudioMode.SelectedIndex = 0;

        cmbRedirectAudioCapture.Items.Add(new ComboBoxItem<bool?>(false, "不录制"));
        cmbRedirectAudioCapture.Items.Add(new ComboBoxItem<bool?>(true, "从本机录制"));
        cmbRedirectAudioCapture.SelectedIndex = 0;

        cmbScreenMode.Items.Add(new ComboBoxItem<ScreenModeOption>(ScreenModeOption.Windowed, "窗口"));
        cmbScreenMode.Items.Add(new ComboBoxItem<ScreenModeOption>(ScreenModeOption.FullScreen, "全屏"));
        cmbScreenMode.Items.Add(new ComboBoxItem<ScreenModeOption>(ScreenModeOption.UseAllMonitors, "使用所有显示器"));
        cmbScreenMode.SelectedIndex = 0;

        var resolutionsWidths = _displayResolutions.Select(res => res.Width).Distinct().ToList();
        var resolutionsHeights = _displayResolutions.Select(res => res.Height).Distinct().ToList();
        foreach (var width in resolutionsWidths)
            cmbWidth.Items.Add(new ComboBoxItem<int>(width, width.ToString()));
        foreach (var height in resolutionsHeights)
            cmbHeight.Items.Add(new ComboBoxItem<int>(height, height.ToString()));

        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(null, "与主机相同"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(100, "100%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(125, "125%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(150, "150%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(175, "175%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(200, "200%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(250, "250%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(300, "300%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(400, "400%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(500, "500%"));
        cmbScaleFactor.SelectedIndex = 0;

        cmbColorDepth.Items.Add(new ComboBoxItem<int?>(15, "增强色（15 位）"));
        cmbColorDepth.Items.Add(new ComboBoxItem<int?>(16, "增强色（16 位）"));
        cmbColorDepth.Items.Add(new ComboBoxItem<int?>(24, "真彩色（24 位）"));
        cmbColorDepth.Items.Add(new ComboBoxItem<int?>(32, "最高质量（32 位）"));
        cmbColorDepth.SelectedIndex = 0;

        cmbAuthenticationLevel.Items.Add(new ComboBoxItem<AuthenticationLevel?>(AuthenticationLevel.ConnectWithoutWarning, "连接时不警告"));
        cmbAuthenticationLevel.Items.Add(new ComboBoxItem<AuthenticationLevel?>(AuthenticationLevel.DoNotConnect, "不连接"));
        cmbAuthenticationLevel.Items.Add(new ComboBoxItem<AuthenticationLevel?>(AuthenticationLevel.WarnUser, "警告用户"));
        cmbAuthenticationLevel.Items.Add(new ComboBoxItem<AuthenticationLevel?>(AuthenticationLevel.NoRequirement, "无要求"));
        cmbAuthenticationLevel.SelectedIndex = 0;
    }

    private void LoadConnectionSettingsToUi(ConnectionSettings settings)
    {
        Text = string.IsNullOrEmpty(settings.Alias)
            ? "设置 - RDPocket"
            : $"设置（{settings.Alias}）- RDPocket";

        var recentConnections = RecentConnectionsService.LoadAll()
            .OrderByDescending(x => x.LastConnected)
            .ToList();

        var recentHostnames = recentConnections
            .Select(setting => new ComboBoxItem<ConnectionSettings>(setting, setting.DisplayName))
            .Cast<object>()
            .ToArray();

        var recentUsernames = recentConnections
            .Select(setting => setting.Username.CombineUsernameAndDomain(setting.Domain))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct()
            .Cast<object>()
            .ToArray();

        cmbHostname.Items.Clear();
        cmbHostname.Items.AddRange(recentHostnames);
        cmbHostname.SelectedIndex = -1;

        cmbUsername.Items.Clear();
        cmbUsername.Items.AddRange(recentUsernames);
        cmbUsername.SelectedIndex = -1;

        cmbHostname.Text = settings.Hostname ?? string.Empty;
        tbAlias.Text = settings.Alias ?? string.Empty;
        cmbUsername.Text = settings.Username.CombineUsernameAndDomain(settings.Domain) ?? string.Empty;

        _passwordLoaded = !string.IsNullOrWhiteSpace(settings.Password);
        tbPassword.Text = settings.Password ?? string.Empty;
        chkSavePassword.Checked = _passwordLoaded;
        chkSavePassword.Enabled = !string.IsNullOrWhiteSpace(cmbHostname.Text) &&
                                  !string.IsNullOrWhiteSpace(cmbUsername.Text);

        chkEnableCredSsp.CheckState = GetCheckState(settings.EnableCredSsp);

        SetComboBoxValue(cmbKeyboardMode, settings.KeyboardMode);
        SetComboBoxValue(cmbAudioMode, settings.AudioPlaybackMode);
        SetComboBoxValue(cmbRedirectAudioCapture, settings.RedirectAudioCapture);
        tbRedirectDrives.Text = settings.RedirectDrives ?? string.Empty;
        chkRedirectClipboard.CheckState = GetCheckState(settings.RedirectClipboard);
        chkRedirectPrinters.CheckState = GetCheckState(settings.RedirectPrinters);
        chkRedirectSmartCards.CheckState = GetCheckState(settings.RedirectSmartCards);

        SetScreenModeComboBoxToUi(settings.ScreenMode, settings.UseAllMonitors);
        cmbWidth.Text = settings.Width.ToString();
        cmbHeight.Text = settings.Height.ToString();
        chkAutoResize.CheckState = GetCheckState(settings.AutoResize);
        chkSmartSizing.CheckState = GetCheckState(settings.SmartSizing);
        SetComboBoxValue(cmbScaleFactor, settings.ScaleFactor);
        SetComboBoxValue(cmbColorDepth, settings.ColorDepth);
        chkEnableCompression.CheckState = GetCheckState(settings.EnableCompression);
        chkEnableBitmapPersistence.CheckState = GetCheckState(settings.EnableBitmapPersistence);

        chkDisplayConnectionBar.CheckState = GetCheckState(settings.DisplayConnectionBar);
        chkPinConnectionBar.CheckState = GetCheckState(settings.PinConnectionBar);
        tbBadgeColor.Text = settings.BadgeColor?.ToColorString() ?? string.Empty;

        SetComboBoxValue(cmbAuthenticationLevel, settings.AuthenticationLevel);
    }

    private ConnectionSettings GetConnectionSettingsFromUi()
    {
        var screenModeOption = GetComboBoxValue<ScreenModeOption>(cmbScreenMode);
        var (screenMode, useAllMonitors) = GetScreenModeValuesFromUi(screenModeOption);

        var updatedConnectionSettings = UpdatedSettings.Connection.Clone();
        updatedConnectionSettings.Hostname = string.IsNullOrWhiteSpace(cmbHostname.Text) ? null : cmbHostname.Text;
        updatedConnectionSettings.Alias = string.IsNullOrWhiteSpace(tbAlias.Text) ? null : tbAlias.Text.Trim();

        var (username, domain) = cmbUsername.Text.ParseUsernameAndDomain();
        updatedConnectionSettings.Username = string.IsNullOrWhiteSpace(username) ? null : username;
        updatedConnectionSettings.Domain = string.IsNullOrWhiteSpace(domain) ? null : domain;
        updatedConnectionSettings.Password = string.IsNullOrWhiteSpace(tbPassword.Text) ? null : tbPassword.Text;
        updatedConnectionSettings.EnableCredSsp = GetBoolValue(chkEnableCredSsp.CheckState);

        updatedConnectionSettings.KeyboardMode = GetComboBoxValue<KeyboardMode?>(cmbKeyboardMode);
        updatedConnectionSettings.AudioPlaybackMode = GetComboBoxValue<AudioPlaybackMode?>(cmbAudioMode);
        updatedConnectionSettings.RedirectAudioCapture = GetComboBoxValue<bool?>(cmbRedirectAudioCapture);
        updatedConnectionSettings.RedirectDrives = string.IsNullOrWhiteSpace(tbRedirectDrives.Text) ? null : tbRedirectDrives.Text;
        updatedConnectionSettings.RedirectClipboard = GetBoolValue(chkRedirectClipboard.CheckState);
        updatedConnectionSettings.RedirectPrinters = GetBoolValue(chkRedirectPrinters.CheckState);
        updatedConnectionSettings.RedirectSmartCards = GetBoolValue(chkRedirectSmartCards.CheckState);

        updatedConnectionSettings.ScreenMode = screenMode;
        updatedConnectionSettings.UseAllMonitors = useAllMonitors;
        updatedConnectionSettings.Width = string.IsNullOrWhiteSpace(cmbWidth.Text) ? null : int.Parse(cmbWidth.Text);
        updatedConnectionSettings.Height = string.IsNullOrWhiteSpace(cmbHeight.Text) ? null : int.Parse(cmbHeight.Text);
        updatedConnectionSettings.AutoResize = GetBoolValue(chkAutoResize.CheckState);
        updatedConnectionSettings.SmartSizing = GetBoolValue(chkSmartSizing.CheckState);
        updatedConnectionSettings.ScaleFactor = GetComboBoxValue<uint?>(cmbScaleFactor);
        updatedConnectionSettings.ColorDepth = GetComboBoxValue<int?>(cmbColorDepth);
        updatedConnectionSettings.EnableCompression = GetBoolValue(chkEnableCompression.CheckState);
        updatedConnectionSettings.EnableBitmapPersistence = GetBoolValue(chkEnableBitmapPersistence.CheckState);

        updatedConnectionSettings.DisplayConnectionBar = GetBoolValue(chkDisplayConnectionBar.CheckState);
        updatedConnectionSettings.PinConnectionBar = GetBoolValue(chkPinConnectionBar.CheckState);
        updatedConnectionSettings.BadgeColor = string.IsNullOrWhiteSpace(tbBadgeColor.Text) ? null : tbBadgeColor.Text.ToColor();

        updatedConnectionSettings.AuthenticationLevel = GetComboBoxValue<AuthenticationLevel?>(cmbAuthenticationLevel);

        return updatedConnectionSettings;
    }

    private static (ScreenMode? screenMode, bool? useAllMonitors) GetScreenModeValuesFromUi(ScreenModeOption screenMode)
    {
        return screenMode switch
        {
            ScreenModeOption.Windowed => (ScreenMode.Windowed, false),
            ScreenModeOption.FullScreen => (ScreenMode.FullScreen, false),
            ScreenModeOption.UseAllMonitors => (ScreenMode.FullScreen, true),
            _ => throw new InvalidOperationException($"Invalid screen mode {screenMode}."),
        };
    }

    private void SetScreenModeComboBoxToUi(ScreenMode? screenMode, bool? useAllMonitors)
    {
        var screenModeOption = (screenMode, useAllMonitors) switch
        {
            (ScreenMode.FullScreen, true) => ScreenModeOption.UseAllMonitors,
            (ScreenMode.FullScreen, _) => ScreenModeOption.FullScreen,
            (ScreenMode.Windowed, _) => ScreenModeOption.Windowed,
            _ => throw new InvalidOperationException($"Invalid screen mode {screenMode}."),
        };

        SetComboBoxValue(cmbScreenMode, screenModeOption);
    }

    private static CheckState GetCheckState(bool? value)
    {
        if (!value.HasValue)
            return CheckState.Indeterminate;
        return value.Value ? CheckState.Checked : CheckState.Unchecked;
    }

    private static bool? GetBoolValue(CheckState checkState)
    {
        return checkState switch
        {
            CheckState.Checked => true,
            CheckState.Unchecked => false,
            _ => null
        };
    }

    private static T? GetComboBoxValue<T>(ComboBox comboBox)
    {
        if (comboBox.SelectedItem is ComboBoxItem<T> item)
            return item.Value;
        return default;
    }

    private static void SetComboBoxValue<T>(ComboBox comboBox, T value)
    {
        var indexToSelect = comboBox.Items
            .OfType<ComboBoxItem<T>>()
            .ToList()
            .FindIndex(item => item.Value?.Equals(value) == true);

        comboBox.SelectedIndex = Math.Max(0, indexToSelect);
    }

    private void UpdateSavePasswordState()
    {
        var hasHost = !string.IsNullOrWhiteSpace(cmbHostname.Text);
        var hasUser = !string.IsNullOrWhiteSpace(cmbUsername.Text);
        chkSavePassword.Enabled = hasHost && hasUser;
        if (!hasHost || !hasUser)
            chkSavePassword.Checked = false;
    }

    private static bool AllowDigitsOnly(char keyChar)
    {
        var isControlKey = char.IsControl(keyChar);
        var isDigit = char.IsDigit(keyChar);
        return !isControlKey && !isDigit;
    }

    private void AllowDigitsOnly(ComboBox? combobox)
    {
        if (combobox == null)
            return;

        var original = combobox.Text;
        var filtered = new string(original.Where(char.IsDigit).ToArray());
        if (original == filtered)
        {
            AdjustWidthAndHeightValues();
            return;
        }

        var selStart = Math.Max(0, combobox.SelectionStart);
        combobox.Text = filtered;
        combobox.SelectionStart = Math.Min(filtered.Length, selStart);

        AdjustWidthAndHeightValues();
    }

    private void AdjustWidthAndHeightValues()
    {
        if (chkAutoResize.Checked)
            return;

        if (string.IsNullOrWhiteSpace(cmbWidth.Text))
        {
            cmbWidth.Text = _currentRdpSize.Width.ToString();
            if (cmbWidth.Focused)
                cmbWidth.SelectAll();
        }

        if (string.IsNullOrWhiteSpace(cmbHeight.Text))
        {
            cmbHeight.Text = _currentRdpSize.Height.ToString();
            if (cmbHeight.Focused)
                cmbHeight.SelectAll();
        }
    }

    private void RemoveRecent(ComboBoxItem<ConnectionSettings> selectedItem)
    {
        if (string.IsNullOrWhiteSpace(selectedItem.Value.Hostname))
            return;

        RecentConnectionsService.Remove(selectedItem.Value.Hostname);
        cmbHostname.Items.Remove(selectedItem);
    }

    private void ChangeColor()
    {
        using var colorDialog = new ColorDialog();
        colorDialog.Color = panelBadgeColor.BackColor;
        var palette = BadgeColorService.Palette.OrderBy(x => x.GetHue()).Select(color => color.R | (color.G << 8) | (color.B << 16)).ToArray();
        colorDialog.CustomColors = palette;
        if (colorDialog.ShowDialog() != DialogResult.OK)
            return;

        panelBadgeColor.BackColor = colorDialog.Color;
        tbBadgeColor.Text = panelBadgeColor.BackColor.ToColorString();
    }

    private void cmbWidth_KeyPress(object sender, KeyPressEventArgs e)
        => e.Handled = AllowDigitsOnly(e.KeyChar);

    private void cmbWidth_TextChanged(object sender, EventArgs e)
        => AllowDigitsOnly(sender as ComboBox);

    private void cmbHeight_KeyPress(object sender, KeyPressEventArgs e)
        => e.Handled = AllowDigitsOnly(e.KeyChar);

    private void cmbHeight_TextChanged(object sender, EventArgs e)
        => AllowDigitsOnly(sender as ComboBox);

    private void chkAutoResize_CheckedChanged(object sender, EventArgs e)
    {
        if (chkAutoResize.Checked)
            chkSmartSizing.Checked = false;

        AdjustWidthAndHeightValues();
    }

    private void chkSmartSizing_CheckedChanged(object sender, EventArgs e)
    {
        if (chkSmartSizing.Checked)
            chkAutoResize.Checked = false;
    }

    private void cmbHostname_TextChanged(object? sender, EventArgs e)
    {
        if (!cmbHostname.DroppedDown)
            UpdateSavePasswordState();
    }

    private void cmbUsername_TextChanged(object? sender, EventArgs e)
    {
        if (!cmbUsername.DroppedDown)
            UpdateSavePasswordState();
    }

    private void cmbHostname_SelectionChangeCommitted(object sender, EventArgs e)
    {
        if (cmbHostname.SelectedItem is ComboBoxItem<ConnectionSettings> item)
            LoadConnectionSettingsToUi(item.Value);
    }

    private void cmbHostname_KeyDown(object sender, KeyEventArgs e)
    {
        var isShiftDelete = e is { Shift: true, KeyCode: Keys.Delete };
        if (!isShiftDelete)
            return;

        if (cmbHostname.SelectedItem is not ComboBoxItem<ConnectionSettings> selectedItem)
            return;

        RemoveRecent(selectedItem);
        e.Handled = true;
    }

    private void FormSettings_FormClosing(object sender, FormClosingEventArgs e)
    {
        // Cancel: discard everything.
        if (DialogResult == DialogResult.Cancel)
            return;

        var connectionSettings = GetConnectionSettingsFromUi();
        if (!connectionSettings.IsValid())
        {
            var validationErrors = connectionSettings.Validate();
            var errorMessage = $"""
                连接设置无效，原因如下：

                {string.Join(Environment.NewLine, validationErrors.Select(err => $"- {err}"))}
                """;

            MessageBox.Show(this, errorMessage, "连接设置无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            e.Cancel = true;
            return;
        }

        // Apply the edited settings and persist everything to the vault. Other
        // settings are always saved; the password is saved only when checked.
        UpdatedSettings.Connection = connectionSettings;
        if (!string.IsNullOrWhiteSpace(connectionSettings.Hostname))
            RecentConnectionsService.AddOrUpdate(connectionSettings, chkSavePassword.Checked);
    }

    private void panelBadgeColor_Click(object sender, EventArgs e)
        => ChangeColor();

    private void tbBadgeColor_TextChanged(object sender, EventArgs e)
    {
        var color = tbBadgeColor.Text.TryToColor();
        panelBadgeColor.BackColor = color ?? SystemColors.Window;
    }

    private enum ScreenModeOption
    {
        Windowed,
        FullScreen,
        UseAllMonitors
    }

    private class ComboBoxItem<T>
    {
        public string Display { get; }

        public T Value { get; }

        public ComboBoxItem(T value, string display)
        {
            Value = value;
            Display = display;
        }

        public override string ToString() => Display;
    }
}
