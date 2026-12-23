# 🛠️ IRON PEAK GYM — Backend API (.NET 10)

**Version:** v1.0.8 — Auth + Members Module

## Chalane Ka Tareeqa (CMD)

```cmd
cd iron-peak-gym
dotnet run --project backend\Gym.Api
```

- API: `http://localhost:5000`
- Health check: `http://localhost:5000/api/health`
- DB: `ironpeak.db` (SQLite — pehli run par khud ban jata hai)
- Default login: **admin / admin123** (baad mein change karein)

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
