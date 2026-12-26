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

    // ===== v2.0.5: full receipt form =====
    public string? Address { get; set; }
    public DateOnly? JoiningDate { get; set; }        // receipt: Joining Date
    public DateOnly? ExpiryDate { get; set; }         // receipt: Expiry Date (auto from plan)
    public string? MembershipType { get; set; }       // Monthly | 3 Months | 6 Months | Year
    public decimal AmountPaid { get; set; }           // receipt: Amount Paid (Rs)
    public string? PaymentMethod { get; set; }        // Cash | Bank Transfer | JazzCash / EasyPaisa
    public string? ReceivedBy { get; set; }           // receipt: Received By
    public string? LockerNo { get; set; }             // locker allotment
    public int RunningMinutes { get; set; }           // Running Machine: 0 | 15 | 30 | 60
    public string? ReceiptNo { get; set; }            // RCP-00001 (auto, editable, unique)
}

// ========== FEE PAYMENTS (monthly / renewal fees) ==========
public class FeePayment
{
    public Guid Id { get; set; }
    public Guid MemberId { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "";   // Cash | Bank Transfer | JazzCash / EasyPaisa
    public string? ReceivedBy { get; set; }
    public DateOnly PaidOn { get; set; }
    public DateOnly PeriodFrom { get; set; }          // membership period covered by this payment
    public DateOnly PeriodTo { get; set; }
    public string FeeReceiptNo { get; set; } = "";    // FEE-0001 (auto, unique)
}

// ========== DATABASE ==========
public class GymDbContext(DbContextOptions<GymDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<FeePayment> FeePayments => Set<FeePayment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Username).IsUnique();
        b.Entity<Member>().HasIndex(m => m.Cnic).IsUnique();
        b.Entity<Member>().HasIndex(m => m.MemberCode).IsUnique();
        b.Entity<Member>().HasIndex(m => m.Phone);
    }
}
