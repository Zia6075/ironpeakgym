# 🏋️ IRON PEAK GYM — PROJECT RULES (MUST FOLLOW)

> These rules apply to every version. Under no circumstances deviate from them.
> Language rule: **English only** — no Roman Urdu anywhere (code, UI strings, docs, replies).

---

## RULE 1 — Versioning Sequence

| # | Rule |
|---|---|
| 1.1 | Work starts at **v1.0.1** |
| 1.2 | Then: 1.0.2 → 1.0.3 → ... → 1.0.11 → ... → 1.0.99 |
| 1.3 | After 1.0.x is exhausted: **2.0.1** |
| 1.4 | Then: 2.0.2 → ... → 2.0.10 → **3.0.1** (the sequence continues forever) |
| 1.5 | Every new piece of work (feature/fix) = one new version |
| 1.6 | Version numbers always written with the `v` prefix (v1.0.1) |

**Version File:** `version.txt` always holds the current version (e.g. `1.0.11`) — the app reads this file for update checks.

---

## RULE 2 — Source Files ZIP

| # | Rule |
|---|---|
| 2.1 | After every version, deliver the source files as a **ZIP** |
| 2.2 | ZIP name is always in this format: **`IRON-PEAK-GYM-v{VERSION}-source.zip`** |
| 2.3 | Example: `IRON-PEAK-GYM-v1.0.1-source.zip`, `IRON-PEAK-GYM-v1.0.2-source.zip` |
| 2.4 | ZIP contains the full source code + version.txt + README |
| 2.5 | ZIP never contains node_modules / build artifacts / .git |

---

## RULE 3 — Project Name

| # | Rule |
|---|---|
| 3.1 | Software name: **IRON PEAK GYM** (always this exact spelling) |
| 3.2 | PC app window title: `IRON PEAK GYM — Fitness Management` |
| 3.3 | Mobile app name: `Iron Peak Gym` |
| 3.4 | Logo/branding: Gold shield + "IRON PEAK" text (matte black theme) |

---

## RULE 4 — GitHub + Auto-Update System

### 4.1 GitHub Flow
- After every version, source is pushed to the **GitHub repo**
- Every version gets a **git tag**: `v1.0.1`, `v1.0.2`, ...
- Every version gets a **GitHub Release** with the ZIP attached
- Repo must be public (required for free auto-update)

### 4.2 Auto-Update Behavior (Client Experience)
```
1. Application starts
2. Background: check GitHub Releases for the latest version
3. New version found -> "Update Available — v1.0.2" dialog appears
4. User clicks "Update"
5. Update downloads in the background (silent progress)
6. Download complete -> installer runs silently
7. Application restarts itself — ON THE NEW VERSION
8. User only sees the "Updated to v1.0.2" confirmation
```

### 4.3 Update Rules
- Update check: at app startup + every 60 minutes in the background
- Download failed -> retry option; the old version keeps running (never crash)
- Never downgrade — only same or newer version
- Version compare: semantic (1.0.10 > 1.0.9, 2.0.1 > 1.0.10)

### 4.4 GitHub Repo Structure
```
IRON-PEAK-GYM (repo)
├── releases/           <- per-version ZIPs (or GitHub Releases assets)
├── backend/            <- .NET source
├── desktop/            <- PC app source
├── web/                <- dashboard source
├── mobile/             <- Flutter source
├── version.txt         <- current version
└── PROJECT-RULES.md    <- this file
```

---

## RULE 5 — Tech Stack (Fixed — will not change)

| Layer | Technology |
|---|---|
| Backend | C# .NET 10 Web API |
| Database | **SQLite** (local desktop - fastest + most reliable for a single-PC gym; lives in the D:\GYM BACKUP data home) / PostgreSQL already wired via config for the cloud phase |
| PC Software | .NET Desktop (WebView2) — installable EXE |
| Mobile App | Flutter (Android + iPhone) |
| Dashboard UI | Luxury black + gold dashboard (served by the API) |
| Update Source | GitHub Releases |

---

## RULE 6 — Development Order

