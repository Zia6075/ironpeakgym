# 🛠️ IRON PEAK GYM — Setup & Build Guide (CMD Commands)

> Just 2 commands. The first one builds only the EXE; the second builds EXE + installer + ZIP + GitHub push.

---

## Step 1 — First time: install the requirements

1. **.NET 10 SDK** download & install: https://dotnet.microsoft.com/download/dotnet/10.0
2. **Git** install (if not installed): https://git-scm.com/download/win
3. **Inno Setup 6** install (free, one-time — builds the Windows installer): https://jrsoftware.org/isdl.php
   - Run the downloaded `innosetup-6.x.x.exe`, click through with defaults
   - Without it the script still works — it only skips the installer file
4. Verify (open CMD and run):
```
dotnet --version
git --version
```

---

## Step 2 — Build Only the EXE (CMD command)

```
cd iron-peak-gym
dotnet publish desktop\IronPeakGym.Desktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o release\publish
```

**Where the EXE lands:**
```
release\publish\IronPeakGym.exe
```

> Double-click it → the IRON PEAK GYM window opens (luxury dashboard).

---

## Step 3 — Build + Installer + ZIP + GitHub Push (One Command)

```
cd iron-peak-gym
setup\build-and-push.bat
```

**The script asks you for ONE thing only:**
1. `GitHub token` → paste the token (it is never shown on screen — security)

> The GitHub repo name **`Zia6075/ironpeakgym`** is saved inside the script — never asked. 

**Then it does everything automatically:**
- ✅ EXE build (`release\publish\`)
- ✅ Windows installer (`release\IRON-PEAK-GYM-Setup-v{VERSION}.exe`) — needs Inno Setup 6
- ✅ `IRON-PEAK-GYM-v{VERSION}-source.zip`
- ✅ `IRON-PEAK-GYM-v{VERSION}-win64.zip` (portable EXE)
- ✅ Git commit + tag `v{VERSION}`
- ✅ Push to GitHub
- ✅ GitHub Release with all files attached ← **auto-update reads this Release**

---

## What the Installer Gives the Client

- Classic Windows setup wizard (Next → Next → Install)
- Installs to `C:\Program Files\Iron Peak Gym`
- Desktop shortcut + Start Menu shortcut
- Uninstall from **Control Panel → Programs and Features** (Apps & Features)
- Creates `D:\GYM BACKUP` (the data home) at install time

---

## GitHub Token (1 minute)

1. GitHub.com → **Settings** → **Developer settings** (left bottom)
2. **Personal access tokens** → **Fine-grained tokens** → **Generate new token**
3. Repository access: **Only select repositories** → `Zia6075/ironpeakgym`
4. Permissions → **Contents: Read and write** → Save
5. **Generate** → copy token → paste it into the script

> ⚠️ The token stays only on your computer — the script deletes it from memory after pushing.

---

## How to Release the Next Version (Sequence Rule)

1. Open `version.txt` → change the number (1.0.11 → 1.0.12 ... → 2.0.1 → 2.0.2)
2. Run the same command: `setup\build-and-push.bat`
3. Done — the new Release appears on GitHub automatically

---

## GitHub Repo (saved — one time only, already done)

1. Repo: **`Zia6075/ironpeakgym`** (exists on GitHub) — saved in `setup\build-and-push.ps1`
2. The script sets `origin` to it by itself — you are never asked for the repo name.
