# Contributing to Jiguda's Stickies

Thanks for taking the time to help. This project is a small, dependency-free
WinForms application, so the process is deliberately simple.

## Before you start

* Search the existing issues and pull requests to avoid duplicates.
* For a bug, include the version (Settings shows it), your Windows version,
  what you did, what you expected and what happened.
* Attach the relevant lines from `jigudas-stickies.log`. Remove any private
  note text, folder paths and account names first.
* For a feature request, describe the problem you are trying to solve rather
  than only the UI you have in mind.

## Building

Requirements: Windows 10 or 11 and .NET Framework 4.8. No SDK, MSBuild,
NuGet, Visual Studio or Internet access is needed.

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

The script compiles `src\*.cs`, runs the 70-check self-test, builds the
installer and refreshes the portable edition and zip. A failing self-test
fails the build. Please run it before sending a change.

Optional checks:

```
JigudasStickies.exe --uismoke [folder]     50 window/layout checks + PNGs
JigudasStickies.exe --smoke                start the UI against a throwaway profile
JigudasStickies.exe --printtest [file.pdf] print a sample note through a real driver
```

## Code style

* Keep the sources **C# 5** compatible: no string interpolation, no null
  conditional operator (`?.`), no tuples, no expression-bodied members, no
  auto-property initializers, no `nameof`. The build uses the `csc.exe` that
  ships with .NET Framework 4.8.
* Do not add third-party packages or native dependencies. The application uses
  only what ships with Windows and .NET Framework, including `winsqlite3.dll`
  for the Stickies import.
* Match the surrounding layout: four spaces, braces on their own line,
  `PascalCase` for types and methods, `camelCase` for locals and fields.
* Keep user-visible text in the existing style: short, plain and specific.
  Put new fixed strings in the relevant form rather than scattering them.
* Every new behaviour should have a self-test check when it can be tested
  headlessly. `SelfTest.cs` is the place for storage, recurrence, sync and
  printing logic.

## Pull requests

* One topic per pull request, with a short title and a description of the
  change and the checks you ran.
* Keep the diff focused; avoid reformatting unrelated code.
* If you change the UI, attach a `--uismoke` / `--screenshots` picture so the
  layout can be reviewed.
* If you change the data format or sync rules, explain the compatibility
  impact and add tests for old and new files.
* Do not commit personal note data, `notes.xml`, `settings.xml`, backups,
  logs, or pictures that contain them. The pictures in `screenshots\` are
  generated from demo data with `--screenshots`.

## Documentation

`docs\FILES.md` describes every file. Keep it and the relevant guide page in
step with behaviour changes. Markdown uses UTF-8 without a byte-order mark and
LF line endings.

## Licence

By contributing you agree that your contribution is licensed under the MIT
licence in `LICENSE`.
