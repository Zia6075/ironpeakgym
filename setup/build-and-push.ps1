# ============================================================
#  IRON PEAK GYM - Build & Push Script
#  This script: builds the EXE -> builds the Windows installer
#  -> creates ZIPs -> pushes to GitHub -> creates the Release
# ============================================================
$ErrorActionPreference = "Stop"

$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

Write-Host "==============================================" -ForegroundColor Yellow
Write-Host "  IRON PEAK GYM - Build & Push to GitHub" -ForegroundColor Yellow
Write-Host "==============================================" -ForegroundColor Yellow

# ---------- [1/7] VERSION ----------
$version = (Get-Content "version.txt" -Raw).Trim()
Write-Host "[1/7] Current version: v$version" -ForegroundColor Cyan

# ---------- [2/7] REPO + TOKEN (hidden input) ----------
$repo = Read-Host "[2/7] GitHub repo (format: username/IRON-PEAK-GYM)"
if ($repo -notmatch '^[A-Za-z0-9._-]+/[A-Za-z0-9._-]+$') {
    throw "Bad repo format. Example: ali123/IRON-PEAK-GYM"
}
$sec = Read-Host "       GitHub token (input will be hidden)" -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
$token = [Runtime.InteropServices.Marshal]::PtrToStringAuto($ptr)
[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
if ([string]::IsNullOrWhiteSpace($token)) { throw "Token is empty" }

# ---------- [3/7] BUILD EXE ----------
# File-lock fix: if an old EXE is running, kill it first
Get-Process -Name "IronPeakGym" -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "       EXE is running - closing it (lock fix)"
    $_.Kill()
}
Start-Sleep -Seconds 1

Write-Host "[3/7] Building desktop EXE (dotnet publish)..." -ForegroundColor Cyan
$publishDir = Join-Path $root "release\publish"
dotnet publish (Join-Path $root "desktop\IronPeakGym.Desktop.csproj") `
    -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true `
    -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "BUILD FAILED - dotnet publish error" }

$exePath = Join-Path $publishDir "IronPeakGym.exe"
if (-not (Test-Path $exePath)) {
    # Fallback: search the desktop output folders
    $found = Get-ChildItem -Path (Join-Path $root "desktop") -Recurse -Filter "IronPeakGym.exe" |
             Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $found) { throw "EXE not found after publish" }
    New-Item -ItemType Directory -Force -Path $publishDir | Out-Null
    Copy-Item $found.FullName $exePath -Force
}

New-Item -ItemType Directory -Force -Path "release" | Out-Null
$exeOut = "release\IRON-PEAK-GYM-v$version-win64.exe"
if (Test-Path $exeOut) { Remove-Item $exeOut -Force -ErrorAction SilentlyContinue }
Copy-Item $exePath $exeOut -Force
Write-Host "       EXE ready: $exeOut" -ForegroundColor Green

# Backend API build (compile check - never push broken code)
Write-Host "       Building backend API..."
dotnet build (Join-Path $root "backend\Gym.Api\Gym.Api.csproj") -c Release
if ($LASTEXITCODE -ne 0) { throw "BACKEND BUILD FAILED - fix the code first" }
Write-Host "       Backend API build OK" -ForegroundColor Green

# ---------- [4/7] WINDOWS INSTALLER (Inno Setup) ----------
Write-Host "[4/7] Building Windows installer (Inno Setup)..." -ForegroundColor Cyan
$iscc = $null
$pf86 = ${env:ProgramFiles(x86)}
if ($pf86) {
    $c = Join-Path $pf86 "Inno Setup 6\ISCC.exe"
    if (Test-Path $c) { $iscc = $c }
}
if (-not $iscc -and $env:ProgramFiles) {
    $c = Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe"
    if (Test-Path $c) { $iscc = $c }
}
if (-not $iscc) {
    $cmd = Get-Command "iscc.exe" -ErrorAction SilentlyContinue
    if ($cmd) { $iscc = $cmd.Source }
}

$setupOut = $null
if ($iscc) {
    & $iscc "/DMyAppVersion=$version" (Join-Path $root "setup\installer.iss")
    if ($LASTEXITCODE -ne 0) { throw "INSTALLER BUILD FAILED (ISCC error)" }
    $setupOut = "release\IRON-PEAK-GYM-Setup-v$version.exe"
    if (-not (Test-Path $setupOut)) { throw "INSTALLER NOT CREATED: $setupOut" }
    Write-Host "       Installer ready: $setupOut" -ForegroundColor Green
} else {
    Write-Host "       Inno Setup NOT FOUND - installer skipped." -ForegroundColor Yellow
    Write-Host "       One-time free install: https://jrsoftware.org/isdl.php" -ForegroundColor Yellow
    Write-Host "       (install Inno Setup 6, then run this script again)" -ForegroundColor Yellow
    Write-Host "       Portable EXE is still created - nothing else is blocked." -ForegroundColor Yellow
}

