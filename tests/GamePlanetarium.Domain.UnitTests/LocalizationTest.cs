using AutoMapper;
using GamePlanetarium.Domain.Entities;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Mappings;
using GamePlanetarium.Domain.Question;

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

    [Theory]
    [InlineData("uk", GameLanguage.Uk)]
    [InlineData("UK", GameLanguage.Uk)]
    [InlineData("en", GameLanguage.En)]
    [InlineData("en-US", GameLanguage.En)]
    [InlineData(null, GameLanguage.Uk)]
    [InlineData("unknown", GameLanguage.Uk)]
    public void ParseCode_ShouldReturnExpectedGameLanguage(string? code, GameLanguage expected)
    {
        GameLanguageExtensions.ParseCode(code).Should()!.Be(expected);
    }

    [Fact]
    public void CreateSeedEntities_ShouldDeduplicateSharedImagesAndRoundTripThroughLoader()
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

        var localizedContent = new Dictionary<GameLanguage, LocalizedGameContent>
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

        var seedEntities = GameDbSeeder.CreateSeedEntities(localizedContent, QuestionsSeed.DefaultCorrectAnswers);
        var distinctImageEntities = seedEntities
            .SelectMany(q => q.Translations)
            .Select(t => t.QuestionImage)
            .Distinct()
            .ToArray();
        var loadedFactory = GameDataLoader.LoadFromEntities(seedEntities, _mapper);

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
}
