# 🛠️ IRON PEAK GYM — Backend API (.NET 10)

**Version:** v1.0.9 — Auth + Members Module + One-Click System

> ⚡ **ONE-CLICK (for the client):** the EXE starts the API in the background by itself -
> koi CMD/localhost setup NAHI. Sirf `IronPeakGym.exe` double-click → login → chalu.
> The method below is for developers only.

## Chalane Ka Tareeqa (CMD — developers only)

```cmd
cd iron-peak-gym
dotnet run --project backend\Gym.Api
```

- API: `http://localhost:5000`
- Health check: `http://localhost:5000/api/health`
- DB: `gym.db` inside the data home (SQLite - created automatically on first run)
- Default login: **admin / admin123** (change it later)

## Endpoints

| Method | URL | Kaam | Auth |
|---|---|---|---|
| GET | `/api/health` | Server status | ❌ |
| POST | `/api/auth/login` | Login → JWT token | ❌ |
| POST | `/api/auth/change-password` | Password badlein | ✅ |
| GET | `/api/members?search=&page=1&pageSize=20` | List + search | ✅ |
| GET | `/api/members/stats` | Total/active counts | ✅ |
| GET | `/api/members/{id}` | Ek member detail | ✅ |
| POST | `/api/members` | Registration (auto GYM-0001) | ✅ |
| PUT | `/api/members/{id}` | Update member | ✅ |
| DELETE | `/api/members/{id}` | Soft delete (inactive) | ✅ |

## Login Example (CMD)

```cmd
curl -X POST http://localhost:5000/api/auth/login -H "Content-Type: application/json" -d "{\"username\":\"admin\",\"password\":\"admin123\"}"
```

## Registration Example

```cmd
curl -X POST http://localhost:5000/api/members -H "Content-Type: application/json" -H "Authorization: Bearer TOKEN" -d "{\"fullName\":\"Ali Ahmed\",\"cnic\":\"35202-1234567-1\",\"phone\":\"03001234567\"}"
```

## Database Switch

- **Dev:** `appsettings.json` → `"Provider": "Sqlite"` (zero setup)
- **Production:** `"Provider": "Postgres"` + `ConnectionStrings:Postgres`

## Rules (v1.0.9+)

- Membership plans + expiry → agla module
- JWT token 8 ghante valid
- CNIC/Phone unique — duplicate par 409 Conflict

## Data Home & Automatic Backups (v2.0.1)

All data lives in the **data home**:

| Location | When |
|---|---|
| `D:\GYM BACKUP\` | Primary (auto-created when the D: drive exists) |
| `%LOCALAPPDATA%\IronPeakGym\` | Fallback (no D: drive) |

Contents:
- `gym.db` - the live database (SQLite)
- `snapshots\gym-<timestamp>.db` - automatic snapshots at startup + every 60 minutes (newest 10 kept)

The data home survives app uninstall and Windows reinstall: reinstall the app
and it automatically picks the data back up (old `ironpeak.db` next to the EXE
is migrated on first run).
