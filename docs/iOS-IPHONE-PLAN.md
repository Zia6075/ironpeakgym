# 📱 iOS / iPhone Plan — IRON PEAK GYM
### Client Question: "Can we run it on iPhone 17 Pro Max? How do updates work? What are the issues?"

**Short Answer: YES — iPhone 17 Pro Max fully supported. One Flutter codebase = Android + iPhone.**

---

## 1. iPhone 17 Pro Max Compatibility

| Check | Status |
|---|---|
| Phone model | ✅ Latest hardware — zero issues |
| iOS version | ✅ Runs latest iOS — Flutter 3.47+ supports iOS 15+, phone is far above |
| TestFlight (beta updates) | ✅ Requires iOS 16+ — iPhone 17 Pro Max ✅ |
| QR camera scan | ✅ |
| Performance | ✅ Best-in-class |

**Note:** If someone has an old iPhone 7/7 Plus (iOS 15 max) — the app would still run, but TestFlight needs iOS 16+, so updates would be limited. **iPhone 17 Pro Max has NO such problem.**

---

## 2. What Is Needed To Build iOS (The Real Issues)

### Issue #1 — Apple Developer Account (MANDATORY)
- **Cost: $99/year** (~PKR 28–30,000/year)
- Without it: app can only be installed for 7 days (useless for client)
- With it: TestFlight + App Store distribution
- Where: https://developer.apple.com → Enroll → Individual or Company

### Issue #2 — iOS Builds Require a Mac (Xcode)
iOS apps **cannot** be built on Windows — Apple's Xcode only runs on macOS.

**Three options:**

| Option | Cost | Best For |
|---|---|---|
| **GitHub Actions macOS CI** ✅ RECOMMENDED | **$0** (our repo is public → free macOS build minutes) | Every release: tag push → .ipa builds automatically in cloud |
| Mac Mini (one-time purchase) | ~$599 + (~PKR 170k) | Long-term in-house builds |
| Cloud Mac rental (MacStadium, etc.) | ~$20–40/month | Occasional builds |

**Recommended: GitHub Actions** — our existing push script tags releases (v1.0.10, v2.0.1...), and a workflow file can build the .ipa on Apple's Mac in the cloud automatically — **zero Mac purchase needed**.

### Issue #3 — Updates on iOS Work Differently Than Windows

**Apple does NOT allow apps to update themselves silently** (unlike our Windows EXE auto-update). iOS updates must go through Apple's channels:

| Platform | Update Method | Speed |
|---|---|---|
| 🖥️ Windows EXE | Built-in auto-update (GitHub Releases) — downloads & installs silently | Instant |
| 📱 iPhone | **TestFlight**: new build → tester gets notification → taps "Update" | Minutes–hours |
| 📱 iPhone (public) | **App Store**: submit → Apple review → user updates from App Store | 1–3 days review |

**TestFlow for client (recommended):**
```
Developer pushes version (e.g. v1.0.10)
  → GitHub Actions builds .ipa (free, automatic)
  → Upload to TestFlight (automatic via API)
  → Client's iPhone gets: "Update available for IRON PEAK GYM"
  → Client taps Update → done (takes 1 minute)
```

---

## 3. Distribution Options Compared

| Method | How Client Installs | Updates | Cost | Verdict |
|---|---|---|---|---|
| **TestFlight** ✅ | Install TestFlight app → accept invite link | Auto-prompt on new build | Free (100 testers) | **BEST for client use** |
| **App Store** | Search & download like any app | App Store updates | Free (but Apple review 1–3 days each release) | Best for public launch later |
| **Ad-Hoc (.ipa direct)** | Email/USB link, device UDID registered | Manual re-download every time | Free (100 devices, 1-yr cert) | Backup option only |

---

## 4. Full Update System (All Platforms, Our Version Rules)

Our version sequence (1.0.10 → 2.0.1 → ...) stays the SAME across all platforms:

```
Har version release par:
├── 🖥️ Windows: GitHub Release → EXE auto-update (BUILT ✓)
├── 📱 Android: APK release → download/TestFlight-analog (Play Store later)
└── 📱 iPhone:  GitHub Actions (macOS) → .ipa → TestFlight → client taps Update
```

- One version number for everything (v1.0.10 = same features everywhere)
- Windows updates **silently** (our existing GitHub-based updater)
- iPhone updates via **TestFlight prompt** (Apple's required way)

---

## 5. Cost Summary (iOS)

| Item | Cost |
|---|---|
| Apple Developer Account | $99/year (~PKR 30k/year) |
| Mac for building | **$0** (GitHub Actions free — public repo) |
| TestFlight | $0 |
| App Store listing | $0 |
| **Total Year 1** | **~PKR 30,000** (just the Apple account) |

---

## 6. Complete Issue List (Honest)

| # | Issue | Severity | Solution |
|---|---|---|---|
| 1 | Apple Developer $99/year | 💰 Cost — unavoidable | Client pays annually |
| 2 | Need Mac to build | ⚠️ Solved | GitHub Actions free CI (public repo) |
| 3 | No silent self-update on iOS | ⚠️ Apple policy | TestFlight update prompt (1-tap) |
| 4 | App Store review (if public) | ⚠️ 1–3 days per release | Use TestFlight for client, App Store later |
| 5 | Old iPhones (iOS < 15) | ❌ N/A for iPhone 17 Pro Max | — |
| 6 | JazzCash/EasyPaisa in app | ✅ No issue | Just API calls — no Apple payment rules violated (gym sells membership, app only records) |
| 7 | QR camera permissions | ✅ Trivial | Standard Info.plist permission |
| 8 | Push notifications (future) | ✅ Easy | Apple Push Notification service — included with account |

---

## 7. Recommended Plan (For Client)

1. **Client buys Apple Developer Account** ($99/year) — the company-name option is best
2. **We build Flutter app** (already planned — same code for Android + iPhone)
3. **We add GitHub Actions iOS workflow** — every release = automatic .ipa (free Mac)
4. **Client installs via TestFlight** — one-time invite link
5. **Every future version** → TestFlight notification → client taps Update → 1 minute

**Timeline:** Flutter app + iOS pipeline ≈ 2–3 weeks extra (on top of current roadmap)

---

*IRON PEAK GYM — iOS Plan Document (v1.0.9+)*
