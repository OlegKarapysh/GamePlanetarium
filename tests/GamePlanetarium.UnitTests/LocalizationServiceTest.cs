using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Services;

namespace GamePlanetarium.UnitTests;

public class LocalizationServiceTest
{
    [Fact]
    public void Constructor_ShouldInitializeDefaultLanguageAndSupportedLanguages()
    {
        // Arrange
        const GameLanguage expectedLanguage = GameLanguage.Uk;

        // Act
        var sut = new LocalizationService();

        // Assert
        sut.CurrentLanguage.Should()!.Be(expectedLanguage);
        sut.CurrentCulture.Name.Should()!.Be("uk");
        sut.SupportedLanguages.Should()!.Equal(GameLanguage.Uk, GameLanguage.En);
    }

    [Fact]
    public void Indexer_ShouldReturnLocalizedStringsForUkAndEn()
    {
        // Arrange
        var sut = new LocalizationService(GameLanguage.Uk);

        // Act
        var ukTitle = sut["GameTitle"];
        var ukIncorrect = sut["IncorrectAnswerMessage"];
        var ukVictory = sut["GameVictoryMessage"];
        sut.SetLanguage(GameLanguage.En);
        var enTitle = sut["GameTitle"];
        var enIncorrect = sut["IncorrectAnswerMessage"];
        var enVictory = sut["GameVictoryMessage"];

        // Assert
        ukTitle.Should()!.Contain("ТЕСТ");
        ukIncorrect.Should()!.NotBeNullOrWhiteSpace();
        ukVictory.Should()!.NotBeNullOrWhiteSpace();
        enTitle.Should()!.Contain("ATTENTION");
        enIncorrect.Should()!.NotBe(ukIncorrect);
        enVictory.Should()!.NotBe(ukVictory);
    }

    [Fact]
    public void SetLanguage_ShouldUpdateCurrentLanguageAndRaiseEvents()
    {
        // Arrange
        var sut = new LocalizationService(GameLanguage.Uk);
        var changedProperties = new List<string?>();
        GameLanguage? raisedLanguage = null;
        sut.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);
        sut.LanguageChanged += (_, lang) => raisedLanguage = lang;

        // Act
        sut.SetLanguage(GameLanguage.En);

        // Assert
        sut.CurrentLanguage.Should()!.Be(GameLanguage.En);
        sut.CurrentCulture.Name.Should()!.Be("en");
        raisedLanguage.Should()!.Be(GameLanguage.En);
        changedProperties.Should()!.Contain(new[] { "CurrentLanguage", "CurrentCulture", "Item[]" });
    }

    [Fact]
    public void SwitchToNextLanguage_ShouldCycleThroughSupportedLanguages()
    {
        // Arrange
        var sut = new LocalizationService(GameLanguage.Uk);

        // Act
        var firstSwitch = sut.SwitchToNextLanguage();
        var secondSwitch = sut.SwitchToNextLanguage();

        // Assert
        firstSwitch.Should()!.Be(GameLanguage.En);
        secondSwitch.Should()!.Be(GameLanguage.Uk);
        sut.CurrentLanguage.Should()!.Be(GameLanguage.Uk);
    }
}
