using Microsoft.Web.WebView2.Core;
using System;
using System.IO;
using System.Windows;

namespace IronPeakGym.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var userData = Path.Combine(Path.GetTempPath(), "IronPeakGymWebView");
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await Browser.EnsureCoreWebView2Async(env);

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var dashboard = Path.Combine(baseDir, "web", "dashboard-prototype.html");

            if (File.Exists(dashboard))
            {
                Browser.CoreWebView2.Navigate(new Uri(dashboard).AbsoluteUri);
            }
            else
            {
                Browser.CoreWebView2.NavigateToString(
                    "<html><body style='background:#0A0A0B;color:#C9A227;" +
                    "font-family:Segoe UI;display:flex;align-items:center;" +
                    "justify-content:center;height:100vh;margin:0'>" +
                    "<div style='text-align:center'><h1>IRON PEAK GYM</h1>" +
                    "<p style='color:#9A9A96'>dashboard file not found</p></div>" +
                    "</body></html>");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Startup error: " + ex.Message, "IRON PEAK GYM",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
