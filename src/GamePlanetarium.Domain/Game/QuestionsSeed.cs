using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.GameSeeds;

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

    public abstract QuestionTextData[] QuestionsText { get; }
}