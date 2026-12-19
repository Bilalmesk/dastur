# Measured, not claimed

From CI run d59b9a8, 2026-12-19T13:22:56Z, on GitHub-hosted runners. All three jobs succeeded.

| What | Result |
| --- | --- |
| engine logic (linux) | success |
| teach, replay, verify on a real window (windows-latest) | success |
| replay the same skill on a different machine (second windows-latest) | success |

## The replay, on the machine that recorded it

```
step 0: launch Dastur.TestTarget.exe                     ok in  14 ms
step 1: wait WindowPresent Dastur Target                 ok in 305 ms
step 2: type into Edit "Body" #body                      ok in  79 ms  (17 chars)
step 3: invoke Button "Save note" #save                  ok in  78 ms
assert WindowPresent("Dastur Target")                    ok
assert TextPresent("hello from dastur" on Edit "Body")   ok
assert FileExists("...\dastur-target.txt")               ok
REPLAY TOTAL: 566 ms
```

## The same skill, replayed on a different machine

```
step 0: launch                                           ok in  76 ms
step 1: wait WindowPresent Dastur Target                 ok in 476 ms
step 2: type into Edit "Body" #body                      ok in 148 ms
step 3: invoke Button "Save note" #save                  ok in 103 ms
REPLAY TOTAL ON A FRESH MACHINE: 907 ms
```

## The run that must fail

The same skill with the Save button renamed to something that does not exist:

```
step 0: launch                                           ok
step 1: wait WindowPresent Dastur Target                 ok
step 2: type into Edit "Body" #body                      ok
step 3: invoke Button "Save everything" #no-such-button  FAIL  could not find it
```

The run reported `failed`, named the step, and left no output file. That is the whole point: it cannot
report success for something it did not do.

Both numbers are well inside the 2000 ms bar, and neither of them is a measurement of a mock: the window is
a real WinForms window driven through real input and found through real UI Automation.
