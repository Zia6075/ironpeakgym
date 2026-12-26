using System;
using System.Threading.Tasks;
using System.Windows;
using Gym.Api.Data;

namespace IronPeakGym.Desktop;

public partial class App : Application
{
    private System.Threading.Timer? _snapshotTimer;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Never fail silently: show any unhandled UI error instead of a window that just vanishes
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show("IRON PEAK GYM could not start this screen:\n" + args.Exception.Message,
                "IRON PEAK GYM", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
            Shutdown(1);
        };

        try
        {
            // Schema + upgrades + admin seed: a few ms on a warm SQLite file
            Store.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Database could not start:\n" + ex.Message, "IRON PEAK GYM",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        // Backups never block startup: first snapshot 20 s after launch, then hourly
        _ = Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(20));
            DataHome.Snapshot();
        });
        _snapshotTimer = new System.Threading.Timer(_ => DataHome.Snapshot(), null,
            TimeSpan.FromMinutes(60), TimeSpan.FromMinutes(60));
    }
}
