<#
.SYNOPSIS
    Checks the watchdog (Watchdog.ps1): launches an instance with a short time limit, keeps the test
    waiting past it, and expects the test to FAIL with a "WATCHDOG: killed ..." line in its reason.
    Expected result: one FAIL whose reason ends with the watchdog line. A PASS means the watchdog did not fire.

.PARAMETER Platform
    "x64" or "x86". Default "x64".

.PARAMETER Minutes
    The watchdog's time limit for the demo instance. Default 1.

.EXAMPLE
    .\Debug-Watchdog.ps1
#>
param(
    [ValidateSet("x64", "x86")]
    [string]$Platform = "x64",
    [int]$Minutes = 1
)

. (Join-Path $PSScriptRoot "TestHelpers.ps1")
$startScript = Join-Path $PSScriptRoot "Start-TestInstance.ps1"
$limitMinutes = $Minutes
$platformName = $Platform

Invoke-Test "Watchdog demo - instance outlives the limit" {
    $instance = & $startScript -Platform $platformName -WatchdogMinutes $limitMinutes
    Write-InstanceStarted -ProcessId $instance.Process.Id -Label "watchdog demo"
    Write-Host "  Waiting past the $limitMinutes-minute limit (the instance should be killed on the way)..."
    Start-Sleep -Seconds ($limitMinutes * 60 + 10)
    Assert-True (-not $instance.Process.HasExited) "Instance was gone after $limitMinutes min + 10 s"
}

Show-TestSummary
Clear-TestArtifacts
