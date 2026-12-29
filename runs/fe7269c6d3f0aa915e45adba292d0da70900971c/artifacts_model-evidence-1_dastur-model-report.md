# a real model on a real window - honesty

- model: `llama3.1:8b-instruct-q4_K_M` at `http://127.0.0.1:11434/v1`
- result: `Done` in 126271 ms
- the model was shown a picture of the screen: no
- the note file exists: yes
- what the run said: the screen shows what the ask said would mean it worked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"
- kept on the shelf: yes - kept as "Put your text into the body field" (put-your-text-into-the-body-field-1798540344)

## every turn the model took

- turn 1: SetText Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget text="hello from a model" destructive=False why="type the note into the body field" | words only 54188 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 2: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click the Save note button" | words only 56844 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)

## steps

- 1. SetText Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (type "hello from a model" into "Body" in Dastur.TestTarget) | the app checked: not on screen yet: saved | asked if finished, it said: "no"
- 2. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"

## how the run knew it was finished

- on screen: the ask says to look for "the status line under the button says it saved", so the app looks for: saved, and for the words it put in quotes: "hello from a model"
- the app and the model disagreed: nowhere

## the healer, with a real model

- model: `llama3.1:8b-instruct-q4_K_M` at `http://127.0.0.1:11434/v1`
- result: `verified-healed` in 34111 ms, healed: True
- the note file exists: yes
- heal: Act 1.00 Button "Save everything" #no-such-button in Dastur.TestTarget -> Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget (9 candidates) confidence 1.00

## the healer, across languages

- model: `llama3.1:8b-instruct-q4_K_M` at `http://127.0.0.1:11434/v1`
- the button on screen: "حفظ" #save at 256,411 140x32
- result: `verified-healed` in 30333 ms, healed: True
- the note file exists: yes
- heal: Act 1.00 Button "Save everything" #no-such-button in Dastur.TestTarget -> Button "حفظ" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget (9 candidates) confidence 1.00

# a real model on a real window - loop

- model: `llama3.1:8b-instruct-q4_K_M` at `http://127.0.0.1:11434/v1`
- result: `Done` in 29729 ms
- the model was shown a picture of the screen: no
- the note file exists: yes
- what the run said: the screen shows what the ask said would mean it worked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"
- kept on the shelf: yes - kept as "Put your text into the body field" (put-your-text-into-the-body-field-1798540441)

## every turn the model took

- turn 1: SetText Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget text="hello from a model" destructive=False why="type the note into the body field" | words only 14484 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 2: Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click the Save note button" | words only 13750 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)

## steps

- 1. SetText Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (type "hello from a model" into "Body" in Dastur.TestTarget) | the app checked: not on screen yet: saved | asked if finished, it said: "no"
- 2. Click Button "Save note" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Save note" in Dastur.TestTarget) | the app checked: "saved" in Text "Saved to D:\a\_temp\dastur-model-note.txt" #status .WindowsForms10.Static.app.0.2042806_r3_ad1 in Dastur.TestTarget, which shows "Saved to D:\a\_temp\dastur-model-note.txt"

## how the run knew it was finished

- on screen: the ask says to look for "the status line under the button says it saved", so the app looks for: saved, and for the words it put in quotes: "hello from a model"
- the app and the model disagreed: nowhere

## the same skill, replayed with nothing configured

- replay: `unverified` in 167 ms, 2 steps
- the note file exists: yes
- the shelf kept: "Put your text into the body field" (put-your-text-into-the-body-field-1798540441), 2 steps, 2 assertions

