# 🏋️ IRON PEAK GYM — Fitness Management Software

**Current Version:** v1.0.1
**Build Combination:** C# .NET 10 + PostgreSQL + Next.js + Flutter + WebView2 Desktop

## Project Structure

```
iron-peak-gym/
├── backend/     → .NET 10 Web API (v1.0.2 se)
├── desktop/     → PC Software / EXE (v1.0.7 se)
├── web/         → Luxury Dashboard (Next.js) — prototype ready
├── mobile/      → Flutter App (v1.0.8 se)
├── docs/        → Documentation
├── version.txt  → Current version (auto-update check)
└── PROJECT-RULES.md → Versioning + ZIP + GitHub rules
```

## Version History

| Version | Date | Changes |
|---|---|---|
| v1.0.1 | 2026-12-22 | Project scaffold, rules, build/push setup scripts |
| v1.0.2 | 2026-12-23 | Luxury dashboard final — real photo avatars, gym background, IRON PEAK GYM branding |
| v1.0.3 | 2026-12-23 | EXE fix — dashboard embedded in EXE (single-file, no external file needed) |
| v1.0.4 | 2026-12-23 | Pakistani version — PKR currency (Rs/Lac), Pakistani names & photos, lighter glass effect, new gym background |
| v1.0.5 | 2026-12-23 | Client presentation — user's gym photo background, 3D tilt cards, colorful accents, Sora/Inter fonts, entrance animations |
| v1.0.6 | 2026-12-23 | Fixes — build file-lock retry (ZipArchiveHelper), white-screen fix (async fonts + dark WebView2 bg), luxury polish v2 |
| v1.0.7 | 2026-12-23 | Animated light lines (Grok design) — moving diagonal streaks, gold/blue beams, traveling light sweep |
| v1.0.8 | 2026-12-23 | Backend API — JWT auth, members CRUD, auto member codes, case-insensitive search, stats — live tested |
| v1.0.9 | 2026-12-23 | One-click system — EXE auto-starts API in background, dashboard served by API, live login/stats/Members module from dashboard |
| v1.0.10 | 2026-12-23 | Instant fixes — parallel API+WebView2 start, 127.0.0.1 (no IPv6 delay), port fallback, instant auto-login, API error log |
| v1.0.11 | 2026-12-23 | English-only UI (zero Roman Urdu in product/docs) + instant login (warm connection, no data wait) |
| v2.0.1 | 2026-12-23 | Windows installer (Inno Setup: wizard + shortcuts + Control Panel uninstall) + D:\GYM BACKUP data home (auto-create, hourly snapshots, survives Windows reinstall) + DB decision: SQLite |
| v2.0.2 | 2026-12-24 | Installer compile fix (MyAppVersion identifier + literal D: paths) + Inno Setup license verified for commercial use |
| v2.0.3 | 2026-12-24 | Startup polish: branded splash (no black screen), session-confirm login (no dashboard flash), maximized window, login warmup, 30-day token |
| v2.0.4 | 2026-12-24 | Login screen redesign: gym photo + glass card (dashboard style), admin hint removed, Remember me (direct open next launch) |
| v2.0.5 | 2026-12-24 | Full receipt Add Member form: photo upload, address, plan + auto expiry, amount, payment, received-by, locker, running 15/30/60 + Edit + Expires column + DB auto-upgrade |
| v2.0.6 | 2026-12-24 | New IRON PEAK emblem everywhere: login + sidebar + splash + favicon + Windows EXE/installer icon |
| v2.0.7 | 2026-12-24 | Sidebar branding: big logo lockup IRON PEAK GYM & FITNESS centered under emblem |
| v2.0.8 | 2026-12-24 | Add Member full-page professional form + minimize-to-tab dock (taskbar-style) |
| v2.0.9 | 2026-12-24 | Push script: repo Zia6075/ironpeakgym saved, asks only for GitHub token |
| v2.0.10 | 2026-12-24 | UI polish: clean sidebar logo, bigger brand text, bottom-right multi-tab dock with close X, no-scroll member form, login scrollbar locked |
| v2.0.11 | 2026-12-24 | Add Member form: gym photo background + glass transparent panels (glassmorphism) |
| v2.0.12 | 2026-12-24 | Startup performance: no black screen (paint-signal splash), instant login (API pre-warm), dashboard halved to 0.84MB, GPU-smooth animations |
| v2.0.13 | 2026-12-24 | Black-screen race fix: splash only collapses after our navigation + painted signal; timing log added |
| v2.0.14 | 2026-12-24 | Add Member form: new gym photo background visible through glass, profile photo box enlarged to 190px |
| v2.0.15 | 2026-12-25 | Speed fix: no blur/heavy animation, lighter member list, debounced search, save false-error fixed, startup snapshot off the boot path |
| v2.0.16 | 2026-12-26 | Desktop converted to native WPF (no WebView2/HTML): instant login, direct data access, member form + photo, 15/15 store tests |
| v2.0.17 | 2026-12-26 | WPF luxury look restored: glass panels, gold gradients, multi-colour KPI accents, pre-blurred gym backgrounds |
| v2.0.18 | 2026-12-26 | Bug fix: installed app did not open (missing dash-bg.jpg resource); startup errors now shown |
| v2.0.19 | 2026-12-26 | Dashboard rebuilt: KPI cards, 6-month revenue chart, expiry reminders, recent members (real data) |
| v2.0.20 | 2026-12-26 | Dark dropdowns/date pickers, top bar with notification bell and logout, sidebar logout removed |
| v2.0.21 | 2026-12-26 | Add Member fields solid black, dropdown white-box bug fixed |
| v2.0.22 | 2026-12-26 | Lighter glass so background photos show, rainbow revenue chart (7 months) |
| v2.0.23 | 2026-12-26 | Background photos regenerated sharp (were over-blurred) |
| v2.0.24 | 2026-12-26 | Darker top overlays for text readability |
| v2.0.25 | 2026-12-26 | Slightly darker top overlays |
| v2.0.26 | 2026-12-26 | Add Member Save and Cancel buttons equal size |
| v2.0.27 | 2026-12-26 | Receipt No: auto RCP-number, editable, duplicates blocked |
| v2.0.28 | 2026-12-26 | Receipt numbers RCP-01 style; remaining overlays slightly darker |
| v2.0.29 | 2026-12-26 | Member profile on row click (photo, status, days left, details, Edit Profile) |
| v2.0.30 | 2026-12-26 | Members list: receipt, locker, running machine columns; view / edit / delete icons |
| v2.0.31 | 2026-12-26 | Receipt first in members list; profile with new background, receipt under photo, colourful luxury styling |
| v2.0.32 | 2026-12-26 | Version update (source ZIP only; Windows EXE/installer built separately) |
| v2.0.33 | 2026-12-26 | Member profile: original uploaded gym photo as background (no blur), lighter overlay |
| v2.0.34 | 2026-12-26 | Member profile: dark overlay removed, original background image fully visible |
| v2.0.35 | 2026-12-26 | Member profile photo: full photo shown (no crop), full-size decode, sharp edges |
| v2.0.36 | 2026-12-26 | Fix: after viewing a member profile, Dashboard/Members navigation works (profile hides on navigation) |
| v2.0.37 | 2026-12-26 | Member photo: any common image type (JPG, PNG, BMP, GIF, TIFF, ICO), whole picture fitted to the circle without cropping |
| v2.0.38 | 2026-12-26 | Dashboard recent members: more columns (receipt, CNIC, phone, expiry, locker, running machine) |
| v2.0.39 | 2026-12-26 | All Members: live search on all columns, 50 per page, receipt No. ascending, pager, pro search bar, thin gold scrollbars |
| v2.0.40 | 2026-12-26 | All Members: larger grid area, white pager text, smaller pager buttons |
| v2.0.41 | 2026-12-26 | Attendance removed; Fees module v1: fee collection, FEE- receipts, renewals, overdue and due-soon tracking |
| v2.0.42 | 2026-12-26 | Fees: new background image, gold row selection (no white row), last paid amount/date and last fee receipt columns |

## Rules

Har version `PROJECT-RULES.md` ke mutabiq:
- Sequence: 1.0.1 → 1.0.10 → 2.0.1 → ...
- ZIP: `IRON-PEAK-GYM-v{VERSION}-source.zip`
- GitHub: every version gets a git tag + Release
