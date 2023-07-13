using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Game;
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
    public void IsGameEnded_ShouldBeTrue_AfterGameEndedEventRaised()
    {
        // Act, Assert.
        _sut.IsGameEnded.Should()!.BeFalse();
        _gameObservableMock.Raise(g => { g.GameEnded += null!; }, EventArgs.Empty);
        _sut.IsGameEnded.Should()!.BeTrue();
    }

    [Fact]
    public void QuestionStatistics_ShouldBeUpdated_AfterTriedAnsweringQuestionEventRaised()
    {
        // Assign.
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

        // Act.
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, wrongAnsweredQuestionInfo);
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, correctAnsweredQuestionInfo);
        
        // Assert.
        _sut.QuestionsStatistics.Count.Should()!.Be(1);
        _sut.QuestionsStatistics[questionNumber].QuestionOrder.Should()!.Be(questionOrder);
        _sut.QuestionsStatistics[questionNumber].FirstAnswerText.Should()!.Be(firstAnswerText);
        _sut.QuestionsStatistics[questionNumber].IncorrectAnswersCount.Should()!.Be(1);
    }

    [Fact]
    public void QuestionsAnsweredCount_ShouldCountOnlyCorrectlyAnsweredQuestions()
    {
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

        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, wrongQ0);
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, wrongQ1);
        var countBeforeCorrect = _sut.QuestionsAnsweredCount;
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, correctQ0);

        countBeforeCorrect.Should()!.Be(0);
        _sut.QuestionsStatistics.Count.Should()!.Be(2);
        _sut.QuestionsStatistics[0].QuestionOrder.Should()!.Be(1);
        _sut.QuestionsStatistics[1].QuestionOrder.Should()!.Be(2);
        _sut.QuestionsAnsweredCount.Should()!.Be(1);
    }

    [Fact]
    public void QuestionStatistics_ShouldNotIncrementIncorrectAnswers_AfterQuestionWasAnsweredCorrectly()
    {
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

        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, correctInfo);
        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, lateWrongInfo);

        _sut.QuestionsAnsweredCount.Should()!.Be(1);
        _sut.QuestionsStatistics[0].IncorrectAnswersCount.Should()!.Be(0);
    }

    [Fact]
    public void QuestionStatistics_ShouldRecordQuestionNumberAndLanguageCode()
    {
        var info = new AnsweredQuestionInfo
        {
            QuestionNumber = 4,
            FirstAnswer = new Answer.Answer("answer", Answers.First, true),
            IsAnsweredCorrectly = true,
            LanguageCode = GameLanguage.En.ToCode()
        };

        _gameObservableMock.Raise(g => { g.TriedAnsweringQuestion += null!; }, info);

        _sut.QuestionsStatistics[4].QuestionNumber.Should()!.Be(5);
        _sut.QuestionsStatistics[4].LanguageCode.Should()!.Be(GameLanguage.En.ToCode());
    }
}