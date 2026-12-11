# Test scripts overview

Tests per script, command-line arguments, examples and the helper tools in `Tests\`.

## 1. Adding tests

Every test script or runner added to `Tests\` is documented in this file: what it checks, which
script it lives in, and a run-time estimate. Add the runner to the list in `Run-AllTests.ps1` as
well, so it runs as part of the full suite. Feature branches add their own section below
("Tests by script") together with their tests.

## 2. Tests by script

`Run-AllTests.ps1` runs every runner in its list, in order, once per platform. The list is empty
here; the runners are added together with the tests they contain.

| Test | What it checks | Script | Est. time (x64) |
|---|---|---|---|

## 3. Command-line arguments

Not every script accepts every argument; the table covers the scripts as a group. Run the scripts from the repository root, for example `.\Tests\Run-AllTests.ps1`.

| Argument | Values | Meaning |
|---|---|---|
| `-Platform` | x64 \| x86 (default x64) | Which build the test launches. Individual runners take one value. |
| `-Platforms` | x64, x86 (default both) | Run-AllTests only: which platforms to run. Pass one value to skip the other. |
| `-Only "text"` | string | Run only tests whose name contains the text (case-insensitive). Not supported by Run-AllTests. |
| `-From "text"` | string | Skip every test until the first whose name contains the text, then run it and everything after. |
| `-PauseOnFailure` | switch | After a failing test, wait for Enter before continuing, so you can inspect the screen. Also turns the watchdog off. |
| `-MainWindowTimeoutSeconds` | number (default 90) | How long each app instance waits for its main window before giving up. |
| `-RepoRoot` | path | Repository root; defaults to the folder above Tests. |
| `-ForceBuild` | switch | Rebuild even if this PowerShell session already built the app. |

**Also:** the scripts relaunch themselves elevated (a UAC prompt appears) because UI automation cannot drive an elevated app from a normal window. Set `$env:EWE_TEST_NO_ELEVATE=1` to skip this. The app is built once per PowerShell session; use a new window or `-ForceBuild` after changing source code or switching branches.

## 4. Watchdog

A test instance that freezes would block the whole run, so every app instance started by the test helpers gets a watchdog (`Watchdog.ps1`, started hidden). After a time limit it kills the instance and its child processes. The default is 5 minutes; set `$env:EWE_TEST_WATCHDOG_MINUTES` to change it. `-PauseOnFailure` turns it off. The watchdog writes to `%TEMP%\EwE-TestRun\watchdog.log`, and a failing test appends the watchdog line to its failure reason. `Debug-Watchdog.ps1` is a demo run that shows the whole sequence.

## 5. Helper and diagnostic scripts

| Script | Purpose |
|---|---|
| `Start-TestInstance.ps1` | Starts an app instance on a model and waits for its main window. |
| `TestHelpers.ps1` | Shared helpers (UI lookup, waiting, watchdog, logging). Dot-sourced by the runners. |
| `Find-UIElement.ps1` | Looks up a UI element in a running app. |
| `Set-UIElementValue.ps1` | Sets the value of a UI element. |
| `Get-SecondInstance.ps1` | Finds a second running app instance. |
| `Watch-OpenWindows.ps1` | Lists the windows and dialogs of a running app for a given time. |
| `Debug-*.ps1` | Small diagnostic runs for the helpers, for example `Debug-DialogChecker.ps1` and `Debug-Watchdog.ps1`. |
| `Tools\DialogChecker` | Small tool that reports the open dialogs and windows of the app. |

The end-to-end scripts `Test-EditCellEndToEnd.ps1`, `Test-EventBasedDialogDetection.ps1` and `Test-SaveFlowNoActualChange.ps1` are example tests of the infrastructure.

## 6. Examples

### Run-AllTests.ps1

Everything, both platforms:

```powershell
.\Tests\Run-AllTests.ps1
```

x64 only:

```powershell
.\Tests\Run-AllTests.ps1 -Platforms x64
```

x86 only:

```powershell
.\Tests\Run-AllTests.ps1 -Platforms x86
```

Resume from the first test whose name contains "6.2" on x64, skipping everything before it:

```powershell
.\Tests\Run-AllTests.ps1 -Platforms x64 -From "6.2"
```

Stop and wait for Enter after each failure:

```powershell
.\Tests\Run-AllTests.ps1 -Platforms x64 -PauseOnFailure
```

### A single runner

Only the tests of one runner whose name contains 4.3:

```powershell
.\Tests\Run-<Name>Tests.ps1 -Platform x64 -Only "4.3"
```
