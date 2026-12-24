using Dastur.Core.Ask;
using Xunit;

namespace Dastur.Core.Tests;

/// <summary>
/// The Ask box has to tell a task from a question only when there is no model, because that is the one case where the
/// two get different answers: a task becomes a recording, and a question gets the sentence saying there is nothing to
/// ask. Reading the words can be wrong, so both directions are held to what the wrong reading costs.
/// </summary>
public class AskIntentTests
{
    [Theory]
    [InlineData("put the words hello into the note and save it")]
    [InlineData("Put the words hello into the note and save it.")]
    [InlineData("open notepad and type today's date")]
    [InlineData("اكتب الكلمات في المفكرة واحفظها")]
    [InlineData("افتح المفكرة واكتب التاريخ")]
    public void A_sentence_that_names_a_task_is_a_task(string sentence)
    {
        Assert.True(AskIntent.NamesATask(sentence));
    }

    [Theory]
    [InlineData("what is on my screen")]
    [InlineData("What is on my screen?")]
    [InlineData("how do I save a note")]
    [InlineData("can you do this for me?")]
    [InlineData("is notepad open")]
    [InlineData("ماذا على الشاشة؟")]
    [InlineData("كيف أحفظ الملاحظة")]
    [InlineData("هل المفكرة مفتوحة")]
    public void A_sentence_that_asks_is_a_question(string sentence)
    {
        Assert.False(AskIntent.NamesATask(sentence));
    }

    [Fact]
    public void An_empty_box_is_not_a_task()
    {
        // An empty box is answered about the empty box, which is a different sentence again.
        Assert.False(AskIntent.NamesATask(""));
        Assert.False(AskIntent.NamesATask("   "));
        Assert.False(AskIntent.NamesATask(null));
    }

    [Fact]
    public void The_question_mark_settles_it_even_when_the_words_do_not()
    {
        // "put the words hello into the note?" is a question about doing it, and a recording is not an answer to a
        // question. The mark is the one thing both languages share.
        Assert.False(AskIntent.NamesATask("put the words hello into the note?"));
        Assert.False(AskIntent.NamesATask("اكتب الكلمات في المفكرة؟"));
    }

    [Fact]
    public void Quotes_and_punctuation_before_the_first_word_do_not_hide_it()
    {
        Assert.False(AskIntent.NamesATask("\"what is on my screen\""));
        Assert.True(AskIntent.NamesATask("\"open notepad\""));
    }
}
