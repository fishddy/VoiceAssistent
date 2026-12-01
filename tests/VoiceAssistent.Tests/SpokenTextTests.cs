using VoiceAssistent.Voice;

namespace VoiceAssistent.Tests;

public class SpokenTextTests
{
    [Theory]
    [InlineData("Berlin is the **capital** of Germany.", "Berlin is the capital of Germany.")]
    [InlineData("## Answer\n\nUse `git status`.", "Answer Use git status.")]
    [InlineData("See [the docs](https://example.com/docs) for more.", "See the docs for more.")]
    [InlineData("More at https://example.com/page today.", "More at today.")]
    [InlineData("  Plain   text\r\non two lines  ", "Plain text on two lines")]
    [InlineData("**`#`**", "")]
    public void From_RemovesFormattingThatShouldNotBeSpoken(string answer, string expected)
    {
        Assert.Equal(expected, SpokenText.From(answer));
    }
}
