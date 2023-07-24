using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GamePlanetarium.Converters;

namespace GamePlanetarium.UnitTests;

public class BitmapImageConverterTest
{
    private static byte[] CreateValidPngBytes(int width, int height)
    {
        var stride = width * 3;
        var pixels = new byte[stride * height];
        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Rgb24, null, pixels, stride);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    [Fact]
    public void ConvertBytesToImage_ShouldReturnFrozenBitmapWithExpectedDimensions()
    {
        // Arrange
        var pngBytes = CreateValidPngBytes(4, 3);

        // Act
        var image = BitmapImageConverter.ConvertBytesToImage(pngBytes);

        // Assert
        image.Should()!.NotBeNull();
        image.IsFrozen.Should()!.BeTrue();
        image.PixelWidth.Should()!.Be(4);
        image.PixelHeight.Should()!.Be(3);
    }

    [Fact]
    public void ConvertImageToBytes_ShouldReadExactFileBytesAndRoundTripToBitmapImage()
    {
        // Arrange
        var expectedBytes = CreateValidPngBytes(2, 2);
        var tempFile = Path.Combine(Path.GetTempPath(), $"GamePlanetariumImg_{Guid.NewGuid():N}.png");
        File.WriteAllBytes(tempFile, expectedBytes);

        try
        {
            // Act
            var readBytes = BitmapImageConverter.ConvertImageToBytes(tempFile);
            var bitmap = BitmapImageConverter.ConvertBytesToImage(readBytes);

            // Assert
            readBytes.Should()!.Equal(expectedBytes);
            bitmap.PixelWidth.Should()!.Be(2);
            bitmap.PixelHeight.Should()!.Be(2);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }
}
