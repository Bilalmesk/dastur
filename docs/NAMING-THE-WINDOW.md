# Naming the window before the ask starts

A design note, not a plan of record. Nothing here is built, and it waits for Bilal's decision.

## The problem, in one example

Bilal is in his browser, opens Dastur, types "put the words hello into the note", and presses Do it. The app steps
aside, and the window that comes forward is not the note: it is whatever was behind Dastur - a terminal, a console, a
browser with eight tabs. The app works there, faithfully, and reports what it did. Nothing on screen ever said which
window it had picked.

This is not hypothetical. On 28 December the runner's app worked on a terminal, then on a model server's console, before
it worked on the note. Each time the app knew which window it had chosen and did not say.

## What the person should see, in the second before it starts

One line, in the Ask view, under the box they typed in:

> I will work in **Untitled - Notepad**.  *Change*

Arabic:

> سأعمل في **Untitled - Notepad**.  *تغيير*

The name is a window title, so it is marked as its own direction - `<bdi dir="ltr">Untitled - Notepad</bdi>` - and it is
never translated. `Change` is quiet, not a second primary button.

## The same line when the app is not sure

The app cannot tell a window the person meant from a window that happens to be there. It can tell two things, though:
whether the window has anything to type into, and whether it looks like a terminal or a console. When it does not, the
line stops being a statement and becomes a question:

> I picked **Windows Terminal**, but that is a terminal rather than a document. Work there, or choose another window?

> اخترت **Windows Terminal**، لكنه طرفية لا مستند. أعمل فيه أم تختار نافذة أخرى؟

Two buttons: `Work there` and `Choose another`. Choosing gives the gesture the app already has for controls - *Click the
window you want me to work in* - so there is no list to read and no settings screen to open.

When there is no other window at all:

> There is no other window open, so there is nothing for me to work in. Open the note first, then ask again.

> لا توجد نافذة أخرى مفتوحة، فليس هناك ما أعمل فيه. افتح الملاحظة أولاً ثم اسأل مرة أخرى.

When the person has chosen:

> Working in **Untitled - Notepad**.

> أعمل في **Untitled - Notepad**.

## The four windows that made this necessary

| What was behind Dastur | What the app did | What it would have said |
| --- | --- | --- |
| Windows Terminal | typed the words into a terminal tab | "I picked Windows Terminal, but that is a terminal rather than a document." |
| llama-server's console | typed into the server's console window | "…that is a console window rather than a document." |
| Untitled - Notepad | worked on the note, judged itself by the model | "I will work in Untitled - Notepad." |
| A browser with eight tabs | would work on whichever tab was in front | "I will work in *the tab's title*. Change" - and the person sees at once it is the wrong one |

## Options, and the one I would pick

**A. Name it and start anyway.** One line, no pause. Cheapest, and it would have caught all four cases above because the
line stays on screen during the run. But it is read after the fact, and the app has already typed into the terminal.

**B. Name it, hold for a beat, and stop to ask when unsure.** The line appears the moment Do it is pressed; the run
starts after about a second unless the person presses `Change` or `Stop`. When the app is unsure - a terminal, a console,
nothing to type into - it does not start until the person answers. Recommended: it costs a second in the common case, and
it costs nothing when the app is right, which is most of the time.

**C. Always ask which window first.** A list of open windows before every run. Safest and the worst to use: a person who
knows what they want is asked a question they did not come to answer.

I would build B, with A's sentence.

## What it costs

- Three new sentences in the string table, each with Arabic beside it, each added to `docs/ARABIC.md` by
  `scripts/arabic-list.py`.
- One new fact in the bridge: the window the ask picked, whether the app is sure of it, and how many other windows there
  are - so the sentence is built from what the app actually has rather than from a guess in the page.
- `Change` reuses `ClickPicker`: the app gets out of the way, the person clicks the window, the title is read from it.
- Tests: the sentence is Arabic and marked when the window is Arabic; the unsure state does not start a run until it is
  answered; a person's pick starts the run in the window they picked. The runner leg can drive all three, because the
  scene that produced this note is the scene it already builds.

## What I would ask Bilal

1. The beat: a second every time, or only when the app is unsure? A second every time is the safer default and the more
   annoying one.
2. Should the app remember a window the person chose, so the same task next time starts there without a line?
3. What to call a console in Arabic. `طرفية` is what I have used for a terminal; a console window may deserve its own
   word, and it is his language, not mine.
