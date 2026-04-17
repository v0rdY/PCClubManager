using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Views;

public partial class StatisticsView : UserControl
{
    private readonly TransactionRepository _tx = new();
    private readonly SessionRepository _sessions = new();
    private readonly ProductSaleRepository _sales = new();
    private readonly ShiftRepository _shifts = new();
    private readonly Dictionary<string, TextBlock> _vals = new();

    private DateTime _rangeFrom;
    private DateTime _rangeTo;
    private List<Transaction> _lastTxs = new();
    private List<ProductSale> _lastSales = new();
    private List<ShiftGridRow> _lastShifts = new();
    private readonly Dictionary<string, string> _summaryForExport = new();

    private sealed record ShiftGridRow(int Id, string Admin, string Start, string End, string Duration, string Deposits, string Shop, string Total);

    public StatisticsView()
    {
        InitializeComponent();
        DtpFrom.SelectedDate = DateTime.Today.AddDays(-90);
        DtpTo.SelectedDate = DateTime.Today;
        BuildCards();
        _ = LoadStats();
    }

    private void BuildCards()
    {
        AddCard("Выручка", "#FFF59E0B");
        AddCard("Сессии", "#FF06B6D4");
        AddCard("Магазин", "#FFEC4899");
        AddCard("Пополнения", "#FF22C55E");
        AddCard("Наличные", "#FF22C55E");
        AddCard("Карта", "#FF3B82F6");
        AddCard("СБП", "#FF8B5CF6");
        AddCard("Кол-во сессий", "#FFE6E6F5");
    }

    private void AddCard(string title, string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        var card = new Border
        {
            Width = 140,
            Height = 80,
            Background = (Brush)FindResource("BackCard"),
            BorderBrush = new SolidColorBrush(Color.FromArgb(50, color.R, color.G, color.B)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Margin = new Thickness(4),
            Padding = new Thickness(10, 8, 10, 8)
        };
        var s = new StackPanel();
        s.Children.Add(new TextBlock { Text = title, FontSize = 11, Foreground = (Brush)FindResource("TextSecondary") });
        var v = new TextBlock
        {
            Text = "0 ₽",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(color),
            Margin = new Thickness(0, 4, 0, 0)
        };
        s.Children.Add(v);
        card.Child = s;
        _vals[title] = v;
        CardsPanel.Children.Add(card);
    }

    private void BtnCalc_Click(object s, RoutedEventArgs e) => _ = LoadStats();

    private async Task LoadStats()
    {
        var fromDay = (DtpFrom.SelectedDate ?? DateTime.Today.AddDays(-90)).Date;
        var toDay = (DtpTo.SelectedDate ?? DateTime.Today).Date;
        if (toDay < fromDay)
            (fromDay, toDay) = (toDay, fromDay);

        var rangeEndExclusive = toDay.AddDays(1);
        _rangeFrom = fromDay;
        _rangeTo = toDay;

        var txs = (await _tx.GetByDateRange(fromDay, rangeEndExclusive)).ToList();
        var sess = (await _sessions.GetByDateRange(fromDay, rangeEndExclusive)).ToList();
        var sal = (await _sales.GetByDateRange(fromDay, rangeEndExclusive)).ToList();
        _lastTxs = txs;
        _lastSales = sal;

        double deposits = txs.Where(t => t.Type == TransactionType.Deposit).Sum(t => t.Amount);
        double sessionPay = txs.Where(t => t.Type == TransactionType.SessionPayment).Sum(t => t.Amount);
        double shop = sal.Sum(s => s.TotalPrice);
        double cash = txs.Where(t => t.PaymentMethod == PaymentMethod.Cash && t.Type == TransactionType.Deposit).Sum(t => t.Amount);
        double card = txs.Where(t => t.PaymentMethod == PaymentMethod.Card && t.Type == TransactionType.Deposit).Sum(t => t.Amount);
        double sbp = txs.Where(t => t.PaymentMethod == PaymentMethod.SBP && t.Type == TransactionType.Deposit).Sum(t => t.Amount);

        Set("Выручка", $"{cash + card + sbp:N0} ₽");
        Set("Сессии", $"{sessionPay:N0} ₽");
        Set("Магазин", $"{shop:N0} ₽");
        Set("Пополнения", $"{deposits:N0} ₽");
        Set("Наличные", $"{cash:N0} ₽");
        Set("Карта", $"{card:N0} ₽");
        Set("СБП", $"{sbp:N0} ₽");
        Set("Кол-во сессий", sess.Count.ToString());

        _summaryForExport.Clear();
        _summaryForExport["Выручка_нал_карта_сбп"] = $"{cash + card + sbp:F2}";
        _summaryForExport["Сессии_оплата"] = $"{sessionPay:F2}";
        _summaryForExport["Магазин"] = $"{shop:F2}";
        _summaryForExport["Пополнения"] = $"{deposits:F2}";
        _summaryForExport["Наличные"] = $"{cash:F2}";
        _summaryForExport["Карта"] = $"{card:F2}";
        _summaryForExport["СБП"] = $"{sbp:F2}";
        _summaryForExport["Количество_сессий"] = sess.Count.ToString(CultureInfo.InvariantCulture);

        RebuildCharts(fromDay, toDay, txs, sal, sessionPay, shop, deposits);

        var shifts = (await _shifts.GetByStartTimeRange(fromDay, rangeEndExclusive)).ToList();
        var rows = new List<ShiftGridRow>();
        foreach (var sh in shifts)
        {
            var d = await _shifts.GetShiftWithRevenue(sh.Id);
            var dep = d.TotalRevenue;
            var shopR = d.ShopRevenue;
            rows.Add(new ShiftGridRow(
                sh.Id,
                sh.AdminName ?? "—",
                sh.StartTime.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                sh.EndTime?.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) ?? "Активна",
                sh.Duration,
                $"{dep:N0} ₽",
                $"{shopR:N0} ₽",
                $"{dep + shopR:N0} ₽"));
        }

        _lastShifts = rows;
        GridShifts.ItemsSource = rows;
    }

