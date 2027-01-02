# What the runner saw

The files at the root of this branch are the **newest run**. Links that point at a file here (the installer, for
instance) keep working because the newest run is always what sits at the root - unless the newest run produced
nothing to download, in which case the last one that did stays there.

Every run is also kept under `runs/<commit>/`, so a number quoted in `docs/STATUS.md` can still be checked after the
next run has landed. `runs/<commit>/run.json` says which commit it was and when it ran.

A run that did not pass is never pruned, however old it gets: a green is superseded by the next green, while a red's
account cannot be reproduced at all - the commit may be gone, the branch it ran on usually is, and the runner's state
certainly is. Only greens are dropped, and only when nothing in `docs/STATUS.md` names their commit, because a record the
document cites must survive or the document and the evidence stop agreeing. If this branch ever gets large enough to
matter, the lever is the document citing fewer specific runs - not this rule keeping fewer cited ones.

What has been checked about that rule, and what has not: it was run against the real record sets on these branches with the
citation list neutralised, and it pruned the old passes while keeping every record that did not pass. That is not a
demonstration that pruning works end to end on a live publish - today a live publish prunes almost nothing, because the
document cites nearly every run it mentions - and it should not be read as one. What is proved end to end is the refusal:
a record that does not say how its run ended stops the publish, names the record, and prunes nothing at all.

An installer is published with its sha256 and its size beside it, in the form `sha256sum -c` reads, and
`INSTALLER.txt` says which commit and which run built it and why this address can be trusted. A link to the root is a
link to the newest run and moves with it; a link under `runs/<commit>/` does not.

Nothing here is hand-written: each workflow publishes what it produced, including the runs that failed. A run that
finished always moves this branch, and `conclusion.txt` at the root says how it ended and which tree it is about -
`passed @ bb976b4 (main)`, `failed @ 34755f2 (checks/selfwindow)`, or `unknown` in place of the word when the workflow
could not tell. The commit is in the line because the root is whichever run published last, on whatever branch, so a bare
word there would be a statement about no tree in particular. Absence of a change therefore means one thing only: the run
is still going.
