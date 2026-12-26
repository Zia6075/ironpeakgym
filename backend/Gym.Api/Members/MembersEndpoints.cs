using System.Text.RegularExpressions;
using Gym.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Gym.Api.Members;

// ===== DTOs (v2.0.5 - full receipt form) =====
public record MemberCreate(
    string FullName, string Cnic, string? Phone, string? Email,
    string? PhotoUrl, string? Gender, DateTime? DateOfBirth,
    string? EmergencyContact,
    string? Address, DateOnly? JoiningDate, DateOnly? ExpiryDate,
    string? MembershipType, decimal AmountPaid, string? PaymentMethod,
    string? ReceivedBy, string? LockerNo, int RunningMinutes);

public record MemberUpdate(
    string FullName, string Cnic, string? Phone, string? Email,
    string? PhotoUrl, string? Gender, DateTime? DateOfBirth,
    string? EmergencyContact, string Status,
    string? Address, DateOnly? JoiningDate, DateOnly? ExpiryDate,
    string? MembershipType, decimal AmountPaid, string? PaymentMethod,
    string? ReceivedBy, string? LockerNo, int RunningMinutes);

public static class MembersEndpoints
{
    // CNIC format: 35202-1234567-1
    private static readonly Regex CnicRegex = new(@"^\d{5}-\d{7}-\d{1}$", RegexOptions.Compiled);

    private static readonly string[] Plans = { "Monthly", "3 Months", "6 Months", "Year" };
    private static readonly int[] RunMinutes = { 0, 15, 30, 60 };

    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/members").RequireAuthorization();

        // GET /api/members?search=ali&page=1&pageSize=20
        g.MapGet("/", async (GymDbContext db, string? search, int page = 1, int pageSize = 20, bool includePhoto = false) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var q = db.Members.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                // Case-insensitive search (works on SQLite + Postgres)
                var s = search.Trim().ToLower();
                q = q.Where(m =>
                    m.FullName.ToLower().Contains(s) ||
                    m.Cnic.ToLower().Contains(s) ||
                    (m.Phone ?? "").Contains(s) ||
                    m.MemberCode.ToLower().Contains(s) ||
                    (m.LockerNo ?? "").ToLower().Contains(s));
            }

