# ============================================================
#  IRON PEAK GYM - Build & Push Script
#  Ye script: EXE banati hai -> ZIP banati hai -> GitHub par
#  push karti hai -> Release banati hai (ZIP attach ke saath)
# ============================================================
$ErrorActionPreference = "Stop"

$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

Write-Host "==============================================" -ForegroundColor Yellow
Write-Host "  IRON PEAK GYM - Build & Push to GitHub" -ForegroundColor Yellow
Write-Host "==============================================" -ForegroundColor Yellow

# ---------- [1/6] VERSION ----------
$version = (Get-Content "version.txt" -Raw).Trim()
Write-Host "[1/6] Current version: v$version" -ForegroundColor Cyan

# ---------- [2/6] REPO + TOKEN (hidden input) ----------
$repo = Read-Host "[2/6] GitHub repo (format: username/IRON-PEAK-GYM)"
if ($repo -notmatch '^[A-Za-z0-9._-]+/[A-Za-z0-9._-]+$') {
    throw "Repo format theek nahi. Example: ali123/IRON-PEAK-GYM"
}
$sec = Read-Host "       GitHub token (input hidden dikhega nahi)" -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
$token = [Runtime.InteropServices.Marshal]::PtrToStringAuto($ptr)
[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
if ([string]::IsNullOrWhiteSpace($token)) { throw "Token khali hai" }

# ---------- [3/6] BUILD EXE ----------
# File-lock fix: agar purani EXE chal rahi hai to pehle band karo
Get-Process -Name "IronPeakGym" -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "       EXE chal rahi hai - band kar raha hoon (lock fix)"
    $_.Kill()
}
Start-Sleep -Seconds 1

Write-Host "[3/6] Building desktop EXE (dotnet publish)..." -ForegroundColor Cyan
dotnet publish (Join-Path $root "desktop\IronPeakGym.Desktop.csproj") `
    -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
if ($LASTEXITCODE -ne 0) { throw "BUILD FAILED - dotnet publish error" }

$exe = Get-ChildItem -Path (Join-Path $root "desktop") -Recurse -Filter "IronPeakGym.exe" |
       Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $exe) { throw "EXE nahi mili" }

New-Item -ItemType Directory -Force -Path "release" | Out-Null
$exeOut = "release\IRON-PEAK-GYM-v$version-win64.exe"
if (Test-Path $exeOut) { Remove-Item $exeOut -Force -ErrorAction SilentlyContinue }
Copy-Item $exe.FullName $exeOut -Force
Write-Host "       EXE ready: $exeOut" -ForegroundColor Green

# Backend API build (compile check - galat code push mat ho)
Write-Host "       Building backend API..."
dotnet build (Join-Path $root "backend\Gym.Api\Gym.Api.csproj") -c Release
if ($LASTEXITCODE -ne 0) { throw "BACKEND BUILD FAILED - code check karein" }
Write-Host "       Backend API build OK" -ForegroundColor Green

# ---------- [4/6] ZIPs ----------
Write-Host "[4/6] Creating ZIPs..." -ForegroundColor Cyan
$zipSource = "IRON-PEAK-GYM-v$version-source.zip"
$zipExe    = "IRON-PEAK-GYM-v$version-win64.zip"

$srcItems = @("PROJECT-RULES.md","README.md","version.txt",
              "backend","desktop","web","mobile","docs","setup") |
            Where-Object { Test-Path $_ }
# File-lock fix: 3 baar retry, beech mein chali hui EXE band
function Compress-WithRetry {
    param([string[]]$src, [string]$dest)
    for ($i = 1; $i -le 3; $i++) {
        try {
            if (Test-Path $dest) { Remove-Item $dest -Force -ErrorAction Stop }
            Compress-Archive -Path $src -DestinationPath $dest -ErrorAction Stop
            return
        } catch {
            Write-Host "       ZIP attempt $i failed - lock fix + retry ($i/3)..."
            Get-Process -Name "IronPeakGym" -ErrorAction SilentlyContinue | Stop-Process -Force
            Start-Sleep -Seconds 2
        }
    }
    throw "ZIP FAILED (file still locked): $dest"
}
Compress-WithRetry -src $srcItems -dest $zipSource
Compress-WithRetry -src $exeOut -dest $zipExe
Write-Host "       $zipSource" -ForegroundColor Green
Write-Host "       $zipExe" -ForegroundColor Green

# ---------- [5/6] GIT INIT + COMMIT + MERGE REMOTE + TAG + PUSH ----------
Write-Host "[5/6] Git init, commit, merge remote & push..." -ForegroundColor Cyan
$tag = "v$version"

# ZIP mein .git nahi hota - agar repo nahi hai to khud init karo
if (-not (Test-Path (Join-Path $root ".git"))) {
    Write-Host "       Git repo nahi mila - init kar raha hoon..."
    git init
}

# Local git config (agar set nahi hai)
if (-not (git config user.name))  { git config user.name  "IRON PEAK GYM Build" }
if (-not (git config user.email)) { git config user.email "build@ironpeakgym.local" }

if (git status --porcelain) {
    git add -A
    git commit -m "$tag - IRON PEAK GYM"
    if ($LASTEXITCODE -ne 0) { throw "COMMIT FAILED" }
} else {
    Write-Host "       (koi naya change nahi - purana commit use hoga)"
}

# Branch name hamesha main (naye repo mein master ho sakta hai)
git branch -M main

# Remote set (2>$null NAHI - warna PowerShell Stop mode mein throw karega)
$remotes = @(git remote)
if ($remotes -contains 'origin') {
    git remote set-url origin "https://github.com/$repo.git"
} else {
    git remote add origin "https://github.com/$repo.git"
}

# Token sirf in commands ke liye (remote URL mein save NAHI hoga)
$basic = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("x-access-token:$token"))

# Agar repo mein pehle se commits hain (e.g. GitHub ki README) to merge karo
$remoteRefs = git -c http.extraheader="AUTHORIZATION: basic $basic" ls-remote origin main
if ($remoteRefs) {
    Write-Host "       Remote par commits milay - merging (unrelated histories)..."
    git -c http.extraheader="AUTHORIZATION: basic $basic" pull origin main `
        --allow-unrelated-histories --no-rebase -X ours --no-edit
    if ($LASTEXITCODE -ne 0) { throw "MERGE FAILED - GitHub par sirf README wali repo confirm karein" }
}

