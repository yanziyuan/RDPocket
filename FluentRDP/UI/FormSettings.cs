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

        cmbLanguage.Items.Add("中文");
        cmbLanguage.Items.Add("English");
        cmbLanguage.SelectedIndex = LocalizationService.IsEnglish ? 1 : 0;
        cmbLanguage.SelectionChangeCommitted += cmbLanguage_SelectionChangeCommitted;

        InitializeEnumComboBoxes();

        Icon = icon;
        UpdatedSettings = settings;
        LoadConnectionSettingsToUi(UpdatedSettings.Connection);
        ApplyLanguage();
    }

    private void InitializeEnumComboBoxes()
    {
        PopulateLocalizedComboBoxes();

        var resolutionsWidths = _displayResolutions.Select(res => res.Width).Distinct().ToList();
        var resolutionsHeights = _displayResolutions.Select(res => res.Height).Distinct().ToList();
        foreach (var width in resolutionsWidths)
            cmbWidth.Items.Add(new ComboBoxItem<int>(width, width.ToString()));
        foreach (var height in resolutionsHeights)
            cmbHeight.Items.Add(new ComboBoxItem<int>(height, height.ToString()));
    }

    /// <summary>
    /// Rebuilds every localized drop-down with the current language. Replacing
    /// the item collection (instead of editing Display in place) forces the
    /// ComboBox to drop its cached item strings, so the drop-down itself shows
    /// the new language immediately.
    /// </summary>
    private void PopulateLocalizedComboBoxes()
    {
        var keyboard = GetComboBoxValue<KeyboardMode?>(cmbKeyboardMode);
        var audio = GetComboBoxValue<AudioPlaybackMode?>(cmbAudioMode);
        var capture = GetComboBoxValue<bool?>(cmbRedirectAudioCapture);
        var screen = GetComboBoxValue<ScreenModeOption>(cmbScreenMode);
        var scale = GetComboBoxValue<uint?>(cmbScaleFactor);
        var color = GetComboBoxValue<int?>(cmbColorDepth);
        var auth = GetComboBoxValue<AuthenticationLevel?>(cmbAuthenticationLevel);

        cmbKeyboardMode.Items.Clear();
        cmbKeyboardMode.Items.Add(new ComboBoxItem<KeyboardMode?>(KeyboardMode.OnLocalComputer, L.KeyboardLocal));
        cmbKeyboardMode.Items.Add(new ComboBoxItem<KeyboardMode?>(KeyboardMode.OnRemoteComputer, L.KeyboardRemote));
        cmbKeyboardMode.Items.Add(new ComboBoxItem<KeyboardMode?>(KeyboardMode.InFullScreenOnly, L.KeyboardFullScreen));
        SetComboBoxValue(cmbKeyboardMode, keyboard);

        cmbAudioMode.Items.Clear();
        cmbAudioMode.Items.Add(new ComboBoxItem<AudioPlaybackMode?>(AudioPlaybackMode.PlayOnLocal, L.AudioLocal));
        cmbAudioMode.Items.Add(new ComboBoxItem<AudioPlaybackMode?>(AudioPlaybackMode.PlayOnRemote, L.AudioRemote));
        cmbAudioMode.Items.Add(new ComboBoxItem<AudioPlaybackMode?>(AudioPlaybackMode.DoNotPlay, L.AudioNone));
        SetComboBoxValue(cmbAudioMode, audio);

        cmbRedirectAudioCapture.Items.Clear();
        cmbRedirectAudioCapture.Items.Add(new ComboBoxItem<bool?>(false, L.CaptureNone));
        cmbRedirectAudioCapture.Items.Add(new ComboBoxItem<bool?>(true, L.CaptureLocal));
        SetComboBoxValue(cmbRedirectAudioCapture, capture);

        cmbScreenMode.Items.Clear();
        cmbScreenMode.Items.Add(new ComboBoxItem<ScreenModeOption>(ScreenModeOption.Windowed, L.Windowed));
        cmbScreenMode.Items.Add(new ComboBoxItem<ScreenModeOption>(ScreenModeOption.FullScreen, L.FullScreen));
        cmbScreenMode.Items.Add(new ComboBoxItem<ScreenModeOption>(ScreenModeOption.UseAllMonitors, L.AllMonitors));
        SetComboBoxValue(cmbScreenMode, screen);

        cmbScaleFactor.Items.Clear();
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(null, L.SameAsHost));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(100, "100%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(125, "125%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(150, "150%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(175, "175%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(200, "200%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(250, "250%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(300, "300%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(400, "400%"));
        cmbScaleFactor.Items.Add(new ComboBoxItem<uint?>(500, "500%"));
        SetComboBoxValue(cmbScaleFactor, scale);

        cmbColorDepth.Items.Clear();
        cmbColorDepth.Items.Add(new ComboBoxItem<int?>(15, L.HighColor15));
        cmbColorDepth.Items.Add(new ComboBoxItem<int?>(16, L.HighColor16));
        cmbColorDepth.Items.Add(new ComboBoxItem<int?>(24, L.TrueColor24));
        cmbColorDepth.Items.Add(new ComboBoxItem<int?>(32, L.Highest32));
        SetComboBoxValue(cmbColorDepth, color);

        cmbAuthenticationLevel.Items.Clear();
        cmbAuthenticationLevel.Items.Add(new ComboBoxItem<AuthenticationLevel?>(AuthenticationLevel.ConnectWithoutWarning, L.AuthConnect));
        cmbAuthenticationLevel.Items.Add(new ComboBoxItem<AuthenticationLevel?>(AuthenticationLevel.DoNotConnect, L.AuthDoNotConnect));
        cmbAuthenticationLevel.Items.Add(new ComboBoxItem<AuthenticationLevel?>(AuthenticationLevel.WarnUser, L.AuthWarn));
        cmbAuthenticationLevel.Items.Add(new ComboBoxItem<AuthenticationLevel?>(AuthenticationLevel.NoRequirement, L.AuthNoRequirement));
        SetComboBoxValue(cmbAuthenticationLevel, auth);
    }

    private void ApplyLanguage()
    {
        UpdateSettingsTitle();
        lblLanguage.Text = L.Language;
        lblKeyboardMode.Text = L.WindowsKey;
        lblRedirectAudioCapture.Text = L.AudioInput;
        lblAudioPlaybackMode.Text = L.Playback;
        lblRedirectDrives.Text = L.LocalDrives;
        grpServerAuthentication.Text = L.ServerAuthentication;
        lblAuthenticationLevel.Text = L.InvalidCertificate;
        grpRedirection.Text = L.Redirection;
        chkRedirectSmartCards.Text = L.RedirectSmartCards;
        chkRedirectPrinters.Text = L.RedirectPrinters;
        chkRedirectClipboard.Text = L.RedirectClipboard;
        grpDisplay.Text = L.Display;
        lblSizing.Text = L.ScreenScaling;
        chkEnableBitmapPersistence.Text = L.BitmapPersistence;
        chkEnableCompression.Text = L.Compression;
        lblScreenMode.Text = L.ScreenMode;
        chkAutoResize.Text = L.AutoResize;
        chkSmartSizing.Text = L.SmartSizing;
        lblScaleFactor.Text = L.DpiScale;
        lblColorDepth.Text = L.ColorDepth;
        lblWidthHeight.Text = L.WidthHeight;
        grpConnection.Text = L.ConnectionGroup;
        lblAlias.Text = L.Alias;
        lblPassword.Text = L.Password;
        chkSavePassword.Text = L.SavePassword;
        chkEnableCredSsp.Text = L.CredSsp;
        lblUsername.Text = L.Username;
        lblHostname.Text = L.HostAddress;
        btnSave.Text = L.Save;
        btnCancel.Text = L.Cancel;
        btnConnect.Text = L.Connect;
        btnAbout.Text = L.About;
        grpExperience.Text = L.Experience;
        chkPinConnectionBar.Text = L.PinConnectionBar;
        chkDisplayConnectionBar.Text = L.ShowConnectionBar;
        lbBadgeColor.Text = L.BadgeColor;

        LocalizeComboBoxItems();
    }

    private void UpdateSettingsTitle()
        => Text = L.SettingsTitle(tbAlias.Text);

    private void LocalizeComboBoxItems()
        => PopulateLocalizedComboBoxes();

    private void cmbLanguage_SelectionChangeCommitted(object? sender, EventArgs e)
    {
        var language = cmbLanguage.SelectedIndex == 1 ? AppLanguage.English : AppLanguage.Chinese;
        LocalizationService.SetLanguage(language);
        ApplyLanguage();
    }

    private void btnAbout_Click(object? sender, EventArgs e)
    {
        using var aboutDialog = new FormAbout(Icon);
        aboutDialog.ShowDialog(this);
    }

    private void LoadConnectionSettingsToUi(ConnectionSettings settings)
    {
        UpdateSettingsTitle();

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
            var errorMessage = L.InvalidSettingsBody(validationErrors);

            MessageBox.Show(this, errorMessage, L.InvalidSettingsTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            e.Cancel = true;
            return;
        }

        // Always apply the edited values in memory so the caller can use them
        // (e.g. a temporary connection). Only the explicit "保存" button
        // (DialogResult.Yes) writes the connection to the vault; clicking
        // "连接" (DialogResult.OK) is a one-off connection and is not saved.
        UpdatedSettings.Connection = connectionSettings;
        if (DialogResult == DialogResult.Yes && !string.IsNullOrWhiteSpace(connectionSettings.Hostname))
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
        public string Display { get; set; }

        public T Value { get; }

        public ComboBoxItem(T value, string display)
        {
            Value = value;
            Display = display;
        }

        public override string ToString() => Display;
    }
}
