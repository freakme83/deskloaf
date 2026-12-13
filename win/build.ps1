param(
    [string]$RuntimeDir = "",
    [string]$BehaviorFile = "",
    [string]$CharacterId = "",
    [string]$OutputDir = "",
    [string]$ExeName = "DeskLoaf.exe",
    [string]$IconPath = ""
)

$ErrorActionPreference = "Stop"

$WinDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoDir = Split-Path -Parent $WinDir

$IsDefaultYoko = [string]::IsNullOrEmpty($RuntimeDir) -and [string]::IsNullOrEmpty($BehaviorFile)
if ($IsDefaultYoko) {
    $RuntimeDir = Join-Path $RepoDir "characters\yoko\m1"
    $BehaviorFile = Join-Path $RepoDir "app\Characters\yoko.json"
    if (!(Test-Path $BehaviorFile)) {
        $BehaviorFile = Join-Path $RepoDir "characters\yoko\behavior.json"
    }
    if ([string]::IsNullOrEmpty($CharacterId)) { $CharacterId = "yoko" }
    if ([string]::IsNullOrEmpty($OutputDir)) { $OutputDir = Join-Path $WinDir ".build" }
} else {
    if ([string]::IsNullOrEmpty($RuntimeDir)) {
        throw "Custom builds require -RuntimeDir."
    }
    if ([string]::IsNullOrEmpty($OutputDir)) {
        throw "Custom builds require an explicit -OutputDir."
    }
    if ([string]::IsNullOrEmpty($BehaviorFile)) {
        $BehaviorFile = Join-Path $RuntimeDir "behavior.json"
    }
    if ($CharacterId -notmatch '^[a-z0-9]+(-[a-z0-9]+)*$' -or $CharacterId.Length -gt 48) {
        throw "Custom builds require -CharacterId (1-48 lowercase ASCII letters/digits with single hyphen separators)."
    }
}

$Csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path $Csc)) {
    throw "C# compiler not found at $Csc"
}

$PythonCmd = Get-Command python -ErrorAction SilentlyContinue
if (!$PythonCmd) {
    throw "Python is required for packaging and runtime validation."
}

$StagedRuntime = Join-Path $OutputDir "runtime"
$StagedSheets = Join-Path $StagedRuntime "sheets"
if (Test-Path $StagedRuntime) {
    Remove-Item -Recurse -Force $StagedRuntime
}
New-Item -ItemType Directory -Path $StagedSheets -Force | Out-Null

Copy-Item -Path (Join-Path $RuntimeDir "runtime.json") -Destination (Join-Path $StagedRuntime "runtime.json") -Force
if (Test-Path $BehaviorFile) {
    Copy-Item -Path $BehaviorFile -Destination (Join-Path $StagedRuntime "behavior.json") -Force
}
Copy-Item -Path (Join-Path $RuntimeDir "sheets\*") -Destination $StagedSheets -Recurse -Force

if ($IsDefaultYoko) {
    & python (Join-Path $RepoDir "tools\package_m31.py") $StagedRuntime $RepoDir
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

& python (Join-Path $RepoDir "tools\validate_runtime.py") $StagedRuntime
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$FrameworkDir = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319"
$WpfDir = Join-Path $FrameworkDir "WPF"
$Sources = Get-ChildItem (Join-Path $WinDir "Sources\*.cs") | ForEach-Object { $_.FullName }
$ExePath = Join-Path $OutputDir $ExeName
$ManifestPath = Join-Path $WinDir "app.manifest"

$CscArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:x64",
    "/win32manifest:$ManifestPath",
    "/out:$ExePath",
    "/r:$WpfDir\PresentationFramework.dll",
    "/r:$WpfDir\PresentationCore.dll",
    "/r:$WpfDir\WindowsBase.dll",
    "/r:$FrameworkDir\System.Xaml.dll",
    "/r:$FrameworkDir\System.Windows.Forms.dll",
    "/r:$FrameworkDir\System.Web.Extensions.dll",
    "/r:$FrameworkDir\System.Drawing.dll"
)
if (![string]::IsNullOrEmpty($IconPath) -and (Test-Path $IconPath)) {
    $CscArgs += "/win32icon:$IconPath"
}
$CscArgs += $Sources

& $Csc @CscArgs
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe compilation failed with exit code $LASTEXITCODE"
}

& $ExePath --validate-character (Join-Path $StagedRuntime "runtime.json") | Out-Host
if ($LASTEXITCODE -ne 0) {
    throw "DeskLoaf.exe --validate-character failed with exit code $LASTEXITCODE"
}

Write-Output "BUILD PASS: $ExePath"
