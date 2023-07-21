using AutoMapper;
using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Entities.Statistics;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Mappings;
using GamePlanetarium.Domain.Question;
using GamePlanetarium.Domain.Statistics;

namespace GamePlanetarium.Domain.UnitTests;

public class MappingsTest
{
    private readonly Mapper _mapper;

    public MappingsTest()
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

    private static QuestionEntity CreateBilingualQuestionEntity()
    {
        var ukImage = new QuestionImageEntity
        {
            Id = 1,
            ImageName = "1.png",
            BlackWhiteImageSource = new byte[] { 1 },
            ColoredImageSource = new byte[] { 2 },
            HashCode = 11
        };
        var enImage = new QuestionImageEntity
        {
            Id = 2,
            ImageName = "1-en.png",
            BlackWhiteImageSource = new byte[] { 3 },
            ColoredImageSource = new byte[] { 4 },
            HashCode = 22
        };

        return new QuestionEntity
        {
            Id = 1,
            QuestionNumber = 1,
            Translations = new QuestionTranslationEntity[]
            {
                new() { LanguageCode = "uk", QuestionText = "Питання", QuestionImage = ukImage },
                new() { LanguageCode = "en", QuestionText = "Question", QuestionImage = enImage }
            },
            Answers = new AnswerEntity[]
            {
                new()
                {
                    AnswerOrder = 0,
                    IsCorrect = false,
                    Translations = new AnswerTranslationEntity[]
                    {
                        new() { LanguageCode = "uk", AnswerText = "А" },
                        new() { LanguageCode = "en", AnswerText = "A" }
                    }
                },
                new()
                {
                    AnswerOrder = 1,
                    IsCorrect = true,
                    Translations = new AnswerTranslationEntity[]
                    {
                        new() { LanguageCode = "uk", AnswerText = "Б" },
                        new() { LanguageCode = "en", AnswerText = "B" }
                    }
                },
                new()
                {
                    AnswerOrder = 2,
                    IsCorrect = false,
                    Translations = new AnswerTranslationEntity[]
                    {
                        new() { LanguageCode = "uk", AnswerText = "В" },
                        new() { LanguageCode = "en", AnswerText = "C" }
                    }
                }
            }
        };
    }

    [Fact]
    public void QuestionStatisticsProfile_ShouldMapQuestionStatisticsData_ToQuestionStatisticsDataEntity()
    {
        // Arrange
        const byte questionNumber = 3;
        const byte questionOrder = 1;
        const byte incorrectAnswerCount = 0;
        const string firstAnswerText = "firstAnswer";
        var languageCode = GameLanguage.En.ToCode();
        var questionStatistics = new QuestionStatisticsData
        {
            QuestionNumber = questionNumber,
            LanguageCode = languageCode,
            QuestionOrder = questionOrder,
            FirstAnswerText = firstAnswerText
        };

        // Act
        var mappedEntity = _mapper.Map<QuestionStatisticsDataEntity>(questionStatistics)!;
        var reverseMapping = _mapper.Map<QuestionStatisticsData>(mappedEntity)!;

        // Assert
        mappedEntity.Should()!.BeOfType<QuestionStatisticsDataEntity>();
        mappedEntity.QuestionNumber.Should()!.Be(questionNumber);
        mappedEntity.LanguageCode.Should()!.Be(languageCode);
        mappedEntity.QuestionOrder.Should()!.Be(questionOrder);
        mappedEntity.IncorrectAnswersCount.Should()!.Be(incorrectAnswerCount);
        mappedEntity.FirstAnswerText.Should()!.Be(firstAnswerText);
        reverseMapping.Should()!.BeOfType<QuestionStatisticsData>();
        reverseMapping.QuestionNumber.Should()!.Be(questionNumber);
        reverseMapping.LanguageCode.Should()!.Be(languageCode);
        reverseMapping.QuestionOrder.Should()!.Be(questionOrder);
        reverseMapping.IncorrectAnswersCount.Should()!.Be(incorrectAnswerCount);
        reverseMapping.FirstAnswerText.Should()!.Be(firstAnswerText);
    }

