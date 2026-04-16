using PCClubManager.Data.Repositories;
using PCClubManager.Helpers;
using PCClubManager.Models;

namespace PCClubManager.Forms.Panels;

public class StatisticsPanel : UserControl
{
    private readonly TransactionRepository _transactions = new();
    private readonly SessionRepository _sessions = new();
    private readonly ProductSaleRepository _sales = new();
    private readonly ShiftRepository _shifts = new();

    private DateTimePicker _dtpFrom = null!;
    private DateTimePicker _dtpTo = null!;
    private FlowLayoutPanel _cardsFlow = null!;
    private Panel _cardTotal = null!;
    private Panel _cardSession = null!;
    private Panel _cardShop = null!;
    private Panel _cardDeposit = null!;
    private Panel _cardCash = null!;
    private Panel _cardCardPay = null!;
    private Panel _cardSbp = null!;
    private Panel _cardCount = null!;
    private DataGridView _gridShifts = null!;

    public StatisticsPanel()
    {
        InitializeComponent();
        _ = LoadStats();
    }

    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        BackColor = UIHelper.BackDark;

        var lblTitle = UIHelper.CreateLabel("Статистика", UIHelper.FontTitle);
        lblTitle.Dock = DockStyle.Top;
        lblTitle.Padding = new Padding(4, 4, 0, 8);

        var dateRow = UIHelper.CreateToolbar();
        dateRow.Controls.Add(UIHelper.CreateLabel("С:"));
        _dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-7), Width = 130, Margin = new Padding(4) };
        dateRow.Controls.Add(_dtpFrom);
        dateRow.Controls.Add(UIHelper.CreateLabel("По:"));
        _dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1), Width = 130, Margin = new Padding(4) };
        dateRow.Controls.Add(_dtpTo);
        var btnCalc = UIHelper.CreateButton("Рассчитать", UIHelper.Accent, 120);
        btnCalc.Click += async (_, _) => await LoadStats();
        dateRow.Controls.Add(btnCalc);

        _cardsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 90,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = UIHelper.BackDark
        };
        _cardTotal = UIHelper.CreateStatCard("Общая выручка", "0 ₽", UIHelper.Warning);
        _cardSession = UIHelper.CreateStatCard("Сессии", "0 ₽", UIHelper.Cyan);
        _cardShop = UIHelper.CreateStatCard("Магазин", "0 ₽", UIHelper.Pink);
        _cardDeposit = UIHelper.CreateStatCard("Пополнения", "0 ₽", UIHelper.Success);
        _cardCash = UIHelper.CreateStatCard("Наличные", "0 ₽", UIHelper.Success);
        _cardCardPay = UIHelper.CreateStatCard("Карта", "0 ₽", UIHelper.Accent);
        _cardSbp = UIHelper.CreateStatCard("СБП", "0 ₽", UIHelper.Purple);
        _cardCount = UIHelper.CreateStatCard("Сессий", "0", UIHelper.TextPrimary);
        _cardsFlow.Controls.AddRange([_cardTotal, _cardSession, _cardShop, _cardDeposit, _cardCash, _cardCardPay, _cardSbp, _cardCount]);

        var lblShifts = UIHelper.CreateLabel("История смен", UIHelper.FontSubtitle);
        lblShifts.Dock = DockStyle.Top;
        lblShifts.Padding = new Padding(4, 8, 0, 6);

        _gridShifts = UIHelper.CreateGrid();
        _gridShifts.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 40 },
            new DataGridViewTextBoxColumn { Name = "Admin", HeaderText = "Администратор", Width = 140 },
            new DataGridViewTextBoxColumn { Name = "Start", HeaderText = "Начало", Width = 120 },
            new DataGridViewTextBoxColumn { Name = "End", HeaderText = "Конец", Width = 120 },
            new DataGridViewTextBoxColumn { Name = "Duration", HeaderText = "Длительность", Width = 100 },
            new DataGridViewTextBoxColumn { Name = "Revenue", HeaderText = "Выручка", Width = 100 }
        );

        Controls.Add(_gridShifts);
        Controls.Add(lblShifts);
        Controls.Add(_cardsFlow);
        Controls.Add(dateRow);
        Controls.Add(lblTitle);
    }

    private static void SetVal(Panel card, string value) { var l = UIHelper.GetStatValue(card); if (l != null) l.Text = value; }

    private async Task LoadStats()
    {
        try
        {
            var from = _dtpFrom.Value.Date;
            var to = _dtpTo.Value.Date;
            var transactions = (await _transactions.GetByDateRange(from, to)).ToList();
            var sessionsList = (await _sessions.GetByDateRange(from, to)).ToList();
            var sales = (await _sales.GetByDateRange(from, to)).ToList();

            double deposits = transactions.Where(t => t.Type == TransactionType.Deposit).Sum(t => t.Amount);
            double sessionPay = transactions.Where(t => t.Type == TransactionType.SessionPayment).Sum(t => t.Amount);
            double shopTotal = sales.Sum(s => s.TotalPrice);
            double cash = transactions.Where(t => t.PaymentMethod == PaymentMethod.Cash && t.Type == TransactionType.Deposit).Sum(t => t.Amount);
            double cardPay = transactions.Where(t => t.PaymentMethod == PaymentMethod.Card && t.Type == TransactionType.Deposit).Sum(t => t.Amount);
            double sbp = transactions.Where(t => t.PaymentMethod == PaymentMethod.SBP && t.Type == TransactionType.Deposit).Sum(t => t.Amount);
            double revenue = cash + cardPay + sbp;

            SetVal(_cardTotal, $"{revenue:N0} ₽");
            SetVal(_cardSession, $"{sessionPay:N0} ₽");
            SetVal(_cardShop, $"{shopTotal:N0} ₽");
            SetVal(_cardDeposit, $"{deposits:N0} ₽");
            SetVal(_cardCash, $"{cash:N0} ₽");
            SetVal(_cardCardPay, $"{cardPay:N0} ₽");
            SetVal(_cardSbp, $"{sbp:N0} ₽");
            SetVal(_cardCount, sessionsList.Count.ToString());

            var shifts = (await _shifts.GetAll()).Where(s => s.StartTime >= from && s.StartTime < to).ToList();
            _gridShifts.Rows.Clear();
            foreach (var s in shifts)
            {
                var data = await _shifts.GetShiftWithRevenue(s.Id);
                _gridShifts.Rows.Add(s.Id, s.AdminName, s.StartTime.ToString("dd.MM HH:mm"),
                    s.EndTime?.ToString("dd.MM HH:mm") ?? "Активна", s.Duration, $"{data.TotalRevenue:N0}₽");
            }
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }
}
