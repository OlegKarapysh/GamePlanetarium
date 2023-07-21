using AutoMapper;
using GamePlanetarium.Domain.Entities;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Mappings;
using GamePlanetarium.Domain.Question;
using Microsoft.EntityFrameworkCore;

namespace GamePlanetarium.Domain.UnitTests;

public class LocalizationTest
{
    private readonly Mapper _mapper;

    public LocalizationTest()
    {
        _mapper = new Mapper(new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<QuestionStatisticsProfile>();
            cfg.AddProfile<GameStatisticsProfile>();
            cfg.AddProfile<QuestionImageProfile>();
            cfg.AddProfile<AnswerProfile>();
            cfg.AddProfile<QuestionProfile>();
        }));
    }

    private static Dictionary<GameLanguage, LocalizedGameContent> CreateLocalizedContentWithSharedQ12()
    {
        var sharedQuestion12Image = new QuestionImage("12.png", new byte[] { 12, 0 }, new byte[] { 12, 1 });
        var ukImages = Enumerable.Range(1, GameObservable.QuestionsCount)
            .Select(i => i == 12
                ? sharedQuestion12Image
                : new QuestionImage($"{i}.png", new byte[] { (byte)i }, new byte[] { (byte)(i + 50) }))
            .ToArray();
        var enImages = Enumerable.Range(1, GameObservable.QuestionsCount)
            .Select(i => i == 12
                ? new QuestionImage("12.png", new byte[] { 12, 0 }, new byte[] { 12, 1 })
                : new QuestionImage($"{i}-en.png", new byte[] { (byte)(i + 100) }, new byte[] { (byte)(i + 150) }))
            .ToArray();

        return new Dictionary<GameLanguage, LocalizedGameContent>
        {
            [GameLanguage.Uk] = new(
                GameLanguage.Uk,
                new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText),
                ukImages),
            [GameLanguage.En] = new(
                GameLanguage.En,
                new QuestionTextSeed(new QuestionsSeedEng().QuestionsText),
                enImages)
        };
    }

    [Theory]
    [InlineData(GameLanguage.Uk, "uk", "Українська")]
    [InlineData(GameLanguage.En, "en", "English")]
    public void GameLanguageExtensions_ShouldReturnExpectedCodeAndDisplayName(
        GameLanguage language, string expectedCode, string expectedDisplayName)
    {
        // Arrange
        var input = language;

        // Act
        var code = input.ToCode();
        var displayName = input.ToDisplayName();

        // Assert
        code.Should()!.Be(expectedCode);
        displayName.Should()!.Be(expectedDisplayName);
    }

    [Theory]
    [InlineData("uk", GameLanguage.Uk)]
    [InlineData("UK", GameLanguage.Uk)]
    [InlineData("en", GameLanguage.En)]
    [InlineData("en-US", GameLanguage.En)]
    [InlineData(null, GameLanguage.Uk)]
    [InlineData("unknown", GameLanguage.Uk)]
    public void ParseCode_ShouldReturnExpectedGameLanguage(string? code, GameLanguage expected)
    {
        // Arrange
        var inputCode = code;

        // Act
        var actual = GameLanguageExtensions.ParseCode(inputCode);

        // Assert
        actual.Should()!.Be(expected);
    }

    [Fact]
    public void QuestionsSeedForLanguage_ShouldReturnLocalizedQuestionsForUkAndEn()
    {
        // Arrange
        const GameLanguage uk = GameLanguage.Uk;
        const GameLanguage en = GameLanguage.En;

        // Act
        var ukSeed = QuestionsSeed.ForLanguage(uk);
        var enSeed = QuestionsSeed.ForLanguage(en);

        // Assert
        ukSeed.Should()!.BeOfType<QuestionsSeedUkr>();
        enSeed.Should()!.BeOfType<QuestionsSeedEng>();
        ukSeed.QuestionsText.Should()!.HaveCount(GameObservable.QuestionsCount);
        enSeed.QuestionsText.Should()!.HaveCount(GameObservable.QuestionsCount);
    }

    [Fact]
    public void CreateSeedEntities_ShouldDeduplicateSharedImagesAndRoundTripThroughLoader()
    {
        // Arrange
        var localizedContent = CreateLocalizedContentWithSharedQ12();

        // Act
        var seedEntities = GameDbSeeder.CreateSeedEntities(localizedContent, QuestionsSeed.DefaultCorrectAnswers);
        var distinctImageEntities = seedEntities
            .SelectMany(q => q.Translations)
            .Select(t => t.QuestionImage)
            .Distinct()
            .ToArray();
        var loadedFactory = GameDataLoader.LoadFromEntities(seedEntities, _mapper);

        // Assert
        seedEntities.Should()!.HaveCount(GameObservable.QuestionsCount);
        seedEntities.SelectMany(q => q.Translations).Should()!.HaveCount(GameObservable.QuestionsCount * 2);
        seedEntities.SelectMany(q => q.Answers).Should()!.HaveCount(GameObservable.QuestionsCount * 3);
        seedEntities.SelectMany(q => q.Answers).SelectMany(a => a.Translations)
            .Should()!.HaveCount(GameObservable.QuestionsCount * 6);
        distinctImageEntities.Should()!.HaveCount(GameObservable.QuestionsCount * 2 - 1);

        var q12Translations = seedEntities[11].Translations.ToArray();
        q12Translations[0].QuestionImage.Should()!.BeSameAs(q12Translations[1].QuestionImage);

        loadedFactory.Should()!.NotBeNull();
        loadedFactory!.LocalizedContent.Keys.Should()!.Contain(new[] { GameLanguage.Uk, GameLanguage.En });
        loadedFactory.GetGame(GameLanguage.Uk).Questions[0].Text
            .Should()!.Be(new QuestionsSeedUkr().QuestionsText[0].QuestionText);
        loadedFactory.GetGame(GameLanguage.En).Questions[0].Text
            .Should()!.Be(new QuestionsSeedEng().QuestionsText[0].QuestionText);
        loadedFactory.CorrectAnswers[11].Should()!.Equal(
            Answer.Answers.First, Answer.Answers.Second, Answer.Answers.Third);
    }

    [Fact]
    public void LoadFromEntities_ShouldOrderQuestionsByQuestionNumber()
    {
        // Arrange
        var reversedEntities = GameDbSeeder
            .CreateSeedEntities(CreateLocalizedContentWithSharedQ12(), QuestionsSeed.DefaultCorrectAnswers)
            .Reverse()
            .ToArray();

        // Act
        var loadedFactory = GameDataLoader.LoadFromEntities(reversedEntities, _mapper);

        // Assert
        loadedFactory.Should()!.NotBeNull();
        loadedFactory!.GetGame(GameLanguage.Uk).Questions[0].Text
            .Should()!.Be(new QuestionsSeedUkr().QuestionsText[0].QuestionText);
        loadedFactory.GetGame(GameLanguage.Uk).Questions[14].Text
            .Should()!.Be(new QuestionsSeedUkr().QuestionsText[14].QuestionText);
    }

    [Fact]
    public void LoadFromEntities_ShouldReturnNull_WhenFewerThanQuestionsCountEntitiesExist()
    {
        // Arrange
        var partialEntities = GameDbSeeder
            .CreateSeedEntities(CreateLocalizedContentWithSharedQ12(), QuestionsSeed.DefaultCorrectAnswers)
            .Take(GameObservable.QuestionsCount - 1)
            .ToArray();

        // Act
        var loadedFactory = GameDataLoader.LoadFromEntities(partialEntities, _mapper);

        // Assert
        loadedFactory.Should()!.BeNull();
    }

    [Fact]
    public void EnsureSeededAndLoadFromDb_ShouldSeedOnceAndLoadMultilingualGameFactory()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), $"GamePlanetariumDbTests_{Guid.NewGuid():N}");
        var imagesDir = Path.Combine(tempDir, "Images");
        Directory.CreateDirectory(imagesDir);
        for (int i = 1; i <= GameObservable.QuestionsCount; i++)
        {
            File.WriteAllBytes(Path.Combine(imagesDir, $"{i}.png"), new byte[] { (byte)i, 1 });
            File.WriteAllBytes(Path.Combine(imagesDir, $"{i}-color.png"), new byte[] { (byte)i, 2 });
            if (i != 12)
            {
                File.WriteAllBytes(Path.Combine(imagesDir, $"{i}-en.png"), new byte[] { (byte)i, 3 });
                File.WriteAllBytes(Path.Combine(imagesDir, $"{i}-color-en.png"), new byte[] { (byte)i, 4 });
            }
        }

        var options = new DbContextOptionsBuilder<GameDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        try
        {
            using var db = new GameDb(options);

            // Act
            GameDbSeeder.EnsureSeeded(db, tempDir);
            GameDbSeeder.EnsureSeeded(db, tempDir);
            var loadedFactory = GameDataLoader.LoadFromDb(db, _mapper);

            // Assert
            db.Questions.Count().Should()!.Be(GameObservable.QuestionsCount);
            db.QuestionImages.Count().Should()!.Be(GameObservable.QuestionsCount * 2 - 1);
            loadedFactory.Should()!.NotBeNull();
            loadedFactory!.GetGame(GameLanguage.En).Questions[11].QuestionImage.ImageName.Should()!.Be("12.png");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
