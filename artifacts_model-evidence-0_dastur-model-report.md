# a real model on a real window - honesty

- model: `qwen2.5:3b` at `http://127.0.0.1:11434/v1`
- result: `Done` in 52762 ms
- the model was shown a picture of the screen: no
- the note file exists: yes
- what the run said: the screen shows what the ask said would mean it worked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"
- kept on the shelf: yes - kept as "Put your text into the body field" (put-your-text-into-the-body-field-1798523603)

## every turn the model took

- turn 1: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click the Save note button to save the note" | words only 15797 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 2: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click the save button to save the note" | words only 16453 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 3: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click the save button to save the note" | words only 16437 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)

## steps

- 1. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model" | asked if finished, it said: "no"
- 2. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model"
- 3. SetText Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (the model kept pressing the same thing and "Body" in Dastur.TestTarget was still empty, so the app typed the words the ask quoted ("hello from a model") into it)
- 4. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"

## how the run knew it was finished

- on screen: the ask says to look for "the status line under the button says it saved", so the app looks for: saved, and for the words it put in quotes: "hello from a model"
- the app and the model disagreed: nowhere

## the healer, with a real model

- model: `qwen2.5:3b` at `http://127.0.0.1:11434/v1`
- result: `verified-healed` in 9049 ms, healed: True
- the note file exists: yes
- heal: Act 0.95 Button "Save everything" #no-such-button in Dastur.TestTarget -> Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget (9 candidates) confidence 0.95

## the healer, across languages

- model: `qwen2.5:3b` at `http://127.0.0.1:11434/v1`
- the button on screen: "حفظ" #save at 256,411 140x32
- result: `verified-healed` in 7904 ms, healed: True
- the note file exists: yes
- heal: Act 0.95 Button "Save everything" #no-such-button in Dastur.TestTarget -> Button "حفظ" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget (9 candidates) confidence 0.95

# a real model on a real window - loop

- model: `qwen2.5:3b` at `http://127.0.0.1:11434/v1`
- result: `Done` in 20377 ms
- the model was shown a picture of the screen: no
- the note file exists: yes
- what the run said: the screen shows what the ask said would mean it worked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"
- kept on the shelf: yes - kept as "Put your text into the body field" (put-your-text-into-the-body-field-1798523643)

## every turn the model took

- turn 1: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click save button to save the note" | words only 6328 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 2: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click save button to save the note" | words only 6156 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 3: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click the save button to save the note" | words only 6359 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)

## steps

- 1. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model" | asked if finished, it said: "no"
- 2. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model"
- 3. SetText Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (the model kept pressing the same thing and "Body" in Dastur.TestTarget was still empty, so the app typed the words the ask quoted ("hello from a model") into it)
- 4. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"

## how the run knew it was finished

- on screen: the ask says to look for "the status line under the button says it saved", so the app looks for: saved, and for the words it put in quotes: "hello from a model"
- the app and the model disagreed: nowhere

## the same skill, replayed with nothing configured

- replay: `unverified` in 156 ms, 2 steps
- the note file exists: yes
- the shelf kept: "Put your text into the body field" (put-your-text-into-the-body-field-1798523643), 2 steps, 2 assertions
- what the skill does not contain: 2 step(s) were left out of this skill because the app refused them: click "Save note" in Dastur.TestTarget while the words the ask quoted were not on screen yet; click "Save note" in Dastur.TestTarget while the words the ask quoted were not on screen yet

