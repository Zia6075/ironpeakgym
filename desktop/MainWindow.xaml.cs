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
    private readonly DispatcherTimer _searchTimer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromMilliseconds(3200) };

    private Guid? _editId;
    private string _editStatus = "active";
    private string? _photoData;
    private DateOnly _expiry;
    private bool _loading;

    public MainWindow()
    {
        InitializeComponent();
        RecentGrid.ItemsSource = _recent;
        MembersGrid.ItemsSource = _members;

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
        view.Visibility = Visibility.Visible;
    }

    private void NavDash_Click(object sender, RoutedEventArgs e) => ShowDashboard();
    private void NavMembers_Click(object sender, RoutedEventArgs e) => ShowMembers();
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
    }

    // ================= DASHBOARD =================
    private void LoadDashboard()
    {
        using var db = Store.NewDb();
        var (total, active) = Store.Stats(db);
        KpiTotal.Text = total.ToString("N0");
        KpiActive.Text = active.ToString("N0");
        Fill(_recent, Store.Recent(db, 5));
    }

    // ================= MEMBERS LIST =================
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void LoadMembers()
    {
        using var db = Store.NewDb();
        var list = Store.Search(db, SearchBox.Text);
        Fill(_members, list);
        MembersCount.Text = "(" + list.Count + ")";
        EmptyText.Visibility = _members.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void Fill(ObservableCollection<MemberRow> target, IEnumerable<Gym.Api.Data.Member> source)
    {
        target.Clear();
        foreach (var m in source) target.Add(MemberRow.From(m));
    }

    private void AddMember_Click(object sender, RoutedEventArgs e) => OpenForm(null);

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not MemberRow row) return;
        using var db = Store.NewDb();
        var m = db.Members.AsNoTracking().FirstOrDefault(x => x.Id == row.Id);
        if (m != null) OpenForm(m);
    }

    // ================= ADD / EDIT FORM =================
    private void OpenForm(Gym.Api.Data.Member? m)
    {
        _loading = true;
        _editId = m?.Id;
        _editStatus = m?.Status ?? "active";

        FormTitle.Text = m == null ? "New Member Registration" : "Edit Member - " + m.MemberCode;
        SaveBtn.Content = m == null ? "Save Member" : "Save Changes";
        StatusRow.Visibility = m == null ? Visibility.Collapsed : Visibility.Visible;

        FName.Text = m?.FullName ?? "";
        FCnic.Text = m?.Cnic ?? "";
        FPhone.Text = m?.Phone ?? "";
        FAddress.Text = m?.Address ?? "";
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
            Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp",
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

            // Success: close the form at once and show the updated lists
            ShowMembers();
            LoadDashboard();
        }
        catch (Exception ex)
        {
            FormError.Text = "Could not save: " + ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => ShowMembers();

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
