# Installing with `Install-JigudasStickies.exe`

## How to install

Copy **`dist\Install-JigudasStickies.exe`** to any Windows 10/11 PC and run it.
It is one self-contained file: the application and its icon are embedded, so
nothing else needs to be copied. It does not need administrator rights.

The setup window offers:

* **Install folder** — default
  `%LOCALAPPDATA%\Programs\Jiguda's Stickies`, with a Browse button.
* **Desktop shortcut** — a `.lnk` on the desktop (also OneDrive Desktop when
  present).
* **Start Menu entry** — a `Jiguda's Stickies` folder in your Start Menu.
* **Taskbar shortcut** — placed in the Quick Launch / User Pinned TaskBar
  folder. Windows 11 does not allow an app to *pin* itself, so you may need to
  right-click the shortcut and choose Pin to taskbar.
* **Start with Windows** — writes a HKCU Run entry (off by default).
* **Run the app when installation finishes** (on by default).

## What gets installed

```
<install folder>\
  JigudasStickies.exe     the application
  Uninstall.exe           a copy of the setup program with uninstall logic
```

Shortcuts point at `JigudasStickies.exe` and use its icon. The app registers
under `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\JigudasStickies`
so it appears in **Windows Settings > Apps > Installed apps** with an
uninstall command.

## Uninstalling

Three ways:

1. The **Uninstall** button in the setup window (asks for confirmation).
2. Windows Settings > Apps > Jiguda's Stickies > Uninstall.
3. Running `Uninstall.exe --uninstall` from the install folder.

Uninstall removes the program files, the shortcuts it created and the
autostart entry. It never deletes notes or settings, which live in
`%APPDATA%\JigudasStickies`.

## Notes about upgrades

Running the installer again over the same folder replaces the exe safely; no
data files are touched. Close a running copy of the app first if the installer
reports that the file is in use.

## Installation log

`%TEMP%\jigudas-stickies-install.log` records the install, the uninstall and
any shortcut that could not be created (for example a protected common Start
Menu folder).