    private void RebuildCharts(DateTime fromDay, DateTime toDayInclusive, List<Transaction> txs, List<ProductSale> sal,
        double totalSession, double totalShop, double totalDeposits)
    {
        DailyChartPanel.Children.Clear();
        BreakdownChartPanel.Children.Clear();

        Brush brSess = (Brush)FindResource("Cyan")!;
        Brush brShop = (Brush)FindResource("Pink")!;
        Brush brDep = (Brush)FindResource("Success")!;

        DailyChartPanel.Children.Add(BuildLegend(brSess, brShop, brDep));

        var daily = new Dictionary<DateTime, (double sess, double shop, double dep)>();
        for (var d = fromDay; d <= toDayInclusive; d = d.AddDays(1))
            daily[d] = (0, 0, 0);

        foreach (var t in txs)
        {
            var day = t.CreatedAt.Date;
            if (!daily.ContainsKey(day)) continue;
            var cur = daily[day];
            if (t.Type == TransactionType.SessionPayment)
                daily[day] = (cur.sess + t.Amount, cur.shop, cur.dep);
            else if (t.Type == TransactionType.Deposit)
                daily[day] = (cur.sess, cur.shop, cur.dep + t.Amount);
        }

        foreach (var s in sal)
        {
            var day = s.CreatedAt.Date;
            if (!daily.ContainsKey(day)) continue;
            var cur = daily[day];
            daily[day] = (cur.sess, cur.shop + s.TotalPrice, cur.dep);
        }

        foreach (var kv in daily.OrderBy(x => x.Key))
        {
            var (sess, shop, dep) = kv.Value;
            var dayTotal = sess + shop + dep;
            DailyChartPanel.Children.Add(BuildDayRow(kv.Key, sess, shop, dep, dayTotal, brSess, brShop, brDep));
        }

        BreakdownChartPanel.Children.Add(BuildLegend(brSess, brShop, brDep));
        var mx = Math.Max(Math.Max(totalSession, totalShop), totalDeposits);
        if (mx < 1) mx = 1;
        BreakdownChartPanel.Children.Add(BuildBreakdownRow("Оплата сессий", totalSession, mx, brSess));
        BreakdownChartPanel.Children.Add(BuildBreakdownRow("Магазин", totalShop, mx, brShop));
        BreakdownChartPanel.Children.Add(BuildBreakdownRow("Пополнения депозитов", totalDeposits, mx, brDep));
    }

