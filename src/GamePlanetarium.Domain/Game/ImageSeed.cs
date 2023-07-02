using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Game;

public abstract class ImageSeed
{
    public abstract QuestionImage[] QuestionImages { get; }
    public const string ColoredImagePostfix = "-color";
    public const string EngPostfix = "-en";
    public const string ImageExtension = ".png";
    protected const string ImagesDirectoryName = "Images";

    private readonly string _baseDirectory;

    protected ImageSeed(string? baseDirectory = null)
    {
        _baseDirectory = baseDirectory ?? AppContext.BaseDirectory;
    }

    public static ImageSeed ForLanguage(GameLanguage language, string? baseDirectory = null) => language switch
    {
        GameLanguage.Uk => new ImageSeedUkr(baseDirectory),
        GameLanguage.En => new ImageSeedEng(baseDirectory),
        _ => throw new ArgumentOutOfRangeException(nameof(language))
    };

    protected byte[] ConvertImageToBytes(string imagePath)
    {
        using var fileStream = new FileStream(imagePath, FileMode.Open, FileAccess.Read);
        using var memoryStream = new MemoryStream();
        fileStream.CopyTo(memoryStream);
        return memoryStream.ToArray();
    }

    protected string BuildPathToImage(string imageName) =>
        Path.Combine(_baseDirectory, ImagesDirectoryName, imageName);
}
