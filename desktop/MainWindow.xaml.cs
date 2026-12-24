using Microsoft.Web.WebView2.Core;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;

namespace IronPeakGym.Desktop;

public partial class MainWindow : Window
{
    // Ports the API tries (first free port wins)
    private static readonly int[] Ports = { 5000, 5001, 5002, 5003 };

    public MainWindow()
    {
        InitializeComponent();
        // White-screen fix: dark background as soon as the window opens
        Browser.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 10, 10, 11);
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            // 1) Start the API IMMEDIATELY — in PARALLEL with WebView2 (instant startup)
            StartApiInBackground();

            // 2) WebView2 init — the API starts while this runs
            var userData = Path.Combine(Path.GetTempPath(), "IronPeakGymWebView");
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await Browser.EnsureCoreWebView2Async(env);

            // Splash hides the moment any page finishes loading (no black screen)
            Browser.CoreWebView2.NavigationCompleted += (_, _) =>
            {
                try { Splash.Visibility = Visibility.Collapsed; } catch { }
            };

            // 3) API ready? Fast poll (150ms) — no IPv6/localhost delay
            var port = await WaitForApiAsync(TimeSpan.FromSeconds(15));

            if (port > 0)
            {
                // 127.0.0.1 = direct IPv4 (kills the localhost IPv6 delay)
                // ?v= = new version busts old cache so the fresh dashboard loads
                Browser.CoreWebView2.Navigate($"http://127.0.0.1:{port}/?v=2.0.11");
            }
            else
            {
                // Fallback: embedded dashboard + the reason in the log file
                var local = GetDashboardPath();
                if (local != null)
                {
                    Browser.CoreWebView2.Navigate(new Uri(local).AbsoluteUri);
                }
                else
                {
                    Browser.CoreWebView2.NavigateToString(
                        "<html><body style='background:#0A0A0B;color:#C9A227;font-family:Segoe UI;" +
                        "display:flex;align-items:center;justify-content:center;height:100vh;margin:0'>" +
                        "<div style='text-align:center'><h1>IRON PEAK GYM</h1>" +
                        "<p style='color:#9A9A96'>API could not start</p>" +
                        "<p style='color:#666;font-size:12px'>Details: %TEMP%\\IronPeakGym.log</p>" +
                        "</div></body></html>");
                }
            }
        }
        catch (Exception ex)
        {
            Log("UI startup: " + ex);
            MessageBox.Show("Startup error: " + ex.Message, "IRON PEAK GYM",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ===== API start in background (port fallback + error log) =====
    private static void StartApiInBackground()
    {
        _ = Task.Run(() =>
        {
            // CWD = exe folder — DB (ironpeak.db) + appsettings live here (permission safe)
            try { Directory.SetCurrentDirectory(AppContext.BaseDirectory); } catch { }

            foreach (var port in Ports)
            {
                Microsoft.AspNetCore.Builder.WebApplication? app = null;
                try
                {
                    app = Gym.Api.ApiBootstrap.Build(
                        new[] { "--urls", $"http://127.0.0.1:{port}" });
                    Log($"API starting on 127.0.0.1:{port} ...");
                    app.Run(); // blocks here — keeps running
                    return;
                }
                catch (Exception ex)
                {
                    Log($"Port {port} failed: {ex.GetType().Name}: {ex.Message}");
                    // bind failed — nothing started; GC cleans up, try next port
                }
            }
            Log("API: ALL PORTS FAILED (5000-5003)");
        });
    }

    // ===== Fast check for API readiness (no long waits) =====
    private static async Task<int> WaitForApiAsync(TimeSpan timeout)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(900) };
        var start = DateTime.UtcNow;
        while (DateTime.UtcNow - start < timeout)
        {
            foreach (var port in Ports)
            {
                try
                {
                    var res = await http.GetAsync($"http://127.0.0.1:{port}/api/health");
                    if (res.IsSuccessStatusCode)
                    {
                        Log($"API ready on port {port}");
                        return port;
                    }
                }
                catch
                {
                    // not ready yet — try next port
                }
            }
            await Task.Delay(150); // fast polling
        }
        Log("API wait timeout (15s)");
        return -1;
    }

    private static void Log(string msg)
    {
        try
        {
            File.AppendAllText(
                Path.Combine(Path.GetTempPath(), "IronPeakGym.log"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + msg + Environment.NewLine);
        }
        catch { }
    }

    // Offline fallback: dashboard embedded inside the EXE
    private static string? GetDashboardPath()
    {
        var local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                                 "web", "dashboard-prototype.html");
        if (File.Exists(local)) return local;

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
