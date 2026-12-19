# Week-one demos

Each script records a task on this machine and then replays it. You do the task once, press Ctrl+Alt+Q, and
the script compiles what you did into a skill and runs it.

| Script | What to do while it records |
| --- | --- |
| `demo-notepad.ps1` | Notepad opens. Type a line, then Ctrl+S, type a file name, Enter. |
| `demo-explorer.ps1` | Explorer opens. Make a folder, rename it, open it. |
| `demo-third-party.ps1 -Exe "C:\Program Files\..."` | Any installed app. Name the exe and do the task. |

Run from the repository root, after `dotnet build Dastur.sln`.

```powershell
pwsh scripts/demo-notepad.ps1
```

What to look at in the output: the compiled steps (`inspect`), the per-step milliseconds of the replay, and
the line that says `VERIFIED` or `FAILED` with the step and reason. A replay that fails is the useful case:
it means the step could not find its control, and it will not claim otherwise.
