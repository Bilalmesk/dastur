# Healing

A skill is a recording. Interfaces move, and when one moves a step cannot find its control. Healing is what
turns that from a failure into a repair, and it is the only part of Dastur where a model decides anything.

## What happens when a step cannot find its control

1. The engine looks for the control the way it always does. If it finds exactly one, nothing else happens.
2. If it finds none, or finds two that cannot be told apart, and a healer is configured, it takes a picture
   of the screen and asks: given what this step meant, which of the controls on screen does it?
3. The healer answers with one of the candidates, a confidence and one sentence of reasoning. It is given
   the list of what is actually there, so it chooses rather than invents.
4. `HealPolicy` decides whether that answer may be applied. The model does not decide this.
5. If it may be applied, the target is rewritten and the step is tried again. Only a rewrite that then
   resolves becomes part of the skill; anything else is put back.
6. If it may not, the run stops and the window is handed back to the person.

Two proposals per step, then the run fails with the reason.

## The policy

A proposal is applied only when all of these hold:

- it named a control (not "nothing here matches");
- its confidence is at least 0.60;
- the step is not marked `destructive`;
- the control type is unchanged (a button stays a button);
- the application is unchanged;
- the proposed control still has a name, an automation id or a class to find it by again.

Anything else that is otherwise plausible stops the run and asks. The reasoning is in the record, so the
person sees why.

## What is recorded

Every healing event is data, not a log line:

```json
{
  "stepIndex": 3,
  "step": "invoke Button \"Save everything\" #no-such-button in Dastur.TestTarget",
  "intent": "press Button \"Save\" #save in Dastur.TestTarget, as part of the skill \"save a note\"",
  "wanted": "Button \"Save everything\" #no-such-button in Dastur.TestTarget",
  "why": "could not find ...: nothing matched",
  "proposed": "Button \"Save note\" #save in Dastur.TestTarget",
  "confidence": 0.95,
  "decision": "Act",
  "reason": "confidence 0.95",
  "applied": true,
  "candidates": 6,
  "model": "qwen2.5vl:7b",
  "latencyMs": 1840,
  "rationale": "the only button that saves",
  "at": "2026-12-19T16:02:11+00:00"
}
```

That record is what tells us whether the healer is right or merely plausible: how many candidates it had to
choose between, how confident it was, and whether the rewrite resolved on the first try.

## A healed run is not a clean run

`verified-healed` is a different status from `verified`, in the run result, in the history file and in
`dastur list`. A person can see at a glance whether the last run did exactly what was recorded or whether
something was repaired to make it work.

## Reverting

Each rewrite is kept on the step (`healed` in the skill file) with what it was before. `dastur revert <id>`
puts the previous targets back and deletes the entry; `--step 2` reverts one step.

## Configuration

```
DASTUR_HEAL_MODEL=qwen2.5vl:7b            # any vision model your endpoint serves
DASTUR_HEAL_BASE_URL=http://localhost:11434/v1   # default: a local Ollama
DASTUR_HEAL_KEY=...                       # only for a hosted endpoint
```

`dastur run <skill> --heal` uses it. `--write-heal` saves the rewrites into the skill file; without it a
healed run leaves the file alone so the rewrite can be reviewed first.
