using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.UnitTests;

public class QuestionTest
{
    private readonly QuestionImage _questionImage;
    private readonly Answer.Answer[] _correctAnswers;
    private readonly Answer.Answer[] _incorrectAnswers;
    private readonly Question.Question _sut;

    public QuestionTest()
    {
        _questionImage = new QuestionImage("QuestionImage1", new byte[] { 1, 2 }, new byte[] { 2, 1 });
        _correctAnswers = new Answer.Answer[]
        {
            new("answer1", Answers.First, false),
            new("answer2", Answers.Second, true),
            new("answer3", Answers.Third, false)
        };
        _incorrectAnswers = new Answer.Answer[]
        {
            new("answer1", Answers.First, false),
            new("answer2", Answers.Second, false),
            new("answer3", Answers.Third, false)
        };
        _sut = new SingleAnswerQuestion("question1", _correctAnswers, _questionImage);
    }

    [Fact]
    public void Constructor_ShouldInitializeQuestionTextAnswersAndImage()
    {
        // Arrange
        const string expectedText = "What is the biggest satellite?";

        // Act
        var question = new SingleAnswerQuestion(expectedText, _correctAnswers, _questionImage);

        // Assert
        question.Text.Should()!.Be(expectedText);
        question.Answers.Should()!.Equal(_correctAnswers);
        question.QuestionImage.Should()!.BeSameAs(_questionImage);
        question.IsAnswered.Should()!.BeFalse();
    }

    [Fact]
    public void CreatingQuestion_ShouldThrowException_WhenConstructorArgsAreInvalid()
    {
        // Arrange
        Answer.Answer[] nullAnswers = null!;
        QuestionImage nullImage = null!;

        // Act
        var createWithNullAnswers = () => new SingleAnswerQuestion("", nullAnswers, _questionImage);
        var createWithNullImage = () => new SingleAnswerQuestion("", _correctAnswers, nullImage);
        var createWithNoCorrectAnswers = () => new SingleAnswerQuestion("", _incorrectAnswers, _questionImage);
        var createMultiWithNoCorrectAnswers = () => new MultiAnswerQuestion("", _incorrectAnswers, _questionImage);

        // Assert
        createWithNullAnswers.Should()!.Throw<ArgumentException>();
        createWithNullImage.Should()!.Throw<ArgumentNullException>();
        createWithNoCorrectAnswers.Should()!.Throw<ArgumentException>();
        createMultiWithNoCorrectAnswers.Should()!.Throw<ArgumentException>();
    }

    [Fact]
    public void AnsweringQuestion_ShouldReturnTrue_WhenAnswerIsCorrect()
    {
        // Arrange
        var correctAnswer = _correctAnswers.First(a => a.IsCorrect);

        // Act
        var result = _sut.TryAnswer(correctAnswer);

        // Assert
        result.Should()!.BeTrue();
        _sut.IsAnswered.Should()!.BeTrue();
    }

    [Fact]
    public void AnsweringQuestion_ShouldReturnFalse_WhenAnswerIsWrong()
    {
        // Arrange
        var wrongAnswer = _correctAnswers.First(a => !a.IsCorrect);

        // Act
        var result = _sut.TryAnswer(wrongAnswer);

        // Assert
        result.Should()!.BeFalse();
        _sut.IsAnswered.Should()!.BeFalse();
    }

    [Fact]
    public void IsAnswered_ShouldStayTrue_AfterCorrectAnswerIsGiven()
    {
        // Arrange
        var correctAnswer = _correctAnswers.First(a => a.IsCorrect);
        var wrongAnswer = _correctAnswers.First(a => !a.IsCorrect);

        // Act
        var resultBeforeAnyAnswers = _sut.IsAnswered;
        _sut.TryAnswer(wrongAnswer);
        var resultAfterWrongAnswer = _sut.IsAnswered;
        _sut.TryAnswer(correctAnswer);
        var resultAfterCorrectAnswer = _sut.IsAnswered;
        _sut.TryAnswer(wrongAnswer);
        var resultAfterQuestionAnswered = _sut.IsAnswered;

        // Assert
        resultBeforeAnyAnswers.Should()!.BeFalse();
        resultAfterWrongAnswer.Should()!.BeFalse();
        resultAfterCorrectAnswer.Should()!.BeTrue();
        resultAfterQuestionAnswered.Should()!.BeTrue();
    }

    [Fact]
    public void SingleAnswerQuestion_ShouldAcceptAnyCorrectAnswer_WhenMultipleAnswersAreCorrect()
    {
        // Arrange
        var allCorrectAnswers = new Answer.Answer[]
        {
            new("a1", Answers.First, true),
            new("a2", Answers.Second, true),
            new("a3", Answers.Third, true)
        };
        var question = new SingleAnswerQuestion("question", allCorrectAnswers, _questionImage);

        // Act
        var firstResult = question.CheckIfCorrect(allCorrectAnswers[0]);
        var secondResult = question.CheckIfCorrect(allCorrectAnswers[1]);
        var thirdResult = question.CheckIfCorrect(allCorrectAnswers[2]);

        // Assert
        firstResult.Should()!.BeTrue();
        secondResult.Should()!.BeTrue();
        thirdResult.Should()!.BeTrue();
    }

    [Fact]
    public void MultiAnswerQuestion_ShouldReturnTrue_WhenAllCorrectAnswersAreSelectedRegardlessOfOrder()
    {
        // Arrange
        var multiAnswers = new Answer.Answer[]
        {
            new("answer1", Answers.First, true),
            new("answer2", Answers.Second, true),
            new("answer3", Answers.Third, false)
        };
        var question = new MultiAnswerQuestion("question", multiAnswers, _questionImage);

        // Act
        var result = question.TryAnswer(multiAnswers[1], multiAnswers[0]);

        // Assert
        result.Should()!.BeTrue();
        question.IsAnswered.Should()!.BeTrue();
    }

    [Fact]
    public void MultiAnswerQuestion_ShouldReturnFalse_WhenSelectionIsIncompleteOrContainsDuplicates()
    {
        // Arrange
        var multiAnswers = new Answer.Answer[]
        {
            new("answer1", Answers.First, true),
            new("answer2", Answers.Second, true),
            new("answer3", Answers.Third, false)
        };
        var question = new MultiAnswerQuestion("question", multiAnswers, _questionImage);

        // Act
        var partialResult = question.TryAnswer(multiAnswers[0]);
        var duplicateResult = question.TryAnswer(multiAnswers[0], multiAnswers[0]);
        var withWrongResult = question.TryAnswer(multiAnswers[0], multiAnswers[1], multiAnswers[2]);

        // Assert
        partialResult.Should()!.BeFalse();
        duplicateResult.Should()!.BeFalse();
        withWrongResult.Should()!.BeFalse();
        question.IsAnswered.Should()!.BeFalse();
    }
}