    [Fact]
    public void GameStatisticsProfile_ShouldMapGameStatisticsDataCollector_ToGameStatisticsDataEntity()
    {
        // Arrange
        var questionImage = new QuestionImage("QuestionImage1", new byte[] { 1, 2 }, new byte[] { 2, 1 });
        var answers1 = new Answer.Answer[]
        {
            new("answer1", Answers.First, false),
            new("answer2", Answers.Second, true),
            new("answer3", Answers.Third, false)
        };
        var answers2 = new Answer.Answer[]
        {
            new("answer4", Answers.First, true),
            new("answer5", Answers.Second, false),
            new("answer6", Answers.Third, false)
        };
        var questions = Enumerable.Range(0, GameObservable.QuestionsCount)
            .Select(i => (IQuestion)new SingleAnswerQuestion(
                $"question{i + 1}",
                i == 0 ? answers1 : answers2,
                questionImage))
            .ToArray();
        var game = new GameObservable(questions);
        var gameStatistics = new GameStatisticsDataCollector(game);
        game.TryAnswerQuestion(0, Answers.Second);

        // Act
        var mappedEntity = _mapper.Map<GameStatisticsDataEntity>(gameStatistics)!;

        // Assert
        mappedEntity.Should()!.BeOfType<GameStatisticsDataEntity>();
        mappedEntity.DateStamp.Should()!.Be(DateOnly.FromDateTime(DateTime.Today));
        mappedEntity.IsGameEnded.Should()!.BeFalse();
        mappedEntity.QuestionsStatistics.Should()!.HaveCount(1);
        mappedEntity.QuestionsAnsweredCount.Should()!.Be(1);
    }

    [Fact]
    public void GameStatisticsProfile_ShouldMapCompletedGameWithAllQuestions()
    {
        // Arrange
        var questionImage = new QuestionImage("QuestionImage1", new byte[] { 1, 2 }, new byte[] { 2, 1 });
        var questions = Enumerable.Range(0, GameObservable.QuestionsCount)
            .Select(i => (IQuestion)new SingleAnswerQuestion(
                $"question{i + 1}",
                new Answer.Answer[]
                {
                    new("answer1", Answers.First, true),
                    new("answer2", Answers.Second, false),
                    new("answer3", Answers.Third, false)
                },
                questionImage))
            .ToArray();
        var game = new GameObservable(questions, GameLanguage.En);
        var gameStatistics = new GameStatisticsDataCollector(game, new DateOnly(2023, 7, 17));
        for (byte i = 0; i < GameObservable.QuestionsCount; i++)
        {
            game.TryAnswerQuestion(i, Answers.First);
        }

        // Act
        var mappedEntity = _mapper.Map<GameStatisticsDataEntity>(gameStatistics)!;

        // Assert
        mappedEntity.IsGameEnded.Should()!.BeTrue();
        mappedEntity.DateStamp.Should()!.Be(new DateOnly(2023, 7, 17));
        mappedEntity.QuestionsAnsweredCount.Should()!.Be((byte)GameObservable.QuestionsCount);
        mappedEntity.QuestionsStatistics.Should()!.HaveCount(GameObservable.QuestionsCount);
        mappedEntity.QuestionsStatistics.Should()!.OnlyContain(q => q.LanguageCode == GameLanguage.En.ToCode());
    }

