using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Game;

public class GameFactory : IGameFactory
{
    public IReadOnlyDictionary<GameLanguage, LocalizedGameContent> LocalizedContent { get; }
    public Answers[][] CorrectAnswers { get; }
    public EventHandler? OnGameEnded { get; set; }

    public GameFactory(
        QuestionTextSeed questionTextSeed,
        QuestionImage[] questionImages,
        Answers[] correctAnswers,
        GameLanguage language = GameLanguage.Uk)
        : this(
            new Dictionary<GameLanguage, LocalizedGameContent>
            {
                [language] = new(language, questionTextSeed, questionImages)
            },
            correctAnswers.Select(a => new[] { a }).ToArray())
    {
    }

    public GameFactory(
        QuestionTextSeed questionTextSeed,
        QuestionImage[] questionImages,
        Answers[][] correctAnswers,
        GameLanguage language = GameLanguage.Uk)
        : this(
            new Dictionary<GameLanguage, LocalizedGameContent>
            {
                [language] = new(language, questionTextSeed, questionImages)
            },
            correctAnswers)
    {
    }

    public GameFactory(
        IReadOnlyDictionary<GameLanguage, LocalizedGameContent> localizedContent,
        Answers[][] correctAnswers)
    {
        ArgumentNullException.ThrowIfNull(localizedContent);
        ArgumentNullException.ThrowIfNull(correctAnswers);

        if (localizedContent.Count == 0 ||
            correctAnswers.Length != GameObservable.QuestionsCount ||
            correctAnswers.Any(a => a.Length == 0))
        {
            throw new ArgumentException("Number of seed data must correspond to QuestionsCount of game!");
        }

        foreach (var (language, content) in localizedContent)
        {
            if (content is null ||
                content.Language != language ||
                content.QuestionTextSeed.Data is null ||
                content.QuestionTextSeed.Data.Length != GameObservable.QuestionsCount ||
                content.QuestionImages.Length != GameObservable.QuestionsCount ||
                content.QuestionImages.Any(img => img is null) ||
                content.QuestionTextSeed.Data.Any(d =>
                    d?.AnswersText is null ||
                    d.AnswersText.Length != Question.Question.AnswersCount))
            {
                throw new ArgumentException("Number of seed data must correspond to QuestionsCount of game!");
            }
        }

        LocalizedContent = localizedContent;
        CorrectAnswers = correctAnswers;
    }

    public static GameFactory CreateDefault(string? imagesBaseDirectory = null)
    {
        var localizedContent = new Dictionary<GameLanguage, LocalizedGameContent>();
        foreach (var language in Enum.GetValues<GameLanguage>())
        {
            var textSeed = new QuestionTextSeed(QuestionsSeed.ForLanguage(language).QuestionsText);
            var images = ImageSeed.ForLanguage(language, imagesBaseDirectory).QuestionImages;
            localizedContent[language] = new LocalizedGameContent(language, textSeed, images);
        }

        return new GameFactory(localizedContent, QuestionsSeed.DefaultCorrectAnswers);
    }

    public GameObservable GetGameBySeed()
    {
        var defaultLanguage = LocalizedContent.ContainsKey(GameLanguage.Uk)
            ? GameLanguage.Uk
            : LocalizedContent.Keys.First();
        return GetGame(defaultLanguage);
    }

    public GameObservable GetGame(GameLanguage language)
    {
        if (!LocalizedContent.TryGetValue(language, out var content))
        {
            throw new ArgumentException($"Language '{language}' is not configured in factory!", nameof(language));
        }

        var questions = new IQuestion[GameObservable.QuestionsCount];
        for (int i = 0; i < GameObservable.QuestionsCount; i++)
        {
            questions[i] = new SingleAnswerQuestion(content.QuestionTextSeed.Data[i].QuestionText,
                new Answer.Answer[]
                {
                    new(content.QuestionTextSeed.Data[i].AnswersText[0], Answers.First,
                        CorrectAnswers[i].Contains(Answers.First)),
                    new(content.QuestionTextSeed.Data[i].AnswersText[1], Answers.Second,
                        CorrectAnswers[i].Contains(Answers.Second)),
                    new(content.QuestionTextSeed.Data[i].AnswersText[2], Answers.Third,
                        CorrectAnswers[i].Contains(Answers.Third)),
                }, content.QuestionImages[i]);
        }

        var game = new GameObservable(questions, language);
        if (OnGameEnded is not null)
        {
            game.GameEnded += OnGameEnded;
        }
        return game;
    }
}
