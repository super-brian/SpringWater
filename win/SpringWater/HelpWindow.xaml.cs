using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace SpringWater;

public partial class HelpWindow : Window
{
    public HelpWindow()
    {
        InitializeComponent();

        // An icon file holds several sizes, and an image shows the first one, which can be tiny.
        var icon = BitmapDecoder.Create(
            new Uri("pack://application:,,,/Resources/SpringWater.ico"),
            BitmapCreateOptions.None,
            BitmapCacheOption.OnLoad);
        AppImage.Source = icon.Frames.OrderByDescending(frame => frame.PixelWidth).First();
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
