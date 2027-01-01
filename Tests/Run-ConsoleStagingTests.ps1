<#
.SYNOPSIS
    Local staging for a plain console host: builds Tests\Tools\StagingConsole (a tiny C# app that only references
    EwECore), runs it on a copy of the starter SQLite model (EwE6.sqlite) and checks its exit code. No UI, no tool build.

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
$script:TestNameFilter = Resolve-TestFilter -Only $Only -ScriptPath $PSCommandPath

if (-not $SourceModelPath) { $SourceModelPath = Join-Path $RepoRoot "Sources\EwECore\Resources\EwE6.sqlite" }
$proj = Join-Path $RepoRoot "Tests\Tools\StagingConsole\StagingConsole.csproj"

Invoke-Test "C.1 - A console host can use EnableLocalStaging with a SQLite model" {
    Assert-True (Test-Path $SourceModelPath) "SQLite model not found: $SourceModelPath"

    $key = "$proj|$Configuration|$Platform".ToLowerInvariant()
    if (-not $global:EwEBuiltProjects) { $global:EwEBuiltProjects = @{} }
    if (-not $global:EwEBuiltProjects[$key]) {
        Write-Step "Building StagingConsole ($Configuration|$Platform)" {
            # The migrator publish is only needed for Access conversion, not for opening a .sqlite model.
            dotnet build $proj -c $Configuration -p:Platform=$Platform | ForEach-Object { Write-Host $_ }
            if ($LASTEXITCODE -ne 0) { throw "Build failed (dotnet build exit code $LASTEXITCODE)." }
        }
        $global:EwEBuiltProjects[$key] = $true
    }

    $exe = Get-ChildItem (Join-Path $RepoRoot "Tests\Tools\StagingConsole\bin") -Filter "StagingConsole.exe" -Recurse |
        Where-Object { $_.FullName -match "\\$Platform\\$Configuration\\" -or $_.FullName -match "\\$Configuration\\" } |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    Assert-True ($null -ne $exe) "StagingConsole.exe not found under Tests\Tools\StagingConsole\bin."

    # Output goes to files and the run is time-boxed, so a hung console app still shows what it printed.
    $outFile = Join-Path ([IO.Path]::GetTempPath()) ("StagingConsole-" + [Guid]::NewGuid().ToString("N") + ".out.txt")
    $errFile = $outFile -replace '\.out\.txt$', '.err.txt'
    $timedOut = $false
    Write-Step "Running StagingConsole" {
        $p = Start-Process -FilePath $exe.FullName -ArgumentList ('"' + $SourceModelPath + '"') -NoNewWindow -PassThru `
            -RedirectStandardOutput $outFile -RedirectStandardError $errFile
        $null = $p.Handle
        if (-not $p.WaitForExit(120000)) { $timedOut = $true; try { $p.Kill() } catch {} }
        $p.WaitForExit()
        $script:ConsoleExit = $p.ExitCode
        $p.Dispose()
    }
    foreach ($f in $outFile, $errFile) {
        if (Test-Path $f) { Get-Content $f | ForEach-Object { Write-Host "    $_" }; Remove-Item $f -Force -ErrorAction SilentlyContinue }
    }
    Assert-True (-not $timedOut) "StagingConsole did not finish within 120 s (see the output above)."
    Assert-True ($script:ConsoleExit -eq 0) "StagingConsole reported failures (exit code $script:ConsoleExit)."
}

Show-TestSummary
$runStopwatch.Stop()
Write-Host "`nTotal duration: $(Format-Duration $runStopwatch.Elapsed)" -ForegroundColor Cyan
Clear-TestArtifacts
