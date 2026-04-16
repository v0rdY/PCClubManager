using PCClubManager.Data.Repositories;
using PCClubManager.Helpers;
using PCClubManager.Models;
using PCClubManager.Services;
using static PCClubManager.Helpers.InputDialog;

namespace PCClubManager.Forms.Panels;

public class DashboardPanel : UserControl
{
    private readonly ComputerRepository _computers = new();
    private readonly ShiftRepository _shifts = new();
    private readonly TariffRepository _tariffs = new();
    private readonly SessionRepository _sessions = new();
    private readonly SessionService _sessionService = new();
    private readonly BalanceService _balanceService = new();
    private readonly UserRepository _users = new();

    private FlowLayoutPanel _cardsFlow = null!;
    private FlowLayoutPanel _pcGrid = null!;
    private Label _lblStatus = null!;
    private Label _lblShiftInfo = null!;
    private Panel _cardCash = null!;
    private Panel _cardCard = null!;
    private Panel _cardSbp = null!;
    private Panel _cardTotal = null!;
    private Panel _cardDepositSpent = null!;
    private Panel _cardShop = null!;
    private Panel _cardDeposits = null!;
    private System.Windows.Forms.Timer _dataTimer = null!;
    private System.Windows.Forms.Timer _tickTimer = null!;
    private List<Computer> _lastComputers = new();
    private bool _gridBuilt;

    public DashboardPanel()
    {
        InitializeComponent();
        _ = LoadData();
        StartAutoRefresh();
    }

    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        BackColor = UIHelper.BackDark;

        var topOuter = new Panel { Dock = DockStyle.Top, Height = 180, BackColor = UIHelper.BackDark, Padding = new Padding(4) };

