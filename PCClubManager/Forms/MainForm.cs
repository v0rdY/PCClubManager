using PCClubManager.Forms.Panels;
using PCClubManager.Helpers;
using PCClubManager.Services;

namespace PCClubManager.Forms;

public class MainForm : Form
{
    private readonly AuthService _auth = new();
    private Panel _sidebar = null!;
    private Panel _content = null!;
    private readonly List<Panel> _navItems = new();
    private Panel? _activeNav;

    public MainForm()
    {
        InitializeComponent();
        ActivateNav(0);
    }

    private void InitializeComponent()
    {
        Text = "PC Club Manager";
        Size = new Size(1400, 850);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        BackColor = UIHelper.BackDark;
        MinimumSize = new Size(1200, 700);

        _sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 220,
            BackColor = UIHelper.BackPanel
        };

        var logoPanel = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = UIHelper.BackPanel };
        var lblLogo = new Label
        {
            Text = "  PC CLUB",
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = UIHelper.Accent,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0)
        };
        logoPanel.Controls.Add(lblLogo);

        var userPanel = new Panel { Dock = DockStyle.Top, Height = 45, BackColor = UIHelper.BackPanel, Padding = new Padding(16, 4, 8, 4) };
        var lblUser = new Label
        {
            Text = AppState.CurrentUser?.FullName ?? "—",
            Font = UIHelper.FontSmall,
            ForeColor = UIHelper.TextSecondary,
            Dock = DockStyle.Top,
            AutoSize = true
        };
        var lblShift = new Label
        {
            Text = AppState.CurrentShift != null ? $"Смена #{AppState.CurrentShift.Id}" : "Нет смены",
            Font = UIHelper.FontSmall,
            ForeColor = UIHelper.TextSecondary,
            Dock = DockStyle.Top,
            AutoSize = true
        };
        userPanel.Controls.Add(lblShift);
        userPanel.Controls.Add(lblUser);

        var sep1 = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = UIHelper.Border };

        var navPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(8, 8, 8, 8),
            BackColor = UIHelper.BackPanel
        };

        AddNavItem(navPanel, "\u25C9  \u0414\u0430\u0448\u0431\u043e\u0440\u0434", () => SetPanel(new DashboardPanel()));
        AddNavItem(navPanel, "\u25A3  \u0421\u0435\u0441\u0441\u0438\u0438", () => SetPanel(new SessionsPanel()));
        AddNavItem(navPanel, "\u25C8  \u041a\u043b\u0438\u0435\u043d\u0442\u044b", () => SetPanel(new ClientsPanel()));
        AddNavItem(navPanel, "\u2637  \u041c\u0430\u0433\u0430\u0437\u0438\u043d", () => SetPanel(new ShopPanel()));
        AddNavItem(navPanel, "\u2630  \u0422\u0430\u0440\u0438\u0444\u044b", () => SetPanel(new TariffsPanel()));

        if (AppState.IsAdmin)
        {
            AddNavItem(navPanel, "\u25B7  \u0421\u0442\u0430\u0442\u0438\u0441\u0442\u0438\u043a\u0430", () => SetPanel(new StatisticsPanel()));
            AddNavItem(navPanel, "\u2692  \u0418\u043d\u0432\u0435\u043d\u0442\u0430\u0440\u044c", () => SetPanel(new InventoryPanel()));
            AddNavItem(navPanel, "\u2699  \u0423\u043f\u0440\u0430\u0432\u043b\u0435\u043d\u0438\u0435", () => SetPanel(new AdminPanel()));
        }

        var logoutPanel = new Panel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(8, 8, 8, 8), BackColor = UIHelper.BackPanel };
        var btnLogout = UIHelper.CreateButton("\u0417\u0430\u0432\u0435\u0440\u0448\u0438\u0442\u044c \u0441\u043c\u0435\u043d\u0443", UIHelper.Danger, 202, 38);
        btnLogout.Dock = DockStyle.Fill;
        btnLogout.Click += BtnLogout_Click;
        logoutPanel.Controls.Add(btnLogout);

        _sidebar.Controls.Add(navPanel);
        _sidebar.Controls.Add(sep1);
        _sidebar.Controls.Add(userPanel);
        _sidebar.Controls.Add(logoPanel);
        _sidebar.Controls.Add(logoutPanel);

        _content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UIHelper.BackDark,
            Padding = new Padding(16)
        };

        Controls.Add(_content);
        Controls.Add(_sidebar);
    }

    private void AddNavItem(FlowLayoutPanel parent, string text, Action onClick)
    {
        var panel = new Panel
        {
            Size = new Size(202, 40),
            BackColor = UIHelper.BackPanel,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 1, 0, 1)
        };

        var accentBar = new Panel
        {
            Size = new Size(3, 40),
            Dock = DockStyle.Left,
            BackColor = Color.Transparent
        };

        var lbl = new Label
        {
            Text = text,
            Font = UIHelper.FontBody,
            ForeColor = UIHelper.TextSecondary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0)
        };

        int idx = _navItems.Count;
        EventHandler click = (_, _) => ActivateNav(idx, onClick);

        panel.Click += click;
        lbl.Click += click;
        accentBar.Click += click;

        panel.MouseEnter += (_, _) => { if (panel != _activeNav) panel.BackColor = UIHelper.BackHover; };
        panel.MouseLeave += (_, _) => { if (panel != _activeNav) panel.BackColor = UIHelper.BackPanel; };
        lbl.MouseEnter += (_, _) => { if (panel != _activeNav) panel.BackColor = UIHelper.BackHover; };
        lbl.MouseLeave += (_, _) => { if (panel != _activeNav) panel.BackColor = UIHelper.BackPanel; };

        panel.Controls.Add(lbl);
        panel.Controls.Add(accentBar);
        panel.Tag = onClick;

        parent.Controls.Add(panel);
        _navItems.Add(panel);
    }

    private void ActivateNav(int index, Action? onClick = null)
    {
        if (index >= _navItems.Count) return;

        if (_activeNav != null)
        {
            _activeNav.BackColor = UIHelper.BackPanel;
            var oldBar = _activeNav.Controls.OfType<Panel>().FirstOrDefault();
            if (oldBar != null) oldBar.BackColor = Color.Transparent;
            var oldLbl = _activeNav.Controls.OfType<Label>().FirstOrDefault();
            if (oldLbl != null) oldLbl.ForeColor = UIHelper.TextSecondary;
        }

        var panel = _navItems[index];
        panel.BackColor = Color.FromArgb(30, 30, 55);
        var bar = panel.Controls.OfType<Panel>().FirstOrDefault();
        if (bar != null) bar.BackColor = UIHelper.Accent;
        var label = panel.Controls.OfType<Label>().FirstOrDefault();
        if (label != null) label.ForeColor = UIHelper.TextPrimary;
        _activeNav = panel;

        if (onClick != null)
            onClick();
        else if (panel.Tag is Action action)
            action();
    }

    private void SetPanel(UserControl panel)
    {
        _content.Controls.Clear();
        panel.Dock = DockStyle.Fill;
        _content.Controls.Add(panel);
    }

    private async void BtnLogout_Click(object? sender, EventArgs e)
    {
        if (!UIHelper.Confirm("\u0417\u0430\u0432\u0435\u0440\u0448\u0438\u0442\u044c \u0441\u043c\u0435\u043d\u0443 \u0438 \u0432\u044b\u0439\u0442\u0438?")) return;
        try
        {
            await _auth.Logout();
            DialogResult = DialogResult.Retry;
            Close();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }
}
