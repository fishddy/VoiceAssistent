using VoiceAssistent.Configuration;
using VoiceAssistent.Voice;

namespace VoiceAssistent.Tests;

public class PiperVoiceCatalogTests
{
    [Fact]
    public void Selected_Automatic_ReturnsChosenGermanAndEnglishVoices()
    {
        var settings = new SpeechSettings { GermanVoice = "de_DE-kerstin-low", EnglishVoice = "en_GB-alba-medium" };

        var voices = PiperVoiceCatalog.Selected(settings);

        Assert.Equal(["de_DE-kerstin-low", "en_GB-alba-medium"], voices.Select(voice => voice.Id));
    }

    [Theory]
    [InlineData(AnswerVoice.German, PiperVoiceCatalog.DefaultGermanVoiceId)]
    [InlineData(AnswerVoice.English, PiperVoiceCatalog.DefaultEnglishVoiceId)]
    public void Selected_SingleLanguage_ReturnsOnlyThatVoice(AnswerVoice answerVoice, string expectedVoiceId)
    {
        var voices = PiperVoiceCatalog.Selected(new SpeechSettings { AnswerVoice = answerVoice });

        Assert.Equal(expectedVoiceId, Assert.Single(voices).Id);
    }

    [Fact]
    public void Selected_ReadingAloudDisabled_ReturnsNoVoices()
    {
        Assert.Empty(PiperVoiceCatalog.Selected(new SpeechSettings { ReadAnswersAloud = false }));
    }

    [Theory]
    [InlineData(SpokenLanguage.German, PiperVoiceCatalog.DefaultGermanVoiceId)]
    [InlineData(SpokenLanguage.English, PiperVoiceCatalog.DefaultEnglishVoiceId)]
    public void VoicesFor_StartsWithDefaultAndMatchesLanguage(SpokenLanguage language, string defaultVoiceId)
    {
        var voices = PiperVoiceCatalog.VoicesFor(language);

        Assert.Equal(defaultVoiceId, voices[0].Id);
        Assert.All(voices, voice => Assert.Equal(language, voice.Language));
        Assert.Equal(voices.Count, voices.Select(voice => voice.Id).Distinct().Count());
    }

    [Fact]
    public void Contains_VoiceOfOtherLanguage_ReturnsFalse()
    {
        Assert.False(PiperVoiceCatalog.Contains(SpokenLanguage.German, PiperVoiceCatalog.DefaultEnglishVoiceId));
    }

    [Fact]
    public void Name_IsTheReleaseArchiveName()
    {
        Assert.Equal("vits-piper-de_DE-thorsten-medium", PiperVoiceCatalog.GermanVoices[0].Name);
    }
}
