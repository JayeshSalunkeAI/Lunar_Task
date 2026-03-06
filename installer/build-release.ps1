<#
.SYNOPSIS
    Builds distributable packages for Lunar Task.

.DESCRIPTION
    Creates:
    1. A self-contained single-file exe in publish/
    2. A portable .zip package in installer/output/
    3. (Optional) An Inno Setup installer .exe if Inno Setup is installed

.EXAMPLE
    .\build-release.ps1
    .\build-release.ps1 -Version "1.2.0"
#>

param(
    [string]$Version = "1.0.0",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot

Write-Host "========================================" -ForegroundColor Cyan
Write-Host " Lunar Task - Release Build v$Version" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# --- Step 1: Clean ---
Write-Host "[1/5] Cleaning previous builds..." -ForegroundColor Yellow
$publishDir = Join-Path $Root "publish"
$outputDir = Join-Path $Root "installer\output"
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
if (Test-Path $outputDir) { Remove-Item $outputDir -Recurse -Force }
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null

# --- Step 2: Run tests ---
Write-Host "[2/5] Running tests..." -ForegroundColor Yellow
dotnet test (Join-Path $Root "TaskAutomation.sln") --nologo -c Release
if ($LASTEXITCODE -ne 0) {
    Write-Host "Tests failed! Aborting release build." -ForegroundColor Red
    exit 1
}
Write-Host "All tests passed." -ForegroundColor Green

# --- Step 3: Publish ---
Write-Host "[3/5] Publishing self-contained single-file exe..." -ForegroundColor Yellow
$appProj = Join-Path $Root "src\TaskAutomation.App\TaskAutomation.App.csproj"
dotnet publish $appProj `
    -c Release `
    -r $Runtime `
    --self-contained `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:Version=$Version `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    Write-Host "Publish failed!" -ForegroundColor Red
    exit 1
}

# Remove PDB files from publish (not needed for distribution)
Get-ChildItem $publishDir -Filter "*.pdb" | Remove-Item -Force
Write-Host "Published to: $publishDir" -ForegroundColor Green

# --- Step 4: Create portable ZIP ---
Write-Host "[4/5] Creating portable ZIP package..." -ForegroundColor Yellow
$zipStaging = Join-Path $Root "installer\staging"
if (Test-Path $zipStaging) { Remove-Item $zipStaging -Recurse -Force }
New-Item -ItemType Directory -Path $zipStaging -Force | Out-Null

# Copy files for zip
Copy-Item (Join-Path $publishDir "LunarTask.exe") $zipStaging
Copy-Item (Join-Path $Root "README.md") $zipStaging
Copy-Item (Join-Path $Root "LICENSE") $zipStaging
New-Item -ItemType Directory -Path (Join-Path $zipStaging "examples") -Force | Out-Null
Copy-Item (Join-Path $Root "examples\*.json") (Join-Path $zipStaging "examples")

$zipFile = Join-Path $outputDir "LunarTask-$Version-portable-$Runtime.zip"
Compress-Archive -Path (Join-Path $zipStaging "*") -DestinationPath $zipFile -Force
Remove-Item $zipStaging -Recurse -Force
$zipSize = [math]::Round((Get-Item $zipFile).Length / 1MB, 2)
Write-Host "Created: $zipFile ($zipSize MB)" -ForegroundColor Green

# --- Step 5: Build Inno Setup installer (if available) ---
Write-Host "[5/5] Building Inno Setup installer..." -ForegroundColor Yellow
$iscc = $null
$issFile = Join-Path $Root "installer\setup.iss"

# Search for Inno Setup compiler
$searchPaths = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 5\ISCC.exe"
)
foreach ($p in $searchPaths) {
    if (Test-Path $p) { $iscc = $p; break }
}

if ($iscc) {
    & $iscc "/DMyAppVersion=$Version" $issFile
    if ($LASTEXITCODE -eq 0) {
        $setupExe = Get-ChildItem $outputDir -Filter "*.exe" | Select-Object -First 1
        if ($setupExe) {
            $setupSize = [math]::Round($setupExe.Length / 1MB, 2)
            Write-Host "Created: $($setupExe.FullName) ($setupSize MB)" -ForegroundColor Green
        }
    } else {
        Write-Host "Inno Setup compilation failed." -ForegroundColor Red
    }
} else {
    Write-Host "Inno Setup not found. Skipping installer creation." -ForegroundColor DarkYellow
    Write-Host "Download from: https://jrsoftware.org/isinfo.php" -ForegroundColor DarkYellow
    Write-Host "Then re-run this script to create the installer." -ForegroundColor DarkYellow
}

# --- Summary ---
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host " Build Complete!" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Output files:" -ForegroundColor White
Get-ChildItem $outputDir | ForEach-Object {
    $size = [math]::Round($_.Length / 1MB, 2)
    Write-Host "  $($_.Name) ($size MB)" -ForegroundColor Green
}
Write-Host ""
Write-Host "Standalone exe:" -ForegroundColor White
Write-Host "  $publishDir\LunarTask.exe" -ForegroundColor Green
Write-Host ""
Write-Host "Users can:" -ForegroundColor White
Write-Host "  1. Run the portable ZIP: Unzip and double-click LunarTask.exe" -ForegroundColor Gray
Write-Host "  2. Run the installer: Double-click LunarTask-Setup-$Version.exe" -ForegroundColor Gray
