# 🏋️ IRON PEAK GYM — PROJECT RULES (MUST FOLLOW)

> Ye rules har version par laagu honge. Kisi bhi halat mein in se deviate NAHI karna.

---

## RULE 1 — Versioning Sequence

| # | Rule |
|---|---|
| 1.1 | Kaam **v1.0.1** se start hoga |
| 1.2 | Uske baad: 1.0.2 → 1.0.3 → ... → 1.0.10 |
| 1.3 | 1.0.10 ke baad: **2.0.1** |
| 1.4 | Uske baad: 2.0.2 → ... → 2.0.10 → **3.0.1** (isi sequence mein chalta rahega) |
| 1.5 | Har naya kaam (feature/fix) = ek naya version |
| 1.6 | Version number hamesha `v` prefix ke saath likhna (v1.0.1) |

**Version File:** `version.txt` mein hamesha current version likhi hogi (e.g. `1.0.1`) — app isi ko padhega update check ke liye.

---

## RULE 2 — Source Files ZIP

| # | Rule |
|---|---|
| 2.1 | Har version ke kaam ke baad source files **ZIP** mein deni hain |
| 2.2 | ZIP ka naam hamesha format mein hoga: **`IRON-PEAK-GYM-v{VERSION}-source.zip`** |
| 2.3 | Example: `IRON-PEAK-GYM-v1.0.1-source.zip`, `IRON-PEAK-GYM-v1.0.2-source.zip` |
| 2.4 | ZIP mein poora source code + version.txt + README ho |
| 2.5 | ZIP ke andar node_modules / build artifacts / .git NAHI honge |

---

## RULE 3 — Project Name

| # | Rule |
|---|---|
| 3.1 | Software ka naam: **IRON PEAK GYM** (hamesha isi spelling mein) |
| 3.2 | PC app window title: `IRON PEAK GYM — Fitness Management` |
| 3.3 | Mobile app name: `Iron Peak Gym` |
| 3.4 | Logo/branding: Gold shield + "IRON PEAK" text (matte black theme) |

---

## RULE 4 — GitHub + Auto-Update System

### 4.1 GitHub Flow
- Har version ke baad source **GitHub repo** mein push hoga
- Har version ka **git tag** lagega: `v1.0.1`, `v1.0.2`, ...
- Har version ka **GitHub Release** banega with ZIP attached
- Repo public honi chahiye (auto-update free ke liye)

### 4.2 Auto-Update Behavior (Client Experience)
```
1. Application ON hoti hai
2. Background mein GitHub Releases se latest version check hoti hai
3. Agar nayi version mili → "Update Available — v1.0.2" dialog dikhta hai
4. User "Update" click kare
5. Update background mein download hoti hai (silent progress)
6. Download complete → installer silently install hota hai
7. Application khud restart hoti hai — NAYI VERSION ke saath
8. User ko sirf "Updated to v1.0.2" confirmation dikhti hai
```

### 4.3 Update Rules
- Update check: app startup par + har 60 minute par background mein
- Download failed → retry option, purani version chalti rahe (crash NAHI)
- Downgrade kabhi NAHI — sirf same ya newer version
- Version compare: semantic (1.0.10 > 1.0.9, 2.0.1 > 1.0.10)

### 4.4 GitHub Repo Structure
```
IRON-PEAK-GYM (repo)
├── releases/           ← har version ki ZIP (ya GitHub Releases assets)
├── backend/            ← .NET source
├── desktop/            ← PC app source
├── web/                ← dashboard source
├── mobile/             ← Flutter source
├── version.txt         ← current version
└── PROJECT-RULES.md    ← ye file
```

---

## RULE 5 — Tech Stack (Fix — change NAHI hoga)

| Layer | Technology |
|---|---|
| Backend | C# .NET 10 Web API |
| Database | PostgreSQL |
| PC Software | .NET Desktop (WebView2) — installable EXE |
| Mobile App | Flutter (Android + iPhone) |
| Dashboard UI | Next.js + Tailwind CSS (black + gold luxury) |
| Update Source | GitHub Releases |

---

## RULE 6 — Development Order

| Version | Kaam |
|---|---|
| **v1.0.1** | Project scaffold + Rules + Build/Push setup scripts |
| **v1.0.2** | ✅ DONE — Luxury Dashboard final (real photos + background) |
| **v1.0.3** | ✅ DONE — EXE fix: dashboard embedded (single self-contained EXE) |
| **v1.0.4** | ✅ DONE — Pakistani version: PKR currency, Pakistani names, light glass effect, new gym background |
| **v1.0.5** | ✅ DONE — Client presentation: user gym photo background, 3D tilt cards, colorful accents (blue/green/yellow/red), Sora/Inter fonts, ambient glow |
| **v1.0.6** | ✅ DONE — Fixes: build file-lock retry, white-screen fix (async fonts + dark WebView2), luxury polish v2 (shine, pulse, grain, rainbow hairline) |
| **v1.0.7** | ✅ DONE — Animated light lines (Grok design): moving diagonal light streaks, gold/blue light beams, traveling highlight sweep |
| **v1.0.8** | ✅ DONE — .NET Backend API: Auth (JWT + PBKDF2) + Members CRUD + auto GYM-0001 codes + search/stats — LIVE TESTED (10/10) |
| v1.0.9 | Membership plans + Expiry logic |
| v1.0.10 | QR Attendance module (API + scan) |
| **v2.0.1** | Billing + Invoices |
| **v2.0.2** | Dashboard live data + Flutter app + modules + Auto-Update |
| **v2.0.3** | Polish + Testing + Client UAT fixes |

*(Sequence rules ke mutabiq — beech mein changes ho sakte hain, lekin numbering sequence wahi rahega)*

---

## RULE 7 — Quality

- Har version kaam karega (broken code deliver NAHI karna)
- Har ZIP mein `version.txt` = us version ka number
- Roman Urdu/English docs ke saath
- Black + Gold luxury theme har jagah consistent

---

*Last updated: v1.0.1 — IRON PEAK GYM Project*
