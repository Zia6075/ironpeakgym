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

## Rules

Har version `PROJECT-RULES.md` ke mutabiq:
- Sequence: 1.0.1 → 1.0.10 → 2.0.1 → ...
- ZIP: `IRON-PEAK-GYM-v{VERSION}-source.zip`
- GitHub: har version = git tag + Release
