using System.Windows;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Services;
using GamePlanetarium.ViewModels;

namespace GamePlanetarium.UnitTests;

public class InfoWindowViewModelTest
{
    [Theory]
    [InlineData(GameLanguage.Uk)]
    [InlineData(GameLanguage.En)]
    public void Constructor_ShouldConfigureIncorrectAnswerLayoutAndLocalizedMessage(GameLanguage language)
    {
        // Arrange
        var localization = new LocalizationService(language);

        // Act
        var sut = new InfoWindowViewModel(InfoWindowViewModel.MessageType.IncorrectAnswer, localization);

        // Assert
        sut.Message.Should()!.Be(localization["IncorrectAnswerMessage"]);
        sut.ImageColumn.Should()!.Be(0);
        sut.ImageHorizontalAlignment.Should()!.Be(HorizontalAlignment.Left);
        sut.MessageColumn.Should()!.Be(1);
        sut.MessageRow.Should()!.Be(1);
        sut.MessageRowSpan.Should()!.Be(1);
        sut.InfoImageSource.Should()!.EndWith("thinking_emoji.png");
    }

    [Theory]
    [InlineData(GameLanguage.Uk)]
    [InlineData(GameLanguage.En)]
    public void Constructor_ShouldConfigureGameVictoryLayoutAndLocalizedMessage(GameLanguage language)
    {
        // Arrange
        var localization = new LocalizationService(language);

        // Act
        var sut = new InfoWindowViewModel(InfoWindowViewModel.MessageType.GameVictory, localization);

        // Assert
        sut.Message.Should()!.Be(localization["GameVictoryMessage"]);
        sut.ImageColumn.Should()!.Be(2);
        sut.ImageHorizontalAlignment.Should()!.Be(HorizontalAlignment.Right);
        sut.MessageColumn.Should()!.Be(0);
        sut.MessageRow.Should()!.Be(0);
        sut.MessageRowSpan.Should()!.Be(2);
        sut.InfoImageSource.Should()!.EndWith("victory_emoji.png");
    }
}
