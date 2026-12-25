# What the runner saw

The files at the root of this branch are the **newest run**. Links that point at a file here (the installer, for
instance) keep working because the newest run is always what sits at the root - unless the newest run produced
nothing to download, in which case the last one that did stays there.

Every run is also kept under `runs/<commit>/` for the last few commits, so a number quoted in `docs/STATUS.md` can
still be checked after the next run has landed. `runs/<commit>/run.json` says which commit it was and when it ran.

An installer is published with its sha256 and its size beside it, in the form `sha256sum -c` reads, and
`INSTALLER.txt` says which commit and which run built it and why this address can be trusted. A link to the root is a
link to the newest run and moves with it; a link under `runs/<commit>/` does not.

Nothing here is hand-written: each workflow publishes what it produced, including the runs that failed. A run that
finished always moves this branch, and `conclusion.txt` at the root says how it ended and which tree it is about -
`passed @ bb976b4 (main)`, `failed @ 34755f2 (checks/selfwindow)`, or `unknown` in place of the word when the workflow
could not tell. The commit is in the line because the root is whichever run published last, on whatever branch, so a bare
word there would be a statement about no tree in particular. Absence of a change therefore means one thing only: the run
is still going.
