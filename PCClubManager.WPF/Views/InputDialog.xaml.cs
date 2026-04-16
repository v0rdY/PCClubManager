using System.Windows;
using System.Windows.Controls;
using PCClubManager.WPF.Data.Repositories;

namespace PCClubManager.WPF.Views;

public partial class InputDialog : Window
{
    private readonly UserRepository _users = new();
    public string? Result { get; private set; }

    public InputDialog(string prompt, string title)
    {
        InitializeComponent();
        Title = title;
        LblPrompt.Text = prompt;
        TxtInput.Focus();
    }

    private async void TxtInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        var q = TxtInput.Text.Trim();
        if (q.Length < 1) { SuggestionList.Visibility = Visibility.Collapsed; return; }

        var results = (await _users.SearchClients(q))
            .Select(u => $"{u.Username}  —  {u.FullName}  ({u.Balance:N0}₽)")
            .Take(8).ToList();

        SuggestionList.ItemsSource = results;
        SuggestionList.Visibility = results.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SuggestionList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SuggestionList.SelectedItem is string item)
        {
            TxtInput.Text = item.Split("  —")[0].Trim();
            SuggestionList.Visibility = Visibility.Collapsed;
            TxtInput.CaretIndex = TxtInput.Text.Length;
        }
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        Result = TxtInput.Text;
        DialogResult = true;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
