using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;
using GamePlanetarium.Domain.Statistics;
using Moq;

namespace GamePlanetarium.Domain.UnitTests;

public class GameStatisticsTest
{
    private readonly Mock<IGameObservable> _gameObservableMock;
    private readonly GameStatisticsDataCollector _sut;

    public GameStatisticsTest()
    {
        _gameObservableMock = new Mock<IGameObservable>();
        _sut = new GameStatisticsDataCollector(_gameObservableMock.Object!);
    }

    [Fact]
    public void Constructor_ShouldInitializeEmptyStatisticsAndDateStamp()
    {
        // Arrange
        var customDate = new DateOnly(2023, 7, 17);

        // Act
        var withCustomDate = new GameStatisticsDataCollector(_gameObservableMock.Object!, customDate);
        var withDefaultDate = new GameStatisticsDataCollector(_gameObservableMock.Object!);

        // Assert
        withCustomDate.IsGameEnded.Should()!.BeFalse();
        withCustomDate.QuestionsAnsweredCount.Should()!.Be(0);
        withCustomDate.QuestionsStatistics.Should()!.BeEmpty();
        withCustomDate.DateStamp.Should()!.Be(customDate);
        withDefaultDate.DateStamp.Should()!.Be(DateOnly.FromDateTime(DateTime.Today));
    }

    [Fact]
    public void QuestionStatisticsData_ShouldIncrementIncorrectAnswersOnlyOnWrongAttempt()
    {
        // Arrange
        var stats = new QuestionStatisticsData
        {
            QuestionNumber = 1,
            FirstAnswerText = "First answer",
            QuestionOrder = 1
        };

        // Act
        stats.UpdateIncorrectAnswersCount(false);
        stats.UpdateIncorrectAnswersCount(false);
        stats.UpdateIncorrectAnswersCount(true);

        // Assert
        stats.IncorrectAnswersCount.Should()!.Be(2);
    }

    [Fact]
    public void IsGameEnded_ShouldBeTrue_AfterGameEndedEventRaised()
    {
        // Arrange
        var initialEndedState = _sut.IsGameEnded;

        // Act
        _gameObservableMock.Raise(g => { g.GameEnded += null!; }, EventArgs.Empty);

        // Assert
        initialEndedState.Should()!.BeFalse();
        _sut.IsGameEnded.Should()!.BeTrue();
    }

