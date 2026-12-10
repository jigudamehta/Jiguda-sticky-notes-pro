# Global hotkeys

These work from any program, not only when the app has focus.

| Combination | Action |
| --- | --- |
| `Ctrl+Alt+N` | new note |
| `Ctrl+Alt+M` | Manage notes |
| `Ctrl+Alt+H` | show / hide all notes |
| `Ctrl+Alt+B` | back up now |
| `Ctrl+Alt+S` | sync now |
| `Ctrl+Alt+G` | open the Quick guide |

## Fallback combinations

Some programs (mouse sharing tools, remote control software, graphics drivers)
reserve `Ctrl+Alt` combinations. On registration failure the app tries:

1. `Ctrl+Shift+…`
2. `Ctrl+Alt+Shift+…`

The combination actually used is written to `jigudas-stickies.log`. If all
three are taken for a given key, that hotkey is simply unavailable; the same
actions remain in the tray and note menus.

## Other shortcuts inside the app

* Double-click a note title bar — roll up / roll down.
* Right-click a note title bar or inside the text — full note menu.
* `Ctrl+P` — print the note you are in (or all selected notes in Manage notes).
* Enter in Manage notes — open the selected note.
* Delete in Manage notes — delete the selected note(s).
