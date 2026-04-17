using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace PCClubManager.WPF.Helpers;

public static class PhoneMask
{
    private static readonly HashSet<TextBox> Applying = new();

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(PhoneMask),
        new UIPropertyMetadata(false, OnIsEnabledChanged));

    public static void SetIsEnabled(DependencyObject element, bool value) =>
        element.SetValue(IsEnabledProperty, value);

    public static bool GetIsEnabled(DependencyObject element) =>
        (bool)element.GetValue(IsEnabledProperty);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox tb) return;

        if ((bool)e.NewValue)
        {
            tb.PreviewTextInput += Tb_PreviewTextInput;
            tb.TextChanged += Tb_TextChanged;
            DataObject.AddPastingHandler(tb, OnPaste);
            if (!string.IsNullOrWhiteSpace(tb.Text))
                Apply(tb, tb.Text);
        }
        else
        {
            tb.PreviewTextInput -= Tb_PreviewTextInput;
            tb.TextChanged -= Tb_TextChanged;
            DataObject.RemovePastingHandler(tb, OnPaste);
        }
    }

    private static void Tb_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
    {
        foreach (var c in e.Text)
        {
            if (!char.IsDigit(c))
            {
                e.Handled = true;
                return;
            }
        }
    }

    private static void OnPaste(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not TextBox tb) return;
        if (!e.DataObject.GetDataPresent(DataFormats.Text)) return;
        e.CancelCommand();
        var paste = (string)e.DataObject.GetData(DataFormats.Text)!;
        var i = tb.SelectionStart;
        var len = tb.SelectionLength;
        var cur = tb.Text;
        if (i > cur.Length) i = cur.Length;
        if (i + len > cur.Length) len = cur.Length - i;
        var merged = len > 0 ? cur.Remove(i, len).Insert(i, paste) : cur.Insert(i, paste);
        Apply(tb, merged);
    }

    private static void Tb_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox tb) return;
        if (Applying.Contains(tb)) return;
        Apply(tb, tb.Text);
    }

    private static void Apply(TextBox tb, string raw)
    {
        var norm = PhoneMaskHelper.NormalizeDigits(raw);
        var display = PhoneMaskHelper.FormatRuPhoneDisplay(norm);
        if (display == tb.Text) return;

        Applying.Add(tb);
        try
        {
            tb.Text = display;
            tb.CaretIndex = display.Length;
        }
        finally
        {
            Applying.Remove(tb);
        }
    }
}
