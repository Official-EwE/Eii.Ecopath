<#
.SYNOPSIS
    Runs every test runner listed in $runners below once for x64 and once for x86, with one combined
    summary at the end, each test labeled with the platform it ran under.

.PARAMETER Platforms
    Which platforms to run. Default both. Pass just one (e.g. -Platforms x64) to skip the other
    without needing to fall back to running the individual scripts by hand.

.EXAMPLE
    .\Run-AllTests.ps1

.PARAMETER Only
    Run just the test whose name contains this text, on each selected platform. Runners without such a test are skipped.
    When nothing matches, all tests are listed with numbers to pick from.

.EXAMPLE
    .\Run-AllTests.ps1 -Platforms x64

.EXAMPLE
    .\Run-AllTests.ps1 -Platforms x64 -Only "Kill mid-save"
#>
param(
    [ValidateSet("x64", "x86")]
    [string[]]$Platforms = @("x64", "x86"),
    # Pause on a failing test (app left open) until Enter is pressed - sets EWE_TEST_PAUSE_ON_FAIL for every runner.
    [switch]$PauseOnFailure,
    # Skip every test before the first one whose name contains this text (restarts for each platform).
    [string]$From,
    # Run only the test whose name contains this text (on each platform); a text that matches nothing shows a menu.
    [string]$Only,
    # Rebuild the app on the first launch, even if this PowerShell session already built it (e.g. after a branch switch).
    [switch]$ForceBuild
)

if ($PauseOnFailure) { $env:EWE_TEST_PAUSE_ON_FAIL = "1" }
# A leftover from an aborted run must not filter the runners below.
Remove-Item Env:\EWE_TEST_ONLY -ErrorAction SilentlyContinue
if ($From) { $env:EWE_TEST_FROM = $From }
if ($From) { Write-Host "Skipping every test until one whose name contains '$From'." -ForegroundColor Yellow }

. (Join-Path $PSScriptRoot "TestHelpers.ps1")
Clear-StaleTestHooks
# -ForceBuild here clears the build cache once; every runner below then builds each platform at most once.
if ($ForceBuild) { $global:EwEBuiltProjects = @{} }
# Named distinctly from $runStopwatch, which every dot-sourced runner below declares for itself -
# since dot-sourcing shares scope, reusing that same name here would get clobbered the moment the
# next runner starts.
$overallStopwatch = [System.Diagnostics.Stopwatch]::StartNew()

# Runners, in run order. Feature branches add their own Run-*.ps1 under their marker line.
$runners = @(
    # conversion runners (first: Run-ConversionHandlingTests asks once for the models folder, so the run is unattended after)
    # SQLite runners (headless, EwECore only)
    "Run-SqliteTests.ps1",
    "Run-ConsoleStagingTests.ps1",
    # staging runners
    "Run-StagingTests.ps1",
    "Run-CrashRecoveryTests.ps1",
    "Run-MultiInstanceTests.ps1",
    "Run-NoStagingCallerTests.ps1"
)

if ($Only) {
    $runnerPaths = $runners | ForEach-Object { Join-Path $PSScriptRoot $_ }
    $Only = Resolve-TestFilter -Only $Only -ScriptPath $runnerPaths
    $env:EWE_TEST_ONLY = $Only
    # Skip runners that hold no matching test: no build or app launch for nothing.
    $entries = @(Get-RunnerTestEntries -ScriptPath $runnerPaths)
    $runners = @($runners | Where-Object {
        $r = $_
        @($entries | Where-Object { $_.Script -eq $r -and (Test-EntryMatchesFilter $_ $Only) }).Count -gt 0
    })
    Write-Host "Running only tests matching '$Only' in: $($runners -join ', ')" -ForegroundColor Yellow
}

foreach ($platform in $Platforms) {
    $script:CurrentPlatformLabel = $platform
    $script:FromStarted = $false
    $platformStopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    foreach ($runner in $runners) {
        Write-Host "`n`n################ $runner ($platform) ################" -ForegroundColor Magenta
        # Dot-sourced, not called via & - needed so each runner's results land in THIS script's own
        # $script:TestResults list instead of a separate, discarded child scope, which is what would
        # happen with a normal call. Each runner still prints its own (progressively more complete)
        # summary and own duration at its own end too, same as running it standalone - a little
        # redundant by the time this script's own final summary covers the same ground, but harmless.
        . (Join-Path $PSScriptRoot $runner) -Platform $platform
    }
    $platformStopwatch.Stop()
    Write-Host "`n################ $platform total: $(Format-Duration $platformStopwatch.Elapsed) ################" -ForegroundColor Magenta
}

$script:CurrentPlatformLabel = $null
Write-Host "`n`n################ COMBINED RESULTS - ALL PLATFORMS ################" -ForegroundColor Magenta
Show-TestSummary
$overallStopwatch.Stop()
Write-Host "`nGrand total (all platforms): $(Format-Duration $overallStopwatch.Elapsed)" -ForegroundColor Cyan
Clear-TestArtifacts

Remove-Item Env:\EWE_TEST_PAUSE_ON_FAIL, Env:\EWE_TEST_FROM, Env:\EWE_TEST_ONLY -ErrorAction SilentlyContinue
