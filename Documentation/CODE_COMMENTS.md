# EwEImportHelper — build workflow

This tool lives under `Tools\EwEImportHelper\`, the same layout as `Tools\mdb2sqlite`:

- `Source\` — the buildable project (`EwEImportHelper.vbproj`)

It is **not** part of the main solution's build graph — `ScientificInterface.vbproj` has no
`ProjectReference` to it. There are no committed binaries: the app build builds the helper from source.

## How it is built

`Sources\ScientificInterface\BuildTools.targets` (imported by `ScientificInterface.vbproj`) runs after the
`Build` target of **x64** app builds:

1. `dotnet build Tools\EwEImportHelper\Source\EwEImportHelper.vbproj -c <Configuration> -p:Platform=x86`
2. copies `Tools\EwEImportHelper\Source\bin\x86\<Configuration>\net48\**` (without `.pdb`) to the
   `EwEImportHelper\` folder in the app's output folder, keeping subfolders
   (e.g. `NativeBinaries\win-x86\lpsolve55.dll`).

x86 app builds skip this: they open Jet files in-process and never start the helper.

Builders need the **.NET 10 SDK** (`dotnet` on PATH): EwECore multi-targets net10.0, so the helper's
restore needs it. The build stops with a clear message if it is missing. To build the app without the
tool (the output folder is then left as is):

```
dotnet build Sources\ScientificInterface\ScientificInterface.vbproj -p:Platform=x64 -p:SkipToolBuild=true
```

## Why a separate `dotnet build`

`EwEImportHelper` must run as a genuine x86 process (the classic `Microsoft.Jet.OLEDB.4.0` provider it
depends on has no 64-bit build), so it must reference an x86 build of `EwECore.dll`. The x64 app builds
`EwECore` as x64, and one MSBuild graph cannot reliably contain both (a `ProjectReference` always resolved
to the x64 DLL, which the x86 exe then fails to load with `BadImageFormatException`).

The nested `dotnet build` runs in its own process after the app build has finished, with a single platform
in play. It builds an extra x86 copy of EwECore under `Sources\EwECore\bin\x86\` and `obj\x86\`, separate
from the x64 outputs, which is why the first x64 build takes longer.

The helper is never loaded in-process; the x64 app starts it as a child process (see
`cEwEAccessDatabase.TryGetLegacyVersionViaX86Helper` and `cLegacyImportLauncher`). It also needs the
32-bit Access Database Engine / Jet on the user's machine.

## Other consumers

- `Deployment\EwE6_relpath.iss` (x64 installer only) and `Deployment\Build-Installer.ps1` take the helper
  from the app's build output (`EwEImportHelper\`).
- `Scripts\ConversionTestHelpers.ps1` builds the helper itself (Debug|x86, once per PowerShell session)
  for the headless tests and does not use the app's copy.

## Changing the helper

Edit `Tools\EwEImportHelper\Source\Program.vb` and rebuild the app (x64). Nothing to publish or commit
besides the source.
