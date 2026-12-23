# 🛠️ IRON PEAK GYM — Setup & Build Guide (CMD Commands)

> Sirf 2 commands. Pehli sirf EXE banati hai, doosri EXE + ZIP + GitHub push.

---

## Step 1 — Pehli dafa: Requirements install karein

1. **.NET 10 SDK** download & install: https://dotnet.microsoft.com/download/dotnet/10.0
2. **Git** install (agar nahi): https://git-scm.com/download/win
3. Check karein (CMD khol kar):
```
dotnet --version
git --version
```

---

## Step 2 — Sirf EXE Banani Ho (CMD command)

```
cd iron-peak-gym
dotnet publish desktop\IronPeakGym.Desktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

**EXE kahan milegi:**
```
desktop\bin\Release\net10.0-windows\win-x64\publish\IronPeakGym.exe
```

> Double-click karo → IRON PEAK GYM window khulegi (luxury dashboard).

---

## Step 3 — Build + ZIP + GitHub Push (Ek Hi Command)

```
cd iron-peak-gym
setup\build-and-push.bat
```

**Ye script aapse poochegi:**
1. `GitHub repo (format: username/IRON-PEAK-GYM)` → aapka repo naam likhein
2. `GitHub token` → token paste karein (screen par nahi dikhega — security)

**Phir khud karegi:**
- ✅ EXE build
- ✅ `IRON-PEAK-GYM-v{VERSION}-source.zip` banana
- ✅ `IRON-PEAK-GYM-v{VERSION}-win64.zip` (EXE wali)
- ✅ Git commit + tag `v{VERSION}`
- ✅ GitHub par push
- ✅ GitHub Release banana (dono ZIP attach ke saath) ← **auto-update isi se chalti hai**

---

## GitHub Token Kaise Banayein (1 minute)

1. GitHub.com → **Settings** → **Developer settings** (left bottom)
2. **Personal access tokens** → **Fine-grained tokens** → **Generate new token**
3. Repository access: **Only select repositories** → `IRON-PEAK-GYM`
4. Permissions → **Contents: Read and write** → Save
5. **Generate** → copy token → script mein paste karein

> ⚠️ Token sirf aapke computer par rehta hai — script push ke baad memory se delete kar deti hai.

---

## Agli Version Kaise Release Karein (Sequence Rule)

1. `version.txt` kholein → number badlein (1.0.1 → 1.0.2 ... 1.0.10 → 2.0.1)
2. Wahi command chalayein: `setup\build-and-push.bat`
3. Ho gaya — nayi Release GitHub par automatically

---

## Repo Pehle Se Banana Ho (sirf ek dafa)

1. GitHub.com → **New repository** → Name: `IRON-PEAK-GYM` → **Public** → Create
2. Bas! Baqi script khud `origin` set kar legi.
