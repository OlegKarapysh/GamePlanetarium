using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;
using GamePlanetarium.Domain.Statistics;

namespace GamePlanetarium.Domain.UnitTests;

public class GameObservableTest
{
    private readonly QuestionImage _questionImage;
    private readonly Answer.Answer[] _answers1;
    private readonly Answer.Answer[] _answers2;
    private readonly IQuestion[] _questions;
    private readonly GameObservable _sut;

    public GameObservableTest()
    {
        _questionImage = new QuestionImage("QuestionImage1", new byte[] { 1, 2 }, new byte[] { 2, 1 });
        _answers1 = new Answer.Answer[]
        {
            new("answer1", Answers.First, false),
            new("answer2", Answers.Second, true),
            new("answer3", Answers.Third, false)
        };
        _answers2 = new Answer.Answer[]
        {
            new("answer4", Answers.First, true),
            new("answer5", Answers.Second, false),
            new("answer6", Answers.Third, false)
        };
        _questions = CreateQuestions(GameObservable.QuestionsCount);
        _sut = new GameObservable(_questions);
    }

    private IQuestion[] CreateQuestions(int count)
    {
        var questions = new IQuestion[count];
        for (int i = 0; i < count; i++)
        {
            var answers = i switch
            {
                0 => _answers1,
                1 => _answers2,
                _ => new Answer.Answer[]
                {
                    new($"answer{i}_1", Answers.First, true),
                    new($"answer{i}_2", Answers.Second, false),
                    new($"answer{i}_3", Answers.Third, false)
                }
            };
            questions[i] = new SingleAnswerQuestion($"question{i + 1}", answers, _questionImage);
        }

        return questions;
    }

    private static void AnswerQuestions(GameObservable game, byte startIndex, byte endExclusive)
    {
        for (byte i = startIndex; i < endExclusive; i++)
        {
            game.TryAnswerQuestion(i, Answers.First);
        }
    }

    [Fact]
    public void Constructor_ShouldInitializeDefaultAndSpecifiedLanguageWithActiveGame()
    {
        // Arrange
        var ukQuestions = CreateQuestions(GameObservable.QuestionsCount);
        var enQuestions = CreateQuestions(GameObservable.QuestionsCount);

        // Act
        var defaultGame = new GameObservable(ukQuestions);
        var englishGame = new GameObservable(enQuestions, GameLanguage.En);

        // Assert
        defaultGame.CurrentLanguage.Should()!.Be(GameLanguage.Uk);
        defaultGame.IsGameEnded.Should()!.BeFalse();
        defaultGame.Questions.Should()!.HaveCount(GameObservable.QuestionsCount);
        englishGame.CurrentLanguage.Should()!.Be(GameLanguage.En);
        englishGame.IsGameEnded.Should()!.BeFalse();
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void TryAnswerQuestion_ShouldReturnTrue_WhenAnswerIsCorrect(byte questionNumber, int answerNumber)
    {
        // Arrange
        var correctAnswer = (Answers)answerNumber;

        // Act
        var result = _sut.TryAnswerQuestion(questionNumber, correctAnswer);

        // Assert
        result.Should()!.BeTrue();
        _sut.Questions[questionNumber].IsAnswered.Should()!.BeTrue();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 2)]
    public void TryAnswerQuestion_ShouldReturnFalse_WhenAnswerIsWrong(byte questionNumber, int answerNumber)
    {
        // Arrange
        var wrongAnswer = (Answers)answerNumber;

        // Act
        var result = _sut.TryAnswerQuestion(questionNumber, wrongAnswer);

        // Assert
        result.Should()!.BeFalse();
        _sut.Questions[questionNumber].IsAnswered.Should()!.BeFalse();
    }

    [Fact]
    public void TryAnswerQuestion_ShouldSetThatGameEnded_WhenAllQuestionsAreAnsweredCorrectly()
    {
        // Arrange
        const Answers correctAnswer1 = Answers.Second;
        const Answers wrongAnswer1 = Answers.Third;
        const Answers correctAnswer2 = Answers.First;

        // Act
        var firstQuestionAnsweredCorrectly = _sut.TryAnswerQuestion(0, correctAnswer1);
        var resultAfterOneQuestionAnswered = _sut.IsGameEnded;
        var firstQuestionAnsweredIncorrectly = _sut.TryAnswerQuestion(0, wrongAnswer1);
        var resultAfterWrongAnswer = _sut.IsGameEnded;
        AnswerQuestions(_sut, 2, GameObservable.QuestionsCount);
        var secondQuestionAnsweredCorrectly = _sut.TryAnswerQuestion(1, correctAnswer2);
        var resultAfterLastCorrectAnswer = _sut.IsGameEnded;

        // Assert
        firstQuestionAnsweredCorrectly.Should()!.BeTrue();
        resultAfterOneQuestionAnswered.Should()!.BeFalse();
        firstQuestionAnsweredIncorrectly.Should()!.BeFalse();
        resultAfterWrongAnswer.Should()!.BeFalse();
        secondQuestionAnsweredCorrectly.Should()!.BeTrue();
        resultAfterLastCorrectAnswer.Should()!.BeTrue();
    }

