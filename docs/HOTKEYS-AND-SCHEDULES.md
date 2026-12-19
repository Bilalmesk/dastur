# Hotkeys and schedules

A skill you have to open a terminal to run is a demo. These two make it part of a day.

## A hotkey

```
dastur hotkey "save-a-note-1" ctrl+alt+1     # one chord, one skill
dastur hotkey "save-a-note-1" none           # clear it
dastur listen                                # register them all and wait
```

`dastur listen` reads `library.json`, registers every chord with Windows, and runs the skill when one is
pressed. Each run goes through the same engine as a manual one and is written to the history with
`trigger: hotkey`, so the record never pretends a person started it.

What it is careful about:

- **One listener.** It takes a named mutex. A second copy of Dastur says "another Dastur is already
  listening" and registers nothing, rather than fighting for the same chords.
- **Capturing a chord.** While a chord is being set, the listener is suspended, so pressing ctrl+alt+1 to
  record it does not also run the skill that is already on ctrl+alt+1.
- **A chord someone else owns.** If Windows refuses the registration because another program holds it, the
  listener says which chord and carries on with the rest instead of failing silently.
- **The skill is read at press time**, so editing one does not need a restart.

A chord must have at least one modifier; `f5` on its own is refused, because a global hotkey with no
modifier swallows that key everywhere.

## A schedule

```
dastur schedule "save-a-note-1" "daily 09:00"
dastur schedule "save-a-note-1" "every 60"
dastur schedule "save-a-note-1" off
dastur schedules
```

It creates a Windows scheduled task named `Dastur\<skill id>` that runs the real executable:

```
dastur.exe run "save-a-note-1" --library "C:\skills" --trigger schedule
```

So a scheduled run is not a thread inside something else: it is the same command a person would type, with
the trigger recorded. A run that was healed says `verified-healed` on a schedule exactly as it does by hand,
and a run that failed says why in the same place.

Limits worth knowing before relying on it:

- The task runs as you, only while you are signed in. That is deliberate: a skill drives a real window, and
  a session with no desktop cannot show one.
- A scheduled skill takes the desktop for as long as it runs. Do not schedule two that both type.
- The task is registered with `schtasks`, so it can also be seen and removed in Task Scheduler under the
  `Dastur` folder. `dastur schedule <id> off` removes it and forgets it in `library.json`.
