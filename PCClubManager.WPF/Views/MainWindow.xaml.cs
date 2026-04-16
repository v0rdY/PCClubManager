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

public partial class MainWindow : Window
{
    private sealed class NavTag
    {
        public required Func<UserControl> ViewFactory { get; init; }
        public required string PageTitle { get; init; }
    }

    private readonly AuthService _auth = new();
    private readonly UserRepository _headerUsers = new();
    private readonly DispatcherTimer _headerSearchDebounce = new() { Interval = TimeSpan.FromMilliseconds(280) };
    private Border? _activeNav;
    private readonly Dictionary<string, Border> _navByTitle = new(StringComparer.OrdinalIgnoreCase);

    public MainWindow()
    {
        InitializeComponent();

        LblUser.Text = AppState.CurrentUser?.FullName ?? "—";
        LblShift.Text = AppState.CurrentShift != null ? $"Смена #{AppState.CurrentShift.Id}" : "Нет активной смены";
        BuildNav();
        UpdateHdrSearchHint();

        _headerSearchDebounce.Tick += (_, _) => RunHeaderSearchTick();
    }

    /// <summary>Переход по заголовку пункта бокового меню.</summary>
    public void NavigateTo(string pageTitle)
    {
        if (_navByTitle.TryGetValue(pageTitle, out var nav))
            ActivateNav(nav);
    }

    private void BuildNav()
    {
        var items = new List<(string icon, string text, Func<UserControl> view)>
        {
            ("◉", "Дашборд", () => new DashboardView()),
            ("◇", "Карта клуба", () => new ClubMapView()),
            ("◎", "Клиенты", () => new ClientsView()),
            ("☷", "Магазин", () => new ShopView()),
            ("☰", "Тарифы", () => new TariffsView()),
        };

        if (AppState.IsAdmin)
        {
            items.Add(("▷", "Статистика", () => new StatisticsView()));
            items.Add(("⚒", "Инвентарь", () => new InventoryView()));
            items.Add(("⚙", "Администрирование", () => new AdminView()));
        }

        var first = true;
        foreach (var (icon, text, viewFactory) in items)
        {
            var nav = CreateNavItem(icon, text, viewFactory);
            NavPanel.Children.Add(nav);
            _navByTitle[text] = nav;
            if (first)
            {
                ActivateNav(nav);
                first = false;
            }
        }
    }

    private Border CreateNavItem(string icon, string text, Func<UserControl> viewFactory)
    {
        var accentBar = new Border
        {
            Width = 3,
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(2),
            Margin = new Thickness(0, 6, 10, 6)
        };
        var lbl = new TextBlock
        {
            Text = $"{icon}   {text}",
            FontSize = 13,
            Foreground = FindResource("TextSecondary") as Brush,
            VerticalAlignment = VerticalAlignment.Center
        };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(accentBar, 0);
        Grid.SetColumn(lbl, 1);
        grid.Children.Add(accentBar);
        grid.Children.Add(lbl);

        var border = new Border
        {
            Child = grid,
            Height = 42,
            Margin = new Thickness(0, 2, 0, 2),
            CornerRadius = new CornerRadius(8),
            Cursor = Cursors.Hand,
            Background = Brushes.Transparent,
            Padding = new Thickness(6, 0, 8, 0),
            Tag = new NavTag { ViewFactory = viewFactory, PageTitle = text }
        };

        border.MouseEnter += (_, _) =>
        {
            if (border != _activeNav)
                border.Background = FindResource("BackHover") as Brush;
        };
        border.MouseLeave += (_, _) =>
        {
            if (border != _activeNav)
                border.Background = Brushes.Transparent;
        };
        border.MouseLeftButtonDown += (_, _) => ActivateNav(border);

        return border;
    }

    private void ActivateNav(Border nav)
    {
        if (_activeNav != null)
        {
            _activeNav.Background = Brushes.Transparent;
            if (_activeNav.Child is Grid oldGrid)
            {
                if (oldGrid.Children[0] is Border oldBar) oldBar.Background = Brushes.Transparent;
                if (oldGrid.Children[1] is TextBlock oldLbl) oldLbl.Foreground = FindResource("TextSecondary") as Brush;
            }
        }

        nav.Background = new SolidColorBrush(Color.FromRgb(0x1c, 0x26, 0x36));
        if (nav.Child is Grid grid)
        {
            if (grid.Children[0] is Border bar) bar.Background = FindResource("Accent") as Brush;
            if (grid.Children[1] is TextBlock lbl) lbl.Foreground = FindResource("TextPrimary") as Brush;
        }

        _activeNav = nav;

        var tag = (NavTag)nav.Tag;
        PageTitle.Text = tag.PageTitle;
        ContentArea.Content = tag.ViewFactory();
    }

    private void BtnHeaderPlus_Click(object sender, RoutedEventArgs e)
    {
        QuickActionsPopup.PlacementTarget = BtnHeaderPlus;
        QuickActionsPopup.Placement = PlacementMode.Bottom;
        QuickActionsPopup.IsOpen = true;
    }

