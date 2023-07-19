using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Game;

public sealed class GameObservable : Game, IGameObservable
{
    public const int QuestionsCount = 15;
    public event EventHandler? GameEnded;
    public event EventHandler<AnsweredQuestionInfo>? TriedAnsweringQuestion;

    public GameLanguage CurrentLanguage { get; set; }

    public override bool IsGameEnded
    {
        get => _isGameEnded;
        protected set
        {
            _isGameEnded = value;
            if (value)
            {
                OnGameEnded();
            }
        }
    }

    private bool _isGameEnded;

    public GameObservable(IQuestion[] questions, GameLanguage initialLanguage = GameLanguage.Uk)
        : base(questions)
    {
        if (questions.Length != QuestionsCount)
        {
            throw new ArgumentException(
                $"Number of questions in game must be equal to {QuestionsCount}!", nameof(questions));
        }

        CurrentLanguage = initialLanguage;
    }

    protected override void OnQuestionAttempted(byte questionNumber, Answer.Answer[] selectedAnswers, bool isCorrect)
    {
        OnQuestionAnswered(questionNumber, selectedAnswers[0], isCorrect);
    }

    private void OnGameEnded() => GameEnded?.Invoke(this, EventArgs.Empty);

    private void OnQuestionAnswered(byte questionNumber, Answer.Answer answer, bool isCorrect)
    {
        TriedAnsweringQuestion?.Invoke(this, new AnsweredQuestionInfo
        {
            QuestionNumber = questionNumber,
            FirstAnswer = answer,
            IsAnsweredCorrectly = isCorrect,
            LanguageCode = CurrentLanguage.ToCode()
        });
    }
}
