using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gym.Api.Auth;
using Gym.Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IronPeakGym.Desktop;

// Data layer for the WPF app: direct EF Core calls (no HTTP, no browser).
public static class Store
{
    public static readonly string[] Plans = { "Monthly", "3 Months", "6 Months", "Year" };
    public static readonly string[] Payments = { "Cash", "Bank Transfer", "JazzCash", "EasyPaisa" };
    public static readonly int[] RunMinutes = { 0, 15, 30, 60 };
    public static readonly string[] Statuses = { "active", "inactive" };

    private static readonly Regex CnicRx = new(@"^\d{5}-\d{7}-\d$");

    // ---------- startup: data home, schema, upgrades, admin seed ----------
    public static void Initialize()
    {
        DataHome.MigrateLegacy(new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() });

        using var db = NewDb();
        db.Database.EnsureCreated();
        AuthService.SeedAdminAsync(db).GetAwaiter().GetResult();

        var conn = (SqliteConnection)db.Database.GetDbConnection();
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
        EnsureCol("ReceiptNo", "\"ReceiptNo\" TEXT");
        // Backfill receipt numbers for existing members (oldest first), then enforce uniqueness
        var missing = db.Members.Where(m => m.ReceiptNo == null).OrderBy(m => m.JoinedAt).ToList();
        if (missing.Count > 0)
        {
            var n = MaxReceiptNumber(db);
            foreach (var m in missing) m.ReceiptNo = FormatReceipt(++n);
            db.SaveChanges();
        }
        using (var uv = conn.CreateCommand())
        {
            uv.CommandText = "PRAGMA user_version";
            if (Convert.ToInt64(uv.ExecuteScalar()) < 2)
            {
                RenumberOldReceipts(db);
                using var set = conn.CreateCommand();
                set.CommandText = "PRAGMA user_version = 2";
                set.ExecuteNonQuery();
            }
        }
        // Fee payments table (added in v2.0.41; matches the FeePayment entity)
        using (var fee = conn.CreateCommand())
        {
            fee.CommandText = @"CREATE TABLE IF NOT EXISTS FeePayments (
                Id TEXT NOT NULL PRIMARY KEY, MemberId TEXT NOT NULL, Amount TEXT NOT NULL,
                PaymentMethod TEXT NOT NULL, ReceivedBy TEXT NULL, PaidOn TEXT NOT NULL,
                PeriodFrom TEXT NOT NULL, PeriodTo TEXT NOT NULL, FeeReceiptNo TEXT NOT NULL)";
            fee.ExecuteNonQuery();
        }
        using (var idx = conn.CreateCommand())
        {
            idx.CommandText = "CREATE UNIQUE INDEX IF NOT EXISTS IX_Members_ReceiptNo ON Members(ReceiptNo)";
            idx.ExecuteNonQuery();
        }
        using var fix = conn.CreateCommand();
        fix.CommandText = "UPDATE Members SET AmountPaid = '0' WHERE AmountPaid IS NULL";
        fix.ExecuteNonQuery();
    }

    public static GymDbContext NewDb()
    {
        var opt = new DbContextOptionsBuilder<GymDbContext>()
            .UseSqlite($"Data Source={DataHome.DbPath}")
            .Options;
        return new GymDbContext(opt);
    }

    public static bool CheckPassword(GymDbContext db, string username, string password, out string fullName)
    {
        var u = db.Users.AsNoTracking().FirstOrDefault(x => x.Username == username && x.IsActive);
        fullName = u?.FullName ?? "";
        return u != null && AuthService.VerifyPassword(password, u.PasswordHash);
    }

    // ---------- queries ----------
    public static (int Total, int Active) Stats(GymDbContext db) =>
        (db.Members.Count(), db.Members.Count(m => m.Status == "active"));

    public sealed class DashboardData
    {
        public int Total;
        public int ActiveMemberships;
        public decimal MonthlyIncome;
        public int ExpiringCount;
        public List<(string Label, decimal Amount)> Revenue = new();
        public List<Member> Expiring = new();
    }

    // Real numbers only: membership dates, amounts paid. (No attendance table exists yet.)
    public static DashboardData Dashboard(GymDbContext db)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var limit = today.AddDays(14);
        var rows = db.Members.AsNoTracking()
            .Select(m => new { m.Id, m.Status, m.JoiningDate, m.ExpiryDate, m.AmountPaid })
            .ToList();

        var d = new DashboardData { Total = rows.Count };
        d.ActiveMemberships = rows.Count(r => r.Status == "active" && (r.ExpiryDate == null || r.ExpiryDate >= today));
        d.MonthlyIncome = rows
            .Where(r => r.JoiningDate is { } j && j.Year == today.Year && j.Month == today.Month)
            .Sum(r => r.AmountPaid);

        var expiring = rows
            .Where(r => r.Status == "active" && r.ExpiryDate is { } e && e >= today && e <= limit)
            .OrderBy(r => r.ExpiryDate).ToList();
        d.ExpiringCount = expiring.Count;
        var ids = expiring.Take(5).Select(r => r.Id).ToList();
        d.Expiring = db.Members.AsNoTracking().Where(m => ids.Contains(m.Id)).ToList()
            .OrderBy(m => m.ExpiryDate).ToList();

        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        for (int i = 6; i >= 0; i--)
        {
            var mo = thisMonth.AddMonths(-i);
            var sum = rows
                .Where(r => r.JoiningDate is { } j && j.Year == mo.Year && j.Month == mo.Month)
                .Sum(r => r.AmountPaid);
            d.Revenue.Add((mo.ToString("MMM", System.Globalization.CultureInfo.InvariantCulture), sum));
        }
        return d;
    }

    public static List<Member> Recent(GymDbContext db, int take) =>
        db.Members.AsNoTracking().OrderByDescending(m => m.JoinedAt).Take(take).ToList();

    public static List<Member> Search(GymDbContext db, string? q, int limit = 500)
    {
        var query = db.Members.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim().ToLower();
            query = query.Where(m =>
                m.FullName.ToLower().Contains(s) ||
                m.Cnic.ToLower().Contains(s) ||
                (m.Phone ?? "").Contains(s) ||
                m.MemberCode.ToLower().Contains(s) ||
                (m.LockerNo ?? "").ToLower().Contains(s) ||
                (m.ReceiptNo ?? "").ToLower().Contains(s));
        }
        return query.OrderByDescending(m => m.JoinedAt).Take(limit).ToList();
    }

    // ---------- receipt numbers ----------
    private static readonly System.Text.RegularExpressions.Regex ReceiptRx =
        new(@"^[A-Za-z0-9-]{1,20}$");

    public static string NormReceipt(string? s) => (s ?? "").Trim().ToUpperInvariant();

    public static string FormatReceipt(int n) => "RCP-" + n.ToString("00", System.Globalization.CultureInfo.InvariantCulture);

    // Old 5-digit format used by v2.0.27 (RCP-00001)
    private static bool IsOldReceipt(string r) => System.Text.RegularExpressions.Regex.IsMatch(r, @"^RCP-\d{5}$");

    // One-time renumber (schema version 2): old RCP-00001 style -> RCP-01, oldest member first.
    // Numbers already used in the new format are skipped so nothing collides.
    private static void RenumberOldReceipts(GymDbContext db)
    {
        var old = db.Members.Where(m => m.ReceiptNo != null).OrderBy(m => m.JoinedAt).ToList()
            .Where(m => IsOldReceipt(m.ReceiptNo!)).ToList();
        if (old.Count == 0) return;
        var taken = db.Members.Where(m => m.ReceiptNo != null).Select(m => m.ReceiptNo!).ToList()
            .Where(r => !IsOldReceipt(r)).ToHashSet(StringComparer.Ordinal);
        var n = 0;
        foreach (var m in old)
        {
            n++;
            while (taken.Contains(FormatReceipt(n))) n++;
            m.ReceiptNo = FormatReceipt(n);
        }
        db.SaveChanges();
    }


    // ---------- fees ----------
    public static string FormatFeeReceipt(int n) => "FEE-" + n.ToString("0000", System.Globalization.CultureInfo.InvariantCulture);

    // "Paid" / "Due soon" (14 days) / "Overdue" / "No plan"
    public static string FeeStatusOf(DateOnly? expiry, DateOnly today)
    {
        if (expiry is not { } e) return "No plan";
        int d = e.DayNumber - today.DayNumber;
        return d < 0 ? "Overdue" : d <= 14 ? "Due soon" : "Paid";
    }

    // Renewal starts from the current expiry (if still valid) or from today, and runs for the plan length
    public static (DateOnly From, DateOnly To) RenewalPeriod(DateOnly? currentExpiry, string? plan, DateOnly today)
    {
        var start = currentExpiry is { } e && e >= today ? e : today;
        return (start, start.AddMonths(MonthsFor(plan ?? "Monthly")));
    }

    public static int MaxFeeNumber(GymDbContext db)
    {
        var max = 0;
        foreach (var r in db.FeePayments.Select(f => f.FeeReceiptNo).ToList())
        {
            var digits = new string(r.Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var n) && n > max) max = n;
        }
        return max;
    }

    // Records a fee payment, extends the membership, and returns the saved payment
    public static FeePayment CollectFee(GymDbContext db, Guid memberId, decimal amount, string method, string? receivedBy, DateOnly today)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be more than 0.");
        if (!Payments.Contains(method)) throw new ArgumentException("Choose a valid payment method.");
        var m = db.Members.First(x => x.Id == memberId);
        var (from, to) = RenewalPeriod(m.ExpiryDate, m.MembershipType, today);
        var p = new FeePayment
        {
            Id = Guid.NewGuid(), MemberId = m.Id, Amount = amount, PaymentMethod = method,
            ReceivedBy = string.IsNullOrWhiteSpace(receivedBy) ? null : receivedBy.Trim(),
            PaidOn = today, PeriodFrom = from, PeriodTo = to,
            FeeReceiptNo = FormatFeeReceipt(MaxFeeNumber(db) + 1),
        };
        db.FeePayments.Add(p);
        m.ExpiryDate = to;
        m.Status = "active";
        db.SaveChanges();
        return p;
    }

    // Top cards on the Fees page (all values from real data)
    public static (decimal Collected, int Payments, int Overdue, int DueSoon) FeeSummary(GymDbContext db, DateOnly today)
    {
        var first = new DateOnly(today.Year, today.Month, 1);
        var month = db.FeePayments.AsNoTracking().ToList().Where(f => f.PaidOn >= first && f.PaidOn <= today).ToList();
        var members = db.Members.AsNoTracking().Select(m => m.ExpiryDate).ToList();
        var statuses = members.Select(e => FeeStatusOf(e, today)).ToList();
        return (month.Sum(f => f.Amount), month.Count,
                statuses.Count(s => s == "Overdue"), statuses.Count(s => s == "Due soon"));
    }

    private static int MaxReceiptNumber(GymDbContext db)
    {
        var max = 0;
        foreach (var r in db.Members.Where(m => m.ReceiptNo != null).Select(m => m.ReceiptNo!).ToList())
        {
            var digits = new string(r.Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var v) && v > max) max = v;
        }
        return max;
    }

    // Next free receipt number (suggestion only; the user may edit it, duplicates are rejected)
    public static string NextReceiptNo(GymDbContext db) => FormatReceipt(MaxReceiptNumber(db) + 1);

    // ---------- input model + validation ----------
    public sealed class MemberInput
    {
        public string FullName { get; set; } = "";
        public string Cnic { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Address { get; set; } = "";
        public DateOnly JoiningDate { get; set; }
        public DateOnly ExpiryDate { get; set; }
        public string Plan { get; set; } = "Monthly";
        public decimal Amount { get; set; }
        public string Payment { get; set; } = "Cash";
        public string ReceivedBy { get; set; } = "";
        public string Locker { get; set; } = "";
        public string Receipt { get; set; } = "";
        public int RunMinutes { get; set; }
        public string? PhotoUrl { get; set; }
        public string Status { get; set; } = "active";
    }

    public static string? Validate(MemberInput i)
    {
        if (string.IsNullOrWhiteSpace(i.FullName)) return "Full name is required";
        if (!CnicRx.IsMatch(i.Cnic)) return "CNIC format must be 35202-1234567-1";
        if (string.IsNullOrWhiteSpace(i.Phone)) return "Phone number is required";
        if (!Plans.Contains(i.Plan)) return "Choose a valid membership plan";
        if (!RunMinutes.Contains(i.RunMinutes)) return "Running machine minutes must be 0, 15, 30 or 60";
        if (i.Amount < 0) return "Amount paid cannot be negative";
        if (i.Receipt.Trim().Length > 0 && !ReceiptRx.IsMatch(i.Receipt.Trim())) return "Receipt no must be 1-20 letters, digits or dashes";
        return null;
    }

    public static string? Duplicate(GymDbContext db, MemberInput i, Guid? editId)
    {
        var ex = editId ?? Guid.Empty;
        if (db.Members.Any(m => m.Phone == i.Phone && m.Id != ex))
            return "This phone number is already registered";
        if (db.Members.Any(m => m.Cnic == i.Cnic && m.Id != ex))
            return "This CNIC is already registered";
        var rc = NormReceipt(i.Receipt);
        if (rc.Length > 0 && db.Members.Any(m => m.ReceiptNo == rc && m.Id != ex))
            return "This receipt number is already used";
        return null;
    }

    public static int MonthsFor(string plan) => plan switch
    {
        "3 Months" => 3,
        "6 Months" => 6,
        "Year" => 12,
        _ => 1,
    };

    // ---------- writes ----------
    public static Member Create(GymDbContext db, MemberInput i)
    {
        if (string.IsNullOrWhiteSpace(i.Receipt)) i.Receipt = NextReceiptNo(db);
        var max = 0;
        foreach (var c in db.Members.Select(m => m.MemberCode).ToList())
        {
            if (int.TryParse(c.Replace("GYM-", ""), out var v) && v > max) max = v;
        }
        var m = new Member
        {
            Id = Guid.NewGuid(),
            MemberCode = $"GYM-{max + 1:0000}",
            JoinedAt = DateTime.UtcNow,
        };
        Apply(m, i);
        db.Members.Add(m);
        db.SaveChanges();
        return m;
    }

    public static void Delete(GymDbContext db, Guid id)
    {
        var m = db.Members.Find(id) ?? throw new InvalidOperationException("Member not found");
        db.Members.Remove(m);
        db.SaveChanges();
    }

    public static void Update(GymDbContext db, Guid id, MemberInput i)
    {
        var m = db.Members.Find(id) ?? throw new InvalidOperationException("Member not found");
        Apply(m, i);
        db.SaveChanges();
    }

    private static void Apply(Member m, MemberInput i)
    {
        m.FullName = i.FullName.Trim();
        m.Cnic = i.Cnic.Trim();
        m.Phone = i.Phone.Trim();
        m.Address = string.IsNullOrWhiteSpace(i.Address) ? null : i.Address.Trim();
        m.JoiningDate = i.JoiningDate;
        m.ExpiryDate = i.ExpiryDate;
        m.MembershipType = i.Plan;
        m.AmountPaid = i.Amount;
        m.PaymentMethod = i.Payment;
        m.ReceivedBy = string.IsNullOrWhiteSpace(i.ReceivedBy) ? null : i.ReceivedBy.Trim();
        m.LockerNo = string.IsNullOrWhiteSpace(i.Locker) ? null : i.Locker.Trim();
        m.RunningMinutes = i.RunMinutes;
        m.PhotoUrl = i.PhotoUrl;
        m.Status = i.Status;
        m.ReceiptNo = NormReceipt(i.Receipt);
    }

}