    [Fact]
    public void QuestionStatistics_ShouldBeUpdated_AfterTriedAnsweringQuestionEventRaised()
    {
        // Arrange
        const byte questionNumber = 0;
        const byte questionOrder = 1;
        const string firstAnswerText = "answer";
        var correctAnsweredQuestionInfo = new AnsweredQuestionInfo
        {
            QuestionNumber = questionNumber,
            FirstAnswer = new Answer.Answer(firstAnswerText + "wrong", Answers.First, true),
            IsAnsweredCorrectly = true
        };
        var wrongAnsweredQuestionInfo = new AnsweredQuestionInfo
        {
            QuestionNumber = questionNumber,
            FirstAnswer = new Answer.Answer(firstAnswerText, Answers.Second, false),
            IsAnsweredCorrectly = false
        };

        // Act
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, wrongAnsweredQuestionInfo);
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, correctAnsweredQuestionInfo);

        // Assert
        _sut.QuestionsStatistics.Count.Should()!.Be(1);
        _sut.QuestionsStatistics[questionNumber].QuestionOrder.Should()!.Be(questionOrder);
        _sut.QuestionsStatistics[questionNumber].FirstAnswerText.Should()!.Be(firstAnswerText);
        _sut.QuestionsStatistics[questionNumber].IncorrectAnswersCount.Should()!.Be(1);
    }

    [Fact]
    public void QuestionsAnsweredCount_ShouldCountOnlyCorrectlyAnsweredQuestions()
    {
        // Arrange
        var wrongQ0 = new AnsweredQuestionInfo
        {
            QuestionNumber = 0,
            FirstAnswer = new Answer.Answer("wrong0", Answers.First, false),
            IsAnsweredCorrectly = false
        };
        var wrongQ1 = new AnsweredQuestionInfo
        {
            QuestionNumber = 1,
            FirstAnswer = new Answer.Answer("wrong1", Answers.Second, false),
            IsAnsweredCorrectly = false
        };
        var correctQ0 = new AnsweredQuestionInfo
        {
            QuestionNumber = 0,
            FirstAnswer = new Answer.Answer("correct0", Answers.Third, true),
            IsAnsweredCorrectly = true
        };

        // Act
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, wrongQ0);
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, wrongQ1);
        var countBeforeCorrect = _sut.QuestionsAnsweredCount;
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, correctQ0);

        // Assert
        countBeforeCorrect.Should()!.Be(0);
        _sut.QuestionsStatistics.Count.Should()!.Be(2);
        _sut.QuestionsStatistics[0].QuestionOrder.Should()!.Be(1);
        _sut.QuestionsStatistics[1].QuestionOrder.Should()!.Be(2);
        _sut.QuestionsAnsweredCount.Should()!.Be(1);
    }

    [Fact]
    public void QuestionStatistics_ShouldNotIncrementIncorrectAnswers_AfterQuestionWasAnsweredCorrectly()
    {
        // Arrange
        var correctInfo = new AnsweredQuestionInfo
        {
            QuestionNumber = 0,
            FirstAnswer = new Answer.Answer("correct", Answers.First, true),
            IsAnsweredCorrectly = true
        };
        var lateWrongInfo = new AnsweredQuestionInfo
        {
            QuestionNumber = 0,
            FirstAnswer = new Answer.Answer("wrong", Answers.Second, false),
            IsAnsweredCorrectly = false
        };

        // Act
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, correctInfo);
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, lateWrongInfo);

        // Assert
        _sut.QuestionsAnsweredCount.Should()!.Be(1);
        _sut.QuestionsStatistics[0].IncorrectAnswersCount.Should()!.Be(0);
    }

    [Fact]
    public void QuestionStatistics_ShouldRecordQuestionNumberAndLanguageCode()
    {
        // Arrange
        var info = new AnsweredQuestionInfo
        {
            QuestionNumber = 4,
            FirstAnswer = new Answer.Answer("answer", Answers.First, true),
            IsAnsweredCorrectly = true,
            LanguageCode = GameLanguage.En.ToCode()
        };

        // Act
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, info);

        // Assert
        _sut.QuestionsStatistics[4].QuestionNumber.Should()!.Be(5);
        _sut.QuestionsStatistics[4].LanguageCode.Should()!.Be(GameLanguage.En.ToCode());
    }

    [Fact]
    public void Collector_ShouldTrackFullPlaythroughAcrossLanguageSwitch()
    {
        // Arrange
        var stubImages = Enumerable.Range(1, GameObservable.QuestionsCount)
            .Select(i => new QuestionImage($"{i}.png", new[] { (byte)i }, new[] { (byte)(i + 50) }))
            .ToArray();
        var ukrSeed = new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText);
        var engSeed = new QuestionTextSeed(new QuestionsSeedEng().QuestionsText);
        var factory = new GameFactory(ukrSeed, stubImages, QuestionsSeed.DefaultCorrectAnswers, GameLanguage.Uk);
        var game = factory.GetGame(GameLanguage.Uk);
        var collector = new GameStatisticsDataCollector(game, new DateOnly(2023, 7, 17));
        var expectedFirstAttemptUkrText = ukrSeed.Data[0].AnswersText[(int)Answers.First];

        // Act
        game.TryAnswerQuestion(0, Answers.First);
        game.CurrentLanguage = GameLanguage.En;
        game.ChangeQuestionsTextBySeed(engSeed);
        game.TryAnswerQuestion(0, QuestionsSeed.DefaultCorrectAnswers[0][0]);
        for (byte i = 1; i < GameObservable.QuestionsCount; i++)
        {
            game.TryAnswerQuestion(i, QuestionsSeed.DefaultCorrectAnswers[i][0]);
        }

        // Assert
        collector.IsGameEnded.Should()!.BeTrue();
        collector.QuestionsAnsweredCount.Should()!.Be((byte)GameObservable.QuestionsCount);
        collector.QuestionsStatistics.Should()!.HaveCount(GameObservable.QuestionsCount);
        collector.QuestionsStatistics[0].QuestionOrder.Should()!.Be(1);
        collector.QuestionsStatistics[0].LanguageCode.Should()!.Be(GameLanguage.Uk.ToCode());
        collector.QuestionsStatistics[0].FirstAnswerText.Should()!.Be(expectedFirstAttemptUkrText);
        collector.QuestionsStatistics[0].IncorrectAnswersCount.Should()!.Be(1);
        collector.QuestionsStatistics[1].LanguageCode.Should()!.Be(GameLanguage.En.ToCode());
        collector.QuestionsStatistics[14].QuestionOrder.Should()!.Be(15);
    }
}
