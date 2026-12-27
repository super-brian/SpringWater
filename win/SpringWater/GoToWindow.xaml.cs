using System.Windows;
using System.Windows.Controls;

namespace SpringWater;

/// <summary>Asks for a reference such as "마1" or "마 1:10", and stays open until it can be read.</summary>
public partial class GoToWindow : Window
{
    public GoToWindow()
    {
        InitializeComponent();
    }

    public PassageRequest? Request { get; private set; }

    private void Go_OnClick(object sender, RoutedEventArgs e)
    {
        if (!BibleCatalog.TryParsePassage(ReferenceBox.Text, out var request, out var error) || request is null)
        {
            MessageText.Text = error;
            ReferenceBox.Focus();
            return;
        }

        Request = request;
        DialogResult = true;
    }

    private void Reference_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        MessageText.Text = "";
    }
}
