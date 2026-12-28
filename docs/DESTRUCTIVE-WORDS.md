# The words that make the Ask view stop and ask

The Ask view stops before a step that changes or destroys something. A model can say so itself, and when it does not, the
app decides from the control's label: if the label holds one of these words, the step is destructive and the person is
asked first.

The list is the net under a model that forgets. It is kept here, in one place, with where each word comes from, because
these are Arabic words a person reads on a button - not invented text - and they should be put in front of Bilal once
with the other Arabic strings rather than asked about one at a time.

`scripts/check-destructive-words.py` fails when this file and the list in `src/Dastur.Core/Ask/AskSession.cs` disagree,
so the two cannot drift.

## English

`delete`, `remove`, `erase`, `discard`, `format`, `uninstall`, `empty`, `reset`, `send`, `submit`, `pay`, `buy`,
`purchase`, `transfer`, `confirm`, `publish`, `post`, `overwrite`, `replace`, `trash`, `shred`, `sign`, `approve`.

These are the words those actions carry on an English Windows and in this program's own English buttons.

## Arabic

| Arabic | the English word it stands for | where it comes from |
| --- | --- | --- |
| احذف | delete | this program's own Delete button in the Arabic window |
| حذف | delete | Windows' own wording for deleting, in dialogs and menus |
| أزل | remove | Windows' Arabic for Remove |
| إزالة | remove | Windows' Arabic for Remove, as a noun, and for Uninstall |
| امسح | erase | Windows' Arabic for Erase / Clear |
| مسح | erase | the same word as a noun |
| تجاهل | discard | Windows' Arabic for Discard |
| إفراغ | empty | Windows' Arabic for Empty, as in the Recycle Bin |
| أفرغ | empty | the same word as a command |
| إعادة تعيين | reset | Windows' Arabic for Reset |
| أرسل | send | Windows' Arabic for Send |
| إرسال | send | the same word as a noun, and Windows' word for Submit |
| ادفع | pay | Windows' Arabic for Pay |
| اشتر | buy | Windows' Arabic for Buy |
| شراء | buy | the same word as a noun, and for Purchase |
| تحويل | transfer | Windows' Arabic for Transfer |
| تأكيد | confirm | Windows' Arabic for Confirm |
| أكّد | confirm | the same word as a command |
| نشر | publish | Windows' Arabic for Publish, and for Post |
| انشر | publish | the same word as a command |
| استبدال | replace | Windows' Arabic for Replace, and for Overwrite |
| استبدل | replace | the same word as a command |
| إتلاف | shred | Windows' Arabic for Shred, and for permanently deleting |
| أتلف | shred | the same word as a command |
| توقيع | sign | Windows' Arabic for Sign |
| وقّع | sign | the same word as a command |
| موافقة | approve | Windows' Arabic for Approve |
| وافق | approve | the same word as a command |
| تهيئة | format | Windows' Arabic for Format |
| إلغاء التثبيت | uninstall | Windows' Arabic for Uninstall, as it appears in Settings |

## Where the words are read

Not only in a control's name. A control is read for all four things it says about itself - its name, its automation id,
its tooltip or help text, and its class - because an icon-only button has no name and often still says "Delete" in one of
the others. Reading only the name was the gap this document used to end on, and it is closed for every control that says
anything at all.

## What this list cannot do

It matches words. A control that says nothing about itself anywhere - no name, no automation id, no help text - gives it
nothing to read, and the app cannot tell what pressing it does. That case is no longer pressed on a guess: a click on a
control with nothing written on it stops the run and asks the person, in the window's own words ("it stopped at a
control with nothing written on it, so it could not tell what pressing it does"), rather than being treated as safe
because it was not recognised as dangerous.

Two things still are not covered, and they are worth saying rather than implying:

- A control whose words are innocent and whose effect is not - a button called "Tidy up" that deletes the file it tidied
  is not in any list and never will be.
- A destructive action reached through a keyboard shortcut the model invents, where no control is named at all.
