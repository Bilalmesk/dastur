# What the runner saw

The files at the root of this branch are the **newest run**. Links that point at a file here (the installer, for
instance) keep working because the newest run is always what sits at the root - unless the newest run produced
nothing to download, in which case the last one that did stays there.

Every run is also kept under `runs/<commit>/` for the last few commits, so a number quoted in `docs/STATUS.md` can
still be checked after the next run has landed. `runs/<commit>/run.json` says which commit it was and when it ran.

Nothing here is hand-written: each workflow publishes what it produced, including the runs that failed. A run that
finished always moves this branch, and `conclusion.txt` at the root says how it ended - `passed`, `failed`, or
`unknown` when the workflow could not tell. Absence of a change therefore means one thing only: the run is still going.
