using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GamePlanetarium.Converters;
using GamePlanetarium.ViewModels;

namespace GamePlanetarium.UnitTests;

public class QuestionImageViewModelTest
{
    private static BitmapImage CreateFrozenBitmap(byte red)
    {
        var bitmap = BitmapSource.Create(
            1, 1, 96, 96, PixelFormats.Rgb24, null, new byte[] { red, 0, 0 }, 3);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return BitmapImageConverter.ConvertBytesToImage(stream.ToArray());
    }

    [Fact]
    public void Constructor_ShouldInitializeCoordinatesRotationMaxHeightAndEnabledState()
    {
        // Arrange
        var bitmap = CreateFrozenBitmap(10);
        var defaultHeightPosition = new QuestionImageViewModel.QuestionImagePosition(15, 530, 11);
        var customHeightPosition = new QuestionImageViewModel.QuestionImagePosition(230, 650, -15, 330);

        // Act
        var defaultVm = new QuestionImageViewModel(0, bitmap, defaultHeightPosition);
        var customVm = new QuestionImageViewModel(5, bitmap, customHeightPosition);

        // Assert
        defaultVm.QuestionImageTagIndex.Should()!.Be(0);
        defaultVm.ImageSource.Should()!.BeSameAs(bitmap);
        defaultVm.IsEnabled.Should()!.BeTrue();
        defaultVm.CanvasTop.Should()!.Be(15);
        defaultVm.CanvasLeft.Should()!.Be(530);
        defaultVm.RotateAngle.Should()!.Be(11);
        defaultVm.MaxHeight.Should()!.Be(QuestionImageViewModel.DefaultMaxHeight);

        customVm.QuestionImageTagIndex.Should()!.Be(5);
        customVm.MaxHeight.Should()!.Be(330);
    }

    [Fact]
    public void SettingImageSourceAndIsEnabled_ShouldRaisePropertyChanged()
    {
        // Arrange
        var initialBitmap = CreateFrozenBitmap(10);
        var updatedBitmap = CreateFrozenBitmap(200);
        var position = new QuestionImageViewModel.QuestionImagePosition(0, 0, 0);
        var sut = new QuestionImageViewModel(2, initialBitmap, position);
        var changedProperties = new List<string?>();
        sut.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        // Act
        sut.ImageSource = updatedBitmap;
        sut.IsEnabled = false;

        // Assert
        sut.ImageSource.Should()!.BeSameAs(updatedBitmap);
        sut.IsEnabled.Should()!.BeFalse();
        changedProperties.Should()!.Equal(
            nameof(QuestionImageViewModel.ImageSource),
            nameof(QuestionImageViewModel.IsEnabled));
    }
}