    /// <summary>Открытие модального окна после закрытия выпадающего списка — надёжнее для ShowDialog.</summary>
    private void OpenQuickWhenMenuClosed(Func<Window> create) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () => ShowQuickDialog(create()));

    private void QuickMenu_Deposit(object sender, RoutedEventArgs e) =>
        OpenQuickWhenMenuClosed(() => new QuickDepositWindow());

    private void QuickMenu_Book(object sender, RoutedEventArgs e) =>
        OpenQuickWhenMenuClosed(() => new QuickBookWindow());

    private void QuickMenu_Income(object sender, RoutedEventArgs e) =>
        OpenQuickWhenMenuClosed(() => new QuickCashOrderWindow(QuickCashOrderWindow.OrderKind.Income));

    private void QuickMenu_Expense(object sender, RoutedEventArgs e) =>
        OpenQuickWhenMenuClosed(() => new QuickCashOrderWindow(QuickCashOrderWindow.OrderKind.Expense));

    private void QuickMenu_Stock(object sender, RoutedEventArgs e) =>
        OpenQuickWhenMenuClosed(() => new QuickStockWindow());

    private void QuickMenu_CreateClient(object sender, RoutedEventArgs e) =>
        OpenQuickWhenMenuClosed(() => new QuickCreateClientWindow());

    /// <summary>Модальное окно-быстрое-действие: владелец = MainWindow, поведение ShowDialog.</summary>
    private void ShowQuickDialog(Window win)
    {
        win.Owner = this;
        win.ShowDialog();
    }

    private void TxtHeaderSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateHdrSearchHint();
        _headerSearchDebounce.Stop();
        _headerSearchDebounce.Start();
    }

    private void RunHeaderSearchTick()
    {
        _headerSearchDebounce.Stop();
        _ = RunHeaderSearchAsync();
    }

    private async Task RunHeaderSearchAsync()
    {
        var q = TxtHeaderSearch.Text.Trim();
        if (q.Length < 2)
        {
            await Dispatcher.InvokeAsync(() =>
            {
                HdrSearchPopup.IsOpen = false;
                HdrSearchList.ItemsSource = null;
            });
            return;
        }

        try
        {
            var list = (await _headerUsers.SearchClients(q)).Take(24).ToList();
            await Dispatcher.InvokeAsync(() =>
            {
                HdrSearchList.ItemsSource = list;
                HdrSearchPopup.IsOpen = list.Count > 0;
            });
        }
        catch
        {
            await Dispatcher.InvokeAsync(() => { HdrSearchPopup.IsOpen = false; });
        }
    }

    private void UpdateHdrSearchHint() =>
        HdrSearchHint.Visibility = string.IsNullOrWhiteSpace(TxtHeaderSearch.Text) ? Visibility.Visible : Visibility.Collapsed;

    private async void TxtHeaderSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        var q = TxtHeaderSearch.Text.Trim();
        if (q.Length < 2) return;

        try
        {
            var first = (await _headerUsers.SearchClients(q)).FirstOrDefault();
            if (first != null)
                OpenClientDetail(first);
        }
        catch
        {
            // ignore
        }
    }

    private void OpenClientDetail(User u)
    {
        HdrSearchPopup.IsOpen = false;
        new ClientDetailWindow(u.Id).Show();
    }

    private void HdrSearchList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var el = e.OriginalSource as DependencyObject;
        while (el != null && el is not ListBoxItem)
            el = VisualTreeHelper.GetParent(el);

        if (el is ListBoxItem { DataContext: User u })
        {
            e.Handled = true;
            OpenClientDetail(u);
        }
    }

    private void TxtHeaderSearch_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        var next = e.NewFocus as DependencyObject;
        if (next != null && IsDescendantOf(next, HdrSearchList))
            return;

        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!HdrSearchPopup.IsOpen) return;
            var fe = Keyboard.FocusedElement as DependencyObject;
            if (fe != null && IsDescendantOf(fe, HdrSearchList))
                return;
            HdrSearchPopup.IsOpen = false;
        }), DispatcherPriority.ApplicationIdle);
    }

    private static bool IsDescendantOf(DependencyObject? node, DependencyObject? ancestor)
    {
        while (node != null)
        {
            if (ReferenceEquals(node, ancestor)) return true;
            node = VisualTreeHelper.GetParent(node);
        }

        return false;
    }

    private void BtnCalls_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show("Вызовы клиентов: интеграция не подключена.", "Вызовы", MessageBoxButton.OK, MessageBoxImage.Information);

    private void BtnSupport_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show("Чат поддержки доступен в полной версии SmartShell.", "Поддержка", MessageBoxButton.OK, MessageBoxImage.Information);

    private async void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Завершить смену и выйти?", "Подтверждение", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;

        await _auth.Logout();
        var login = new LoginWindow();
        login.Show();
        Close();
    }
}
