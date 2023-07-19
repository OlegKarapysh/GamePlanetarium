using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Game;

public class Game
{
    public virtual bool IsGameEnded { get; protected set; }
    public IQuestion[] Questions { get; }
        
    public Game(IQuestion[] questions)
    {
        ArgumentNullException.ThrowIfNull(questions);
        if (questions.Length == 0 || questions.Any(q => q is null))
        {
            throw new ArgumentException("Questions cannot be empty or contain null elements!", nameof(questions));
        }

        Questions = questions;
    }

    public virtual bool TryAnswerQuestion(byte questionNumber, params Answers[] answerNumbers)
    {
        ArgumentNullException.ThrowIfNull(answerNumbers);
        if (questionNumber >= Questions.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(questionNumber));
        }
        if (answerNumbers.Length == 0)
        {
            throw new ArgumentException("At least one answer must be provided!", nameof(answerNumbers));
        }
        if (IsGameEnded)
        {
            throw new InvalidOperationException("Cannot answer the question when the game has ended!");
        }

        var question = Questions[questionNumber];
        var selectedAnswers = new Answer.Answer[answerNumbers.Length];
        for (int i = 0; i < answerNumbers.Length; i++)
        {
            var answerIndex = (int)answerNumbers[i];
            if (answerIndex < 0 || answerIndex >= question.Answers.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(answerNumbers));
            }
            selectedAnswers[i] = question.Answers[answerIndex];
        }

        var isAnswerCorrect = question.TryAnswer(selectedAnswers);
        OnQuestionAttempted(questionNumber, selectedAnswers, isAnswerCorrect);
        if (isAnswerCorrect)
        {
            IsGameEnded = Questions.All(q => q.IsAnswered);
        }

        return isAnswerCorrect;
    }

    protected virtual void OnQuestionAttempted(byte questionNumber, Answer.Answer[] selectedAnswers, bool isCorrect)
    {
    }

    public QuestionTextSeed GetQuestionTextSeed()
    {
        return new QuestionTextSeed(
            Questions
                .Select(q => new QuestionTextData(
                    q.Text, q.Answers.Select(a => a.Text).ToArray())).ToArray());
    }

    public Answers[] GetCorrectAnswers()
    {
        return Questions
            .Select(q => q.Answers.First(a => a.IsCorrect).Number)
            .ToArray();
    }

    public Answers[][] GetAllCorrectAnswers()
    {
        return Questions
            .Select(q => q.Answers.Where(a => a.IsCorrect).Select(a => a.Number).ToArray())
            .ToArray();
    }

    public QuestionImage[] GetQuestionImages() => Questions.Select(q => q.QuestionImage).ToArray();

    public void ChangeQuestionsTextBySeed(QuestionTextSeed seed)
    {
        ArgumentNullException.ThrowIfNull(seed);
            
        var questionsToChange = Math.Min(seed.Data.Length, Questions.Length);
        for (int i = 0; i < questionsToChange; i++)
        {
            Questions[i].Text = seed.Data[i].QuestionText;
            var answersToChange = Math.Min(seed.Data[i].AnswersText.Length,
                Questions[i].Answers.Length);
            for (int j = 0; j < answersToChange; j++)
            {
                Questions[i].Answers[j].Text = seed.Data[i].AnswersText[j];
            }
        }
    }
}