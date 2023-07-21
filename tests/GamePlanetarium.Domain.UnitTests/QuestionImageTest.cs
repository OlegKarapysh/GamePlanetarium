using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.UnitTests;

public class QuestionImageTest
{
    private readonly QuestionImage _sut;
    private readonly string _imageName = "firstImage";
    private readonly byte[] _blackWhiteImage = { 1, 2 };
    private readonly byte[] _coloredImage = { 2, 1 };

    public QuestionImageTest()
    {
        _sut = new QuestionImage(_imageName, _blackWhiteImage, _coloredImage);
    }

    [Fact]
    public void Constructor_ShouldInitializeProperties()
    {
        // Arrange
        const string imageName = "planet.png";
        var blackWhite = new byte[] { 10, 20, 30 };
        var colored = new byte[] { 40, 50, 60 };

        // Act
        var image = new QuestionImage(imageName, blackWhite, colored);

        // Assert
        image.ImageName.Should()!.Be(imageName);
        image.BlackWhiteImageSource.Should()!.Equal(blackWhite);
        image.ColoredImageSource.Should()!.Equal(colored);
    }

    [Fact]
    public void Equals_ShouldReturnTrue_WhenQuestionImagesAreEqual()
    {
        // Arrange
        var equalSut = new QuestionImage(_imageName, _blackWhiteImage, _coloredImage);

        // Act
        var result = _sut.Equals(equalSut);

        // Assert
        result.Should()!.BeTrue();
    }

    [Theory]
    [InlineData("differentName", new byte[] { 0 }, new byte[] { 0 })]
    [InlineData("firstImage", new byte[] { 0, 0 }, new byte[] { 0, 0 })]
    [InlineData("firstImage", new byte[] { 1, 2 }, new byte[] { 0, 0 })]
    [InlineData("firstImage", new byte[] { 1, 2 }, new byte[] { 2, 0 })]
    public void Equals_ShouldReturnFalse_WhenQuestionImagesAreDifferent(
        string imageName, byte[] blackWhiteImage, byte[] coloredImage)
    {
        // Arrange
        var differentSut = new QuestionImage(imageName, blackWhiteImage, coloredImage);

        // Act
        var result = _sut.Equals(differentSut);

        // Assert
        result.Should()!.BeFalse();
    }

    [Theory]
    [InlineData(new byte[] { 0 }, new byte[] { 0 })]
    [InlineData(new byte[] { 1, 2 }, new byte[] { 0 })]
    [InlineData(new byte[] { 1, 2 }, new byte[] { 2, 0 })]
    public void GetHashCode_ShouldReturnDifferentCode_WhenQuestionImagesAreDifferent(
        byte[] blackWhiteImage, byte[] coloredImage)
    {
        // Arrange
        var differentSut = new QuestionImage("", blackWhiteImage, coloredImage);

        // Act
        var areDifferent = _sut.GetHashCode() != differentSut.GetHashCode();

        // Assert
        areDifferent.Should()!.BeTrue();
    }

    [Fact]
    public void GetHashCode_ShouldReturnSameCode_WhenQuestionImagesAreEqual()
    {
        // Arrange
        var equalSut = new QuestionImage(_imageName, _blackWhiteImage, _coloredImage);

        // Act
        var areEqual = _sut.GetHashCode() == equalSut.GetHashCode();

        // Assert
        areEqual.Should()!.BeTrue();
    }

    [Fact]
    public void ToString_ShouldReturnImageName()
    {
        // Arrange
        var expected = _imageName;

        // Act
        var result = _sut.ToString();

        // Assert
        result.Should()!.Be(expected);
    }
}
