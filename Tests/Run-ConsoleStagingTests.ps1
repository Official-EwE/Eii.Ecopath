<#
.SYNOPSIS
    Local staging for a plain console host: builds Tests\Tools\StagingConsole (a tiny C# app that only references
    EwECore), runs it on a copy of the sample SQLite model and checks its exit code. No UI, no tool build.

.DESCRIPTION
    The app sets cEwEDatabase.EnableLocalStaging, opens a .sqlite model, edits a group name, saves, closes, and checks:
    one working copy appears under %LocalAppData%\Ecopath with Ecosim\DBs, the real file stays untouched until Save,
    the working copy is gone after close, the edit is in the real file, and staging off creates no copy.

.PARAMETER Platform
    "x64" or "x86". Default "x64".
.EXAMPLE
    .\Run-ConsoleStagingTests.ps1
#>
param(
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot),
    [ValidateSet("x64", "x86")]
    [string]$Platform = "x64",
    [string]$Configuration = "Debug",
    [string]$SourceModelPath,
    [string]$Only,
    # Rebuild even if this PowerShell session already built the app.
    [switch]$ForceBuild
)

. (Join-Path $PSScriptRoot "TestHelpers.ps1")
if ($ForceBuild) { $global:EwEBuiltProjects = @{} }
$runStopwatch = [System.Diagnostics.Stopwatch]::StartNew()
$script:TestNameFilter = $Only

if (-not $SourceModelPath) { $SourceModelPath = Join-Path $RepoRoot "Database\Anchovy Bay Spatial.sqlite" }
$proj = Join-Path $RepoRoot "Tests\Tools\StagingConsole\StagingConsole.csproj"

Invoke-Test "C.1 - A console host can use EnableLocalStaging with a SQLite model" {
    Assert-True (Test-Path $SourceModelPath) "Sample SQLite model not found: $SourceModelPath"

    $key = "$proj|$Configuration|$Platform".ToLowerInvariant()
    if (-not $global:EwEBuiltProjects) { $global:EwEBuiltProjects = @{} }
    if (-not $global:EwEBuiltProjects[$key]) {
        Write-Step "Building StagingConsole ($Configuration|$Platform)" {
            # The migrator publish is only needed for Access conversion, not for opening a .sqlite model.
            dotnet build $proj -c $Configuration -p:Platform=$Platform -p:SkipToolBuild=true | ForEach-Object { Write-Host $_ }
            if ($LASTEXITCODE -ne 0) { throw "Build failed (dotnet build exit code $LASTEXITCODE)." }
        }
        $global:EwEBuiltProjects[$key] = $true
    }

    $exe = Get-ChildItem (Join-Path $RepoRoot "Tests\Tools\StagingConsole\bin") -Filter "StagingConsole.exe" -Recurse |
        Where-Object { $_.FullName -match "\\$Platform\\$Configuration\\" -or $_.FullName -match "\\$Configuration\\" } |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    Assert-True ($null -ne $exe) "StagingConsole.exe not found under Tests\Tools\StagingConsole\bin."

    $output = Write-Step "Running StagingConsole" { & $exe.FullName $SourceModelPath 2>&1 | ForEach-Object { "$_" } }
    $code = $LASTEXITCODE
    $output | ForEach-Object { Write-Host "    $_" }
    Assert-True ($code -eq 0) "StagingConsole reported failures (exit code $code)."
}

Show-TestSummary
$runStopwatch.Stop()
Write-Host "`nTotal duration: $(Format-Duration $runStopwatch.Elapsed)" -ForegroundColor Cyan
Clear-TestArtifacts
