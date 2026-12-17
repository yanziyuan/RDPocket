using FluentRDP.Configuration;
using FluentRDP.Services;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FluentRDP.UI;

/// <summary>
/// A fully custom-drawn connection card. Everything (background, rounded
/// border, colour bar and text) is painted in one OnPaint pass with no child
/// controls, so mouse clicks always land on the card itself — Click and
/// DoubleClick fire reliably — and the border is never clipped by children.
/// </summary>
internal sealed class ConnectionCard : Control
{
    private static readonly Color BgNormal = Color.White;
    private static readonly Color BgSelected = Color.FromArgb(232, 240, 254);
    private static readonly Color BorderNormal = Color.FromArgb(214, 220, 232);
    private static readonly Color BorderSelected = Color.FromArgb(46, 105, 224);
    private static readonly Color TitleColor = Color.FromArgb(32, 38, 52);
    private static readonly Color DetailColor = Color.FromArgb(108, 116, 135);
    private static readonly Color HintColor = Color.FromArgb(150, 156, 170);

    private bool _selected;

    public ConnectionSettings Connection { get; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value)
                return;
            _selected = value;
            Invalidate();
        }
    }

    public ConnectionCard(ConnectionSettings connection)
    {
        Connection = connection ?? throw new ArgumentNullException(nameof(connection));

        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint |
                 ControlStyles.StandardClick |
                 ControlStyles.StandardDoubleClick, true);

        // Fully custom-drawn: match the FlowLayoutPanel background so the
        // rounded corners blend in. Control does not support Color.Transparent
        // unless SupportsTransparentBackColor is set, and an opaque background
        // avoids repaint artefacts while scrolling.
        BackColor = Color.FromArgb(250, 250, 252);
        Cursor = Cursors.Hand;
        Size = new Size(260, 92);
        Margin = new Padding(10, 8, 10, 8);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using var path = RoundedRectangle(rect, 10);

        // Background fill.
        using (var brush = new SolidBrush(_selected ? BgSelected : BgNormal))
            g.FillPath(brush, path);

        // Left colour bar, clipped to the rounded outline.
        var barColor = Connection.BadgeColor ?? BorderSelected;
        var clip = g.Save();
        g.SetClip(path);
        using (var barBrush = new SolidBrush(barColor))
            g.FillRectangle(barBrush, rect.X, rect.Y, 6, rect.Height);
        g.Restore(clip);

        // Text column.
        const int textLeft = 22;
        var textWidth = Width - textLeft - 14;
        using var titleFont = new Font("Microsoft YaHei", 11F, FontStyle.Bold);
        using var detailFont = new Font("Microsoft YaHei", 9F);
        using var hintFont = new Font("Microsoft YaHei", 8F);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };

        using var titleBrush = new SolidBrush(TitleColor);
        using var detailBrush = new SolidBrush(DetailColor);
        using var hintBrush = new SolidBrush(HintColor);

        g.DrawString(Connection.DisplayName, titleFont, titleBrush,
            new RectangleF(textLeft, 12, textWidth, 24), format);
        g.DrawString(BuildDetail(), detailFont, detailBrush,
            new RectangleF(textLeft, 36, textWidth, 20), format);
        g.DrawString(BuildPortHint(Connection), hintFont, hintBrush,
            new RectangleF(textLeft, 56, textWidth, 18), format);

        // Connect affordance on the right.
        using var arrowFont = new Font("Segoe UI", 18F);
        g.DrawString("›", arrowFont, hintBrush,
            new RectangleF(Width - 30, 8, 22, Height - 16), format);

        // Full rounded border drawn last so nothing clips it.
        using var pen = new Pen(_selected ? BorderSelected : BorderNormal, _selected ? 2 : 1);
        g.DrawPath(pen, path);
    }

    private string BuildDetail()
    {
        var user = string.IsNullOrWhiteSpace(Connection.Username) ? "" : $" · {Connection.Username}";
        return $"{Connection.Hostname}{user}";
    }

    private static string BuildPortHint(ConnectionSettings c)
    {
        var host = c.Hostname ?? string.Empty;
        var port = 3389;
        var lastColon = host.LastIndexOf(':');
        if (lastColon > 0 && !host.EndsWith("]") && int.TryParse(host[(lastColon + 1)..], out var parsed))
            port = parsed;
        return port == 3389 ? L.DefaultPort : L.Port(port);
    }

    private static GraphicsPath RoundedRectangle(Rectangle r, int radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
