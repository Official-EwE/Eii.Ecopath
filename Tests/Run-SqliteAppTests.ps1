<#
.SYNOPSIS
    SQLite tests that need the ScientificInterface app: the shipped build layout, the installer, and opening, editing
    and saving a .sqlite model through the UI. The headless counterpart is Run-SqliteTests.ps1 (EwECore only).

.DESCRIPTION
    S.1  mdb2sqlite\, migrator\, e_sqlite3.dll and EwECore.dll are in the app's build output   (was 6.6)
    S.2  The installer registers the .ewesqlite extension                                      (was 6.8)
    S.3  The app opens a .sqlite model, stages a working copy, and Save publishes an edit
         (UI counterpart of the console test C.1 in Run-ConsoleStagingTests.ps1)

.PARAMETER Platform
    "x64" or "x86". Default "x64".
.EXAMPLE
    .\Run-SqliteAppTests.ps1 -Only "S.3"
#>
param(
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot),
    [ValidateSet("x64", "x86")]
    [string]$Platform = "x64",
    [string]$Configuration = "Debug",
    [string]$SourceModelPath,
    [string]$Only,
    [int]$MainWindowTimeoutSeconds = 90,
    # Rebuild even if this PowerShell session already built the app.
    [switch]$ForceBuild
)

. (Join-Path $PSScriptRoot "TestHelpers.ps1")
Clear-StaleTestHooks
if ($ForceBuild) { $global:EwEBuiltProjects = @{} }
$runStopwatch = [System.Diagnostics.Stopwatch]::StartNew()
$script:TestNameFilter = $Only

if (-not $SourceModelPath) { $SourceModelPath = Join-Path $RepoRoot "Database\Anchovy Bay Spatial.sqlite" }

# Same session table as Start-TestInstance.ps1: the app is built once per PowerShell session.
$siProj = Join-Path $RepoRoot "Sources\ScientificInterface\ScientificInterface.vbproj"
if (-not $global:EwEBuiltProjects) { $global:EwEBuiltProjects = @{} }
$buildKey = "$siProj|$Configuration|$Platform".ToLowerInvariant()
if ($global:EwEBuiltProjects[$buildKey] -and -not $ForceBuild) {
    Write-Host "Already built in this session ($Configuration|$Platform) - skipping the build (use -ForceBuild to rebuild)."
} else {
    Write-Host "Building ScientificInterface ($Configuration|$Platform)..."
    dotnet build $siProj -c $Configuration -p:Platform=$Platform | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) { throw "Build failed (dotnet build exit code $LASTEXITCODE)." }
    $global:EwEBuiltProjects[$buildKey] = $true
}
$binFolder = Join-Path $RepoRoot "Sources\ScientificInterface\bin\$Platform\$Configuration\net48"

Invoke-Test "S.1 - mdb2sqlite, migrator and the SQLite native DLL are in the app build output" {
    foreach ($rel in "EwECore.dll", "e_sqlite3.dll", "mdb2sqlite\mdb2sqlite.exe", "migrator\Eii.Ecopath.Storage.Migrator.exe") {
        Assert-True (Test-Path (Join-Path $binFolder $rel)) "Missing from the app build output: $rel"
    }
}

Invoke-Test "S.2 - The installer registers the .ewesqlite extension" {
    $iss = Get-ChildItem (Join-Path $RepoRoot "Deployment") -Filter "*.iss" -Recurse -ErrorAction SilentlyContinue
    Assert-True ($iss.Count -gt 0) "No Inno Setup (.iss) script found under Deployment."
    $hit = $iss | Select-String -Pattern "ewesqlite" -SimpleMatch
    Assert-True ($null -ne $hit) "No .iss script mentions 'ewesqlite'."
}

Invoke-Test "S.3 - The app opens a .sqlite model, stages a working copy, and Save publishes an edit" {
    Assert-True (Test-Path $SourceModelPath) "Sample SQLite model not found: $SourceModelPath"
    $dir = Join-Path $env:TEMP "EwE-TestRun\SqliteApp-$(Get-Random)"
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    $modelPath = Join-Path $dir (Split-Path -Leaf $SourceModelPath)
    Copy-Item $SourceModelPath $modelPath -Force
    Set-ItemProperty $modelPath -Name IsReadOnly -Value $false
    $proc = $null
    try {
        $before = @(Get-StagedCopies | ForEach-Object { $_.FullName })
        $hashBefore = (Get-FileHash $modelPath -Algorithm SHA256).Hash
        Write-Host "  Starting the app on the .sqlite model:"
        $proc = Start-InstanceOnExistingModel -RepoRoot $RepoRoot -ModelPath $modelPath -Platform $Platform `
            -Configuration $Configuration -MainWindowTimeoutSeconds $MainWindowTimeoutSeconds
        Write-InstanceStarted -ProcessId $proc.Id -Label "S.3"
        Register-DialogCheck -ProcessId $proc.Id -Baseline (Get-WindowBaseline -ProcessId $proc.Id)

        $new = Write-Step "Waiting for a staged working copy of the .sqlite file" {
            $deadline = (Get-Date).AddSeconds(30)
            do {
                $found = @(Get-StagedCopies | Where-Object { $_.FullName -notin $before -and $_.Extension -eq [IO.Path]::GetExtension($modelPath) })
                if ($found.Count -gt 0) { break }
                Start-Sleep -Milliseconds 300
            } while ((Get-Date) -lt $deadline)
            $found
        }
        Assert-True ($new.Count -gt 0) "No staged '$([IO.Path]::GetExtension($modelPath))' working copy appeared after ~30 seconds."
        Assert-True ((Get-FileHash $modelPath -Algorithm SHA256).Hash -eq $hashBefore) "Opening changed the real file."

        Write-Step "Making a change in Basic Input" { Set-SafeRestorableEdit -Proc $proc }
        Assert-True (Test-SaveButtonEnabled -Proc $proc) "Save is not enabled after making a change."
        Assert-True ((Get-FileHash $modelPath -Algorithm SHA256).Hash -eq $hashBefore) "The real file changed before Save."
        Write-Step "Saving" { Invoke-SaveChanges -Proc $proc; Start-Sleep -Milliseconds 1000 }
        Assert-True (-not (Test-SaveButtonEnabled -Proc $proc)) "Save is still enabled after saving."
        Assert-True ((Get-FileHash $modelPath -Algorithm SHA256).Hash -ne $hashBefore) "Save did not publish the edit to the real file."
    } finally {
        if ($proc) { Stop-TestInstance -ProcessId $proc.Id -Label "S.3" }
        Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Show-TestSummary
$runStopwatch.Stop()
Write-Host "`nTotal duration: $(Format-Duration $runStopwatch.Elapsed)" -ForegroundColor Cyan
Clear-TestArtifacts
