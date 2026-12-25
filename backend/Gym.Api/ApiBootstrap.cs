using System.Text;
using Gym.Api.Auth;
using Gym.Api.Data;
using Gym.Api.Members;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Gym.Api;

// The desktop EXE also starts the API from here (in background) — no manual setup
public static class ApiBootstrap
{
    private static System.Threading.Timer? _snapshotTimer;

    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        // PERF: no per-query SQL logging in production (it costs CPU on every request)
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", Microsoft.Extensions.Logging.LogLevel.Warning);

        // Data home: D:\GYM BACKUP (primary - survives Windows reinstall)
        // or %LOCALAPPDATA%\IronPeakGym when the D: drive is missing.
        // Old ironpeak.db (next to EXE) is migrated automatically on first run.
        DataHome.MigrateLegacy(new[]
        {
            builder.Environment.ContentRootPath,
            AppContext.BaseDirectory,
            Directory.GetCurrentDirectory()
        });
        builder.Configuration["ConnectionStrings:Default"] = $"Data Source={DataHome.DbPath}";

        // CORS - dashboard + mobile app
        builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
            p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

        // Database: "Sqlite" (default, zero setup) or "Postgres" (production/cloud)
        var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
        builder.Services.AddDbContext<GymDbContext>(ef =>
        {
            if (string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase))
                ef.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")
                    ?? "Host=localhost;Database=ironpeak;Username=postgres;Password=postgres");
            else
                ef.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=ironpeak.db");
        });

        // JWT
        var jwtKey = builder.Configuration["Jwt:Key"] ?? "iron-peak-gym-dev-secret-key-change-me-2026";
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
                };
            });
        builder.Services.AddAuthorization();

        var app = builder.Build();

        // First run: create DB + default admin (admin / admin123)
        // Snapshot #1 into the data home, then one more every 60 minutes
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GymDbContext>();
            db.Database.EnsureCreated();
            AuthService.SeedAdminAsync(db).GetAwaiter().GetResult();

            // Upgrade older databases: add v2.0.5 receipt columns (SQLite only)
            if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                var conn = (Microsoft.Data.Sqlite.SqliteConnection)db.Database.GetDbConnection();
                conn.Open();
                void EnsureCol(string name, string ddl)
                {
                    using var chk = conn.CreateCommand();
                    chk.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('Members') WHERE name = '{name}'";
                    if (Convert.ToInt64(chk.ExecuteScalar()) == 0)
                    {
                        using var alt = conn.CreateCommand();
                        alt.CommandText = $"ALTER TABLE Members ADD COLUMN {ddl}";
                        alt.ExecuteNonQuery();
                    }
                }
                EnsureCol("Address", "\"Address\" TEXT");
                EnsureCol("JoiningDate", "\"JoiningDate\" TEXT");
                EnsureCol("ExpiryDate", "\"ExpiryDate\" TEXT");
                EnsureCol("MembershipType", "\"MembershipType\" TEXT");
                EnsureCol("AmountPaid", "\"AmountPaid\" TEXT DEFAULT '0'");
                EnsureCol("PaymentMethod", "\"PaymentMethod\" TEXT");
                EnsureCol("ReceivedBy", "\"ReceivedBy\" TEXT");
                EnsureCol("LockerNo", "\"LockerNo\" TEXT");
                EnsureCol("RunningMinutes", "\"RunningMinutes\" INTEGER NOT NULL DEFAULT 0");
                using var fix = conn.CreateCommand();
                fix.CommandText = "UPDATE Members SET AmountPaid = '0' WHERE AmountPaid IS NULL";
                fix.ExecuteNonQuery();
            }
        }

        // PERF: snapshot runs AFTER the API is listening (never blocks startup)
        _ = System.Threading.Tasks.Task.Run(async () =>
        {
            await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(20));
            DataHome.Snapshot();
        });
        _snapshotTimer = new System.Threading.Timer(
            _ => DataHome.Snapshot(), null,
            TimeSpan.FromMinutes(60), TimeSpan.FromMinutes(60));

        app.UseCors();
        app.UseAuthentication();
        app.UseAuthorization();

        AuthEndpoints.Map(app);
        MembersEndpoints.Map(app);

        app.MapGet("/api/health", () => Results.Ok(new
        {
            status = "ok",
            app = "IRON PEAK GYM API",
            version = "2.0.16",
            database = provider,
            dataHome = DataHome.Dir
        }));

        // Dashboard (embedded HTML) - the EXE navigates to this URL
        app.MapGet("/", ServeDashboard);
        app.MapGet("/index.html", ServeDashboard);

        return app;
    }

    private static IResult ServeDashboard()
    {
        var asm = typeof(ApiBootstrap).Assembly;
        using var stream = asm.GetManifestResourceStream("dashboard.html");
        if (stream == null)
            return Results.Text("dashboard.html not found in app", "text/plain");
        using var reader = new StreamReader(stream);
        return Results.Content(reader.ReadToEnd(), "text/html; charset=utf-8");
    }
}