            var total = await q.CountAsync();
            var items = await q
                .OrderByDescending(m => m.JoinedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(m => new
                {
                    m.Id, m.MemberCode, m.FullName, m.Cnic, m.Phone, m.Email,
                    PhotoUrl = includePhoto ? m.PhotoUrl : null,
                    HasPhoto = m.PhotoUrl != null,
                    m.Gender, m.DateOfBirth, m.EmergencyContact,
                    m.Status, m.JoinedAt,
                    m.Address, m.JoiningDate, m.ExpiryDate, m.MembershipType,
                    m.AmountPaid, m.PaymentMethod, m.ReceivedBy, m.LockerNo,
                    m.RunningMinutes
                })
                .ToListAsync();

            return Results.Ok(new { total, page, pageSize, items });
        });

        // GET /api/members/stats -> dashboard counts
        g.MapGet("/stats", async (GymDbContext db) =>
        {
            var total = await db.Members.CountAsync();
            var active = await db.Members.CountAsync(m => m.Status == "active");
            return Results.Ok(new { total, active, inactive = total - active });
        });

        // GET /api/members/{id}
        g.MapGet("/{id:guid}", async (Guid id, GymDbContext db) =>
        {
            var m = await db.Members.FindAsync(id);
            return m == null
                ? Results.NotFound(new { error = "Member not found" })
                : Results.Ok(m);
        });

        // POST /api/members  (Registration + auto GYM-0001 code)
        g.MapPost("/", async (MemberCreate req, GymDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(req.FullName))
                return Results.BadRequest(new { error = "Full name is required" });

            var cnic = req.Cnic?.Trim() ?? "";
            if (!CnicRegex.IsMatch(cnic))
                return Results.BadRequest(new { error = "Invalid CNIC format — example: 35202-1234567-1" });

            if (string.IsNullOrWhiteSpace(req.Phone))
                return Results.BadRequest(new { error = "Phone number is required" });

            var phone = req.Phone.Trim();
            if (await db.Members.AnyAsync(m => m.Phone == phone))
                return Results.Conflict(new { error = "This phone number is already registered" });

            if (await db.Members.AnyAsync(m => m.Cnic == cnic))
                return Results.Conflict(new { error = "This CNIC is already registered" });

            if (req.MembershipType != null && !Plans.Contains(req.MembershipType))
                return Results.BadRequest(new { error = "Invalid membership type" });

            if (!RunMinutes.Contains(req.RunningMinutes))
                return Results.BadRequest(new { error = "Running machine minutes must be 0, 15, 30 or 60" });

            if (req.AmountPaid < 0)
                return Results.BadRequest(new { error = "Amount paid cannot be negative" });

            // Auto member code: GYM-0001, GYM-0002, ...
            var max = 0;
            var codes = await db.Members.Select(m => m.MemberCode).ToListAsync();
            foreach (var c in codes)
            {
                var numPart = c.Replace("GYM-", "");
                if (int.TryParse(numPart, out var v) && v > max) max = v;
            }

            var member = new Member
            {
                Id = Guid.NewGuid(),
                MemberCode = $"GYM-{max + 1:0000}",
                FullName = req.FullName.Trim(),
                Cnic = cnic,
                Phone = phone,
                Email = req.Email?.Trim(),
                PhotoUrl = req.PhotoUrl,
                Gender = req.Gender,
                DateOfBirth = req.DateOfBirth,
                EmergencyContact = req.EmergencyContact?.Trim(),
                Status = "active",
                JoinedAt = DateTime.UtcNow,
                Address = req.Address?.Trim(),
                JoiningDate = req.JoiningDate,
                ExpiryDate = req.ExpiryDate,
                MembershipType = req.MembershipType,
                AmountPaid = req.AmountPaid,
                PaymentMethod = req.PaymentMethod,
                ReceivedBy = req.ReceivedBy?.Trim(),
                LockerNo = req.LockerNo?.Trim(),
                RunningMinutes = req.RunningMinutes
            };

            db.Members.Add(member);
            await db.SaveChangesAsync();

            return Results.Created($"/api/members/{member.Id}", member);
        });

        // PUT /api/members/{id}  (edit full receipt details)
        g.MapPut("/{id:guid}", async (Guid id, MemberUpdate req, GymDbContext db) =>
        {
            var m = await db.Members.FindAsync(id);
            if (m == null) return Results.NotFound(new { error = "Member not found" });

            if (string.IsNullOrWhiteSpace(req.FullName))
                return Results.BadRequest(new { error = "Full name is required" });

            var cnic = req.Cnic?.Trim() ?? "";
            if (!CnicRegex.IsMatch(cnic))
                return Results.BadRequest(new { error = "Invalid CNIC format — example: 35202-1234567-1" });

            if (await db.Members.AnyAsync(x => x.Cnic == cnic && x.Id != id))
                return Results.Conflict(new { error = "This CNIC belongs to another member" });

            if (req.MembershipType != null && !Plans.Contains(req.MembershipType))
                return Results.BadRequest(new { error = "Invalid membership type" });

            if (!RunMinutes.Contains(req.RunningMinutes))
                return Results.BadRequest(new { error = "Running machine minutes must be 0, 15, 30 or 60" });

            if (req.AmountPaid < 0)
                return Results.BadRequest(new { error = "Amount paid cannot be negative" });

            m.FullName = req.FullName.Trim();
            m.Cnic = cnic;
            m.Phone = req.Phone?.Trim();
            m.Email = req.Email?.Trim();
            m.PhotoUrl = req.PhotoUrl;
            m.Gender = req.Gender;
            m.DateOfBirth = req.DateOfBirth;
            m.EmergencyContact = req.EmergencyContact?.Trim();
            if (req.Status is "active" or "inactive") m.Status = req.Status;
            m.Address = req.Address?.Trim();
            m.JoiningDate = req.JoiningDate;
            m.ExpiryDate = req.ExpiryDate;
            m.MembershipType = req.MembershipType;
            m.AmountPaid = req.AmountPaid;
            m.PaymentMethod = req.PaymentMethod;
            m.ReceivedBy = req.ReceivedBy?.Trim();
            m.LockerNo = req.LockerNo?.Trim();
            m.RunningMinutes = req.RunningMinutes;

            await db.SaveChangesAsync();
            return Results.Ok(m);
        });

        // DELETE /api/members/{id}  (soft delete -> inactive)
        g.MapDelete("/{id:guid}", async (Guid id, GymDbContext db) =>
        {
            var m = await db.Members.FindAsync(id);
            if (m == null) return Results.NotFound(new { error = "Member not found" });

            m.Status = "inactive";
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Member deactivated" });
        });
    }
}