# Tag hamesha latest HEAD par
$hasTag = git tag --list $tag
if ($hasTag) {
    $sameCommit = (git rev-parse "$tag^{commit}") -eq (git rev-parse "HEAD")
    if (-not $sameCommit) {
        git tag -d $tag | Out-Null
        git tag $tag
    }
} else {
    git tag $tag
}

# Push
git -c http.extraheader="AUTHORIZATION: basic $basic" push origin main --tags
if ($LASTEXITCODE -ne 0) { throw "PUSH FAILED - token/repo check karein" }
Write-Host "       Pushed: main + $tag" -ForegroundColor Green

# ---------- [6/6] GITHUB RELEASE ----------
Write-Host "[6/6] Creating GitHub Release + uploading ZIPs..." -ForegroundColor Cyan
$headers = @{
    Authorization = "Bearer $token"
    Accept        = "application/vnd.github+json"
    "User-Agent"  = "IronPeakGym-Build"
}
$body = @{
    tag_name = $tag
    name     = "IRON PEAK GYM $tag"
    body     = "Source code + Windows build for $tag. Auto-update release."
} | ConvertTo-Json

try {
    $rel = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases" `
            -Method Post -Headers $headers -Body $body
    $uploadBase = $rel.upload_url -replace '\{.*\}$', ''
    foreach ($f in @($zipSource, $zipExe)) {
        Invoke-RestMethod -Uri "$uploadBase`?name=$([uri]::EscapeDataString($f))" `
            -Method Post -Headers $headers -InFile $f -ContentType "application/zip" | Out-Null
    }
    Write-Host "       Release: $($rel.html_url)" -ForegroundColor Green
} catch {
    Write-Host "       WARNING: Release upload fail: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "       (Push ho chuka hai - aap GitHub par manually Release bana sakte hain)" -ForegroundColor Yellow
}

# Token memory se hatao
$token = $null; $basic = $null; $sec = $null

Write-Host "==============================================" -ForegroundColor Green
Write-Host "  DONE! v$version build + push complete." -ForegroundColor Green
Write-Host "==============================================" -ForegroundColor Green
