# Building from source

## Requirements

* Windows 10 or 11.
* .NET Framework 4.8 (installed by default on Windows 10/11).
* No .NET SDK, MSBuild, NuGet, Visual Studio or Internet access is needed.
  The build uses `csc.exe` from
  `C:\Windows\Microsoft.NET\Framework64\v4.0.30319`.

## Build

From this folder:

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

The script:

1. Compiles all `src\*.cs` into `dist\JigudasStickies.exe` (WinExe, DPI-aware
   manifest, Common Controls 6, application icon).
2. Runs `JigudasStickies.exe --selftest` against a throwaway profile and prints
   every check. A nonzero exit code fails the build.
3. Compiles `installer\Installer.cs` into `dist\Install-JigudasStickies.exe`,
   embedding the application exe and icon as resources.
4. Refreshes `dist\Portable\` (exe + `portable.txt` + a clean `Data\` folder)
   and writes `dist\JigudasStickies-Portable.zip`.

## Language constraints

Sources are intentionally C# 5 compatible: no string interpolation, null
conditional operators, expression-bodied members, tuples or auto-property
initializers. This is what allows compilation with the framework's bundled
`csc.exe` instead of a modern SDK.

## Useful switches

```
JigudasStickies.exe --selftest      headless checks; writes selftest.log to a temp profile
JigudasStickies.exe --smoke         start the UI against a throwaway profile, then exit
JigudasStickies.exe --manage        start the UI directly in Manage notes
JigudasStickies.exe --uismoke [dir] render every window, check the layout, drive the dialogs
JigudasStickies.exe --screenshots [dir]  render the documentation pictures with demo notes
JigudasStickies.exe --printtest [file.pdf]  print a sample note through a real driver
```

Set `JIGUDAS_STICKIES_HOME` (or the legacy `STICKIESCLONE_HOME`) to point the
app at a different data folder. `portable.txt` next to the exe switches the
app into portable mode automatically.

## Before rebuilding

Stop any running `JigudasStickies.exe` first; Windows locks the exe file while
it is running. `build.ps1` does not stop it for you.

## Troubleshooting a build

* **`csc.exe not found`** — check `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`.
  On a 32-bit system the compiler lives under `Framework` instead; edit the
  `$fw` line in `build.ps1`.
* **`The process cannot access the file ... JigudasStickies.exe`** — the app is
  still running; close it from the tray and retry.
* **Self-test failures** — read `selftest.log` in the newest
  `%TEMP%\jigudas-stickies-selftest-*` folder.
* **Portable zip not created** — `Compress-Archive` is missing; the `Portable`
  folder is still complete and can be zipped manually.
