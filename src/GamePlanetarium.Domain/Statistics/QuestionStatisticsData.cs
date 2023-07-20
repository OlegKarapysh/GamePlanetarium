using GamePlanetarium.Domain.Localization;

namespace GamePlanetarium.Domain.Statistics;

public class QuestionStatisticsData
{
    public byte QuestionNumber { get; init; }
    public string LanguageCode { get; init; } = GameLanguage.Uk.ToCode();
    public required string FirstAnswerText { get; init; }
    public required byte QuestionOrder { get; init; }
    public byte IncorrectAnswersCount { get; private set; }

    public void UpdateIncorrectAnswersCount(bool isAnswerCorrect)
    {
        if (!isAnswerCorrect && IncorrectAnswersCount < byte.MaxValue)
        {
            IncorrectAnswersCount++;
        }
    }
}