    private static StackPanel BuildLegend(Brush sess, Brush shop, Brush dep)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        void Pill(string text, Brush b)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 16, 0) };
            sp.Children.Add(new Border
            {
                Width = 12,
                Height = 12,
                CornerRadius = new CornerRadius(2),
                Background = b,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
            sp.Children.Add(new TextBlock { Text = text, FontSize = 11, VerticalAlignment = VerticalAlignment.Center });
            p.Children.Add(sp);
        }

        Pill("Сессии", sess);
        Pill("Магазин", shop);
        Pill("Пополнения", dep);
        return p;
    }

    private static Grid BuildDayRow(DateTime day, double sess, double shop, double dep, double dayTotal,
        Brush brSess, Brush brShop, Brush brDep)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });

        var lbl = new TextBlock
        {
            Text = day.ToString("dd.MM"),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        Grid.SetColumn(lbl, 0);

        var barHost = new Grid { Height = 18, MinWidth = 40 };
        var t = dayTotal < 0.01 ? 1 : dayTotal;
        barHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(sess / t, GridUnitType.Star) });
        barHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(shop / t, GridUnitType.Star) });
        barHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(dep / t, GridUnitType.Star) });
        var b0 = new Border { Background = brSess, CornerRadius = new CornerRadius(4, 0, 0, 4) };
        var b1 = new Border { Background = brShop };
        var b2 = new Border { Background = brDep, CornerRadius = new CornerRadius(0, 4, 4, 0) };
        Grid.SetColumn(b0, 0);
        Grid.SetColumn(b1, 1);
        Grid.SetColumn(b2, 2);
        barHost.Children.Add(b0);
        barHost.Children.Add(b1);
        barHost.Children.Add(b2);
        Grid.SetColumn(barHost, 1);

        var sum = new TextBlock
        {
            Text = $"{dayTotal:N0} ₽",
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(8, 0, 0, 0)
        };
        Grid.SetColumn(sum, 2);

        grid.Children.Add(lbl);
        grid.Children.Add(barHost);
        grid.Children.Add(sum);
        return grid;
    }

    private Grid BuildBreakdownRow(string label, double value, double max, Brush brush)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        grid.Children.Add(new TextBlock
        {
            Text = $"{label} — {value:N0} ₽",
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 4)
        });

        var track = new Border
        {
            Height = 14,
            Background = (Brush)FindResource("TrackBarBg")!,
            CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var fill = new Border
        {
            Height = 14,
            HorizontalAlignment = HorizontalAlignment.Left,
            Width = 0,
            Background = brush,
            CornerRadius = new CornerRadius(4)
        };
        var overlay = new Grid();
        overlay.Children.Add(track);
        overlay.Children.Add(fill);
        Grid.SetRow(overlay, 1);
        grid.Children.Add(overlay);

        void UpdateFill()
        {
            var tw = track.ActualWidth;
            if (tw <= 0) return;
            var w = tw * (value / max);
            fill.Width = w <= 0 ? 0 : Math.Max(2, Math.Min(tw, w));
        }

        track.Loaded += (_, _) => UpdateFill();
        track.SizeChanged += (_, _) => UpdateFill();

        return grid;
    }

    private void Set(string k, string v)
    {
        if (_vals.TryGetValue(k, out var t)) t.Text = v;
    }

    private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = $"statistics_{_rangeFrom:yyyyMMdd}_{_rangeTo:yyyyMMdd}.csv"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine(
                $"Период;{_rangeFrom:yyyy-MM-dd HH:mm};{_rangeTo:yyyy-MM-dd HH:mm}");
            sb.AppendLine();
            sb.AppendLine("Сводка;Значение");
            foreach (var kv in _summaryForExport.OrderBy(x => x.Key))
                sb.AppendLine(CsvLine(kv.Key, kv.Value));
            sb.AppendLine();
            sb.AppendLine("По дням;Сессии;Магазин;Пополнения;Итого день");

            for (var d = _rangeFrom; d <= _rangeTo; d = d.AddDays(1))
            {
                double sess = 0, shop = 0, dep = 0;
                foreach (var t in _lastTxs.Where(x => x.CreatedAt.Date == d))
                {
                    if (t.Type == TransactionType.SessionPayment) sess += t.Amount;
                    else if (t.Type == TransactionType.Deposit) dep += t.Amount;
                }

                shop += _lastSales.Where(x => x.CreatedAt.Date == d).Sum(x => x.TotalPrice);
                var dayTot = sess + shop + dep;
                sb.AppendLine(
                    $"{d:yyyy-MM-dd};{sess.ToString("F2", CultureInfo.InvariantCulture)};{shop.ToString("F2", CultureInfo.InvariantCulture)};{dep.ToString("F2", CultureInfo.InvariantCulture)};{dayTot.ToString("F2", CultureInfo.InvariantCulture)}");
            }

            sb.AppendLine();
            sb.AppendLine("ID;Администратор;Начало;Конец;Длительность;Пополнения;Магазин;Всего");
            foreach (var r in _lastShifts)
                sb.AppendLine(CsvLine(
                    r.Id.ToString(CultureInfo.InvariantCulture),
                    r.Admin,
                    r.Start,
                    r.End,
                    r.Duration,
                    r.Deposits,
                    r.Shop,
                    r.Total));

            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show($"Файл сохранён:\n{dlg.FileName}", "Экспорт CSV", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Экспорт CSV", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string CsvLine(params string[] fields) =>
        string.Join(";", fields.Select(f =>
        {
            if (f.Contains(';') || f.Contains('"') || f.Contains('\n'))
                return $"\"{f.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
            return f;
        }));
}
