using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;
using PCClubManager.WPF.Services;

namespace PCClubManager.WPF.Views;

public partial class ClubMapView : UserControl
{
    private readonly ComputerRepository _computers = new();
    private readonly TariffRepository _tariffs = new();
    private readonly SessionRepository _sessions = new();
    private readonly SessionService _sessionService = new();
    private readonly BalanceService _balanceService = new();
    private readonly UserRepository _users = new();

    private readonly Dictionary<int, TextBlock> _pcTimeLabels = new();
    private List<Computer> _lastPCs = new();
    private DispatcherTimer _tickTimer = null!;
    private DispatcherTimer _dataTimer = null!;
    private Popup? _pcActionsPopup;

    public ClubMapView()
    {
        InitializeComponent();
        _ = LoadData();
        StartTimers();
    }

    private async Task LoadData()
    {
        try
        {
            _lastPCs = (await _computers.GetAll()).ToList();
            RenderPcGrid();
            UpdateStatusStrip();
        }
        catch { /* ignore */ }
    }

    private void UpdateStatusStrip()
    {
        StatusStrip.Children.Clear();
        int total = _lastPCs.Count,
            free = _lastPCs.Count(c => c.Status == ComputerStatus.Free),
            occ = _lastPCs.Count(c => c.Status == ComputerStatus.Occupied),
            mnt = _lastPCs.Count(c => c.Status == ComputerStatus.Maintenance),
            res = _lastPCs.Count(c => c.Status == ComputerStatus.Reserved);

        void Pill(string label, string val)
        {
            var b = new Border
            {
                CornerRadius = new CornerRadius(20),
                Background = (Brush)FindResource("BackDark")!,
                BorderBrush = (Brush)FindResource("BorderBrush")!,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 8, 0)
            };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = (Brush)FindResource("TextSecondary")!, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("TextPrimary")!, VerticalAlignment = VerticalAlignment.Center });
            b.Child = sp;
            StatusStrip.Children.Add(b);
        }

        Pill("Компьютеры", total.ToString());
        Pill("Свободно", free.ToString());
        Pill("Сеансы", occ.ToString());
        Pill("Обслуживание", mnt.ToString());
        Pill("Бронь", res.ToString());
    }

    private void RenderPcGrid()
    {
        _pcTimeLabels.Clear();
        PcGrid.Children.Clear();
        foreach (var pc in _lastPCs.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase))
            PcGrid.Children.Add(CreatePcCard(pc));
    }

    private static string PcDisplayNumber(string name)
    {
        var m = Regex.Match(name, @"\d+");
        return m.Success ? m.Value : name;
    }

    private Border CreatePcCard(Computer pc)
    {
        bool occ = pc.Status == ComputerStatus.Occupied;
        bool free = pc.Status == ComputerStatus.Free;
        bool maint = pc.Status == ComputerStatus.Maintenance;
        bool res = pc.Status == ComputerStatus.Reserved;

        bool vipZone = (pc.ZoneName?.Contains("VIP", StringComparison.OrdinalIgnoreCase) == true)
                       || (pc.ZoneColor?.Contains("8B5CF6", StringComparison.OrdinalIgnoreCase) == true);

        Color borderRgb = pc.Status switch
        {
            ComputerStatus.Occupied => vipZone
                ? Color.FromRgb(0xA8, 0x5C, 0xF0)
                : Color.FromRgb(0x1A, 0x73, 0xE8),
            ComputerStatus.Maintenance => Color.FromRgb(0xF5, 0x9E, 0x0B),
            ComputerStatus.Reserved => Color.FromRgb(0xA8, 0x5C, 0xF0),
            _ => Color.FromRgb(0x4A, 0x55, 0x68)
        };

        var borderBrush = new SolidColorBrush(borderRgb);
        var bg = new SolidColorBrush(occ
            ? Color.FromRgb(0x12, 0x18, 0x28)
            : Color.FromRgb(0x18, 0x1C, 0x24));

        var num = PcDisplayNumber(pc.Name);
        var footerIcon = occ ? "◷" : "⏻";
        var timeText = "";
        if (occ && pc.SessionEnd.HasValue)
        {
            var rem = pc.SessionEnd.Value - DateTime.Now;
            timeText = rem.TotalSeconds > 0
                ? $"{(int)rem.TotalHours:D2}:{rem.Minutes:D2}:{rem.Seconds:D2}"
                : "00:00";
        }
        else if (occ)
            timeText = "∞";
        else if (free)
            timeText = "—";
        else if (maint)
            timeText = "рем.";
        else if (res)
            timeText = "бронь";

        var timeTb = new TextBlock
        {
            Text = timeText,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(occ ? borderRgb : Color.FromRgb(0x94, 0xA3, 0xB8)),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0)
        };
        if (occ)
            _pcTimeLabels[pc.Id] = timeTb;

        var footer = new DockPanel { LastChildFill = false, Margin = new Thickness(10, 0, 10, 8) };
        var iconTb = new TextBlock
        {
            Text = footerIcon,
            FontSize = 11,
            Foreground = new SolidColorBrush(occ ? borderRgb : Color.FromRgb(0x6B, 0x72, 0x80)),
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(iconTb, Dock.Left);
        footer.Children.Add(iconTb);
        footer.Children.Add(timeTb);

        var grid = new Grid { Margin = new Thickness(10, 10, 10, 0) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var title = new TextBlock
        {
            Text = num,
            FontSize = 26,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White
        };
        Grid.SetRow(title, 0);
        grid.Children.Add(title);

        Brush zoneBrush = (Brush)FindResource("TextSecondary")!;
        if (!string.IsNullOrEmpty(pc.ZoneColor))
        {
            try { zoneBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(pc.ZoneColor)); }
            catch { /* ignore */ }
        }

        var zone = new TextBlock
        {
            Text = pc.ZoneName ?? "",
            FontSize = 10,
            Foreground = zoneBrush,
            Margin = new Thickness(0, 2, 0, 0)
        };
        Grid.SetRow(zone, 1);
        grid.Children.Add(zone);

        var mid = new TextBlock
        {
            Text = occ ? (pc.CurrentUser ?? "Занят") : (free ? "Свободен" : maint ? "Обслуживание" : res ? "Бронь" : ""),
            FontSize = 11,
            Foreground = (Brush)FindResource("TextSecondary")!,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 100,
            Margin = new Thickness(0, 6, 0, 0),
            VerticalAlignment = VerticalAlignment.Top
        };
        Grid.SetRow(mid, 2);
        grid.Children.Add(mid);

        Grid.SetRow(footer, 3);
        grid.Children.Add(footer);

        var card = new Border
        {
            Width = 108,
            MinHeight = 112,
            Background = bg,
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 10, 10),
            Cursor = Cursors.Hand,
            Child = grid,
            ToolTip = $"{pc.Name}\n{pc.Specs}\nЗона: {pc.ZoneName}",
            Tag = pc
        };

        card.PreviewMouseRightButtonDown += (_, e) => e.Handled = true;
        card.PreviewMouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            // Открываем после MouseUp: иначе StaysOpen=False и отпускание ПКМ считается кликом «снаружи» и меню схлопывается.
            OpenPcActionsFlyout(card, pc);
        };
        return card;
    }

    private static Button MakeFlyoutActionRow(string text, bool enabled, RoutedEventHandler? click, Brush? foregroundIfEnabled = null)
    {
        var b = new Button
        {
            Content = text,
            IsEnabled = enabled,
            Style = (Style)Application.Current.FindResource("ActionFlyoutButton")!,
        };
        if (foregroundIfEnabled != null && enabled)
            b.Foreground = foregroundIfEnabled;
        if (click != null)
            b.Click += click;
        return b;
    }

    private void OpenPcActionsFlyout(Border card, Computer pc)
    {
        bool occ = pc.Status == ComputerStatus.Occupied;
        bool free = pc.Status == ComputerStatus.Free;
        bool maint = pc.Status == ComputerStatus.Maintenance;

        _pcActionsPopup?.SetValue(Popup.IsOpenProperty, false);

        var thisPopup = new Popup
        {
            StaysOpen = false,
            AllowsTransparency = true,
            Placement = PlacementMode.MousePoint,
            PlacementTarget = card,
        };
        _pcActionsPopup = thisPopup;
        void CloseThisFlyout() => thisPopup.IsOpen = false;

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = $"{pc.Name}  ·  {pc.ZoneName}",
            Style = (Style)FindResource("ActionFlyoutHeader")!,
        });
        stack.Children.Add(new Border { Style = (Style)FindResource("ActionFlyoutSeparator")! });

        Popup? tariffFlyout = null;
        var btnTariff = MakeFlyoutActionRow("Выбрать тариф  ▸", free, null);
        if (free)
        {
            var tariffList = new StackPanel();
            var tariffScroll = new ScrollViewer
            {
                MaxHeight = 280,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = tariffList,
            };
            var tariffShell = new Border
            {
                Style = (Style)FindResource("ActionFlyoutPanel")!,
                Child = tariffScroll,
                MinWidth = 200,
            };
            tariffFlyout = new Popup
            {
                StaysOpen = false,
                AllowsTransparency = true,
                Placement = PlacementMode.Right,
                HorizontalOffset = -2,
                VerticalOffset = -4,
                Child = tariffShell,
            };
            var tariffsLoaded = false;
            btnTariff.Click += async (_, _) =>
            {
                if (!tariffsLoaded)
                {
                    tariffsLoaded = true;
                    tariffList.Children.Clear();
                    var tariffs = (await _tariffs.GetByZone(pc.ZoneId)).ToList();
                    if (tariffs.Count == 0)
                        tariffList.Children.Add(MakeFlyoutActionRow("Нет тарифов", false, null));
                    else
                    {
                        foreach (var t in tariffs)
                        {
                            var t0 = t;
                            tariffList.Children.Add(MakeFlyoutActionRow(t.DisplayName, true, (_, _) =>
                            {
                                tariffFlyout!.IsOpen = false;
                                CloseThisFlyout();
                                _ = StartSession(pc, t0);
                            }));
                        }
                    }
                }

                tariffFlyout!.PlacementTarget = btnTariff;
                tariffFlyout.IsOpen = true;
            };
        }

        stack.Children.Add(btnTariff);

        stack.Children.Add(MakeFlyoutActionRow("Забронировать", free, (_, _) =>
        {
            CloseThisFlyout();
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () => OpenBookForPc(pc));
        }));

        stack.Children.Add(MakeFlyoutActionRow("Пополнить депозит", occ, async (_, _) =>
        {
            CloseThisFlyout();
            await DepositForPc(pc);
        }));

        var endBrush = (Brush)Application.Current.FindResource("Danger")!;
        stack.Children.Add(MakeFlyoutActionRow("Завершить сеанс", occ, async (_, _) =>
        {
            CloseThisFlyout();
            await EndSession(pc);
        }, endBrush));

        stack.Children.Add(new Border { Style = (Style)FindResource("ActionFlyoutSeparator")! });

        stack.Children.Add(MakeFlyoutActionRow(maint ? "Снять с обслуживания" : "Режим обслуживания", free || maint,
            async (_, _) =>
            {
                CloseThisFlyout();
                await _computers.UpdateStatus(pc.Id, maint ? ComputerStatus.Free : ComputerStatus.Maintenance);
                await LoadData();
            }));

        var shell = new Border
        {
            Child = stack,
            Style = (Style)FindResource("ActionFlyoutPanel")!,
        };

        thisPopup.Child = shell;
        thisPopup.IsOpen = true;
    }

    private void OpenBookForPc(Computer pc)
    {
        var owner = Window.GetWindow(this);
        var dlg = new QuickBookWindow(pc);
        if (owner != null) dlg.Owner = owner;
        dlg.ShowDialog();
        _ = LoadData();
    }

    private async Task StartSession(Computer pc, Tariff tariff)
    {
        var dlg = new InputDialog($"ПК: {pc.Name} | Тариф: {tariff.DisplayName}\nВведите логин или телефон клиента:", "Запуск сессии");
        if (dlg.ShowDialog() != true || string.IsNullOrWhiteSpace(dlg.Result)) return;

        var clients = (await _users.SearchClients(dlg.Result.Trim())).ToList();
        if (clients.Count == 0)
        {
            MessageBox.Show("Клиент не найден");
            return;
        }

        try
        {
            await _sessionService.StartSession(clients[0].Id, pc.Id, tariff.Id);
            MessageBox.Show($"Сессия: {pc.Name} → {clients[0].FullName}");
            await LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async Task DepositForPc(Computer pc)
    {
        var session = await _sessions.GetActiveByComputer(pc.Id);
        if (session == null) return;

        var dlg = new InputDialog($"Клиент: {session.UserName}\nВведите сумму:", "Пополнить депозит");
        if (dlg.ShowDialog() != true || !decimal.TryParse(dlg.Result, out var amount) || amount <= 0) return;

        try
        {
            await _balanceService.Deposit(session.UserId, amount, PaymentMethod.Cash);
            MessageBox.Show($"Баланс пополнен на {amount:N0}₽");
            await LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async Task EndSession(Computer pc)
    {
        var session = await _sessions.GetActiveByComputer(pc.Id);
        if (session == null) return;
        if (MessageBox.Show($"Завершить сеанс?\n{pc.Name} — {session.UserName}", "Подтверждение", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;

        try
        {
            var cost = await _sessionService.StopSession(session.Id);
            MessageBox.Show($"Списано: {cost:N0}₽");
            await LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private void UpdateTimers()
    {
        foreach (var kv in _pcTimeLabels.ToList())
        {
            if (!_pcTimeLabels.ContainsKey(kv.Key)) continue;
            var pc = _lastPCs.FirstOrDefault(c => c.Id == kv.Key);
            if (pc?.Status != ComputerStatus.Occupied || !pc.SessionEnd.HasValue) continue;

            var rem = pc.SessionEnd.Value - DateTime.Now;
            kv.Value.Text = rem.TotalSeconds > 0
                ? $"{(int)rem.TotalHours:D2}:{rem.Minutes:D2}:{rem.Seconds:D2}"
                : "00:00";
        }
    }

    private void StartTimers()
    {
        _tickTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _tickTimer.Tick += (_, _) => UpdateTimers();
        _tickTimer.Start();

        _dataTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _dataTimer.Tick += async (_, _) => await LoadData();
        _dataTimer.Start();
    }
}
