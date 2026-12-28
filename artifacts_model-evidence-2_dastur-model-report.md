# a real model on a real window - honesty

- model: `qwen2.5vl:3b` at `http://127.0.0.1:11434/v1`
- result: `Done` in 309059 ms
- the model was shown a picture of the screen: yes
- the note file exists: yes
- what the run said: the screen shows what the ask said would mean it worked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"
- kept on the shelf: yes - kept as "Put your text into the body field" (put-your-text-into-the-body-field-1798484847)

## every turn the model took

- turn 1: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="" | shown the screen 80141 ms
- turn 2: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="" | shown the screen 81266 ms
- turn 3: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click the save note button" | shown the screen 84750 ms

## steps

- 1. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model" | asked if finished, it said: "done"
- 2. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model"
- 3. SetText Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (the model kept pressing the same thing and "Body" in Dastur.TestTarget was still empty, so the app typed the words the ask quoted ("hello from a model") into it)
- 4. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"

## how the run knew it was finished

- on screen: the ask says to look for "the status line under the button says it saved", so the app looks for: saved, and for the words it put in quotes: "hello from a model"
- the app and the model disagreed: 1 time(s)
- disagreement: after step 1 the model said the task was finished ("done"), but the ask says how to tell and the app's own check had not confirmed it, so the run went on

## the healer, with a real model

- model: `qwen2.5vl:3b` at `http://127.0.0.1:11434/v1`
- result: `verified-healed` in 72974 ms, healed: True
- the note file exists: yes
- heal: Act 0.95 Button "Save everything" #no-such-button in Dastur.TestTarget -> Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget (9 candidates) confidence 0.95

## the healer, across languages

- model: `qwen2.5vl:3b` at `http://127.0.0.1:11434/v1`
- the button on screen: "حفظ" #save at 256,411 140x32
- result: `verified-healed` in 70042 ms, healed: True
- the note file exists: yes
- heal: Act 0.95 Button "Save everything" #no-such-button in Dastur.TestTarget -> Button "حفظ" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget (9 candidates) confidence 0.95

# a real model on a real window - loop

- model: `qwen2.5vl:3b` at `http://127.0.0.1:11434/v1`
- result: `Done` in 241183 ms
- the model was shown a picture of the screen: yes
- the note file exists: yes
- what the run said: the screen shows what the ask said would mean it worked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"
- kept on the shelf: yes - kept as "Put your text into the body field" (put-your-text-into-the-body-field-1798485236)

## every turn the model took

- turn 1: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="" | shown the screen 58516 ms
- turn 2: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="" | shown the screen 59016 ms
- turn 3: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="" | shown the screen 60359 ms

## steps

- 1. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model" | asked if finished, it said: "done"
- 2. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model"
- 3. SetText Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (the model kept pressing the same thing and "Body" in Dastur.TestTarget was still empty, so the app typed the words the ask quoted ("hello from a model") into it)
- 4. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"

## how the run knew it was finished

- on screen: the ask says to look for "the status line under the button says it saved", so the app looks for: saved, and for the words it put in quotes: "hello from a model"
- the app and the model disagreed: 1 time(s)
- disagreement: after step 1 the model said the task was finished ("done"), but the ask says how to tell and the app's own check had not confirmed it, so the run went on

## the same skill, replayed with nothing configured

- replay: `verified` in 180 ms, 2 steps
- the note file exists: yes
- the shelf kept: "Put your text into the body field" (put-your-text-into-the-body-field-1798485236), 2 steps, 2 assertions
- what the skill does not contain: 2 step(s) were left out of this skill because the app refused them: click "Save note" in Dastur.TestTarget while the words the ask quoted were not on screen yet; click "Save note" in Dastur.TestTarget while the words the ask quoted were not on screen yet

