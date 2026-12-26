using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Gym.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace IronPeakGym.Desktop;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<MemberRow> _recent = new();
    private readonly ObservableCollection<MemberRow> _members = new();
    private readonly ObservableCollection<ExpiryRow> _expiryRows = new();
    private readonly DispatcherTimer _searchTimer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromMilliseconds(3200) };

    private Guid? _editId;
    private string _editStatus = "active";
    private string? _photoData;
    private DateOnly _expiry;
    private bool _loading;
    private int _expiringCount;
    private Guid? _formReturnId;
    private Guid? _profileId;

    public MainWindow()
    {
        InitializeComponent();
        RecentGrid.ItemsSource = _recent;
        MembersGrid.ItemsSource = _members;
        ExpiryList.ItemsSource = _expiryRows;

        PlanBox.ItemsSource = Store.Plans;
        PayBox.ItemsSource = Store.Payments;
        RunBox.ItemsSource = Store.RunMinutes;
        StatusBox.ItemsSource = Store.Statuses;

        _searchTimer.Tick += (_, _) => { _searchTimer.Stop(); LoadMembers(); };
        _toastTimer.Tick += (_, _) => { _toastTimer.Stop(); ToastBorder.Visibility = Visibility.Collapsed; };

        LoginUser.Text = "admin";
        Loaded += (_, _) => (string.IsNullOrEmpty(LoginUser.Text) ? (UIElement)LoginUser : LoginPass).Focus();
    }

    // ================= LOGIN =================
    private void Login_Click(object sender, RoutedEventArgs e) => _ = DoLoginAsync();

    private void LoginPass_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) _ = DoLoginAsync();
    }

    private async Task DoLoginAsync()
    {
        LoginError.Text = "";
        var user = LoginUser.Text.Trim();
        var pass = LoginPass.Password;
        if (user.Length == 0 || pass.Length == 0)
        {
            LoginError.Text = "Enter username and password";
            return;
        }

        LoginBtn.IsEnabled = false;
        LoginBtn.Content = "Checking...";
        try
        {
            // DB lookup is instant; PBKDF2 runs off the UI thread so typing never freezes
            var ok = false;
            var fullName = "";
            using (var db = Store.NewDb())
            {
                var hash = db.Users.AsNoTracking().FirstOrDefault(x => x.Username == user && x.IsActive);
                if (hash != null)
                {
                    fullName = hash.FullName;
                    ok = await Task.Run(() => Gym.Api.Auth.AuthService.VerifyPassword(pass, hash.PasswordHash));
                }
            }

            if (!ok)
            {
                LoginError.Text = "Invalid username or password";
                LoginPass.Clear();
                LoginPass.Focus();
                return;
            }

            UserName.Text = fullName;
            UserInitials.Text = string.IsNullOrWhiteSpace(fullName) ? "A" : fullName.Trim()[0].ToString().ToUpperInvariant();
            LoginPass.Clear();
            LoginView.Visibility = Visibility.Collapsed;
            ShowDashboard();
        }
        catch (Exception ex)
        {
            LoginError.Text = "Login failed: " + ex.Message;
        }
        finally
        {
            LoginBtn.IsEnabled = true;
            LoginBtn.Content = "Login";
        }
    }

    private void UserBtn_Click(object sender, RoutedEventArgs e)
    {
        // Logout
        LoginView.Visibility = Visibility.Visible;
        LoginPass.Clear();
        LoginPass.Focus();
    }

    // ================= NAVIGATION =================
    private void SetView(UIElement view)
    {
        DashboardView.Visibility = Visibility.Collapsed;
        MembersView.Visibility = Visibility.Collapsed;
        FormView.Visibility = Visibility.Collapsed;
        ProfileView.Visibility = Visibility.Collapsed; // was missing: profile stayed on top of other pages
        FeesView.Visibility = Visibility.Collapsed;
        view.Visibility = Visibility.Visible;
        PageTitle.Text = ReferenceEquals(view, DashboardView) ? "Dashboard"
                       : ReferenceEquals(view, FeesView) ? "Fees" : "Members";
    }

    private void Bell_Click(object sender, RoutedEventArgs e)
    {
        var n = _expiringCount;
        if (n == 0) Toast("No new notifications", true);
        else Toast($"{n} membership(s) expire in the next 14 days", false);
    }

    private void NavDash_Click(object sender, RoutedEventArgs e) => ShowDashboard();
    private void NavMembers_Click(object sender, RoutedEventArgs e) => ShowMembers();
    private void NavFees_Click(object sender, RoutedEventArgs e) => ShowFees();
    private void Soon_Click(object sender, RoutedEventArgs e) => Toast("This module is coming in a future version", false);

    private void ShowDashboard()
    {
        SetView(DashboardView);
        SetNav(NavDashBtn);
        LoadDashboard();
    }

    private void ShowMembers()
    {
        SetView(MembersView);
        SetNav(NavMembersBtn);
        LoadMembers();
    }

    // Sidebar gold bar on the active section (style trigger reads Tag)
    private void SetNav(Button active)
    {
        NavDashBtn.Tag = active == NavDashBtn ? "selected" : null;
        NavMembersBtn.Tag = active == NavMembersBtn ? "selected" : null;
        NavFeesBtn.Tag = active == NavFeesBtn ? "selected" : null;
    }

    // ================= DASHBOARD =================
    private void LoadDashboard()
    {
        using var db = Store.NewDb();
        var d = Store.Dashboard(db);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var inv = CultureInfo.InvariantCulture;

        KpiTotal.Text = d.Total.ToString("N0", inv);
        KpiTotalSub.Text = "all registered members";
        KpiActive.Text = d.ActiveMemberships.ToString("N0", inv);
        KpiActiveSub.Text = "status active, not expired";
        KpiIncome.Text = "Rs " + d.MonthlyIncome.ToString("N0", inv);
        KpiIncomeSub.Text = "paid by members joined this month";
        KpiExpiring.Text = d.ExpiringCount.ToString("N0", inv);
        KpiExpiringSub.Text = "expiring in the next 14 days";
        _expiringCount = d.ExpiringCount;
        BellCount.Text = d.ExpiringCount > 99 ? "99+" : d.ExpiringCount.ToString(inv);
        BellBadge.Visibility = d.ExpiringCount > 0 ? Visibility.Visible : Visibility.Collapsed;

        DrawRevenue(d.Revenue);

        _expiryRows.Clear();
        var rose = ((SolidColorBrush)FindResource("RoseBrush")).Color;
        var amber = ((SolidColorBrush)FindResource("AmberBrush")).Color;
        foreach (var m in d.Expiring)
        {
            var exp = m.ExpiryDate!.Value;
            int days = exp.DayNumber - today.DayNumber;
            bool urgent = days <= 3;
            var c = urgent ? rose : amber;
            _expiryRows.Add(new ExpiryRow
            {
                Name = m.FullName,
                Plan = m.MembershipType ?? "",
                Initials = string.Concat(m.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => w[0])).ToUpperInvariant(),
                Photo = Store.Thumb(m.Id, m.PhotoUrl),
                Badge = "Expires " + exp.ToString("dd MMM", inv) + (days == 0 ? " (today)" : $" ({days}d)"),
                BadgeFore = new SolidColorBrush(c),
                BadgeBack = new SolidColorBrush(Color.FromArgb(0x33, c.R, c.G, c.B)),
            });
        }
        ExpiryEmpty.Visibility = _expiryRows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ExpiryList.Visibility = _expiryRows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        Fill(_recent, Store.Recent(db, 5));
    }

    private static string Compact(decimal n) =>
        n >= 1000 ? (n / 1000m).ToString("0.0", CultureInfo.InvariantCulture) + "k"
                  : n.ToString("0", CultureInfo.InvariantCulture);

    // Rainbow palette: one colour per month (7 months = all 7 colours)
    private static readonly Color[] Rainbow =
    {
        Color.FromRgb(0xEF, 0x44, 0x44), // red
        Color.FromRgb(0xF9, 0x73, 0x16), // orange
        Color.FromRgb(0xFA, 0xCC, 0x15), // yellow
        Color.FromRgb(0x22, 0xC5, 0x5E), // green
        Color.FromRgb(0x3B, 0x82, 0xF6), // blue
        Color.FromRgb(0x63, 0x66, 0xF1), // indigo
        Color.FromRgb(0xA8, 0x55, 0xF7), // violet
    };

    private static Color Shade(Color c, double k) =>
        Color.FromRgb((byte)(c.R * k), (byte)(c.G * k), (byte)(c.B * k));

    // Multi-colour bar chart built from real monthly totals
    private void DrawRevenue(IReadOnlyList<(string Label, decimal Amount)> bars)
    {
        RevenueBars.Children.Clear();
        RevenueBars.ColumnDefinitions.Clear();
        decimal max = bars.Count == 0 ? 0 : bars.Max(b => b.Amount);
        if (max <= 0) max = 1;
        var muted = (Brush)FindResource("MutedBrush");
        for (int i = 0; i < bars.Count; i++)
        {
            RevenueBars.ColumnDefinitions.Add(new ColumnDefinition());
            var (label, amt) = bars[i];
            var c = Rainbow[i % Rainbow.Length];
            var fill = new LinearGradientBrush(c, Shade(c, 0.6), 90);
            var valueBrush = new SolidColorBrush(c);
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 6, 0) };
            Grid.SetColumn(panel, i);
            panel.Children.Add(new TextBlock { Text = "Rs " + Compact(amt), Foreground = valueBrush, FontSize = 12, FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) });
            panel.Children.Add(new Border { Height = 4 + (double)(amt / max) * 150, CornerRadius = new CornerRadius(8, 8, 0, 0), Background = fill });
            panel.Children.Add(new TextBlock { Text = label, Foreground = muted, FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) });
            RevenueBars.Children.Add(panel);
        }
    }

    // ================= MEMBERS LIST =================
    private const int PageSize = 50;
    private List<(Gym.Api.Data.Member M, string Text)> _index = new();   // all members, receipt No. ascending
    private List<(Gym.Api.Data.Member M, string Text)> _matches = new(); // after live search
    private int _page = 1;

    // Live search: every keystroke filters the in-memory index (all columns), no database hit
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var hasText = !string.IsNullOrEmpty(SearchBox.Text);
        SearchHint.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
        SearchClear.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
        _page = 1;
        ApplyFilter();
    }

    private void SearchClear_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        SearchBox.Focus();
    }

    private void LoadMembers()
    {
        using (var db = Store.NewDb())
            _index = MemberIndex.Build(MemberIndex.LoadLight(db));
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var tokens = (SearchBox.Text ?? "").ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        _matches = tokens.Length == 0
            ? _index
            : _index.Where(x => tokens.All(tk => x.Text.Contains(tk, StringComparison.Ordinal))).ToList();

        int total = _matches.Count;
        int pages = Math.Max(1, (total + PageSize - 1) / PageSize);
        if (_page > pages) _page = pages;
        if (_page < 1) _page = 1;

        var ids = _matches.Skip((_page - 1) * PageSize).Take(PageSize).Select(x => x.M.Id).ToList();
        var full = new List<Gym.Api.Data.Member>();
        if (ids.Count > 0)
        {
            using var db = Store.NewDb();
            var byId = db.Members.AsNoTracking().Where(m => ids.Contains(m.Id)).ToDictionary(m => m.Id);
            foreach (var id in ids) if (byId.TryGetValue(id, out var m)) full.Add(m);
        }
        Fill(_members, full);

        MembersCount.Text = "(" + total + ")";
        PageRange.Text = total == 0 ? "" : $"Showing {(_page - 1) * PageSize + 1}–{Math.Min(total, _page * PageSize)} of {total}";
        PageInfo.Text = $"Page {_page} of {pages}";
        PrevBtn.IsEnabled = _page > 1;
        NextBtn.IsEnabled = _page < pages;
        EmptyText.Visibility = total == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Prev_Click(object sender, RoutedEventArgs e) { _page--; ApplyFilter(); }
    private void Next_Click(object sender, RoutedEventArgs e) { _page++; ApplyFilter(); }

    private static void Fill(ObservableCollection<MemberRow> target, IEnumerable<Gym.Api.Data.Member> source)
    {
        target.Clear();
        foreach (var m in source) target.Add(MemberRow.From(m));
    }

    private void AddMember_Click(object sender, RoutedEventArgs e) => OpenForm(null);

    private void View_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is MemberRow row) ShowProfile(row.Id);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not MemberRow row) return;
        var ask = MessageBox.Show($"Delete member {row.Name} ({row.Receipt})?\nThis cannot be undone.",
            "IRON PEAK GYM", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (ask != MessageBoxResult.Yes) return;
        try
        {
            using (var db = Store.NewDb()) Store.Delete(db, row.Id);
            LoadMembers();
            LoadDashboard();
            Toast("Member deleted", true);
        }
        catch (Exception ex)
        {
            Toast("Could not delete: " + ex.Message, false);
        }
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not MemberRow row) return;
        using var db = Store.NewDb();
        var m = db.Members.AsNoTracking().FirstOrDefault(x => x.Id == row.Id);
        if (m != null) OpenForm(m);
    }

    // ================= ADD / EDIT FORM =================
    private void OpenForm(Gym.Api.Data.Member? m, Guid? returnTo = null)
    {
        _loading = true;
        _editId = m?.Id;
        _formReturnId = returnTo;
        _editStatus = m?.Status ?? "active";

        FormTitle.Text = m == null ? "New Member Registration" : "Edit Member - " + m.MemberCode;
        SaveBtn.Content = m == null ? "Save Member" : "Save Changes";
        StatusRow.Visibility = m == null ? Visibility.Collapsed : Visibility.Visible;

        FName.Text = m?.FullName ?? "";
        FCnic.Text = m?.Cnic ?? "";
        FPhone.Text = m?.Phone ?? "";
        FAddress.Text = m?.Address ?? "";
        using (var rdb = Store.NewDb())
            FReceipt.Text = m?.ReceiptNo ?? Store.NextReceiptNo(rdb);
        FJoin.SelectedDate = m?.JoiningDate?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        PlanBox.SelectedItem = m?.MembershipType ?? "Monthly";
        FAmount.Text = m == null ? "" : m.AmountPaid.ToString("0.##");
        PayBox.SelectedItem = m?.PaymentMethod ?? "Cash";
        FReceived.Text = m?.ReceivedBy ?? "";
        FLocker.Text = m?.LockerNo ?? "";
        RunBox.SelectedItem = m?.RunningMinutes ?? 0;
        StatusBox.SelectedItem = _editStatus;

        _photoData = m?.PhotoUrl;
        RefreshPhoto();
        FormError.Text = "";

        _expiry = m?.ExpiryDate ?? AddPlan(DateOnly.FromDateTime(FJoin.SelectedDate ?? DateTime.Today), PlanBox.SelectedItem as string);
        FExpiry.Text = _expiry.ToString("dd MMM yyyy");
        _loading = false;

        SetView(FormView);
        FName.Focus();
    }

    private static DateOnly AddPlan(DateOnly start, string? plan) =>
        start.AddMonths(Store.MonthsFor(plan ?? "Monthly"));

    private void Plan_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        RecalcExpiry();
    }

    private void Join_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        RecalcExpiry();
    }

    private void RecalcExpiry()
    {
        var join = DateOnly.FromDateTime(FJoin.SelectedDate ?? DateTime.Today);
        _expiry = AddPlan(join, PlanBox.SelectedItem as string);
        FExpiry.Text = _expiry.ToString("dd MMM yyyy");
    }

    private void Photo_Click(object sender, MouseButtonEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Choose profile photo",
            Filter = "All images|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff;*.ico;*.webp|JPG|*.jpg;*.jpeg|PNG|*.png|BMP|*.bmp|GIF|*.gif|TIFF|*.tif;*.tiff|All files|*.*",
        };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            _photoData = Store.PhotoFromFile(dlg.FileName);
            RefreshPhoto();
        }
        catch (Exception ex)
        {
            FormError.Text = "Photo could not be read: " + ex.Message;
        }
    }

    private void RemovePhoto_Click(object sender, RoutedEventArgs e)
    {
        _photoData = null;
        RefreshPhoto();
    }

    private void RefreshPhoto()
    {
        var img = Store.Image(_photoData, 400);
        PhotoPreview.Source = img;
        PhotoPreview.Visibility = img == null ? Visibility.Collapsed : Visibility.Visible;
        PhotoHint.Visibility = img == null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        FormError.Text = "";
        var input = new Store.MemberInput
        {
            FullName = FName.Text.Trim(),
            Cnic = FCnic.Text.Trim(),
            Phone = FPhone.Text.Trim(),
            Address = FAddress.Text.Trim(),
            JoiningDate = DateOnly.FromDateTime(FJoin.SelectedDate ?? DateTime.Today),
            ExpiryDate = _expiry,
            Plan = PlanBox.SelectedItem as string ?? "Monthly",
            Amount = decimal.TryParse(FAmount.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var amt) ? amt : 0,
            Payment = PayBox.SelectedItem as string ?? "Cash",
            ReceivedBy = FReceived.Text.Trim(),
            Locker = FLocker.Text.Trim(),
            Receipt = FReceipt.Text.Trim(),
            RunMinutes = RunBox.SelectedItem is int r ? r : 0,
            PhotoUrl = _photoData,
            Status = StatusBox.SelectedItem as string ?? _editStatus,
        };

        var err = Store.Validate(input);
        if (err != null)
        {
            FormError.Text = err;
            return;
        }

        try
        {
            using var db = Store.NewDb();
            var dup = Store.Duplicate(db, input, _editId);
            if (dup != null)
            {
                FormError.Text = dup;
                return;
            }

            if (_editId == null)
            {
                var created = Store.Create(db, input);
                Toast("Member added: " + created.MemberCode, true);
            }
            else
            {
                Store.Update(db, _editId.Value, input);
                Toast("Member updated!", true);
            }

            // Success: close the form at once; back to the profile if we came from there
            var back = _formReturnId;
            _formReturnId = null;
            if (back is Guid bid) ShowProfile(bid);
            else ShowMembers();
            LoadDashboard();
        }
        catch (Exception ex)
        {
            FormError.Text = "Could not save: " + ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        var back = _formReturnId;
        _formReturnId = null;
        if (back is Guid bid) ShowProfile(bid);
        else ShowMembers();
    }

    // ================= FEES =================
    private readonly ObservableCollection<FeeRow> _fees = new();
    private static readonly string[] FeeFilters = { "All members", "Overdue", "Due soon", "Paid", "No plan" };

    private void ShowFees()
    {
        SetView(FeesView);
        SetNav(NavFeesBtn);
        if (FeeFilter.Items.Count == 0)
        {
            foreach (var f in FeeFilters) FeeFilter.Items.Add(f);
            FeeFilter.SelectedIndex = 0;
            FeeMethod.ItemsSource = Store.Payments;
            FeeMethod.SelectedIndex = 0;
            FeeGrid.ItemsSource = _fees;
        }
        LoadFees();
    }

    private void LoadFees()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        using var db = Store.NewDb();
        var s = Store.FeeSummary(db, today);
        FeeKpiCollected.Text = "Rs " + s.Collected.ToString("N0", CultureInfo.InvariantCulture);
        FeeKpiPayments.Text = s.Payments.ToString(CultureInfo.InvariantCulture);
        FeeKpiOverdue.Text = s.Overdue.ToString(CultureInfo.InvariantCulture);
        FeeKpiDueSoon.Text = s.DueSoon.ToString(CultureInfo.InvariantCulture);

        var lastPay = db.FeePayments.AsNoTracking().ToList()
            .GroupBy(f => f.MemberId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(f => f.PaidOn).ThenByDescending(f => f.FeeReceiptNo).First());
        var all = MemberIndex.LoadLight(db)
            .OrderBy(m => MemberIndex.ReceiptSeq(m.ReceiptNo)).ThenBy(m => m.JoinedAt)
            .Select(m => FeeRow.From(m, today, lastPay.TryGetValue(m.Id, out var lp) ? lp : null)).ToList();
        FeeCount.Text = "(" + all.Count + ")";

        var filter = FeeFilter.SelectedItem as string ?? "All members";
        var tokens = (FeeSearch.Text ?? "").ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var rows = all.Where(r =>
            (filter == "All members" || r.Status == filter) &&
            tokens.All(tk => r.Search.Contains(tk, StringComparison.Ordinal))).ToList();

        _fees.Clear();
        foreach (var r in rows) _fees.Add(r);
        FeeEmpty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void FeeSearch_Changed(object sender, TextChangedEventArgs e) { if (FeeGrid != null) LoadFees(); }
    private void FeeFilter_Changed(object sender, SelectionChangedEventArgs e) { if (FeeGrid != null) LoadFees(); }

    private Guid? _collectId;
    private DateOnly _collectToday;

    private void Collect_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not FeeRow row) return;
        _collectId = row.Id;
        _collectToday = DateOnly.FromDateTime(DateTime.Today);
        FeeCollectName.Text = row.Name + "   ·   " + row.Receipt + "   ·   " + row.Plan;
        FeeAmount.Text = row.FeeRaw > 0 ? row.FeeRaw.ToString("0", CultureInfo.InvariantCulture) : "";
        FeeMethod.SelectedIndex = 0;
        FeeBy.Text = "";
        FeeError.Text = "";
        UpdateFeePeriod(row.Expiry, row.Plan);
        CollectOverlay.Visibility = Visibility.Visible;
        FeeAmount.Focus();
    }

    private void UpdateFeePeriod(DateOnly? expiry, string? plan)
    {
        if (plan == null || plan == "-") { FeePeriod.Text = ""; return; }
        var (from, to) = Store.RenewalPeriod(expiry, plan, _collectToday);
        FeePeriod.Text = $"Membership covers {from:dd MMM yyyy} to {to:dd MMM yyyy}";
    }

    private void CollectCancel_Click(object sender, RoutedEventArgs e)
    {
        CollectOverlay.Visibility = Visibility.Collapsed;
        _collectId = null;
    }

    private void CollectConfirm_Click(object sender, RoutedEventArgs e)
    {
        if (_collectId is not Guid id) return;
        if (!decimal.TryParse(FeeAmount.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount <= 0)
        {
            FeeError.Text = "Enter a valid amount greater than 0.";
            return;
        }
        if (FeeMethod.SelectedItem is not string method)
        {
            FeeError.Text = "Choose a payment method.";
            return;
        }
        try
        {
            using var db = Store.NewDb();
            var p = Store.CollectFee(db, id, amount, method, FeeBy.Text, _collectToday);
            CollectOverlay.Visibility = Visibility.Collapsed;
            _collectId = null;
            Toast($"Payment saved: {p.FeeReceiptNo}", true);
            LoadFees();
        }
        catch (Exception ex)
        {
            FeeError.Text = "Payment could not be saved: " + ex.Message;
        }
    }

    // ================= MEMBER PROFILE =================
    private void ShowProfile(Guid id)
    {
        using var db = Store.NewDb();
        var m = db.Members.AsNoTracking().FirstOrDefault(x => x.Id == id);
        if (m == null) { Toast("Member not found", false); return; }
        var inv = CultureInfo.InvariantCulture;
        var today = DateOnly.FromDateTime(DateTime.Today);
        _profileId = id;

        var initials = string.Concat((m.FullName ?? "?").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => w[0])).ToUpperInvariant();
        ProfInitials.Text = initials;
        ProfPhotoBrush.ImageSource = Store.Image(m.PhotoUrl, 480); // full-size decode, not the 80px list thumb
        ProfName.Text = m.FullName;
        ProfCode.Text = m.ReceiptNo ?? "-";

        var active = m.Status == "active";
        var sc = ((SolidColorBrush)FindResource(active ? "EmeraldBrush" : "RoseBrush")).Color;
        ProfStatus.Text = active ? "ACTIVE" : "INACTIVE";
        ProfStatus.Foreground = new SolidColorBrush(sc);
        ProfStatusPill.Background = new SolidColorBrush(Color.FromArgb(0x33, sc.R, sc.G, sc.B));

        if (m.ExpiryDate is { } exp)
        {
            int days = exp.DayNumber - today.DayNumber;
            ProfDaysLeft.Text = days < 0 ? "Expired" : days.ToString(inv);
            ProfDaysSub.Text = days < 0 ? $"expired {-days} day(s) ago" : "days until expiry";
            var col = days <= 3 ? ((SolidColorBrush)FindResource("RoseBrush")).Color
                    : days <= 14 ? ((SolidColorBrush)FindResource("AmberBrush")).Color
                    : ((SolidColorBrush)FindResource("EmeraldBrush")).Color;
            ProfDaysLeft.Foreground = new SolidColorBrush(col);
        }
        else
        {
            ProfDaysLeft.Text = "-";
            ProfDaysSub.Text = "no expiry date";
            ProfDaysLeft.Foreground = (Brush)FindResource("MutedBrush");
        }

        ProfReceipt.Text = m.ReceiptNo ?? "-";
        ProfCnic.Text = m.Cnic;
        ProfPhone.Text = m.Phone ?? "-";
        ProfPlan.Text = m.MembershipType ?? "-";
        ProfJoin.Text = m.JoiningDate?.ToString("dd MMM yyyy", inv) ?? m.JoinedAt.ToString("dd MMM yyyy", inv);
        ProfExpiry.Text = m.ExpiryDate?.ToString("dd MMM yyyy", inv) ?? "-";
        ProfAmount.Text = "Rs " + m.AmountPaid.ToString("N0", inv);
        ProfPay.Text = m.PaymentMethod ?? "-";
        ProfRecv.Text = m.ReceivedBy ?? "-";
        ProfLocker.Text = m.LockerNo ?? "-";
        ProfRun.Text = m.RunningMinutes == 0 ? "Not used" : m.RunningMinutes + " min";
        ProfAddress.Text = m.Address ?? "-";

        SetView(ProfileView);
        SetNav(NavMembersBtn);
    }

    private void ProfileBack_Click(object sender, RoutedEventArgs e) => ShowMembers();

    private void ProfileEdit_Click(object sender, RoutedEventArgs e)
    {
        if (_profileId is not Guid id) return;
        using var db = Store.NewDb();
        var m = db.Members.AsNoTracking().FirstOrDefault(x => x.Id == id);
        if (m != null) OpenForm(m, id);
    }

    // A click on a member row opens its profile (buttons inside the row, like Edit, keep their own action)
    private void Grid_RowClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject src) return;
        if (FindVisualParent<Button>(src) != null) return;
        var row = FindVisualParent<DataGridRow>(src);
        if (row?.Item is MemberRow mr) ShowProfile(mr.Id);
    }

    private static T? FindVisualParent<T>(DependencyObject? d) where T : DependencyObject
    {
        while (d != null)
        {
            if (d is T t) return t;
            d = VisualTreeHelper.GetParent(d);
        }
        return null;
    }

    // ================= TOAST =================
    private void Toast(string message, bool ok)
    {
        ToastText.Text = message;
        ToastBorder.BorderBrush = ok
            ? (Brush)FindResource("GreenBrush")
            : (Brush)FindResource("RedBrush");
        ToastBorder.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }
}

public sealed class ExpiryRow
{
    public string Name { get; init; } = "";
    public string Plan { get; init; } = "";
    public string Initials { get; init; } = "";
    public ImageSource? Photo { get; init; }
    public string Badge { get; init; } = "";
    public Brush BadgeFore { get; init; } = Brushes.White;
    public Brush BadgeBack { get; init; } = Brushes.Transparent;
}
