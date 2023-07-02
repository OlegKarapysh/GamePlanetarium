using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;

namespace GamePlanetarium.Domain.Game;

public abstract class QuestionsSeed
{
    public static Answers[][] DefaultCorrectAnswers => new[]
    {
        new[] { Answers.Second },
        new[] { Answers.First },
        new[] { Answers.Third },
        new[] { Answers.First },
        new[] { Answers.Third },
        new[] { Answers.Second },
        new[] { Answers.Third },
        new[] { Answers.First },
        new[] { Answers.Second },
        new[] { Answers.Third },
        new[] { Answers.Third },
        new[] { Answers.First, Answers.Second, Answers.Third },
        new[] { Answers.First },
        new[] { Answers.Second },
        new[] { Answers.Second }
    };

    public static QuestionsSeed ForLanguage(GameLanguage language) => language switch
    {
        GameLanguage.Uk => new QuestionsSeedUkr(),
        GameLanguage.En => new QuestionsSeedEng(),
        _ => throw new ArgumentOutOfRangeException(nameof(language))
    };

    public abstract QuestionTextData[] QuestionsText { get; }
}
