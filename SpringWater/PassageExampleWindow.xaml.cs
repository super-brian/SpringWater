using System.Windows;
using System.Windows.Input;

namespace SpringWater;

public partial class PassageExampleWindow : Window
{
    public PassageExampleWindow()
    {
        InitializeComponent();
    }

    private void Window_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter && e.Key != Key.Escape)
        {
            return;
        }

        Close();
        e.Handled = true;
    }
}