    [Fact]
    public void QuestionImageProfile_ShouldMapQuestionImage_ToQuestionImageEntity()
    {
        // Arrange
        var questionImage = new QuestionImage("QuestionImage1", new byte[] { 1, 2 }, new byte[] { 2, 1 });

        // Act
        var mappedEntity = _mapper.Map<QuestionImageEntity>(questionImage)!;
        var reverseMapping = _mapper.Map<QuestionImage>(mappedEntity)!;

        // Assert
        mappedEntity.Should()!.BeOfType<QuestionImageEntity>();
        mappedEntity.ImageName.Should()!.Be(questionImage.ImageName);
        mappedEntity.HashCode.Should()!.Be(questionImage.GetHashCode());
        mappedEntity.BlackWhiteImageSource.Should()!.Equal(questionImage.BlackWhiteImageSource);
        mappedEntity.ColoredImageSource.Should()!.Equal(questionImage.ColoredImageSource);
        reverseMapping.Should()!.BeOfType<QuestionImage>();
        reverseMapping.ImageName.Should()!.Be(questionImage.ImageName);
        reverseMapping.GetHashCode().Should()!.Be(questionImage.GetHashCode());
        reverseMapping.BlackWhiteImageSource.Should()!.Equal(questionImage.BlackWhiteImageSource);
        reverseMapping.ColoredImageSource.Should()!.Equal(questionImage.ColoredImageSource);
    }

    [Theory]
    [InlineData("a", 0, false)]
    [InlineData("ab", 1, false)]
    [InlineData("Abc1", 2, true)]
    public void AnswerProfile_ShouldMapAnswer_ToAnswerEntity(string text, int order, bool isCorrect)
    {
        // Arrange
        var answer = new Answer.Answer(text, (Answers)order, isCorrect);

        // Act
        var mappedEntity = _mapper.Map<AnswerEntity>(answer)!;
        var reverseMapping = _mapper.Map<Answer.Answer>(mappedEntity)!;

        // Assert
        mappedEntity.Should()!.BeOfType<AnswerEntity>();
        mappedEntity.IsCorrect.Should()!.Be(answer.IsCorrect);
        mappedEntity.AnswerOrder.Should()!.Be((int)answer.Number);
        mappedEntity.Translations.Should()!.ContainSingle(t => t.AnswerText == answer.Text);
        reverseMapping.Should()!.BeOfType<Answer.Answer>();
        reverseMapping.Text.Should()!.Be(answer.Text);
        reverseMapping.IsCorrect.Should()!.Be(answer.IsCorrect);
        reverseMapping.Number.Should()!.Be(answer.Number);
    }

    [Fact]
    public void QuestionProfile_ShouldMapQuestion_ToQuestionEntityWithContextLanguage()
    {
        // Arrange
        var questionImage = new QuestionImage("QuestionImage1", new byte[] { 1, 2 }, new byte[] { 2, 1 });
        var answers1 = new Answer.Answer[]
        {
            new("answer1", Answers.First, false),
            new("answer2", Answers.Second, true),
            new("answer3", Answers.Third, false)
        };
        var question = new SingleAnswerQuestion("question1", answers1, questionImage);

        // Act
        var mappedEntity = _mapper.Map<QuestionEntity>(
            question, opt => opt.Items[AnswerProfile.LanguageCodeContextKey] = GameLanguage.En.ToCode())!;
        var reverseMapping = _mapper.Map<SingleAnswerQuestion>(mappedEntity)!;

        // Assert
        mappedEntity.Should()!.BeOfType<QuestionEntity>();
        mappedEntity.Translations.Should()!.ContainSingle(
            t => t.QuestionText == question.Text && t.LanguageCode == GameLanguage.En.ToCode());
        mappedEntity.Answers.Should()!.HaveCount(answers1.Length);
        mappedEntity.Translations.First().QuestionImage.Should()!.NotBeNull()!.And.BeOfType<QuestionImageEntity>();
        reverseMapping.Should()!.BeOfType<SingleAnswerQuestion>();
        reverseMapping.Text.Should()!.Be(question.Text);
        reverseMapping.Answers.Should()!.HaveCount(answers1.Length);
        reverseMapping.QuestionImage.Should()!.NotBeNull()!.And.BeOfType<QuestionImage>();
    }

