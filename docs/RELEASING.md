# Cutting a version

Two numbers have to agree, and nothing else has to happen.

1. `<Version>` in `src/Dastur.App/Dastur.App.csproj`. The window shows it (it is the number the update check compares
   against), and the installer carries it.
2. `latest.json` at the root of this repository: `version`, the `download` address a person is sent to, and an optional
   `notes` line. This file is what a running Dastur reads to find out whether it is out of date.

The order that never leaves anyone stranded: bump the project first, push, then set `latest.json` to the same number.
A file that names a version before the installer for it exists sends people to a download that is not there yet.

An installed Dastur asks for `https://raw.githubusercontent.com/Bilalmesk/dastur/main/latest.json` once, when its window
opens. The request is a plain GET of a public file: no name, no identifier, no version of its own, nothing that says who
asked. It is a file anyone can read in a browser, and the check works for someone whose machine never tells us anything
about them. A failure - offline, slow, the file missing - says nothing in the window; it is not an error a person has to
deal with.

There is no background service, no timer and no retry: one ask per window, and the line disappears the moment the file
no longer names something newer.
