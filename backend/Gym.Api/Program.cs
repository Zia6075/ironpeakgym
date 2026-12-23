using System.Text;
using Gym.Api.Auth;
using Gym.Api.Data;
using Gym.Api.Members;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ===== CORS — dashboard (browser) + mobile app ke liye =====
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

// ===== Database =====
// appsettings.json -> "Database:Provider" = "Sqlite" (dev, zero setup) ya "Postgres" (production)
var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
builder.Services.AddDbContext<GymDbContext>(ef =>
{
    if (string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase))
        ef.UseNpgsql(builder.Configuration.GetConnectionString("Postgres"));
    else
        ef.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=ironpeak.db");
});

// ===== JWT Authentication =====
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

// ===== Pehli run: DB create + default admin seed =====
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GymDbContext>();
    db.Database.EnsureCreated();
    await AuthService.SeedAdminAsync(db);
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// ===== Routes =====
AuthEndpoints.Map(app);
MembersEndpoints.Map(app);

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    app = "IRON PEAK GYM API",
    version = "1.0.8",
    database = provider
}));

app.Run();
