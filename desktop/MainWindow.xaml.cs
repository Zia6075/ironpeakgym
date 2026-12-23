using Microsoft.Web.WebView2.Core;
using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace IronPeakGym.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        // White-screen fix: window khulte hi dark background (WebView2 default white nahi)
        Browser.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 10, 10, 11);
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var userData = Path.Combine(Path.GetTempPath(), "IronPeakGymWebView");
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await Browser.EnsureCoreWebView2Async(env);

            var dashboard = GetDashboardPath();
            if (dashboard != null)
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
                    "<p style='color:#9A9A96'>dashboard could not be loaded</p></div>" +
                    "</body></html>");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Startup error: " + ex.Message, "IRON PEAK GYM",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // Dashboard milegi: (1) EXE ke bagal web folder se, (2) warna EXE ke andar se (embed)
    private static string? GetDashboardPath()
    {
        // 1) Local file (dev / folder build)
        var local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                                 "web", "dashboard-prototype.html");
        if (File.Exists(local)) return local;

        // 2) Embedded resource -> temp mein extract
        try
        {
            var asm = typeof(MainWindow).Assembly;
            var resName = asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("dashboard-prototype.html",
                                                 StringComparison.OrdinalIgnoreCase));
            if (resName == null) return null;

            var dir = Path.Combine(Path.GetTempPath(), "IronPeakGym");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, "dashboard.html");

            using var src = asm.GetManifestResourceStream(resName);
            if (src == null) return null;

            // Agar pehle se extract ho chuki hai aur size match karta hai to reuse
            if (File.Exists(file) && new FileInfo(file).Length == src.Length)
                return file;

            using var dst = File.Create(file);
            src.CopyTo(dst);
            return file;
        }
        catch
        {
            return null;
        }
    }
}
