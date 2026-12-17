using FluentRDP.Services;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace FluentRDP.UI;

/// <summary>
/// About dialog with product information, sponsor message and the embedded
/// Alipay / WeChat Pay QR codes. The images are embedded resources, so the
/// dialog works from any install location without extra files.
/// Layout is measured at runtime so both languages fit without overlap.
/// </summary>
internal sealed class FormAbout : Form
{
    private const int ContentWidth = 672;
    private const int MarginLeft = 24;
    private const string ProjectUrl = "https://github.com/yanziyuan/RDPocket";
    private const string FeedbackEmail = "yanziyuanchn@foxmail.com";

    private Image? _alipayImage;
    private Image? _wechatImage;

    internal FormAbout(Icon? icon)
    {
        Text = L.AboutTitle;
        Icon = icon;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = new Font("Microsoft YaHei", 9F);

        var infoText = L.AboutBody(AppInfo.Version);
        var infoHeight = MeasureTextHeight(infoText) + 8;
        var info = new Label
        {
            Location = new Point(MarginLeft, 18),
            Size = new Size(ContentWidth, infoHeight),
            AutoSize = false,
            ForeColor = Color.FromArgb(55, 65, 81),
            Text = infoText,
        };
        Controls.Add(info);

        var projectY = info.Bottom + 8;
        Controls.Add(CreateLinkRow(L.ProjectLabel, ProjectUrl, projectY, ProjectUrl));

        var feedbackY = projectY + 24;
        Controls.Add(CreateLinkRow(L.FeedbackLabel, FeedbackEmail, feedbackY, "mailto:" + FeedbackEmail));

        var titleY = feedbackY + 24 + 14;
        var sponsorTitle = new Label
        {
            Location = new Point(MarginLeft, titleY),
            Size = new Size(ContentWidth, 26),
            AutoSize = false,
            ForeColor = Color.FromArgb(32, 38, 52),
            Text = L.SponsorTitle,
        };
        Controls.Add(sponsorTitle);

        _alipayImage = LoadResource("RDPocket.Assets.Sponsor.AlipayQr.png");
        _wechatImage = LoadResource("RDPocket.Assets.Sponsor.WeChatQr.png");

        var qrY = sponsorTitle.Bottom + 10;
        Controls.Add(CreateQrPanel(L.Alipay, _alipayImage, new Point(40, qrY)));
        Controls.Add(CreateQrPanel(L.WeChatPay, _wechatImage, new Point(380, qrY)));

        var sponsorY = qrY + 330 + 14;
        var sponsorText = L.SponsorText;
        var sponsorHeight = MeasureTextHeight(sponsorText) + 8;
        var sponsorLabel = new Label
        {
            Location = new Point(MarginLeft, sponsorY),
            Size = new Size(ContentWidth, sponsorHeight),
            AutoSize = false,
            ForeColor = Color.FromArgb(90, 98, 114),
            Text = sponsorText,
        };
        Controls.Add(sponsorLabel);

        var closeY = sponsorLabel.Bottom + 12;
        var closeButton = new Button
        {
            Location = new Point(611, closeY),
            Size = new Size(85, 27),
            DialogResult = DialogResult.Cancel,
            Text = L.Close,
        };
        AcceptButton = closeButton;
        CancelButton = closeButton;
        Controls.Add(closeButton);

        ClientSize = new Size(720, closeButton.Bottom + 14);
    }

    private int MeasureTextHeight(string text)
    {
        var size = TextRenderer.MeasureText(
            text,
            Font,
            new Size(ContentWidth, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        return size.Height;
    }

    private static LinkLabel CreateLinkRow(string label, string text, int y, string target)
    {
        var link = new LinkLabel
        {
            Location = new Point(MarginLeft, y),
            Size = new Size(ContentWidth, 20),
            AutoSize = false,
            ForeColor = Color.FromArgb(55, 65, 81),
            Text = label + text,
            LinkBehavior = LinkBehavior.HoverUnderline,
        };
        // Setting Text resets LinkArea, so assign the clickable range afterwards.
        link.LinkArea = new LinkArea(label.Length, text.Length);
        link.LinkClicked += (sender, args) => OpenLink(target);
        return link;
    }

    private static void OpenLink(string target)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            ShowOpenLinkFailed();
        }
        catch (InvalidOperationException)
        {
            ShowOpenLinkFailed();
        }
    }

    private static void ShowOpenLinkFailed()
        => MessageBox.Show(L.OpenLinkFailed, L.OpenLinkFailedTitle,
                           MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private Panel CreateQrPanel(string caption, Image? image, Point location)
    {
        var panel = new Panel
        {
            Location = location,
            Size = new Size(300, 330),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
        };

        var title = new Label
        {
            Location = new Point(8, 6),
            Size = new Size(284, 26),
            AutoSize = false,
            ForeColor = Color.FromArgb(32, 38, 52),
            TextAlign = ContentAlignment.MiddleCenter,
            Text = caption,
        };
        panel.Controls.Add(title);

        var picture = new PictureBox
        {
            Location = new Point(14, 36),
            Size = new Size(272, 272),
            BackColor = Color.White,
            SizeMode = PictureBoxSizeMode.Zoom,
            Image = image,
        };
        panel.Controls.Add(picture);

        return panel;
    }

    private static Image? LoadResource(string resourceName)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        if (stream == null)
            return null;

        // Clone into a standalone bitmap so the stream can be closed immediately.
        using var source = Image.FromStream(stream);
        return new Bitmap(source);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _alipayImage?.Dispose();
            _wechatImage?.Dispose();
        }

        base.Dispose(disposing);
    }
}