    [Fact]
    public void TryAnswerQuestion_ShouldThrowException_WhenTryingToAnswerAfterGameEnded()
    {
        // Arrange
        const Answers correctAnswer1 = Answers.Second;
        const Answers correctAnswer2 = Answers.First;
        _sut.TryAnswerQuestion(0, correctAnswer1);
        _sut.TryAnswerQuestion(1, correctAnswer2);
        AnswerQuestions(_sut, 2, GameObservable.QuestionsCount);

        // Act
        var act = () => _sut.TryAnswerQuestion(0, correctAnswer1);

        // Assert
        _sut.IsGameEnded.Should()!.BeTrue();
        act.Should()!.Throw<InvalidOperationException>();
    }

    [Fact]
    public void TryAnswerQuestion_ShouldRaiseTriedAnsweringQuestionEvent_WithCorrectArgs()
    {
        // Arrange
        using var monitoredSut = _sut.Monitor();

        // Act
        _sut.TryAnswerQuestion(0, Answers.First);

        // Assert
        monitoredSut!.Should()!.Raise("TriedAnsweringQuestion")!
                    .WithSender(_sut)!
                    .WithArgs<AnsweredQuestionInfo>();
    }

    [Fact]
    public void TryAnswerQuestion_ShouldRaiseGameEndedEvent_AfterAllQuestionsAnswered()
    {
        // Arrange
        using var monitoredSut = _sut.Monitor();
        const Answers correctAnswer1 = Answers.Second;
        const Answers correctAnswer2 = Answers.First;

        // Act
        _sut.TryAnswerQuestion(0, correctAnswer1);
        _sut.TryAnswerQuestion(1, correctAnswer2);
        AnswerQuestions(_sut, 2, GameObservable.QuestionsCount);

        // Assert
        monitoredSut!.Should()!.Raise("GameEnded")!
                     .WithSender(_sut)!
                     .WithArgs<EventArgs>();
    }

    [Fact]
    public void TryAnswerQuestion_ShouldRaiseTriedAnsweringQuestionBeforeGameEnded_WhenLastQuestionIsAnswered()
    {
        // Arrange
        var eventsOrder = new List<string>();
        var statistics = new GameStatisticsDataCollector(_sut);
        byte? answeredCountWhenGameEnded = null;

        _sut.TriedAnsweringQuestion += (_, _) => eventsOrder.Add(nameof(GameObservable.TriedAnsweringQuestion));
        _sut.GameEnded += (_, _) =>
        {
            eventsOrder.Add(nameof(GameObservable.GameEnded));
            answeredCountWhenGameEnded = statistics.QuestionsAnsweredCount;
        };

        _sut.TryAnswerQuestion(0, Answers.Second);
        AnswerQuestions(_sut, 2, GameObservable.QuestionsCount);
        eventsOrder.Clear();

        // Act
        _sut.TryAnswerQuestion(1, Answers.First);

        // Assert
        eventsOrder.Should()!.Equal(nameof(GameObservable.TriedAnsweringQuestion), nameof(GameObservable.GameEnded));
        answeredCountWhenGameEnded.Should()!.Be((byte)GameObservable.QuestionsCount);
    }

    [Fact]
    public void TryAnswerQuestion_ShouldSupportMultiAnswerQuestionInsideGame()
    {
        // Arrange
        var multiAnswers = new Answer.Answer[]
        {
            new("a1", Answers.First, true),
            new("a2", Answers.Second, true),
            new("a3", Answers.Third, false)
        };
        var game = new Domain.Game.Game(new IQuestion[]
        {
            new MultiAnswerQuestion("multi", multiAnswers, _questionImage)
        });

        // Act
        var partialAttempt = game.TryAnswerQuestion(0, Answers.First);
        var fullAttempt = game.TryAnswerQuestion(0, Answers.First, Answers.Second);

        // Assert
        partialAttempt.Should()!.BeFalse();
        fullAttempt.Should()!.BeTrue();
        game.IsGameEnded.Should()!.BeTrue();
    }

    [Fact]
    public void GetCorrectAnswers_ShouldReturnArrayOfCorrectAnswers()
    {
        // Arrange
        var expectedAnswers = Enumerable.Range(0, GameObservable.QuestionsCount)
            .Select(i => i == 0 ? Answers.Second : Answers.First)
            .ToArray();

        // Act
        var actualAnswers = _sut.GetCorrectAnswers();

        // Assert
        actualAnswers.Should()!.Equal(expectedAnswers);
    }

