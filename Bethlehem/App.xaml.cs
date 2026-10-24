using System.Text;
using System.Windows;

namespace Bethlehem;

public partial class App : Application
{
    public App()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }
}
