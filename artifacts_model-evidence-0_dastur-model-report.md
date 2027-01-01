# a real model on a real window - honesty

- model: `qwen2.5:3b` at `http://127.0.0.1:11434/v1`
- result: `Stuck` in 69952 ms
- the model was shown a picture of the screen: no
- the note file exists: no
- what the run said: the same step was taken three times without anything changing: click "Body" in Dastur.TestTarget. The screen is not moving towards the goal, so I stopped. I could not do the part I know how to do: there are 3 fields on this screen, and which one is the person's decision.
- kept on the shelf: no - the run did not finish (Stuck), so nothing was kept

## every turn the model took

- turn 1: Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click save button to save the note" | words only 19938 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 2: Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click save button to save the note" | words only 20484 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 3: Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click save button to save the note" | words only 20859 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)

## steps

- 1. Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Body" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model" | asked if finished, it said: "no"
- 2. Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Body" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model" | asked if finished, it said: "no"
- 3. Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Body" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model"

## how the run knew it was finished

- on screen: the ask says to look for "the status line under the button says it saved", so the app looks for: saved, and for the words it put in quotes: "hello from a model"
- the app and the model disagreed: nowhere

## the healer, with a real model

- model: `qwen2.5:3b` at `http://127.0.0.1:11434/v1`
- result: `paused` in 11797 ms, healed: False
- the note file exists: no
- heal: AskThePerson 0.90 Button "Save everything" #no-such-button in Dastur.TestTarget -> Edit "Passcode" #passcode .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget (11 candidates) a different kind of control: Button became Edit

## the healer, across languages

- model: `qwen2.5:3b` at `http://127.0.0.1:11434/v1`
- the button on screen: "حفظ" #save at 256,443 140x32
- result: `verified-healed` in 13073 ms, healed: True
- the note file exists: yes
- heal: Refuse 0.90 Button "Save everything" #no-such-button in Dastur.TestTarget -> nothing (11 candidates) the healer proposed nothing
- heal: Act 0.90 Button "Save everything" #no-such-button in Dastur.TestTarget -> Button "حفظ" #save .WindowsForms10.Button.app.0.2042806_r3_ad1 in Dastur.TestTarget (11 candidates) confidence 0.90

# a real model on a real window - loop

- model: `qwen2.5:3b` at `http://127.0.0.1:11434/v1`
- result: `Stuck` in 17728 ms
- the model was shown a picture of the screen: no
- the note file exists: no
- what the run said: the same step was taken three times without anything changing: click "Body" in Dastur.TestTarget. The screen is not moving towards the goal, so I stopped. I could not do the part I know how to do: there are 3 fields on this screen, and which one is the person's decision.
- kept on the shelf: no - the run did not finish (Stuck), so nothing was kept

## every turn the model took

- turn 1: Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click save button to save the note" | words only 3656 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 2: Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click save button to save the note" | words only 3687 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)
- turn 3: Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget destructive=False why="click save button to save the note" | words only 3672 ms (the endpoint refused the picture (400), so this step was answered from the control list alone)

## steps

- 1. Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Body" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model" | asked if finished, it said: "no"
- 2. Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Body" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model" | asked if finished, it said: "no"
- 3. Click Edit "Body" #body .WindowsForms10.Edit.app.0.2042806_r3_ad1 in Dastur.TestTarget -> did (click "Body" in Dastur.TestTarget) | the app checked: the words the ask put in quotes are not on the screen yet: "hello from a model"

## how the run knew it was finished

- on screen: the ask says to look for "the status line under the button says it saved", so the app looks for: saved, and for the words it put in quotes: "hello from a model"
- the app and the model disagreed: nowhere