| Version | Work |
|---|---|
| **v1.0.1** | Project scaffold + Rules + Build/Push setup scripts |
| **v1.0.2** | ✅ DONE — Luxury Dashboard final (real photos + background) |
| **v1.0.3** | ✅ DONE — EXE fix: dashboard embedded (single self-contained EXE) |
| **v1.0.4** | ✅ DONE — Pakistani version: PKR currency, Pakistani names, light glass effect, new gym background |
| **v1.0.5** | ✅ DONE — Client presentation: user gym photo background, 3D tilt cards, colorful accents (blue/green/yellow/red), Sora/Inter fonts, ambient glow |
| **v1.0.6** | ✅ DONE — Fixes: build file-lock retry, white-screen fix (async fonts + dark WebView2), luxury polish v2 (shine, pulse, grain, rainbow hairline) |
| **v1.0.7** | ✅ DONE — Animated light lines: moving diagonal light streaks, gold/blue light beams, traveling highlight sweep |
| **v1.0.8** | ✅ DONE — .NET Backend API: Auth (JWT + PBKDF2) + Members CRUD + auto GYM-0001 codes + search/stats — LIVE TESTED (10/10) |
| **v1.0.9** | ✅ DONE — ONE-CLICK SYSTEM: EXE auto-starts API (no localhost setup), API serves dashboard, LIVE login + stats + Members module (list/search/add/activate) from dashboard |
| **v1.0.10** | ✅ DONE — INSTANT system: parallel API start (no delay), 127.0.0.1 (no IPv6 delay), port fallback 5000-5003, instant auto-login, error log file, cache-bust |
| **v1.0.11** | ✅ DONE — ENGLISH-ONLY (zero Roman Urdu in product, docs, code) + INSTANT LOGIN (warm connection at page load, login no longer waits for data) |
| **v2.0.1** | DONE - Windows Installer (Inno Setup: wizard, desktop shortcut, Control Panel uninstall) + Data Home **D:\GYM BACKUP** (auto-created, live DB + hourly snapshots, survives Windows reinstall) + DB decision: **SQLite** |
| **v2.0.2** | DONE - Installer compile fix: MyAppVersion identifier mismatch + D: paths as literals + Inno Setup license verified (commercial use allowed) |
| **v2.0.3** | DONE - Startup polish: branded splash (no black screen), session-confirm login (no dashboard flash), maximized window, login-form connection warmup, 30-day token |
| **v2.0.4** | DONE - Login screen redesign: gym photo background + dashboard-style glass card, admin hint removed, Remember me checkbox (direct open next launch) |
| **v2.0.5** | DONE - Full receipt Add Member form: photo upload (square crop, in-DB), address, joining/expiry dates (auto-calc from plan), membership type, amount paid, payment method, received by, locker allotment, running machine 15/30/60 min + member Edit + Expires column + SQLite schema auto-upgrade |
| **v2.0.6** | DONE - Brand logo everywhere: new IRON PEAK emblem (transparent) on login card + sidebar + splash, favicon, Windows EXE icon (desktop shortcut + installer + Control Panel) |
| **v2.0.7** | DONE - Sidebar branding: big logo (132px) + IRON PEAK GYM / & FITNESS lockup, centered vertical |
| **v2.0.8** | DONE - Add Member full-page pro form: fullscreen panel, sectioned layout (Personal / Membership / Locker), window-style header, Minimize-to-bottom-tab dock (keeps typing, click to restore), Close discards |
| **v2.0.9** | DONE - GitHub repo `Zia6075/ironpeakgym` saved in push script + docs; build-and-push asks ONLY for the token |
| **v2.0.10** | DONE - UI polish: sidebar logo glow/pulse removed (clean), brand text enlarged (18.5/12.5px), member form compacted (no scroll), multi-tab dock moved bottom-right with per-tab close X (generic dock system for all future modules), login screen scrollbar locked |
| **v2.0.11** | DONE - Add Member form restyle: gym photo background (client-supplied), glassmorphism everywhere (frosted panel, glass sections, glass header/footer, blur+saturate), light hairline dividers |
| **v2.0.12** | DONE - Startup performance overhaul: dashboard 1.76MB -> 0.84MB (image diet), splash collapses on first painted frame (zero black gap), API auth pipeline pre-warmed during splash (instant login), blur radii reduced, sweep animation moved to GPU compositor (smooth typing) |
| **v2.0.13** | DONE - Black-screen race fix: splash collapse gated to OUR navigation only (about:blank NavigationCompleted no longer collapses it early), painted signal is primary trigger, warm-up moved after Navigate (zero CPU fight with first paint), millisecond timing log in %TEMP%\IronPeakGym.log |
| **v2.0.14** | DONE - Add Member form: new client gym photo background (overlay lightened so the photo shows clearly through the glass), profile photo box enlarged 118px -> 190px |
| **v2.0.15** | DONE - Real speed fix (measured): removed all backdrop blur + sweep animation (typing/login lag), animations pause on login/form, member list no longer ships photos (1.25MB -> 17KB), search debounced, save no longer shows false error (missing recent-table id), EF SQL logging off, startup DB snapshot moved after API start |
| **v2.0.16** | DONE - Native WPF desktop: WebView2/HTML dashboard removed; login, dashboard, members list, add/edit member (glass form over gym photo, profile photo), search, toast all in WPF with direct EF Core (no HTTP, no browser). Store logic tested (15/15, tests/StoreTests). Startup snapshot off the boot path. API project kept for future mobile app |
| **v2.0.17** | DONE - WPF luxury look restored natively: glass panels (gradient fill + gold gradient edge), pre-blurred gym-photo backgrounds (static, zero runtime cost), gold gradient buttons with glow hover, multi-colour KPI accents (gold/emerald), gold focus rings, sidebar gold selected bar, glass receipt form and login card |
| **v2.0.18** | DONE - Bug fix: installed app did not open. dash-bg.jpg was used by the window but not embedded in the project, so the window crashed on load with no visible error. Added it as a resource and added a visible error handler so startup failures are shown, not silent |
| **v2.0.19** | DONE - Dashboard rebuilt to the approved design: 4 KPI cards (total, active memberships, monthly income, expiring in 14 days), 6-month revenue bar chart, membership expiry reminders, recent members with join date and status. Real data only; weekly attendance chart waits for a check-in feature |
| **v2.0.20** | DONE - Dark dropdowns and date pickers everywhere (no white system boxes or white text); logout moved from sidebar to top-right bar; notification bell with live count of memberships expiring in 14 days; top bar with page title and user block |
| **v2.0.21** | DONE - Add Member fields all solid black with white text. Fixed the dropdown bug: the inner toggle took the system white background instead of the field's, so boxes stayed white |
| **v2.0.22** | DONE - Less dark glass and overlays so the gym photo shows through (sidebar, cards, top bar, forms, login, toast); revenue chart in rainbow colours (7 months, one colour each) |
| **v2.0.23** | DONE - Background photos regenerated sharp from the original gym photo (were heavily blurred and dark). Dashboard, form and login backgrounds now clearly show the gym |
| **v2.0.24** | DONE - Darker top overlays for text contrast: glass top tint now dark instead of white, top bar, sidebar and form overlay darkened. Backgrounds stay visible |
| **v2.0.25** | DONE - Slightly darker top overlays (glass, top bar, form). Pending user confirmation; once confirmed, this becomes the standard overlay setting for all modules |
| **v2.0.26** | DONE - Add Member: Save Member and Cancel buttons now the same size (210 x 50) |
| **v2.0.27** | DONE - Add Member: Receipt No field. Auto-suggested RCP-00001 style, editable, duplicates rejected (case-insensitive). Existing members backfilled oldest-first; unique index added |
| **v2.0.28** | DONE - Receipt numbers start at RCP-01 (2-digit, no leading 000). One-time migration renumbers v2.0.27 receipts to RCP-01, RCP-02... (oldest first). Other overlays slightly darker |
| **v2.0.29** | DONE - Member profile: click any member row (dashboard or members list) to open a professional profile with photo, status, days left, all details, and Edit Profile. Profile background uses the motivational gym image with the standard overlay. Edit returns to the profile after save or cancel |
| **v2.0.30** | DONE - Members list: CODE replaced by RECEIPT NO; new LOCKER and RUNNING MACHINE columns (None when not used, - when no locker); action icons per member: view (eye), edit (pencil), delete (bin with confirmation). Delete tested |
| **v2.0.31** | DONE - Members list: RECEIPT NO is the first column. Member profile: new gym background image, receipt number shown under the photo (GYM code removed), colourful gold/sapphire/emerald/amber/rose accents and luxury styling |
| **v2.0.32** | DONE - Version update, source ZIP only (no code change) |
| **v2.0.33** | DONE - Member profile background: original photo, no blur, lighter overlay |
| **v2.0.34** | DONE - Member profile: overlay removed |
| **v2.0.35** | DONE - Member profile photo: uncropped, full-size decode |
| **v2.0.36** | DONE - Fix: profile stayed on top after navigating to Dashboard/Members |
| **v2.0.37** | DONE - Member photo: any common image type, whole image fitted to circle (no crop) |
| **v2.0.38** | DONE - Dashboard recent members: more columns |
| **v2.0.39** | DONE - All Members: live search (all columns), 50 per page, receipt No. ascending, pager, styled search bar, gold scrollbars |
| **v2.0.40** | DONE - All Members: larger grid, white pager text, smaller pager buttons |
| **v2.0.41** | DONE - Attendance removed; Fees module v1 (FeePayments table, collect fee, FEE- receipts) |
| **v2.0.42** | DONE - Fees: background image, gold selection, last paid and last fee receipt columns |
| **v2.0.32** | QR Attendance + Billing |
| **v2.0.33** | Flutter app + Diet/Workout/Trainer/Progress + Auto-Update |
| **v2.0.34** | Polish + Testing + Client UAT fixes |

*(Per the sequence rules — details may change, but the numbering order stays the same)*

---

## RULE 7 — Quality

- Every version must work (never deliver broken code)
- Every ZIP has `version.txt` = that version's number
- **All docs, UI strings, comments, and chat replies in English only — no Roman Urdu anywhere**
- Black + Gold luxury theme consistent everywhere

---

*Last updated: v2.0.42 — IRON PEAK GYM Project*