    [Fact]
    public void QuestionProfile_ShouldOrderAnswersByAnswerOrder_WhenMappingFromEntity()
    {
        // Arrange
        var entity = new QuestionEntity
        {
            Id = 1,
            QuestionNumber = 1,
            Translations = new QuestionTranslationEntity[]
            {
                new()
                {
                    Id = 1,
                    LanguageCode = GameLanguage.Uk.ToCode(),
                    QuestionText = "question1",
                    QuestionImage = new QuestionImageEntity
                    {
                        Id = 1,
                        ImageName = "1.png",
                        BlackWhiteImageSource = new byte[] { 1, 2 },
                        ColoredImageSource = new byte[] { 3, 4 },
                        HashCode = 123
                    }
                }
            },
            Answers = new AnswerEntity[]
            {
                new()
                {
                    Id = 3,
                    AnswerOrder = 2,
                    IsCorrect = false,
                    Translations = new AnswerTranslationEntity[]
                    {
                        new() { LanguageCode = GameLanguage.Uk.ToCode(), AnswerText = "third" }
                    }
                },
                new()
                {
                    Id = 1,
                    AnswerOrder = 0,
                    IsCorrect = true,
                    Translations = new AnswerTranslationEntity[]
                    {
                        new() { LanguageCode = GameLanguage.Uk.ToCode(), AnswerText = "first" }
                    }
                },
                new()
                {
                    Id = 2,
                    AnswerOrder = 1,
                    IsCorrect = false,
                    Translations = new AnswerTranslationEntity[]
                    {
                        new() { LanguageCode = GameLanguage.Uk.ToCode(), AnswerText = "second" }
                    }
                }
            }
        };

        // Act
        var mapped = _mapper.Map<SingleAnswerQuestion>(entity)!;

        // Assert
        mapped.Answers[0].Number.Should()!.Be(Answers.First);
        mapped.Answers[0].Text.Should()!.Be("first");
        mapped.Answers[1].Number.Should()!.Be(Answers.Second);
        mapped.Answers[1].Text.Should()!.Be("second");
        mapped.Answers[2].Number.Should()!.Be(Answers.Third);
        mapped.Answers[2].Text.Should()!.Be("third");
    }

    [Fact]
    public void QuestionProfile_ShouldMapRequestedLanguageTranslation_WhenMultipleLanguagesExist()
    {
        // Arrange
        var entity = CreateBilingualQuestionEntity();

        // Act
        var mappedUk = _mapper.Map<SingleAnswerQuestion>(
            entity, opt => opt.Items[AnswerProfile.LanguageCodeContextKey] = GameLanguage.Uk.ToCode())!;
        var mappedEn = _mapper.Map<SingleAnswerQuestion>(
            entity, opt => opt.Items[AnswerProfile.LanguageCodeContextKey] = GameLanguage.En.ToCode())!;

        // Assert
        mappedUk.Text.Should()!.Be("Питання");
        mappedUk.QuestionImage.ImageName.Should()!.Be("1.png");
        mappedUk.Answers.Select(a => a.Text).Should()!.Equal("А", "Б", "В");
        mappedUk.Answers[1].IsCorrect.Should()!.BeTrue();

        mappedEn.Text.Should()!.Be("Question");
        mappedEn.QuestionImage.ImageName.Should()!.Be("1-en.png");
        mappedEn.Answers.Select(a => a.Text).Should()!.Equal("A", "B", "C");
        mappedEn.Answers[1].IsCorrect.Should()!.BeTrue();
    }

    [Fact]
    public void QuestionProfile_ShouldMatchLanguageCodeCaseInsensitively()
    {
        // Arrange
        var entity = CreateBilingualQuestionEntity();

        // Act
        var mappedEn = _mapper.Map<SingleAnswerQuestion>(
            entity, opt => opt.Items[AnswerProfile.LanguageCodeContextKey] = "EN")!;

        // Assert
        mappedEn.Text.Should()!.Be("Question");
        mappedEn.QuestionImage.ImageName.Should()!.Be("1-en.png");
        mappedEn.Answers.Select(a => a.Text).Should()!.Equal("A", "B", "C");
    }
}
