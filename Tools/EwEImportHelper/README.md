# EwEImportHelper

x86 helper process used by the 64-bit app to read and import legacy (pre-Access-2000, Jet3) Ecopath 5
databases. The classic `Microsoft.Jet.OLEDB.4.0` provider it depends on has no 64-bit build, so this
runs as a separate x86 `.exe` that the x64 app starts as a child process.

- `Source\` — the project (`EwEImportHelper.vbproj`, net48, x86). It is not part of the EwE solution.
- No committed binaries: `Sources\ScientificInterface\BuildTools.targets` builds it from source during
  x64 app builds and copies it to the `EwEImportHelper\` folder of the app's output. x86 app builds
  do not include it.
- Needs the .NET 10 SDK to build. `-p:SkipToolBuild=true` skips the tool build.

To change the helper, edit `Source\` and rebuild the app (x64). See
`Documentation\CODE_COMMENTS.md` for how the build works and why it is a separate `dotnet build`.
