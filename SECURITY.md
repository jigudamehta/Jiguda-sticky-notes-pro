# Security policy

## Supported versions

| Version | Supported |
| --- | --- |
| 1.7.x | Yes |
| Older | No |

Only the current release receives fixes.

## Reporting a problem

Please **do not open a public issue** for a security problem.

Use GitHub's private reporting: open the repository's **Security** tab and
choose **Report a vulnerability**. That starts a private advisory visible only
to the maintainers. Include:

* the version and your Windows version;
* what an attacker could do and what access they need;
* steps to reproduce, or a small proof of concept;
* any relevant log lines with private note text and paths removed.

You will get an acknowledgement as soon as the report is read. Please allow
time for a fix before writing about the problem publicly.

## What is in scope

Jiguda's Stickies is a local desktop application. It has no server component
and makes no network connections unless you enable cloud sync.

Areas worth reporting:

* a way to read or change another user's notes or settings;
* a way to execute code through a note, a file association, an import file or
  a sync/backup folder;
* a weakness in the DPAPI handling of the WebDAV password;
* path traversal or arbitrary file write through backup, restore, import or
  sync;
* a crash or memory-safety problem reachable from untrusted content.

## What is out of scope

* The content of your own notes, backups or cloud folder. They are plain XML
  and are not encrypted at rest; protect the folder with your own permissions
  or an encrypted volume.
* Anything that requires an attacker to already have your Windows account,
  administrator rights, or write access to your data folder.
* The WebDAV server or cloud provider itself.
* Old versions, and builds not produced by `build.ps1`.

## Handling of data

* Notes and settings are stored as XML in `%APPDATA%\JigudasStickies` or in
  the portable `Data\` folder.
* The WebDAV password is encrypted with Windows DPAPI for the current Windows
  user before it is written to `settings.xml`.
* The application sends no telemetry and collects no analytics.
