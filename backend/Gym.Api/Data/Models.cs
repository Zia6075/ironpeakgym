using Microsoft.EntityFrameworkCore;

namespace Gym.Api.Data;

// ========== USERS (Admin / Trainers login) ==========
public class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "admin";       // admin / trainer
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ========== MEMBERS (Registration + Photo + CNIC) ==========
public class Member
{
    public Guid Id { get; set; }
    public string MemberCode { get; set; } = "";      // GYM-0001 (auto)
    public string FullName { get; set; } = "";
    public string Cnic { get; set; } = "";            // 35202-1234567-1 (unique)
    public string? Phone { get; set; }                // unique (agar ho)
    public string? Email { get; set; }
    public string? PhotoUrl { get; set; }             // Cloud Storage URL (v2)
    public string? Gender { get; set; }               // male / female
    public DateTime? DateOfBirth { get; set; }
    public string? EmergencyContact { get; set; }
    public string Status { get; set; } = "active";    // active / inactive
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

// ========== DATABASE ==========
public class GymDbContext(DbContextOptions<GymDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Member> Members => Set<Member>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Username).IsUnique();
        b.Entity<Member>().HasIndex(m => m.Cnic).IsUnique();
        b.Entity<Member>().HasIndex(m => m.MemberCode).IsUnique();
        b.Entity<Member>().HasIndex(m => m.Phone);
    }
}
