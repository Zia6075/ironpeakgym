using System.Security.Claims;
using Gym.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Gym.Api.Auth;

public record LoginRequest(string Username, string Password);
public record ChangePasswordRequest(string OldPassword, string NewPassword);

public static class AuthEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth");

        // POST /api/auth/login  -> { token, username, fullName, role }
        g.MapPost("/login", async (LoginRequest req, GymDbContext db, IConfiguration cfg) =>
        {
            var user = await db.Users.FirstOrDefaultAsync(u =>
                u.Username == req.Username && u.IsActive);

            if (user == null || !AuthService.VerifyPassword(req.Password, user.PasswordHash))
                return Results.Json(new { error = "Galat username ya password" }, statusCode: 401);

            var key = cfg["Jwt:Key"] ?? "iron-peak-gym-dev-secret-key-change-me-2026";
            var hours = int.TryParse(cfg["Jwt:Hours"], out var h) ? h : 8;
            var token = AuthService.CreateToken(user, key, hours);

            return Results.Ok(new
            {
                token,
                username = user.Username,
                fullName = user.FullName,
                role = user.Role
            });
        });

        // POST /api/auth/change-password (login required)
        g.MapPost("/change-password", async (ChangePasswordRequest req, ClaimsPrincipal principal, GymDbContext db) =>
        {
            var username = principal.FindFirstValue("username");
            if (string.IsNullOrEmpty(username)) return Results.Unauthorized();

            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null) return Results.Unauthorized();

            if (!AuthService.VerifyPassword(req.OldPassword, user.PasswordHash))
                return Results.Json(new { error = "Current password is incorrect" }, statusCode: 400);

            if (string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 6)
                return Results.Json(new { error = "Naya password kam se kam 6 characters ka ho" }, statusCode: 400);

            user.PasswordHash = AuthService.HashPassword(req.NewPassword);
            await db.SaveChangesAsync();

            return Results.Ok(new { message = "Password changed successfully" });
        }).RequireAuthorization();
    }
}
