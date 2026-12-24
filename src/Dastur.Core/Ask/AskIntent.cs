namespace Dastur.Core.Ask;

/// <summary>
/// Whether a sentence in the Ask box names a task or asks a question.
///
/// It matters only when no model is set up. A task - "put the words hello into the note and save it" - is something this
/// program can keep without a model: the person does it once and the recording becomes the skill. A question - "what is
/// on my screen" - is not something a recording can answer, and starting one would be a worse answer than saying plainly
/// that there is no model to ask.
///
/// This is a reading of the words, so it can be wrong, and it is built so that being wrong is cheap: a question read as
/// a task starts a recording the person can stop, and a task read as a question gets the sentence that was there before.
/// The words that mark a question are the ones both languages start a question with, plus the question mark itself.
/// </summary>
public static class AskIntent
{
    private static readonly HashSet<string> QuestionWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // English
        "what", "why", "how", "who", "whom", "whose", "where", "when", "which",
        "is", "are", "was", "were", "am", "do", "does", "did", "can", "could",
        "will", "would", "should", "shall", "may", "might", "must", "has", "have", "had",
        // Arabic
        "ما", "ماذا", "لماذا", "كيف", "من", "أين", "اين", "متى", "هل", "كم", "أي", "اي", "لم", "ألم",
    };

    /// <summary>True when the sentence reads as something to do rather than something to answer.</summary>
    public static bool NamesATask(string? sentence)
    {
        var text = (sentence ?? "").Trim();
        if (text.Length == 0) return false;

        // The question mark first: it is the one mark both languages share, and it settles the sentence on its own.
        var last = text[^1];
        if (last == '?' || last == '؟') return false;

        var first = FirstWord(text);
        if (first.Length == 0) return false;
        return !QuestionWords.Contains(first);
    }

    /// <summary>The first word, without punctuation, quotes or the diacritics Arabic questions are often written with.</summary>
    private static string FirstWord(string text)
    {
        var word = new System.Text.StringBuilder();
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch)) break;
            if (char.IsPunctuation(ch) || ch == '«' || ch == '»' || ch == '"' || ch == '\'') continue;
            // Arabic diacritics sit on the letters and are not part of the word as it is matched.
            if (ch is >= '\u064B' and <= '\u0652') continue;
            word.Append(ch);
        }
        return word.ToString();
    }
}
