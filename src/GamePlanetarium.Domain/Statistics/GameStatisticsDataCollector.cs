using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Statistics;

public class GameStatisticsDataCollector
{
    private readonly HashSet<byte> _answeredQuestions = new();

    public bool IsGameEnded { get; private set; }
    public Dictionary<byte, QuestionStatisticsData> QuestionsStatistics { get; } = new();
    public byte QuestionsAnsweredCount => (byte)_answeredQuestions.Count;
    public DateOnly DateStamp { get; }

    public GameStatisticsDataCollector(IGameObservable game, DateOnly? dateStamp = null)
    {
        ArgumentNullException.ThrowIfNull(game);

        DateStamp = dateStamp ?? DateOnly.FromDateTime(DateTime.Today);
        game.GameEnded += OnGameEnded;
        game.TriedAnsweringQuestion += OnQuestionAnswered;
    }

    private void OnQuestionAnswered(object? sender, AnsweredQuestionInfo info)
    {
        byte questionNumber = info.QuestionNumber;
        if (!QuestionsStatistics.ContainsKey(questionNumber))
        {
            QuestionsStatistics.Add(questionNumber, new QuestionStatisticsData
            {
                QuestionNumber = (byte)(questionNumber + 1),
                LanguageCode = info.LanguageCode,
                FirstAnswerText = info.FirstAnswer.Text,
                QuestionOrder = (byte)(QuestionsStatistics.Count + 1)
            });
        }
        if (!_answeredQuestions.Contains(questionNumber))
        {
            QuestionsStatistics[questionNumber].UpdateIncorrectAnswersCount(info.IsAnsweredCorrectly);
            if (info.IsAnsweredCorrectly)
            {
                _answeredQuestions.Add(questionNumber);
            }
        }
    }

    private void OnGameEnded(object? sender, EventArgs e) => IsGameEnded = true;
}
