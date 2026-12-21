using System.Globalization;
using GamePublishing.UI;

namespace GamePublishing;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Số tiền hiện dạng 1.000.000 và tỷ lệ dạng 50,6% trên mọi máy, không phụ thuộc cài đặt Windows.
        var culture = new CultureInfo("vi-VN");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