        var titleRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, Height = 50,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = UIHelper.BackDark, Padding = new Padding(0, 4, 0, 0)
        };

        var lblTitle = UIHelper.CreateLabel("\u0414\u0430\u0448\u0431\u043e\u0440\u0434", UIHelper.FontTitle);
        _lblShiftInfo = UIHelper.CreateLabel("", UIHelper.FontSmall);
        _lblShiftInfo.ForeColor = UIHelper.TextSecondary;
        _lblShiftInfo.Margin = new Padding(16, 14, 0, 0);
        titleRow.Controls.AddRange([lblTitle, _lblShiftInfo]);

        _cardsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true, AutoScroll = false,
            BackColor = UIHelper.BackDark, Padding = new Padding(0, 4, 0, 0)
        };

        _cardTotal = UIHelper.CreateStatCard("\u0412\u044b\u0440\u0443\u0447\u043a\u0430", "0 \u20bd", UIHelper.Warning);
        _cardCash = UIHelper.CreateStatCard("\u041d\u0430\u043b\u0438\u0447\u043d\u044b\u0435", "0 \u20bd", UIHelper.Success);
        _cardCard = UIHelper.CreateStatCard("\u041a\u0430\u0440\u0442\u0430", "0 \u20bd", UIHelper.Accent);
        _cardSbp = UIHelper.CreateStatCard("\u0421\u0411\u041f (\u043e\u043d\u043b\u0430\u0439\u043d)", "0 \u20bd", UIHelper.Purple);
        _cardDeposits = UIHelper.CreateStatCard("\u041f\u043e\u043f\u043e\u043b\u043d\u0435\u043d\u0438\u044f", "0 \u20bd", UIHelper.Success);
        _cardDepositSpent = UIHelper.CreateStatCard("\u0422\u0440\u0430\u0442\u044b \u0441 \u0434\u0435\u043f\u043e\u0437\u0438\u0442\u0430", "0 \u20bd", UIHelper.Cyan);
        _cardShop = UIHelper.CreateStatCard("\u0422\u043e\u0432\u0430\u0440\u044b", "0 \u20bd", UIHelper.Pink);
        _cardsFlow.Controls.AddRange([_cardTotal, _cardCash, _cardCard, _cardSbp, _cardDeposits, _cardDepositSpent, _cardShop]);

        topOuter.Controls.Add(_cardsFlow);
        topOuter.Controls.Add(titleRow);

        var statusBar = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = UIHelper.BackCard, Padding = new Padding(12, 0, 12, 0) };
        _lblStatus = new Label
        {
            Text = "\u0417\u0430\u0433\u0440\u0443\u0437\u043a\u0430...", Font = UIHelper.FontSmall,
            ForeColor = UIHelper.TextSecondary, Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        statusBar.Controls.Add(_lblStatus);

        var pcLabel = UIHelper.CreateLabel("\u041a\u0430\u0440\u0442\u0430 \u043a\u043e\u043c\u043f\u044c\u044e\u0442\u0435\u0440\u043e\u0432", UIHelper.FontSubtitle);
        pcLabel.Dock = DockStyle.Top;
        pcLabel.Padding = new Padding(4, 10, 0, 6);

        _pcGrid = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true,
            BackColor = UIHelper.BackDark, Padding = new Padding(4)
        };

        Controls.Add(_pcGrid);
        Controls.Add(pcLabel);
        Controls.Add(statusBar);
        Controls.Add(topOuter);
    }

    private async Task LoadData()
    {
        try
        {
            _lastComputers = (await _computers.GetAll()).ToList();
            if (!_gridBuilt)
            {
                RenderPCGrid(_lastComputers);
                _gridBuilt = true;
            }
            else
            {
                UpdatePCCards(_lastComputers);
            }
            UpdateStatusBar(_lastComputers);
            await LoadShiftData();
        }
        catch { }
    }

    private async Task LoadShiftData()
    {
        if (AppState.CurrentShift == null) return;
        var shift = await _shifts.GetShiftWithRevenue(AppState.CurrentShift.Id);
        SetCardValue(_cardCash, $"{shift.CashRevenue:N0} \u20bd");
        SetCardValue(_cardCard, $"{shift.CardRevenue:N0} \u20bd");
        SetCardValue(_cardSbp, $"{shift.SbpRevenue:N0} \u20bd");
        SetCardValue(_cardTotal, $"{shift.TotalRevenue:N0} \u20bd");
        SetCardValue(_cardDeposits, $"{shift.DepositRevenue:N0} \u20bd");
        SetCardValue(_cardDepositSpent, $"{shift.DepositSpent:N0} \u20bd");
        SetCardValue(_cardShop, $"{shift.ShopRevenue:N0} \u20bd");
        _lblShiftInfo.Text = $"\u0421\u043c\u0435\u043d\u0430 #{shift.Id}  |  \u041d\u0430\u0447\u0430\u043b\u043e: {shift.StartTime:HH:mm}  |  {shift.Duration}";
    }

    private static void SetCardValue(Panel card, string value)
    {
        var lbl = UIHelper.GetStatValue(card);
        if (lbl != null) lbl.Text = value;
    }

    private void UpdateStatusBar(List<Computer> computers)
    {
        int total = computers.Count;
        int free = computers.Count(c => c.Status == ComputerStatus.Free);
        int occupied = computers.Count(c => c.Status == ComputerStatus.Occupied);
        int maint = computers.Count(c => c.Status == ComputerStatus.Maintenance);
        _lblStatus.Text = $"\u041a\u043e\u043c\u043f\u044c\u044e\u0442\u0435\u0440\u044b: {total}     \u0421\u0432\u043e\u0431\u043e\u0434\u043d\u044b\u0435: {free}     \u0410\u043a\u0442\u0438\u0432\u043d\u044b\u0435 \u0441\u0435\u0430\u043d\u0441\u044b: {occupied}     \u041e\u0431\u0441\u043b\u0443\u0436\u0438\u0432\u0430\u043d\u0438\u0435: {maint}";
    }

    private void RenderPCGrid(IEnumerable<Computer> computers)
    {
        _pcGrid.SuspendLayout();
        _pcGrid.Controls.Clear();

        foreach (var pc in computers)
        {
            bool isOccupied = pc.Status == ComputerStatus.Occupied;

            Color statusColor = pc.Status switch
            {
                ComputerStatus.Free => Color.FromArgb(55, 55, 75),
                ComputerStatus.Occupied => UIHelper.Success,
                ComputerStatus.Maintenance => UIHelper.Warning,
                ComputerStatus.Reserved => UIHelper.Accent,
                _ => UIHelper.TextSecondary
            };

            Color cardBg = pc.Status switch
            {
                ComputerStatus.Free => UIHelper.BackCard,
                ComputerStatus.Occupied => Color.FromArgb(20, 50, 35),
                ComputerStatus.Maintenance => Color.FromArgb(50, 40, 15),
                ComputerStatus.Reserved => Color.FromArgb(20, 30, 55),
                _ => UIHelper.BackCard
            };

            var card = new Panel
            {
                Size = new Size(148, 108),
                BackColor = cardBg,
                Margin = new Padding(4),
                Cursor = Cursors.Hand,
                Tag = pc
            };
            card.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(60, statusColor), 1);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                using var brush = new SolidBrush(statusColor);
                e.Graphics.FillRectangle(brush, 0, 0, card.Width, 3);
            };

            var lblName = new Label
            {
                Text = pc.Name, Font = UIHelper.FontSubtitle,
                ForeColor = UIHelper.TextPrimary, BackColor = Color.Transparent,
                AutoSize = true, Location = new Point(8, 8)
            };

            var zoneColor = pc.ZoneColor != null ? ColorHelper.FromHex(pc.ZoneColor) : UIHelper.TextSecondary;
            var lblZone = new Label
            {
                Text = pc.ZoneName ?? "", Font = UIHelper.FontSmall,
                ForeColor = zoneColor, BackColor = Color.Transparent,
                AutoSize = true, Location = new Point(8, 32)
            };

            string infoText = pc.Status switch
            {
                ComputerStatus.Free => "\u0421\u0432\u043e\u0431\u043e\u0434\u0435\u043d",
                ComputerStatus.Occupied => pc.CurrentUser ?? "\u0417\u0430\u043d\u044f\u0442",
                ComputerStatus.Maintenance => "\u041e\u0431\u0441\u043b\u0443\u0436\u0438\u0432\u0430\u043d\u0438\u0435",
                ComputerStatus.Reserved => "\u0411\u0440\u043e\u043d\u044c",
                _ => ""
            };

            var lblInfo = new Label
            {
                Text = infoText, Font = UIHelper.FontSmall,
                ForeColor = pc.Status == ComputerStatus.Free ? UIHelper.TextSecondary : statusColor,
                BackColor = Color.Transparent, AutoSize = true,
                Location = new Point(8, 50), MaximumSize = new Size(132, 0)
            };

            string timeText = "";
            if (isOccupied && pc.SessionEnd.HasValue)
            {
                var remaining = pc.SessionEnd.Value - DateTime.Now;
                if (remaining.TotalSeconds > 0)
                    timeText = $"\u23f1 {(int)remaining.TotalHours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
                else
                    timeText = "\u23f1 \u0412\u0440\u0435\u043c\u044f \u0432\u044b\u0448\u043b\u043e!";
            }
            else if (isOccupied)
            {
                timeText = "\u23f1 \u043f\u043e\u0447\u0430\u0441\u043e\u0432\u043e\u0439";
            }

            var lblTime = new Label
            {
                Text = timeText, Font = UIHelper.FontSmall,
                ForeColor = UIHelper.Warning, BackColor = Color.Transparent,
                AutoSize = true, Location = new Point(8, 70)
            };

            card.Controls.AddRange([lblName, lblZone, lblInfo, lblTime]);

            // Right-click context menu
            var menu = BuildContextMenu(pc);
            card.ContextMenuStrip = menu;
            foreach (Control c in card.Controls) c.ContextMenuStrip = menu;

            var tt = new ToolTip();
            tt.SetToolTip(card, $"{pc.Name}\n{pc.Specs}\n\u0417\u043e\u043d\u0430: {pc.ZoneName}");

            _pcGrid.Controls.Add(card);
        }
        _pcGrid.ResumeLayout();
    }

    private ContextMenuStrip BuildContextMenu(Computer pc)
    {
        bool isOccupied = pc.Status == ComputerStatus.Occupied;
        bool isFree = pc.Status == ComputerStatus.Free;

        var menu = new ContextMenuStrip();
        menu.BackColor = Color.FromArgb(24, 24, 40);
        menu.ForeColor = UIHelper.TextPrimary;
        menu.Font = UIHelper.FontBody;
        menu.Renderer = new DarkMenuRenderer();
        menu.ShowImageMargin = true;

        // Header
        var header = new ToolStripLabel($"  {pc.Name}  —  {pc.ZoneName}")
        {
            ForeColor = UIHelper.Accent,
            Font = UIHelper.FontSubtitle,
            Padding = new Padding(4, 6, 4, 6)
        };
        menu.Items.Add(header);
        menu.Items.Add(new ToolStripSeparator());

        // Tariff submenu
        var tariffItem = new ToolStripMenuItem("\u0412\u044b\u0431\u0440\u0430\u0442\u044c \u0442\u0430\u0440\u0438\u0444");
        tariffItem.Enabled = isFree;
        if (isFree)
        {
            menu.Opening += async (_, _) =>
            {
                if (tariffItem.DropDownItems.Count > 0) return;
                var tariffList = (await _tariffs.GetByZone(pc.ZoneId)).ToList();
                if (tariffList.Count == 0)
                {
                    tariffItem.DropDownItems.Add(new ToolStripMenuItem("\u041d\u0435\u0442 \u0442\u0430\u0440\u0438\u0444\u043e\u0432") { Enabled = false });
                    return;
                }
                foreach (var t in tariffList)
                {
                    var tItem = new ToolStripMenuItem(t.DisplayName);
                    tItem.Click += (_, _) => _ = StartSessionFromMenu(pc, t);
                    tariffItem.DropDownItems.Add(tItem);
                }
            };
        }
        menu.Items.Add(tariffItem);

        menu.Items.Add(new ToolStripSeparator());

        // Deposit
        var depositItem = new ToolStripMenuItem("\u041f\u043e\u043f\u043e\u043b\u043d\u0438\u0442\u044c \u0434\u0435\u043f\u043e\u0437\u0438\u0442");
        depositItem.Enabled = isOccupied;
        if (isOccupied) depositItem.Click += (_, _) => _ = DepositFromMenu(pc);
        menu.Items.Add(depositItem);

        // End session
        var endItem = new ToolStripMenuItem("\u0417\u0430\u0432\u0435\u0440\u0448\u0438\u0442\u044c \u0441\u0435\u0430\u043d\u0441");
        endItem.Enabled = isOccupied;
        if (isOccupied) endItem.Click += (_, _) => _ = EndSessionFromMenu(pc);
        menu.Items.Add(endItem);

        menu.Items.Add(new ToolStripSeparator());

        // Maintenance toggle
        bool isMaint = pc.Status == ComputerStatus.Maintenance;
        var maintItem = new ToolStripMenuItem(isMaint ? "\u0421\u043d\u044f\u0442\u044c \u0441 \u043e\u0431\u0441\u043b\u0443\u0436\u0438\u0432\u0430\u043d\u0438\u044f" : "\u0420\u0435\u0436\u0438\u043c \u043e\u0431\u0441\u043b\u0443\u0436\u0438\u0432\u0430\u043d\u0438\u044f");
        maintItem.Enabled = isFree || isMaint;
        maintItem.Click += async (_, _) =>
        {
            var newStatus = isMaint ? ComputerStatus.Free : ComputerStatus.Maintenance;
            await _computers.UpdateStatus(pc.Id, newStatus);
            await LoadData();
        };
        menu.Items.Add(maintItem);

        return menu;
    }

    private async Task StartSessionFromMenu(Computer pc, Tariff tariff)
    {
        var clientLogin = InputDialog.Show(
            $"\u041f\u041a: {pc.Name} | \u0422\u0430\u0440\u0438\u0444: {tariff.DisplayName}\n\u0412\u0432\u0435\u0434\u0438\u0442\u0435 \u043b\u043e\u0433\u0438\u043d \u0438\u043b\u0438 \u0442\u0435\u043b\u0435\u0444\u043e\u043d \u043a\u043b\u0438\u0435\u043d\u0442\u0430:",
            "\u0417\u0430\u043f\u0443\u0441\u043a \u0441\u0435\u0441\u0441\u0438\u0438");
        if (string.IsNullOrWhiteSpace(clientLogin)) return;

        try
        {
            var clients = (await _users.SearchClients(clientLogin.Trim())).ToList();
            if (clients.Count == 0) { UIHelper.ShowError("\u041a\u043b\u0438\u0435\u043d\u0442 \u043d\u0435 \u043d\u0430\u0439\u0434\u0435\u043d"); return; }
            var client = clients[0];

            await _sessionService.StartSession(client.Id, pc.Id, tariff.Id);
            UIHelper.ShowSuccess($"\u0421\u0435\u0441\u0441\u0438\u044f \u0437\u0430\u043f\u0443\u0449\u0435\u043d\u0430: {pc.Name} \u2192 {client.FullName}");
            await LoadData();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async Task DepositFromMenu(Computer pc)
    {
        var session = await _sessions.GetActiveByComputer(pc.Id);
        if (session == null) { UIHelper.ShowError("\u041d\u0435\u0442 \u0430\u043a\u0442\u0438\u0432\u043d\u043e\u0439 \u0441\u0435\u0441\u0441\u0438\u0438"); return; }

        var input = InputDialog.Show(
            $"\u041a\u043b\u0438\u0435\u043d\u0442: {session.UserName}\n\u0412\u0432\u0435\u0434\u0438\u0442\u0435 \u0441\u0443\u043c\u043c\u0443:",
            "\u041f\u043e\u043f\u043e\u043b\u043d\u0438\u0442\u044c \u0434\u0435\u043f\u043e\u0437\u0438\u0442", clientAutocomplete: false);
        if (string.IsNullOrWhiteSpace(input)) return;

        if (!decimal.TryParse(input, out var amount) || amount <= 0) { UIHelper.ShowError("\u041d\u0435\u043a\u043e\u0440\u0440\u0435\u043a\u0442\u043d\u0430\u044f \u0441\u0443\u043c\u043c\u0430"); return; }

        try
        {
            await _balanceService.Deposit(session.UserId, amount, PaymentMethod.Cash);
            UIHelper.ShowSuccess($"\u0411\u0430\u043b\u0430\u043d\u0441 \u043f\u043e\u043f\u043e\u043b\u043d\u0435\u043d \u043d\u0430 {amount:N0}\u20bd");
            await LoadData();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async Task EndSessionFromMenu(Computer pc)
    {
        var session = await _sessions.GetActiveByComputer(pc.Id);
        if (session == null) { UIHelper.ShowError("\u041d\u0435\u0442 \u0430\u043a\u0442\u0438\u0432\u043d\u043e\u0439 \u0441\u0435\u0441\u0441\u0438\u0438"); return; }

        if (!UIHelper.Confirm($"\u0417\u0430\u0432\u0435\u0440\u0448\u0438\u0442\u044c \u0441\u0435\u0430\u043d\u0441?\n{pc.Name} \u2014 {session.UserName}")) return;

        try
        {
            var cost = await _sessionService.StopSession(session.Id);
            UIHelper.ShowSuccess($"\u0421\u0435\u0430\u043d\u0441 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043d. \u0421\u043f\u0438\u0441\u0430\u043d\u043e: {cost:N0}\u20bd");
            await LoadData();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private void UpdatePCCards(List<Computer> computers)
    {
        if (_pcGrid.Controls.Count != computers.Count)
        {
            _gridBuilt = false;
            RenderPCGrid(computers);
            _gridBuilt = true;
            return;
        }

        for (int i = 0; i < computers.Count; i++)
        {
            var pc = computers[i];
            var card = _pcGrid.Controls[i] as Panel;
            if (card == null) continue;

            card.Tag = pc;

            bool isOccupied = pc.Status == ComputerStatus.Occupied;
            Color statusColor = pc.Status switch
            {
                ComputerStatus.Free => Color.FromArgb(55, 55, 75),
                ComputerStatus.Occupied => UIHelper.Success,
                ComputerStatus.Maintenance => UIHelper.Warning,
                ComputerStatus.Reserved => UIHelper.Accent,
                _ => UIHelper.TextSecondary
            };
            Color cardBg = pc.Status switch
            {
                ComputerStatus.Free => UIHelper.BackCard,
                ComputerStatus.Occupied => Color.FromArgb(20, 50, 35),
                ComputerStatus.Maintenance => Color.FromArgb(50, 40, 15),
                ComputerStatus.Reserved => Color.FromArgb(20, 30, 55),
                _ => UIHelper.BackCard
            };
            card.BackColor = cardBg;

            var labels = card.Controls.OfType<Label>().ToList();
            if (labels.Count < 4) continue;

            string infoText = pc.Status switch
            {
                ComputerStatus.Free => "\u0421\u0432\u043e\u0431\u043e\u0434\u0435\u043d",
                ComputerStatus.Occupied => pc.CurrentUser ?? "\u0417\u0430\u043d\u044f\u0442",
                ComputerStatus.Maintenance => "\u041e\u0431\u0441\u043b\u0443\u0436\u0438\u0432\u0430\u043d\u0438\u0435",
                ComputerStatus.Reserved => "\u0411\u0440\u043e\u043d\u044c",
                _ => ""
            };
            labels[2].Text = infoText;
            labels[2].ForeColor = pc.Status == ComputerStatus.Free ? UIHelper.TextSecondary : statusColor;

            UpdateTimeLabel(labels[3], pc);

            var menu = BuildContextMenu(pc);
            card.ContextMenuStrip = menu;
            foreach (Control c in card.Controls) c.ContextMenuStrip = menu;

            card.Invalidate();
        }
    }

    private void UpdateTimers()
    {
        for (int i = 0; i < _pcGrid.Controls.Count && i < _lastComputers.Count; i++)
        {
            var card = _pcGrid.Controls[i] as Panel;
            if (card == null) continue;
            var labels = card.Controls.OfType<Label>().ToList();
            if (labels.Count < 4) continue;
            UpdateTimeLabel(labels[3], _lastComputers[i]);
        }
    }

    private static void UpdateTimeLabel(Label lbl, Computer pc)
    {
        if (pc.Status == ComputerStatus.Occupied && pc.SessionEnd.HasValue)
        {
            var remaining = pc.SessionEnd.Value - DateTime.Now;
            lbl.Text = remaining.TotalSeconds > 0
                ? $"\u23f1 {(int)remaining.TotalHours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}"
                : "\u23f1 \u0412\u0440\u0435\u043c\u044f \u0432\u044b\u0448\u043b\u043e!";
        }
        else if (pc.Status == ComputerStatus.Occupied)
        {
            lbl.Text = "\u23f1 \u043f\u043e\u0447\u0430\u0441\u043e\u0432\u043e\u0439";
        }
        else
        {
            lbl.Text = "";
        }
    }

    private void StartAutoRefresh()
    {
        _tickTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _tickTimer.Tick += (_, _) => UpdateTimers();
        _tickTimer.Start();

        _dataTimer = new System.Windows.Forms.Timer { Interval = 30000 };
        _dataTimer.Tick += async (_, _) => await LoadData();
        _dataTimer.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tickTimer?.Stop(); _tickTimer?.Dispose();
            _dataTimer?.Stop(); _dataTimer?.Dispose();
        }
        base.Dispose(disposing);
    }
}

public class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkColorTable()) { }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? UIHelper.TextPrimary : UIHelper.TextSecondary;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.Item.Selected && e.Item.Enabled)
        {
            using var brush = new SolidBrush(UIHelper.BackHover);
            e.Graphics.FillRectangle(brush, e.Item.ContentRectangle);
        }
        else
        {
            using var brush = new SolidBrush(Color.FromArgb(24, 24, 40));
            e.Graphics.FillRectangle(brush, e.Item.ContentRectangle);
        }
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        var rect = e.Item.ContentRectangle;
        using var pen = new Pen(UIHelper.Border);
        int y = rect.Top + rect.Height / 2;
        e.Graphics.DrawLine(pen, rect.Left + 4, y, rect.Right - 4, y);
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var brush = new SolidBrush(Color.FromArgb(24, 24, 40));
        e.Graphics.FillRectangle(brush, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var pen = new Pen(UIHelper.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = UIHelper.TextSecondary;
        base.OnRenderArrow(e);
    }
}

public class DarkColorTable : ProfessionalColorTable
{
    public override Color MenuBorder => UIHelper.Border;
    public override Color MenuItemBorder => Color.Transparent;
    public override Color MenuItemSelected => UIHelper.BackHover;
    public override Color MenuStripGradientBegin => Color.FromArgb(24, 24, 40);
    public override Color MenuStripGradientEnd => Color.FromArgb(24, 24, 40);
    public override Color MenuItemSelectedGradientBegin => UIHelper.BackHover;
    public override Color MenuItemSelectedGradientEnd => UIHelper.BackHover;
    public override Color MenuItemPressedGradientBegin => UIHelper.BackHover;
    public override Color MenuItemPressedGradientEnd => UIHelper.BackHover;
    public override Color ImageMarginGradientBegin => Color.FromArgb(24, 24, 40);
    public override Color ImageMarginGradientMiddle => Color.FromArgb(24, 24, 40);
    public override Color ImageMarginGradientEnd => Color.FromArgb(24, 24, 40);
    public override Color SeparatorDark => UIHelper.Border;
    public override Color SeparatorLight => Color.Transparent;
    public override Color ToolStripDropDownBackground => Color.FromArgb(24, 24, 40);
}
