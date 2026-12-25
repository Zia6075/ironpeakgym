using Microsoft.Web.WebView2.Core;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace IronPeakGym.Desktop;

public partial class MainWindow : Window
{
    // Ports the API tries (first free port wins)
    private static readonly int[] Ports = { 5000, 5001, 5002, 5003 };

    private int _splashGone;          // 0/1 - fade exactly once
    private volatile bool _navStarted; // true ONLY after OUR Navigate() call
                                      // (blocks the about:blank race that
                                      // caused the black-screen gap)

    public MainWindow()
    {
        InitializeComponent();
        // Dark background as soon as the window opens (no white flash)
        Browser.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 10, 10, 11);
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            // 1) API starts IMMEDIATELY in background - parallel with WebView2
            StartApiInBackground();

            // 2) WebView2 init while the API boots
            var userData = Path.Combine(Path.GetTempPath(), "IronPeakGymWebView");
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await Browser.EnsureCoreWebView2Async(env);

            // PRIMARY: the page itself says "first frame painted" -> fade.
            // Only accepted AFTER our navigation started (never for about:blank).
            Browser.CoreWebView2.WebMessageReceived += (_, e2) =>
            {
                try
                {
                    if (_navStarted && (e2.WebMessageAsJson ?? "").Contains("painted"))
                    {
                        Log("painted signal received -> fade splash");
                        CollapseSplash();
                    }
                }
                catch { }
            };

            // FALLBACK: our page finished loading but JS signal never arrived
            // (e.g. script error). Gated: about:blank completions are ignored.
            Browser.CoreWebView2.NavigationCompleted += async (_, e2) =>
            {
                try
                {
                    if (!_navStarted) return;   // <-- kills the about:blank race
                    Log($"NavigationCompleted success={e2.IsSuccess}");
                    await Task.Delay(1200);      // give the first frame time to present
                    CollapseSplash();
                }
                catch { }
            };

            // 3) API ready? Fast poll (150ms)
            var port = await WaitForApiAsync(TimeSpan.FromSeconds(15));

            if (port > 0)
            {
                // Navigate FIRST so the page parse/paint owns the CPU,
                // then warm the auth pipeline in parallel (instant login later)
                _navStarted = true;
                Log("Navigate -> dashboard");
                Browser.CoreWebView2.Navigate($"http://127.0.0.1:{port}/?v=2.0.13");
                _ = WarmApiAsync(port);

                // Last-resort cap: never trap the user behind the splash
                _ = Task.Run(async () =>
                {
                    await Task.Delay(8000);
                    CollapseSplash();
                });
            }
            else
            {
                var local = GetDashboardPath();
                _navStarted = true;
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
                _ = Task.Run(async () =>
                {
                    await Task.Delay(8000);
                    CollapseSplash();
                });
            }
        }
        catch (Exception ex)
        {
            Log("UI startup: " + ex);
            MessageBox.Show("Startup error: " + ex.Message, "IRON PEAK GYM",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ===== Fade the splash out (idempotent, UI thread) =====
    private void CollapseSplash()
    {
        try
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (Splash.Visibility != Visibility.Visible) return;
                if (System.Threading.Interlocked.Exchange(ref _splashGone, 1) == 1) return;
                Log("Splash fade out");
                var fade = new System.Windows.Media.Animation.DoubleAnimation(
                    1d, 0d, TimeSpan.FromMilliseconds(150));
                fade.Completed += (_, _) => Splash.Visibility = Visibility.Collapsed;
                Splash.BeginAnimation(UIElement.OpacityProperty, fade);
            }));
        }
        catch { }
    }

    // ===== API warm-up: run AFTER navigation so first paint is never blocked =====
    private static async Task WarmApiAsync(int port)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            var baseUrl = $"http://127.0.0.1:{port}";

            // warm 1: health (Kestrel + middleware pipeline JIT)
            try { await http.GetAsync(baseUrl + "/api/health"); } catch { }

            // warm 2: REAL login path - compiles EF + PBKDF2 + JWT and runs
            // the hash once. Works even after the admin password changes
            // (wrong password still exercises PBKDF2 + EF lookup).
            var token = (string?)null;
            try
            {
                var res = await http.PostAsync(baseUrl + "/api/auth/login",
                    new StringContent(
                        "{\"username\":\"admin\",\"password\":\"admin123\"}",
                        Encoding.UTF8, "application/json"));
                var json = await res.Content.ReadAsStringAsync();
                var m = System.Text.RegularExpressions.Regex.Match(
                    json, "\"token\"\\s*:\\s*\"([^\"]+)\"");
                if (m.Success) token = m.Groups[1].Value;
            }
            catch { }

            // warm 3: authenticated stats (auth middleware + members pipeline)
            if (!string.IsNullOrEmpty(token))
            {
                try
                {
                    var req = new HttpRequestMessage(HttpMethod.Get,
                        baseUrl + "/api/members/stats");
                    req.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    await http.SendAsync(req);
                }
                catch { }
            }
            Log("API warm-up complete");
        }
        catch { }
    }

    // ===== API start in background (port fallback + error log) =====
    private static void StartApiInBackground()
    {
        _ = Task.Run(() =>
        {
            // CWD = exe folder — DB (ironpeak.db) + appsettings live here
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
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + msg + Environment.NewLine);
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