# ---------- [5/7] ZIPs ----------
Write-Host "[5/7] Creating ZIPs..." -ForegroundColor Cyan
$zipSource = "IRON-PEAK-GYM-v$version-source.zip"
$zipExe    = "IRON-PEAK-GYM-v$version-win64.zip"

$srcItems = @("PROJECT-RULES.md","README.md","version.txt",
              "backend","desktop","web","mobile","docs","setup") |
            Where-Object { Test-Path $_ }
# File-lock fix: 3 retries, kill any running EXE between attempts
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

# ---------- [6/7] GIT INIT + COMMIT + MERGE REMOTE + TAG + PUSH ----------
Write-Host "[6/7] Git init, commit, merge remote & push..." -ForegroundColor Cyan
$tag = "v$version"

# ZIPs never contain .git - init automatically if missing
if (-not (Test-Path (Join-Path $root ".git"))) {
    Write-Host "       Git repo not found - initializing..."
    git init
}

# Local git config (only if not set)
if (-not (git config user.name))  { git config user.name  "IRON PEAK GYM Build" }
if (-not (git config user.email)) { git config user.email "build@ironpeakgym.local" }

if (git status --porcelain) {
    git add -A
    git commit -m "$tag - IRON PEAK GYM"
    if ($LASTEXITCODE -ne 0) { throw "COMMIT FAILED" }
} else {
    Write-Host "       (no new changes - using the existing commit)"
}

# Branch is always main (a fresh repo may default to master)
git branch -M main

# Remote set (never 2>$null - PowerShell Stop mode would throw)
$remotes = @(git remote)
if ($remotes -contains 'origin') {
    git remote set-url origin "https://github.com/$repo.git"
} else {
    git remote add origin "https://github.com/$repo.git"
}

# Token is used only for these commands (never saved into the remote URL)
$basic = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("x-access-token:$token"))

# If the remote already has commits (e.g. GitHub's README), merge them
$remoteRefs = git -c http.extraheader="AUTHORIZATION: basic $basic" ls-remote origin main
if ($remoteRefs) {
    Write-Host "       Remote has commits - merging (unrelated histories)..."
    git -c http.extraheader="AUTHORIZATION: basic $basic" pull origin main `
        --allow-unrelated-histories --no-rebase -X ours --no-edit
    if ($LASTEXITCODE -ne 0) { throw "MERGE FAILED - confirm the GitHub repo only has the README" }
}

# Tag always points at the latest HEAD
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
if ($LASTEXITCODE -ne 0) { throw "PUSH FAILED - check token/repo" }
Write-Host "       Pushed: main + $tag" -ForegroundColor Green

# ---------- [7/7] GITHUB RELEASE ----------
Write-Host "[7/7] Creating GitHub Release + uploading files..." -ForegroundColor Cyan
$headers = @{
    Authorization = "Bearer $token"
    Accept        = "application/vnd.github+json"
    "User-Agent"  = "IronPeakGym-Build"
}
$body = @{
    tag_name = $tag
    name     = "IRON PEAK GYM $tag"
    body     = "Source code + Windows build + Installer for $tag. Auto-update release."
} | ConvertTo-Json

# Upload list: source ZIP + portable EXE ZIP (+ installer when built)
$uploadFiles = @($zipSource, $zipExe)
if ($setupOut -and (Test-Path $setupOut)) { $uploadFiles += $setupOut }

try {
    $rel = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases" `
            -Method Post -Headers $headers -Body $body
    $uploadBase = $rel.upload_url -replace '\{.*\}$', ''
    foreach ($f in $uploadFiles) {
        $ct = "application/zip"
        if ($f -like "*.exe") { $ct = "application/octet-stream" }
        Invoke-RestMethod -Uri "$uploadBase`?name=$([uri]::EscapeDataString($f))" `
            -Method Post -Headers $headers -InFile $f -ContentType $ct | Out-Null
    }
    Write-Host "       Release: $($rel.html_url)" -ForegroundColor Green
} catch {
    Write-Host "       WARNING: Release upload failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "       (Push succeeded - you can create the Release manually on GitHub)" -ForegroundColor Yellow
}

# Clear token from memory
$token = $null; $basic = $null; $sec = $null

Write-Host "==============================================" -ForegroundColor Green
Write-Host "  DONE! v$version build + push complete." -ForegroundColor Green
if ($setupOut) {
    Write-Host "  Installer: $setupOut" -ForegroundColor Green
} else {
    Write-Host "  Installer: skipped (install Inno Setup 6 to build it)" -ForegroundColor Yellow
}
Write-Host "==============================================" -ForegroundColor Green
