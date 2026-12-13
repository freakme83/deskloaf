$ErrorActionPreference = "Stop"

$WinDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoDir = Split-Path -Parent $WinDir
$BuildDir = Join-Path $WinDir ".build"
$ExePath = Join-Path $BuildDir "DeskLoaf.exe"
$RuntimeJson = Join-Path $BuildDir "runtime\runtime.json"

if (!(Test-Path $ExePath) -or !(Test-Path $RuntimeJson)) {
    & (Join-Path $WinDir "build.ps1")
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$Csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$FrameworkDir = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319"
$WpfDir = Join-Path $FrameworkDir "WPF"

$CoreSources = @(
    (Join-Path $WinDir "Sources\JsonUtil.cs"),
    (Join-Path $WinDir "Sources\SpriteLibrary.cs"),
    (Join-Path $WinDir "Sources\BehaviorScheduler.cs"),
    (Join-Path $WinDir "Sources\PetPlayer.cs"),
    (Join-Path $WinDir "Sources\PetSession.cs"),
    (Join-Path $WinDir "Sources\OverlayLayout.cs"),
    (Join-Path $WinDir "Sources\PetPreferences.cs"),
    (Join-Path $WinDir "Sources\StartupManager.cs"),
    (Join-Path $WinDir "Sources\UiStrings.cs"),
    (Join-Path $WinDir "Tests\RuntimeChecks.cs")
)

$TestExe = Join-Path $BuildDir "DeskLoafTests.exe"
$CscArgs = @(
    "/nologo",
    "/target:exe",
    "/optimize+",
    "/platform:x64",
    "/out:$TestExe",
    "/r:$WpfDir\PresentationFramework.dll",
    "/r:$WpfDir\PresentationCore.dll",
    "/r:$WpfDir\WindowsBase.dll",
    "/r:$FrameworkDir\System.Xaml.dll",
    "/r:$FrameworkDir\System.Web.Extensions.dll"
) + $CoreSources

Write-Output "=== 1. Compiling C# unit tests ==="
& $Csc @CscArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Output "=== 2. Running C# unit tests ==="
& $TestExe $RuntimeJson
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Output "=== 3. Running DeskLoaf.exe --validate-character ==="
& $ExePath --validate-character $RuntimeJson | Out-Host
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Output "=== 4. Running DeskLoaf.exe --smoke-test ==="
& $ExePath --smoke-test | Out-Host
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Output "=== 5. Running Python sprite tools tests ==="
Push-Location $RepoDir
try {
    & python -m unittest discover -s tools -p "test_*.py"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} finally {
    Pop-Location
}

Write-Output "ALL WINDOWS SUITE CHECKS PASSED"
