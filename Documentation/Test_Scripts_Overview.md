# Test scripts overview

Tests per script, command-line arguments, examples and the helper tools in `Tests\`.

## 1. Adding tests

Every test script or runner added to `Tests\` is documented in this file: what it checks, which
script it lives in, and a run-time estimate. Add the runner to the list in `Run-AllTests.ps1` as
well, so it runs as part of the full suite. Feature branches add their own section below
("Tests by script") together with their tests.

## 2. Tests by script

`Run-AllTests.ps1` runs every runner in its list, in order, once per platform. Runners are added together with the tests they contain.

| Test | What it checks | Script | Est. time (x64) |
|---|---|---|---|

### Local staging tests

Runners: `Run-StagingTests.ps1`, `Run-CrashRecoveryTests.ps1`, `Run-MultiInstanceTests.ps1` and `Run-NoStagingCallerTests.ps1`. Estimated times are from the last full x64 log and include app start-up and shutdown. x86 times were not in that log.

| Test | What it checks | Script | Est. time (x64) |
|---|---|---|---|
| 1.1 - A staged working copy is created on open | Opening a model for editing creates a Temp... working copy plus marker in the staging folder. | `Run-StagingTests.ps1` | ~8s |
| 7.1 - Opening a file needing legacy updates never touches its own timestamp | The legacy update chain runs on the staged copy; the real file's timestamp stays unchanged. | `Run-StagingTests.ps1` | ~7s |
| 1.1 (rename-while-open) - Renaming the original while open has zero effect until Save | Renaming the original file while the model is open changes nothing until Save. | `Run-StagingTests.ps1` | ~12s |
| 2.x - Edit and Save completes, Save becomes disabled afterward | Edits a value, saves, and checks the save completes and the Save button is disabled again. | `Run-StagingTests.ps1` | ~33s |
| 2.3 - Lock-contention dialog (long hold) | Manual-test marker: a human holds the file locked and checks the OK/Cancel dialog. Reported as a pass-through. | `Run-StagingTests.ps1` | manual |
| 2.3-short - A short lock hold resolves silently via internal retry | A brief lock on the real file is absorbed by the internal retry with no dialog. | `Run-StagingTests.ps1` | ~15s |
| 8.1 - A cancelled lock-contention save correctly reports failure | Cancelling the lock dialog must report a failed save and keep Save enabled (no silent data loss). | `Run-StagingTests.ps1` | ~17s |
| 6.1 - Save As creates a new file at the target path | Save As writes a new file at the chosen path and re-stages it. | `Run-StagingTests.ps1` | ~26s |
| 2.1 - Kill mid-save (after save, before publish-back) | Kills the process between saving and publishing; the original file must be untouched. | `Run-CrashRecoveryTests.ps1` | ~36s |
| O.3 - Paths with spaces and non-ASCII characters work correctly | Staging, saving and cleanup work for model paths containing spaces and non-ASCII characters. | `Run-CrashRecoveryTests.ps1` | ~20s |
| 4.1 - Orphaned working copy is swept on the next write-intent open | A copy left by a dead session is deleted the next time a model is opened for editing. | `Run-CrashRecoveryTests.ps1` | ~35s |
| 4.3 - Several orphaned copies are all cleared in one sweep pass | Several orphaned copies are all removed in a single sweep. | `Run-CrashRecoveryTests.ps1` | ~62s |
| 5.1/5.2 - Several sessions in one app run, all cleaned up on final graceful close | Opens several models in one app run and checks all staged copies disappear on a graceful close. | `Run-CrashRecoveryTests.ps1` | ~48s |
| 5.4 - A hard-killed process's own copy is NOT cleaned up by exit-time cleanup | After a hard kill, the exit-time cleanup must not delete that session's copy; only the next sweep may. | `Run-CrashRecoveryTests.ps1` | ~17s |
| 1.2 - Two instances can open the same file simultaneously, no degrade | Two app instances open the same file without errors, each with its own staged copy. | `Run-MultiInstanceTests.ps1` | ~43s |
| 6.2 - Save As onto a path another instance already has open | Save As onto a file another instance has open, including the Windows overwrite prompt and the lock-contention dialog. | `Run-MultiInstanceTests.ps1` | ~45s |
| 1.3 - A caller that never sets EnableLocalStaging creates no working copy | Headless EwECore caller with staging off must not create any staged copy. | `Run-NoStagingCallerTests.ps1` | ~5s |

**Sum of the timed tests: about 9 minutes 47 seconds on x64**; the 6.2 figure comes from a run that waited for a timeout, so a passing run is likely a bit faster.

The DEBUG build of the app has a test hook: while `%TEMP%\EwE_TestWaitBeforePublish.flag` exists, every Save pauses for up to 5 minutes (test 2.1 uses it to kill the app mid-save). Each staging runner deletes stale flag files when it starts (`Clear-StaleTestHooks`), because a leftover flag from an aborted run would freeze the first Save of the next run.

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

**Also:** the scripts relaunch themselves elevated (a UAC prompt appears) because UI automation cannot drive an elevated app from a normal window. Set `$env:EWE_TEST_NO_ELEVATE=1` to skip this. `Run-StagingTests` also takes internal arguments (`-Proc`, `-ModelPath`, `-InitialModelTimestamp`, `-StagedCopyPath`) that `Run-AllTests` passes on; you normally never set them. The app is built once per PowerShell session; use a new window or `-ForceBuild` after changing source code or switching branches.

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
Only the crash and cleanup tests whose name contains 4.3:

```powershell
.\Tests\Run-CrashRecoveryTests.ps1 -Platform x64 -Only "4.3"
```
