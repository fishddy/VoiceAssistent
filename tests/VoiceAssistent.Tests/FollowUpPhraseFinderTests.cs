using VoiceAssistent.Speech;

namespace VoiceAssistent.Tests;

public class FollowUpPhraseFinderTests
{
    private readonly FollowUpPhraseFinder _finder = new(["hey james"]);

    [Theory]
    [InlineData("Hey James, what is the capital of France?", "what is the capital of France?")]
    [InlineData("hey james wie spät ist es", "wie spät ist es")]
    [InlineData("Okay. Hey, James! Tell me more.", "Tell me more.")]
    [InlineData("Hey James.", "")]
    [InlineData("HEY JAMES", "")]
    public void TryFind_TranscriptWithPhrase_ReturnsTextAfterIt(string utterance, string expectedText)
    {
        Assert.True(_finder.TryFind(utterance, out var textAfterPhrase));
        Assert.Equal(expectedText, textAfterPhrase);
    }

    [Theory]
    [InlineData("Hey Jameson, how are you?")]
    [InlineData("They James")]
    [InlineData("Hey games!")]
    [InlineData("James")]
    [InlineData("")]
    public void TryFind_TranscriptWithoutPhrase_ReturnsFalse(string utterance)
    {
        Assert.False(_finder.TryFind(utterance, out var textAfterPhrase));
        Assert.Empty(textAfterPhrase);
    }

    [Fact]
    public void TryFind_SeveralPhrases_UsesTheEarliestMatch()
    {
        var finder = new FollowUpPhraseFinder(["hey claude", "hey james"]);

        Assert.True(finder.TryFind("Hey James, ask hey Claude something", out var textAfterPhrase));
        Assert.Equal("ask hey Claude something", textAfterPhrase);
    }

    [Fact]
    public void TryFind_PunctuationInPhrase_IsIgnored()
    {
        var finder = new FollowUpPhraseFinder(["c++ bot"]);

        Assert.True(finder.TryFind("C bot, hello", out var textAfterPhrase));
        Assert.Equal("hello", textAfterPhrase);
    }
}
