# The skill file

A skill is JSON. It is meant to be read, diffed and edited by hand, which is the opposite of how a
computer-use agent stores what it learned (it does not).

```json
{
  "schemaVersion": "1",
  "id": "save-a-note-1766150000",
  "name": "save a note",
  "recordedAt": "2026-12-19T13:00:00+00:00",
  "recordedOn": { "machine": "a Windows PC", "windows": "Microsoft Windows NT 10.0.26100.0" },
  "parameters": [ { "name": "path", "sample": "C:\\notes.txt", "description": "a path that changes between runs" } ],
  "steps": [
    { "index": 0, "kind": "launch", "text": "notepad.exe", "timeoutMs": 15000 },
    { "index": 1, "kind": "wait", "wait": { "kind": "windowPresent", "value": "Untitled - Notepad" }, "timeoutMs": 15000 },
    { "index": 2, "kind": "setText", "target": { "controlType": "Edit", "automationId": "15", "process": "notepad" }, "text": "{{path}}" },
    { "index": 3, "kind": "keys", "keys": [ "ctrl", "s" ] }
  ],
  "assertions": [
    { "kind": "windowPresent", "value": "Untitled - Notepad" },
    { "kind": "fileExists", "value": "{{path}}" }
  ]
}
```

## Steps

| Kind | What it does | How it acts |
| --- | --- | --- |
| `launch` | starts a process | shell execute, then waits for the recorded window if one was recorded |
| `focus` | puts focus on a control | UI Automation `SetFocus` |
| `invoke` | presses a button, link, menu item, tab, check box | `InvokePattern`, then `LegacyIAccessible.DoDefaultAction` |
| `setText` | puts text into a control | `ValuePattern.SetValue`, else focus plus `SendInput` keystrokes |
| `keys` | a key chord such as `ctrl+s`, `enter`, `tab` | `SendInput` |
| `click` | a pointer click | only with `--allow-coordinates`, at the recorded bounds |
| `wait` | waits for a window or an element, or for one to go away | polled every 25 ms, bounded by `timeoutMs` |

`text` and assertion `value` may contain `{{parameter}}` placeholders. A run with a placeholder that has no
value fails before it types anything.

## Parameters, and the ones a model writes

A parameter is a `{{name}}` placeholder in a step or an assertion. Most are values a person supplies for a run:
a path, a file name, a number.

```json
{ "name": "body", "kind": "slot", "sample": "the first note I wrote",
  "prompt": "Write what goes in \"Body\" for the task \"write a note\", which the person described as: write a short note about the day.",
  "shape": "plain text, ready to type",
  "inputs": [ "path = C:\\notes.txt" ],
  "pinned": false }
```

`kind` is `fixed` (the default) or `slot`. A slot is a value that has to be written fresh on every run. It carries
the prompt, the shape of the answer, the facts the run already knows, and a sample of what it was the first time.
`pinned` is set when a person chose the value; from then on the slot is answered by its sample and needs no model.

Slots are found by recording the same task twice: a typed value that came out different the second time, and is
not a path or a number, becomes a slot. See `docs/ALGORITHM.md`.

## How the compiler turns a recording into steps

Deterministic, no model:

1. Consecutive keystrokes on the same control within `mergeTextMs` (1.5 s) become one `setText` step.
2. A pause longer than that, or a focus change, starts a new step.
3. A click on a button-like control becomes `invoke`. A click on a field becomes `focus`, and is dropped
   when the next step targets the same control, because typing implies focus.
4. When the task moves to another window, a `wait` for that window is inserted in front of the next step.
5. A typed value that looks like a path is lifted into a `{{path}}` parameter, and any parameter you named
   with `--param name=sample` replaces its sample value with `{{name}}`.
6. Assertions come from the end state: the last window is a `windowPresent`, and the last typed text is a
   `textPresent` on its control, but only while that control's window is still the last window. If the task
   moved on after typing (a dialog closed), the text assertion is left out rather than written to fail.
   `--assert-file` adds a `fileExists`.

## How a step finds its control

Scored against what is on screen, with two rules that are not negotiable:

- A candidate that contradicts a recorded identity field is rejected: different process, different control
  type, different automation id.
- An automation id is worth 100 points, an exact name 45, a partial name 20, the control type 15, the class
  10, and each matching ancestor up to 40. Below 60 points nothing is accepted. Two candidates within 15
  points of each other are **ambiguous**, and ambiguous is a failure, not a coin flip.

The last known bounds are carried in the file as evidence and for the opt-in coordinate fallback. They are
never the way a step identifies its control.

`anchorX` and `anchorY` are the control's position inside its own window, recorded when the recording knows the
window's rectangle. They are what makes a replay survive the window being moved: the policy acts on the anchor at
0.97 when the window has moved and the control has not.

```json
"target": { "controlType": "Button", "name": "Save note", "automationId": "save", "process": "app",
            "lastBounds": { "x": 1146, "y": 128, "width": 140, "height": 32 }, "anchorX": 46, "anchorY": 88 }
```

## What the policy learned

A skill also holds what the policy worked out on a screen it did not recognise, so the same screen never has to
be worked out twice. Each entry is keyed by the shape of that screen and the step it belongs to.

```json
"learned": [
  { "shapeKey": "4b1f9c02", "stepIndex": 3, "target": { "controlType": "Button", "name": "Save everything" },
    "confidence": 0.75, "why": "the only button that saves", "consultant": "qwen2.5vl:3b",
    "at": "2026-12-19T20:02:11+00:00" }
]
```

Deleting an entry is how a person makes the app ask again.

## Why a run cannot lie

`RunResult.Verified` is only true when every step ran and every assertion passed. There is no code path
that returns a verified result after a failure, and a skill with no assertions is refused before it starts.
A failed run reports the step index, the step text, the reason and the windows that were open.

## What is missing from the format (next)

A `postcondition` per step, so a step can be checked before the next one starts; a `timeout` per wait that
the recorder learned from the actual pause; and a `heal` block recording what changed when a target had to
be rewritten. None of these exist yet, by design: week one is teach, replay, verify.
