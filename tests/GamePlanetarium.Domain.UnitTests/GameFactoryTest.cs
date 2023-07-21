using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.UnitTests;

public class GameFactoryTest
{
    private static QuestionImage[] CreateStubImages(int count, byte offset = 0)
    {
        return Enumerable.Range(1, count)
            .Select(i => new QuestionImage(
                $"{i}.png",
                new[] { (byte)(i + offset) },
                new[] { (byte)(i + offset + 100) }))
            .ToArray();
    }

    private static string CreateTempImagesDirectory(bool omitEnglishQuestion12 = true)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"GamePlanetariumTests_{Guid.NewGuid():N}");
        var imagesDir = Path.Combine(tempDir, "Images");
        Directory.CreateDirectory(imagesDir);

        for (int i = 1; i <= GameObservable.QuestionsCount; i++)
        {
            File.WriteAllBytes(Path.Combine(imagesDir, $"{i}.png"), new byte[] { (byte)i, 1 });
            File.WriteAllBytes(Path.Combine(imagesDir, $"{i}-color.png"), new byte[] { (byte)i, 2 });

            if (!omitEnglishQuestion12 || i != 12)
            {
                File.WriteAllBytes(Path.Combine(imagesDir, $"{i}-en.png"), new byte[] { (byte)i, 3 });
                File.WriteAllBytes(Path.Combine(imagesDir, $"{i}-color-en.png"), new byte[] { (byte)i, 4 });
            }
        }

        return tempDir;
    }

    [Fact]
    public void DefaultSeeds_ShouldContainExpectedQuestionsAndAnswersCount()
    {
        // Arrange
        var ukrSeed = new QuestionsSeedUkr();
        var engSeed = new QuestionsSeedEng();

        // Act
        var ukrQuestions = ukrSeed.QuestionsText;
        var engQuestions = engSeed.QuestionsText;
        var defaultCorrectAnswers = QuestionsSeed.DefaultCorrectAnswers;

        // Assert
        ukrQuestions.Should()!.HaveCount(GameObservable.QuestionsCount);
        engQuestions.Should()!.HaveCount(GameObservable.QuestionsCount);
        defaultCorrectAnswers.Should()!.HaveCount(GameObservable.QuestionsCount);
        foreach (var item in ukrQuestions.Concat(engQuestions))
        {
            item.QuestionText.Should()!.NotBeNullOrWhiteSpace();
            item.AnswersText.Should()!.HaveCount(Question.Question.AnswersCount);
            item.AnswersText.Should()!.OnlyContain(a => !string.IsNullOrWhiteSpace(a));
        }
        defaultCorrectAnswers.Should()!.OnlyContain(a => a.Length > 0);
    }

    [Fact]
    public void GetGameBySeed_ShouldCreateAllQuestionsAndSupportMultipleCorrectAnswers()
    {
        // Arrange
        var factory = new GameFactory(
            new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText),
            CreateStubImages(GameObservable.QuestionsCount),
            QuestionsSeed.DefaultCorrectAnswers);

        // Act
        var game = factory.GetGameBySeed();
        var question12 = game.Questions[11];

        // Assert
        game.Questions.Should()!.HaveCount(GameObservable.QuestionsCount);
        game.CurrentLanguage.Should()!.Be(GameLanguage.Uk);
        question12.CheckIfCorrect(question12.Answers[(int)Answers.First]).Should()!.BeTrue();
        question12.CheckIfCorrect(question12.Answers[(int)Answers.Second]).Should()!.BeTrue();
        question12.CheckIfCorrect(question12.Answers[(int)Answers.Third]).Should()!.BeTrue();
        game.GetAllCorrectAnswers()[11].Should()!.Equal(Answers.First, Answers.Second, Answers.Third);
    }

    [Fact]
    public void GetGame_ShouldCreateLocalizedGameForEachConfiguredLanguage()
    {
        // Arrange
        var localizedContent = new Dictionary<GameLanguage, LocalizedGameContent>
        {
            [GameLanguage.Uk] = new(
                GameLanguage.Uk,
                new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText),
                CreateStubImages(GameObservable.QuestionsCount, 0)),
            [GameLanguage.En] = new(
                GameLanguage.En,
                new QuestionTextSeed(new QuestionsSeedEng().QuestionsText),
                CreateStubImages(GameObservable.QuestionsCount, 50))
        };
        var factory = new GameFactory(localizedContent, QuestionsSeed.DefaultCorrectAnswers);

        // Act
        var gameUk = factory.GetGame(GameLanguage.Uk);
        var gameEn = factory.GetGame(GameLanguage.En);

        // Assert
        gameUk.CurrentLanguage.Should()!.Be(GameLanguage.Uk);
        gameEn.CurrentLanguage.Should()!.Be(GameLanguage.En);
        gameUk.Questions[0].Text.Should()!.Be(new QuestionsSeedUkr().QuestionsText[0].QuestionText);
        gameEn.Questions[0].Text.Should()!.Be(new QuestionsSeedEng().QuestionsText[0].QuestionText);
        gameUk.GetAllCorrectAnswers().Should()!.BeEquivalentTo(gameEn.GetAllCorrectAnswers());
    }

    [Fact]
    public void GetGame_ShouldReturnIndependentInstancesWithFreshQuestionState()
    {
        // Arrange
        var factory = new GameFactory(
            new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText),
            CreateStubImages(GameObservable.QuestionsCount),
            QuestionsSeed.DefaultCorrectAnswers);

        // Act
        var firstGame = factory.GetGame(GameLanguage.Uk);
        var secondGame = factory.GetGame(GameLanguage.Uk);
        firstGame.TryAnswerQuestion(0, QuestionsSeed.DefaultCorrectAnswers[0][0]);

        // Assert
        firstGame.Questions[0].IsAnswered.Should()!.BeTrue();
        secondGame.Questions[0].IsAnswered.Should()!.BeFalse();
    }

    [Fact]
    public void CreatingGameFactory_ShouldThrowException_WhenSeedCountsDoNotMatchQuestionsCount()
    {
        // Arrange
        var textSeed = new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText);
        var validImages = CreateStubImages(GameObservable.QuestionsCount);
        var shortImages = CreateStubImages(GameObservable.QuestionsCount - 1);
        var shortAnswers = QuestionsSeed.DefaultCorrectAnswers.Take(GameObservable.QuestionsCount - 1).ToArray();

        // Act
        var createWithShortImages = () => new GameFactory(textSeed, shortImages, QuestionsSeed.DefaultCorrectAnswers);
        var createWithShortAnswers = () => new GameFactory(textSeed, validImages, shortAnswers);

        // Assert
        createWithShortImages.Should()!.Throw<ArgumentException>();
        createWithShortAnswers.Should()!.Throw<ArgumentException>();
    }

    [Fact]
    public void GetGameBySeed_ShouldAttachOnGameEndedHandler()
    {
        // Arrange
        var endedRaised = false;
        var factory = new GameFactory(
            new QuestionTextSeed(new QuestionsSeedEng().QuestionsText),
            CreateStubImages(GameObservable.QuestionsCount),
            QuestionsSeed.DefaultCorrectAnswers,
            GameLanguage.En)
        {
            OnGameEnded = (_, _) => endedRaised = true
        };
        var game = factory.GetGame(GameLanguage.En);

        // Act
        for (byte i = 0; i < GameObservable.QuestionsCount; i++)
        {
            game.TryAnswerQuestion(i, QuestionsSeed.DefaultCorrectAnswers[i][0]).Should()!.BeTrue();
        }

        // Assert
        game.IsGameEnded.Should()!.BeTrue();
        endedRaised.Should()!.BeTrue();
    }

    [Fact]
    public void ImageSeedUkr_ShouldLoadAllQuestionImagesFromDirectory()
    {
        // Arrange
        var tempDir = CreateTempImagesDirectory(omitEnglishQuestion12: true);
        try
        {
            var ukSeed = ImageSeed.ForLanguage(GameLanguage.Uk, tempDir);

            // Act
            var ukImages = ukSeed.QuestionImages;

            // Assert
            ukImages.Should()!.HaveCount(GameObservable.QuestionsCount);
            ukImages[0].ImageName.Should()!.Be("1.png");
            ukImages[0].BlackWhiteImageSource.Should()!.Equal(new byte[] { 1, 1 });
            ukImages[0].ColoredImageSource.Should()!.Equal(new byte[] { 1, 2 });
            ukImages[14].ImageName.Should()!.Be("15.png");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void ImageSeedEng_ShouldLoadLocalizedImagesAndFallbackForSharedQuestion12()
    {
        // Arrange
        var tempDir = CreateTempImagesDirectory(omitEnglishQuestion12: true);
        try
        {
            var ukSeed = ImageSeed.ForLanguage(GameLanguage.Uk, tempDir);
            var enSeed = ImageSeed.ForLanguage(GameLanguage.En, tempDir);

            // Act
            var ukImages = ukSeed.QuestionImages;
            var enImages = enSeed.QuestionImages;

            // Assert
            enImages.Should()!.HaveCount(GameObservable.QuestionsCount);
            enImages[0].ImageName.Should()!.Be("1-en.png");
            enImages[0].BlackWhiteImageSource.Should()!.Equal(new byte[] { 1, 3 });
            enImages[11].ImageName.Should()!.Be("12.png");
            enImages[11].Should()!.Be(ukImages[11]);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void CreateDefault_ShouldLoadBothLanguagesFromImagesDirectory()
    {
        // Arrange
        var tempDir = CreateTempImagesDirectory(omitEnglishQuestion12: true);
        try
        {
            // Act
            var factory = GameFactory.CreateDefault(tempDir);

            // Assert
            factory.LocalizedContent.Keys.Should()!.BeEquivalentTo(new[] { GameLanguage.Uk, GameLanguage.En });
            factory.LocalizedContent[GameLanguage.Uk].QuestionImages[11]
                .Should()!.Be(factory.LocalizedContent[GameLanguage.En].QuestionImages[11]);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
