<#
.SYNOPSIS
    Kills a test instance (and its child processes) if it is still running after a time limit.
    Started hidden by Start-InstanceWatchdog (TestHelpers.ps1); runs as its own process so it still
    works while the test script is blocked in a UI Automation call on a frozen app. Ends by itself
    when the instance exits.

.PARAMETER ProcessId
    The app instance to watch.

.PARAMETER TimeoutSeconds
    Time limit, counted from when this script starts.

.PARAMETER LogPath
    Appended to with one line when the instance is killed.
#>
param(
    [Parameter(Mandatory = $true)][int]$ProcessId,
    [Parameter(Mandatory = $true)][int]$TimeoutSeconds,
    [Parameter(Mandatory = $true)][string]$LogPath
)

# The Process object is held from the start, so a later reuse of the PID cannot be hit by mistake.
$proc = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
if (-not $proc) { exit 0 }
if ($proc.WaitForExit($TimeoutSeconds * 1000)) { exit 0 }

function Stop-Tree {
    param([int]$ParentId)
    foreach ($child in @(Get-CimInstance Win32_Process -Filter "ParentProcessId=$ParentId" -ErrorAction SilentlyContinue)) {
        Stop-Tree -ParentId $child.ProcessId
        Stop-Process -Id $child.ProcessId -Force -ErrorAction SilentlyContinue
    }
}

$name = $proc.ProcessName
$responding = try { $proc.Responding } catch { "unknown" }
Stop-Tree -ParentId $ProcessId
Stop-Process -Id $ProcessId -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path (Split-Path -Parent $LogPath) -Force -ErrorAction SilentlyContinue | Out-Null
Add-Content -Path $LogPath -Value "WATCHDOG: killed $name (PID $ProcessId, responding=$responding) after $TimeoutSeconds s"