    [Fact]
    public void GetAllCorrectAnswers_ShouldReturnAllCorrectAnswersPerQuestion()
    {
        // Arrange
        var allCorrectAnswers = new Answer.Answer[]
        {
            new("a1", Answers.First, true),
            new("a2", Answers.Second, true),
            new("a3", Answers.Third, true)
        };
        var questions = CreateQuestions(GameObservable.QuestionsCount);
        questions[1] = new SingleAnswerQuestion("q2", allCorrectAnswers, _questionImage);
        var game = new GameObservable(questions);

        // Act
        var result = game.GetAllCorrectAnswers();

        // Assert
        result.Should()!.HaveCount(GameObservable.QuestionsCount);
        result[0].Should()!.Equal(Answers.Second);
        result[1].Should()!.Equal(Answers.First, Answers.Second, Answers.Third);
    }

    [Fact]
    public void GetQuestionImages_ShouldReturnAllQuestionImagesInOrder()
    {
        // Arrange
        var images = Enumerable.Range(1, GameObservable.QuestionsCount)
            .Select(i => new QuestionImage($"{i}.png", new[] { (byte)i }, new[] { (byte)(i + 10) }))
            .ToArray();
        var questions = images
            .Select((img, idx) => (IQuestion)new SingleAnswerQuestion($"q{idx}", _answers2, img))
            .ToArray();
        var game = new GameObservable(questions);

        // Act
        var result = game.GetQuestionImages();

        // Assert
        result.Should()!.Equal(images);
    }

    [Fact]
    public void GetQuestionTextSeed_ShouldReturnQuestionTextSeed()
    {
        // Arrange
        var expectedQuestionCount = _questions.Length;

        // Act
        var actualQuestionTextSeed = _sut.GetQuestionTextSeed();

        // Assert
        actualQuestionTextSeed.Data.Should()!.HaveCount(expectedQuestionCount);
        actualQuestionTextSeed.Data[0].QuestionText.Should()!.Be(_questions[0].Text);
        actualQuestionTextSeed.Data[1].QuestionText.Should()!.Be(_questions[1].Text);
        actualQuestionTextSeed.Data[0].AnswersText.Should()!.HaveCount(_answers1.Length);
        actualQuestionTextSeed.Data[1].AnswersText.Should()!.HaveCount(_answers2.Length);
        actualQuestionTextSeed.Data[0].AnswersText[0].Should()!.Be(_answers1[0].Text);
        actualQuestionTextSeed.Data[1].AnswersText[0].Should()!.Be(_answers2[0].Text);
    }

    [Fact]
    public void ChangeQuestionsTextBySeed_ShouldUpdateTextAndPreserveAnsweredAndCorrectState()
    {
        // Arrange
        _sut.TryAnswerQuestion(0, Answers.Second);
        var seed = new QuestionTextSeed(new QuestionTextData[]
        {
            new("newQuestion1", new[] { "newAnswer1", "newAnswer2", "newAnswer3" }),
            new("newQuestion2", new[] { "newAnswer4", "newAnswer5", "newAnswer6" })
        });

        // Act
        _sut.ChangeQuestionsTextBySeed(seed);

        // Assert
        _sut.Questions[0].Text.Should()!.Be(seed.Data[0].QuestionText);
        _sut.Questions[1].Text.Should()!.Be(seed.Data[1].QuestionText);
        _sut.Questions[0].Answers[0].Text.Should()!.Be(seed.Data[0].AnswersText[0]);
        _sut.Questions[1].Answers[1].Text.Should()!.Be(seed.Data[1].AnswersText[1]);
        _sut.Questions[0].IsAnswered.Should()!.BeTrue();
        _sut.Questions[1].IsAnswered.Should()!.BeFalse();
        _sut.Questions[0].Answers[1].IsCorrect.Should()!.BeTrue();
    }

    [Fact]
    public void TryAnswerQuestion_ShouldReportCurrentLanguageCode_InEventArgs()
    {
        // Arrange
        AnsweredQuestionInfo? capturedInfo = null;
        _sut.CurrentLanguage = GameLanguage.En;
        _sut.TriedAnsweringQuestion += (_, info) => capturedInfo = info;

        // Act
        _sut.TryAnswerQuestion(0, Answers.Second);

        // Assert
        capturedInfo.Should()!.NotBeNull();
        capturedInfo!.LanguageCode.Should()!.Be(GameLanguage.En.ToCode());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(GameObservable.QuestionsCount - 1)]
    [InlineData(GameObservable.QuestionsCount + 1)]
    public void Constructor_ShouldThrowArgumentException_WhenQuestionCountDoesNotMatchQuestionsCount(int count)
    {
        // Arrange
        var questions = CreateQuestions(count);

        // Act
        var act = () => new GameObservable(questions);

        // Assert
        act.Should()!.Throw<ArgumentException>();
    }
}
