using System;
using System.Linq;
using IronPeakGym.Desktop;

int pass = 0, fail = 0;
void Check(bool ok, string name) { if (ok) pass++; else fail++; Console.WriteLine((ok ? "PASS " : "FAIL ") + name); }

Store.Initialize();
using (var db = Store.NewDb())
{
    Check(Store.CheckPassword(db, "admin", "admin123", out var n) && n.Length > 0, "admin login (PBKDF2 verify)");
    Check(!Store.CheckPassword(db, "admin", "wrong", out _), "wrong password rejected");
}

var phone = "0300" + Environment.TickCount64 % 10000000;
var cnic = "35202-" + (1000000 + Environment.TickCount64 % 8999999) + "-3";
var input = new Store.MemberInput
{
    FullName = "Test Member", Cnic = cnic, Phone = phone, Address = "Kohat",
    JoiningDate = new DateOnly(2026, 12, 1), ExpiryDate = new DateOnly(2027, 1, 1),
    Plan = "Monthly", Amount = 3000, Payment = "Cash", ReceivedBy = "Admin", Locker = "L-7", RunMinutes = 15,
};
Check(Store.Validate(input) == null, "valid input passes validation");
Check(Store.Validate(new Store.MemberInput { FullName = "", Cnic = cnic, Phone = "1" }) != null, "empty name rejected");
Check(Store.Validate(new Store.MemberInput { FullName = "X", Cnic = "bad", Phone = "1" }) != null, "bad CNIC rejected");

using (var db = Store.NewDb())
{
    Check(Store.Duplicate(db, input, null) == null, "no duplicate before create");
    var created = Store.Create(db, input);
    Check(created.MemberCode.StartsWith("GYM-"), "member code generated: " + created.MemberCode);
    Check(Store.Duplicate(db, input, null) != null, "duplicate phone/CNIC detected after create");
    Check(Store.Duplicate(db, input, created.Id) == null, "editing same member is not a duplicate");
}

using (var db = Store.NewDb())
{
    var found = Store.Search(db, phone);
    Check(found.Count == 1 && found[0].Phone == phone, "search by phone finds the new member");
    var byName = Store.Search(db, "test member");
    Check(byName.Any(m => m.Phone == phone), "case-insensitive name search works");
    var rows = Store.Recent(db, 5);
    Check(rows.Any(m => m.Phone == phone), "new member appears in recent list");
    var (total, active) = Store.Stats(db);
    Check(total >= 1 && active <= total, $"stats total={total} active={active}");
    Check(found[0].ExpiryDate?.ToString("dd MMM yyyy") == "01 Jan 2027", "expiry date stored");
}

// update path
using (var db = Store.NewDb())
{
    var id = Store.Search(db, phone)[0].Id;
    input.Amount = 3500; input.RunMinutes = 30;
    Store.Update(db, id, input);
}
using (var db = Store.NewDb())
{
    var m = db.Members.First(x => x.Phone == phone);
    Check(m.AmountPaid == 3500 && m.RunningMinutes == 30, "update persists amount + running minutes");
}

// photo pipeline

Console.WriteLine($"\nRESULT: {pass} passed, {fail} failed");
Environment.Exit(fail == 0 ? 0 : 1);
