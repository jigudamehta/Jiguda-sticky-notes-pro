# Sleep menu

The note menu contains a **Sleep** submenu laid out like Stickies 10.2a:
first a list of amounts, each with its own submenu of units, then the special
commands.

```
Sleep ▸  1   ▸  minutes
         2   ▸  hours
         3   ▸  days
         4   ▸  weeks
         5   ▸  months
         6   ▸  years
         10  ▸  ...
         12
         15
         20
         30
         45
         90
         ─────────────
         Until tomorrow
         Recurring...
         Custom...
         Until alarm sounds   (enabled when the note has an alarm)
         Wake now             (enabled while sleeping)
```

Picking e.g. **15 → days** sleeps the note for 15 days. The amount is stored
as `SleepType = "for"` with `SleepHours` and `SleepMinutes`.

## Special commands

* **Until tomorrow** — sleeps until the time set on Settings > Alerts
  (00:01 by default).
* **Recurring...** — opens the alarm dialog to set a repeating alarm.
* **Custom...** — opens the Sleep note dialog: *for* a number of
  minutes / hours / days / weeks / months / years, *until* a chosen date and
  time, or *until the alarm sounds*. It also has **Play sound on wake**,
  **Trigger alarm on wake** and **On top on wake**.
* **Until alarm sounds** — enabled only when the note has a future alarm.
* **Wake now** — its text shows the wake time while a note sleeps.

## Behaviour

A sleeping note's window is hidden; its title shows `zZ <wake time>`. It is
excluded from "show all notes" and appears in Manage > Sleeping. It wakes by
itself, or early when its alarm sounds. Sleep fields are saved in `notes.xml`
and survive restart, restore and sync.
