using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Game;

public class ImageSeedEng : ImageSeed
{
    public ImageSeedEng(string? baseDirectory = null) : base(baseDirectory)
    {
    }

    public override QuestionImage[] QuestionImages
    {
        get
        {
            var images = new List<QuestionImage>();
            for (int i = 1; i <= GameObservable.QuestionsCount; i++)
            {
                var imageName = i + EngPostfix + ImageExtension;
                var coloredImageName = i + ColoredImagePostfix + EngPostfix + ImageExtension;
                var blackWhitePath = BuildPathToImage(imageName);
                var coloredPath = BuildPathToImage(coloredImageName);
                if (!File.Exists(blackWhitePath))
                {
                    imageName = i + ImageExtension;
                    blackWhitePath = BuildPathToImage(imageName);
                }
                if (!File.Exists(coloredPath))
                {
                    coloredImageName = i + ColoredImagePostfix + ImageExtension;
                    coloredPath = BuildPathToImage(coloredImageName);
                }
                var blackWhiteImage = ConvertImageToBytes(blackWhitePath);
                var coloredImage = ConvertImageToBytes(coloredPath);
                var image = new QuestionImage(imageName, blackWhiteImage, coloredImage);
                images.Add(image);
            }

            return images.ToArray();
        }
    }
}
