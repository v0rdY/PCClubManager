using System.Drawing.Drawing2D;

namespace PCClubManager.Helpers;

public static class UIHelper
{
    // SmartShell-style dark palette
    public static readonly Color BackDark = Color.FromArgb(13, 13, 20);
    public static readonly Color BackPanel = Color.FromArgb(20, 20, 31);
    public static readonly Color BackCard = Color.FromArgb(26, 26, 46);
    public static readonly Color BackInput = Color.FromArgb(22, 22, 36);
    public static readonly Color BackHover = Color.FromArgb(36, 36, 58);
    public static readonly Color Border = Color.FromArgb(40, 40, 65);
    public static readonly Color Accent = Color.FromArgb(59, 130, 246);
    public static readonly Color AccentHover = Color.FromArgb(96, 165, 250);
    public static readonly Color TextPrimary = Color.FromArgb(230, 230, 245);
    public static readonly Color TextSecondary = Color.FromArgb(120, 120, 150);
    public static readonly Color Success = Color.FromArgb(34, 197, 94);
    public static readonly Color Warning = Color.FromArgb(245, 158, 11);
    public static readonly Color Danger = Color.FromArgb(239, 68, 68);
    public static readonly Color Purple = Color.FromArgb(139, 92, 246);
    public static readonly Color Pink = Color.FromArgb(236, 72, 153);
    public static readonly Color Cyan = Color.FromArgb(6, 182, 212);

    public static readonly Font FontTitle = new("Segoe UI", 18, FontStyle.Bold);
    public static readonly Font FontSubtitle = new("Segoe UI", 12, FontStyle.Bold);
    public static readonly Font FontBody = new("Segoe UI", 10);
    public static readonly Font FontSmall = new("Segoe UI", 8.5f);
    public static readonly Font FontBigValue = new("Segoe UI", 16, FontStyle.Bold);

    public static Button CreateButton(string text, Color? bgColor = null, int width = 140, int height = 36)
    {
        var bg = bgColor ?? Accent;
        var btn = new Button
        {
            Text = text,
            Size = new Size(width, height),
            FlatStyle = FlatStyle.Flat,
            BackColor = bg,
            ForeColor = TextPrimary,
            Font = FontBody,
            Cursor = Cursors.Hand,
            Margin = new Padding(4),
            Padding = new Padding(8, 0, 8, 0)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = ColorHelper.Lighten(bg, 0.15);
        return btn;
    }

    public static TextBox CreateTextBox(int width = 200)
    {
        return new TextBox
        {
            Width = width,
            Height = 32,
            BackColor = BackInput,
            ForeColor = TextPrimary,
            Font = FontBody,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(4)
        };
    }

    public static Label CreateLabel(string text, Font? font = null)
    {
        return new Label
        {
            Text = text,
            ForeColor = TextPrimary,
            Font = font ?? FontBody,
            AutoSize = true,
            Margin = new Padding(4, 7, 4, 4)
        };
    }

    public static Panel CreateCard(int width = 0, int height = 0)
    {
        var p = new Panel
        {
            BackColor = BackCard,
            Padding = new Padding(12),
            Margin = new Padding(4)
        };
        if (width > 0) p.Width = width;
        if (height > 0) p.Height = height;
        return p;
    }

    public static Panel CreateStatCard(string title, string value, Color accentColor, int width = 150, int height = 80)
    {
        var card = new Panel
        {
            Size = new Size(width, height),
            BackColor = BackCard,
            Margin = new Padding(4),
            Padding = new Padding(10, 8, 10, 8)
        };
        card.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(30, accentColor), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        var lblTitle = new Label
        {
            Text = title,
            Font = FontSmall,
            ForeColor = TextSecondary,
            AutoSize = true,
            Location = new Point(10, 8),
            BackColor = Color.Transparent
        };

        var lblValue = new Label
        {
            Text = value,
            Font = FontBigValue,
            ForeColor = accentColor,
            AutoSize = true,
            Location = new Point(10, 32),
            BackColor = Color.Transparent,
            Tag = "value"
        };

        card.Controls.AddRange([lblTitle, lblValue]);
        return card;
    }

    public static Label? GetStatValue(Panel card)
    {
        foreach (Control c in card.Controls)
            if (c is Label lbl && lbl.Tag?.ToString() == "value") return lbl;
        return null;
    }

    public static DataGridView CreateGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = BackPanel,
            ForeColor = TextPrimary,
            GridColor = Border,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            EnableHeadersVisualStyles = false,
            Font = FontBody,
            Margin = new Padding(0, 8, 0, 0)
        };

        grid.DefaultCellStyle.BackColor = BackPanel;
        grid.DefaultCellStyle.ForeColor = TextPrimary;
        grid.DefaultCellStyle.SelectionBackColor = BackHover;
        grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
        grid.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
        grid.RowTemplate.Height = 38;

        grid.ColumnHeadersDefaultCellStyle.BackColor = BackDark;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 6, 8, 6);
        grid.ColumnHeadersHeight = 42;

        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(22, 22, 38);

        return grid;
    }

    public static ComboBox CreateComboBox(int width = 200)
    {
        return new ComboBox
        {
            Width = width,
            Height = 32,
            BackColor = BackInput,
            ForeColor = TextPrimary,
            Font = FontBody,
            FlatStyle = FlatStyle.Flat,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(4)
        };
    }

    public static FlowLayoutPanel CreateToolbar()
    {
        return new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = BackDark,
            Padding = new Padding(0, 4, 0, 4)
        };
    }

    public static Panel CreateSeparator()
    {
        return new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Border, Margin = new Padding(0, 4, 0, 4) };
    }

    public static void ShowError(string message)
    {
        MessageBox.Show(message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static void ShowSuccess(string message)
    {
        MessageBox.Show(message, "Успешно", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static bool Confirm(string message)
    {
        return MessageBox.Show(message, "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            == DialogResult.Yes;
    }
}
