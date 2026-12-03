using VoiceAssistent.Speech;

namespace VoiceAssistent.Tests;

public class WakePhraseFinderTests
{
    private readonly WakePhraseFinder _finder = new(["hey james"]);

    [Theory]
    [InlineData("Hey James, what is the capital of France?", "what is the capital of France?")]
    [InlineData("hey james wie spät ist es", "wie spät ist es")]
    [InlineData("Okay. Hey, James! Tell me more.", "Tell me more.")]
    [InlineData("Hey James.", "")]
    [InlineData("HEY JAMES", "")]
    public void TryFind_TranscriptWithWakePhrase_ReturnsTextAfterIt(string utterance, string expectedText)
    {
        Assert.True(_finder.TryFind(utterance, out var textAfterWakePhrase));
        Assert.Equal(expectedText, textAfterWakePhrase);
    }

    [Theory]
    [InlineData("Hey Jameson, how are you?")]
    [InlineData("They James")]
    [InlineData("Hey games!")]
    [InlineData("James")]
    [InlineData("")]
    public void TryFind_TranscriptWithoutWakePhrase_ReturnsFalse(string utterance)
    {
        Assert.False(_finder.TryFind(utterance, out var textAfterWakePhrase));
        Assert.Empty(textAfterWakePhrase);
    }

    [Fact]
    public void TryFind_SeveralPhrases_UsesTheEarliestMatch()
    {
        var finder = new WakePhraseFinder(["hey claude", "hey james"]);

        Assert.True(finder.TryFind("Hey James, ask hey Claude something", out var textAfterWakePhrase));
        Assert.Equal("ask hey Claude something", textAfterWakePhrase);
    }

    [Fact]
    public void TryFind_PunctuationInPhrase_IsIgnored()
    {
        var finder = new WakePhraseFinder(["c++ bot"]);

        Assert.True(finder.TryFind("C bot, hello", out var textAfterWakePhrase));
        Assert.Equal("hello", textAfterWakePhrase);
    }
}
