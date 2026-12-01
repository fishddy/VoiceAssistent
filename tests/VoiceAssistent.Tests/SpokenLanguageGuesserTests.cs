using VoiceAssistent.Voice;

namespace VoiceAssistent.Tests;

public class SpokenLanguageGuesserTests
{
    [Theory]
    [InlineData("Berlin ist die Hauptstadt von Deutschland und hat etwa 3,7 Millionen Einwohner.")]
    [InlineData("Morgen wird es sonnig, mit bis zu 22 Grad.")]
    [InlineData("Grüß dich! Schön, dass du fragst.")]
    public void Guess_GermanText_ReturnsGerman(string text)
    {
        Assert.Equal(SpokenLanguage.German, SpokenLanguageGuesser.Guess(text, SpokenLanguage.English));
    }

    [Theory]
    [InlineData("Berlin is the capital of Germany and has about 3.7 million inhabitants.")]
    [InlineData("It will be sunny tomorrow, with highs of 22 degrees.")]
    [InlineData("Yes, you can do that from the settings window.")]
    public void Guess_EnglishText_ReturnsEnglish(string text)
    {
        Assert.Equal(SpokenLanguage.English, SpokenLanguageGuesser.Guess(text, SpokenLanguage.German));
    }

    [Theory]
    [InlineData("", SpokenLanguage.German)]
    [InlineData("", SpokenLanguage.English)]
    [InlineData("42.", SpokenLanguage.German)]
    [InlineData("42.", SpokenLanguage.English)]
    public void Guess_WithoutLanguageHints_ReturnsFallback(string text, SpokenLanguage fallback)
    {
        Assert.Equal(fallback, SpokenLanguageGuesser.Guess(text, fallback));
    }

    [Fact]
    public void Guess_GermanLettersOnly_ReturnsGerman()
    {
        Assert.Equal(SpokenLanguage.German, SpokenLanguageGuesser.Guess("Berlin, Hamburg, München", SpokenLanguage.English));
    }
}
