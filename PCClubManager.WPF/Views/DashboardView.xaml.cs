using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;
using PCClubManager.WPF.Services;

namespace PCClubManager.WPF.Views;

public partial class DashboardView : UserControl
{
    private readonly ComputerRepository _computers = new();
    private readonly ShiftRepository _shifts = new();

    private TextBlock? _txtRevTotal;
    private ProgressBar? _pbCash, _pbCard, _pbSbp;
    private TextBlock? _txtCashAmt, _txtCardAmt, _txtSbpAmt;
    private TextBlock? _txtShop, _txtDepositSpent;

    private List<Computer> _lastPCs = new();
    private DispatcherTimer _dataTimer = null!;

    public DashboardView()
    {
        InitializeComponent();
        BuildSummaryStrip();
        _ = LoadData();
        _dataTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _dataTimer.Tick += async (_, _) => await LoadData();
        _dataTimer.Start();
    }

    private static Border ShellCard(double minWidth, double minHeight)
    {
        return new Border
        {
            MinWidth = minWidth,
            MinHeight = minHeight,
            Background = (Brush)Application.Current.FindResource("BackCard")!,
            BorderBrush = (Brush)Application.Current.FindResource("BorderBrush")!,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 12, 0),
            Padding = new Thickness(14, 12, 14, 12)
        };
    }

    private void BuildSummaryStrip()
    {
        CardsPanel.Children.Clear();

        var profile = ShellCard(200, 118);
        var u = AppState.CurrentUser;
        var pStack = new StackPanel();
        pStack.Children.Add(new TextBlock { Text = "Кассир", FontSize = 11, Foreground = (Brush)FindResource("TextSecondary")! });
        pStack.Children.Add(new TextBlock
        {
            Text = u?.FullName ?? "—",
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            Margin = new Thickness(0, 4, 0, 0),
            TextWrapping = TextWrapping.Wrap
        });
        var phone = u?.Phone;
        pStack.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(phone) ? "Телефон не указан" : phone,
            FontSize = 11,
            Foreground = (Brush)FindResource("TextSecondary")!,
            Margin = new Thickness(0, 6, 0, 0)
        });
        pStack.Children.Add(new TextBlock
        {
            Text = "Сейчас в системе",
            FontSize = 10,
            Foreground = (Brush)FindResource("Accent")!,
            Margin = new Thickness(0, 10, 0, 0)
        });
        profile.Child = pStack;
        CardsPanel.Children.Add(profile);

        var rev = ShellCard(320, 118);
        var revStack = new StackPanel();
        revStack.Children.Add(new TextBlock { Text = "Выручка (пополнения)", FontSize = 11, Foreground = (Brush)FindResource("TextSecondary")! });
        _txtRevTotal = new TextBlock
        {
            Text = "0 ₽",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            Margin = new Thickness(0, 2, 0, 8)
        };
        revStack.Children.Add(_txtRevTotal);

        var barBrush = (Brush)FindResource("Accent")!;
        _pbCash = AddRevenueChannelRow(revStack, "Наличные", barBrush, out _txtCashAmt);
        _pbCard = AddRevenueChannelRow(revStack, "Карта", barBrush, out _txtCardAmt);
        _pbSbp = AddRevenueChannelRow(revStack, "СБП", barBrush, out _txtSbpAmt);
        rev.Child = revStack;
        CardsPanel.Children.Add(rev);

        var shop = ShellCard(160, 118);
        var shopStack = new StackPanel();
        shopStack.Children.Add(new TextBlock { Text = "Товары", FontSize = 11, Foreground = (Brush)FindResource("TextSecondary")! });
        _txtShop = new TextBlock
        {
            Text = "0 ₽",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("TextPrimary")!,
            Margin = new Thickness(0, 6, 0, 0)
        };
        shopStack.Children.Add(_txtShop);
        shop.Child = shopStack;
        CardsPanel.Children.Add(shop);

        var dep = ShellCard(180, 118);
        var depStack = new StackPanel();
        depStack.Children.Add(new TextBlock { Text = "Списано с депозита", FontSize = 11, Foreground = (Brush)FindResource("TextSecondary")! });
        _txtDepositSpent = new TextBlock
        {
            Text = "0 ₽",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("TextPrimary")!,
            Margin = new Thickness(0, 6, 0, 0)
        };
        depStack.Children.Add(_txtDepositSpent);
        dep.Child = depStack;
        CardsPanel.Children.Add(dep);
    }

    private static ProgressBar AddRevenueChannelRow(StackPanel parent, string caption, Brush barForeground, out TextBlock amountLabel)
    {
        var td = (Brush)Application.Current.FindResource("TextSecondary")!;
        var tp = (Brush)Application.Current.FindResource("TextPrimary")!;

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        var cap = new TextBlock
        {
            Text = caption,
            FontSize = 10,
            Foreground = td,
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(cap, Dock.Left);
        header.Children.Add(cap);

        amountLabel = new TextBlock
        {
            Text = "0 ₽",
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = tp,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        DockPanel.SetDock(amountLabel, Dock.Right);
        header.Children.Add(amountLabel);
        parent.Children.Add(header);

        var pb = new ProgressBar
        {
            Maximum = 100,
            Value = 0,
            Style = (Style)Application.Current.FindResource("ThinProgressBar")!,
            Foreground = barForeground,
            Height = 6,
            Margin = new Thickness(0, 0, 0, 6)
        };
        parent.Children.Add(pb);
        return pb;
    }

    private async Task LoadData()
    {
        try
        {
            _lastPCs = (await _computers.GetAll()).ToList();
            UpdateStatusStrip();
            await LoadShiftData();
        }
        catch { /* ignore */ }
    }

    private async Task LoadShiftData()
    {
        if (AppState.CurrentShift == null)
        {
            LblShiftInfo.Text = "Нет активной смены — выручка и смена не привязаны.";
            ResetRevenueUi();
            return;
        }

        var s = await _shifts.GetShiftWithRevenue(AppState.CurrentShift.Id);
        LblShiftInfo.Text = $"Смена #{s.Id}  ·  Начало {s.StartTime:dd.MM HH:mm}  ·  Длительность {s.Duration}";

        var total = s.TotalRevenue;
        if (_txtRevTotal != null) _txtRevTotal.Text = $"{total:N0} ₽";
        if (_txtShop != null) _txtShop.Text = $"{s.ShopRevenue:N0} ₽";
        if (_txtDepositSpent != null) _txtDepositSpent.Text = $"{s.DepositSpent:N0} ₽";

        if (_txtCashAmt != null) _txtCashAmt.Text = $"{s.CashRevenue:N0} ₽";
        if (_txtCardAmt != null) _txtCardAmt.Text = $"{s.CardRevenue:N0} ₽";
        if (_txtSbpAmt != null) _txtSbpAmt.Text = $"{s.SbpRevenue:N0} ₽";

        if (total > 0 && _pbCash != null && _pbCard != null && _pbSbp != null)
        {
            _pbCash.Value = (double)(s.CashRevenue / total * 100m);
            _pbCard.Value = (double)(s.CardRevenue / total * 100m);
            _pbSbp.Value = (double)(s.SbpRevenue / total * 100m);
        }
        else
        {
            if (_pbCash != null) _pbCash.Value = 0;
            if (_pbCard != null) _pbCard.Value = 0;
            if (_pbSbp != null) _pbSbp.Value = 0;
        }
    }

    private void ResetRevenueUi()
    {
        if (_txtRevTotal != null) _txtRevTotal.Text = "0 ₽";
        if (_txtShop != null) _txtShop.Text = "0 ₽";
        if (_txtDepositSpent != null) _txtDepositSpent.Text = "0 ₽";
        if (_txtCashAmt != null) _txtCashAmt.Text = "0 ₽";
        if (_txtCardAmt != null) _txtCardAmt.Text = "0 ₽";
        if (_txtSbpAmt != null) _txtSbpAmt.Text = "0 ₽";
        if (_pbCash != null) _pbCash.Value = 0;
        if (_pbCard != null) _pbCard.Value = 0;
        if (_pbSbp != null) _pbSbp.Value = 0;
    }

    private void UpdateStatusStrip()
    {
        StatusStrip.Children.Clear();
        int total = _lastPCs.Count,
            free = _lastPCs.Count(c => c.Status == ComputerStatus.Free),
            occ = _lastPCs.Count(c => c.Status == ComputerStatus.Occupied),
            mnt = _lastPCs.Count(c => c.Status == ComputerStatus.Maintenance),
            res = _lastPCs.Count(c => c.Status == ComputerStatus.Reserved);

        void Square(string label, string val)
        {
            var b = new Border
            {
                Width = 76,
                Height = 76,
                CornerRadius = new CornerRadius(10),
                Background = (Brush)FindResource("BackDark")!,
                BorderBrush = (Brush)FindResource("BorderBrush")!,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 10, 0)
            };
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = val,
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("TextPrimary")!,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 10,
                Foreground = (Brush)FindResource("TextSecondary")!,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(4, 6, 4, 0),
                MaxWidth = 72
            });
            b.Child = sp;
            StatusStrip.Children.Add(b);
        }

        Square("Компьютеры", total.ToString());
        Square("Свободно", free.ToString());
        Square("Сеансы", occ.ToString());
        Square("Обслуживание", mnt.ToString());
        Square("Бронь", res.ToString());
    }
}
