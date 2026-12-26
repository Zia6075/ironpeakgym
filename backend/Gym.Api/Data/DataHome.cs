using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Gym.Api.Data;

// ============================================================
//  DATA HOME - where all gym data lives
//
//  Primary:   D:\GYM BACKUP          (auto-created; survives
//             Windows reinstall - reinstall the app and it
//             picks the data up from here automatically)
//  Fallback:  %LOCALAPPDATA%\IronPeakGym  (when D: is missing)
//
//  Inside the data home:
//    gym.db                      - the live database
//    snapshots\gym-<time>.db     - rolling backups (last 10)
// ============================================================
public static class DataHome
{
    public static string Dir { get; } = Resolve();

    public static string DbPath => Path.Combine(Dir, "gym.db");

    public static string SnapshotsDir => Path.Combine(Dir, "snapshots");

    private static string Resolve()
    {
        try
        {
            if (Directory.Exists(@"D:\"))
            {
                var dir = @"D:\GYM BACKUP";
                Directory.CreateDirectory(dir);
                Directory.CreateDirectory(Path.Combine(dir, "snapshots"));
                return dir;
            }
        }
        catch
        {
            // D: not usable - fall through to LocalAppData
        }

        var fb = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "IronPeakGym");
        Directory.CreateDirectory(fb);
        Directory.CreateDirectory(Path.Combine(fb, "snapshots"));
        return fb;
    }

    // First run at a new location: bring the old database along
    // (legacy versions kept ironpeak.db next to the EXE / project folder)
    public static void MigrateLegacy(string[] searchDirs)
    {
        try
        {
            if (File.Exists(DbPath)) return;
            foreach (var d in searchDirs)
            {
                if (string.IsNullOrWhiteSpace(d)) continue;
                var legacy = Path.Combine(d, "ironpeak.db");
                if (File.Exists(legacy))
                {
                    File.Copy(legacy, DbPath, overwrite: false);
                    return;
                }
            }
        }
        catch
        {
            // migration is best-effort - never block startup
        }
    }

    // Consistent snapshot using the SQLite online-backup API.
    // Keeps the newest 10 snapshots, deletes older ones.
    public static void Snapshot()
    {
        try
        {
            if (!File.Exists(DbPath)) return;
            Directory.CreateDirectory(SnapshotsDir);

            var name = "gym-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".db";
            var target = Path.Combine(SnapshotsDir, name);

            using (var src = new SqliteConnection($"Data Source={DbPath}"))
            {
                src.Open();
                using var dst = new SqliteConnection($"Data Source={target}");
                dst.Open();
                src.BackupDatabase(dst);
            }

            var files = Directory.GetFiles(SnapshotsDir, "gym-*.db");
            Array.Sort(files, StringComparer.Ordinal);
            for (var i = 0; i < files.Length - 10; i++)
            {
                try { File.Delete(files[i]); } catch { }
            }
        }
        catch
        {
            // snapshot is best-effort - never block startup
        }
    }
}
