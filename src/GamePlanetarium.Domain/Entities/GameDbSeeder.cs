using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Entities;

public static class GameDbSeeder
{
    public static void EnsureSeeded(GameDb db, string? imagesBaseDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(db);

        db.Database.EnsureCreated();
        if (db.Questions.Any())
        {
            return;
        }

        var defaultFactory = GameFactory.CreateDefault(imagesBaseDirectory);
        var entities = CreateSeedEntities(defaultFactory.LocalizedContent, defaultFactory.CorrectAnswers);
        db.Questions.AddRange(entities);
        db.SaveChanges();
    }

    public static QuestionEntity[] CreateSeedEntities(
        IReadOnlyDictionary<GameLanguage, LocalizedGameContent> localizedContent,
        Answers[][] correctAnswers)
    {
        ArgumentNullException.ThrowIfNull(localizedContent);
        ArgumentNullException.ThrowIfNull(correctAnswers);

        var imageCache = new Dictionary<QuestionImage, QuestionImageEntity>();
        var questions = new QuestionEntity[GameObservable.QuestionsCount];

        for (int i = 0; i < GameObservable.QuestionsCount; i++)
        {
            var questionEntity = new QuestionEntity
            {
                QuestionNumber = i + 1
            };

            var answers = new AnswerEntity[Question.Question.AnswersCount];
            for (int j = 0; j < Question.Question.AnswersCount; j++)
            {
                var answerOrder = (Answers)j;
                answers[j] = new AnswerEntity
                {
                    AnswerOrder = j,
                    IsCorrect = correctAnswers[i].Contains(answerOrder),
                    Question = questionEntity
                };
                questionEntity.Answers.Add(answers[j]);
            }

            foreach (var (language, content) in localizedContent)
            {
                var languageCode = language.ToCode();
                var questionImage = content.QuestionImages[i];
                if (!imageCache.TryGetValue(questionImage, out var imageEntity))
                {
                    imageEntity = new QuestionImageEntity
                    {
                        ImageName = questionImage.ImageName,
                        HashCode = questionImage.GetHashCode(),
                        BlackWhiteImageSource = questionImage.BlackWhiteImageSource,
                        ColoredImageSource = questionImage.ColoredImageSource
                    };
                    imageCache[questionImage] = imageEntity;
                }

                questionEntity.Translations.Add(new QuestionTranslationEntity
                {
                    LanguageCode = languageCode,
                    QuestionText = content.QuestionTextSeed.Data[i].QuestionText,
                    Question = questionEntity,
                    QuestionImage = imageEntity
                });

                for (int j = 0; j < Question.Question.AnswersCount; j++)
                {
                    answers[j].Translations.Add(new AnswerTranslationEntity
                    {
                        LanguageCode = languageCode,
                        AnswerText = content.QuestionTextSeed.Data[i].AnswersText[j],
                        Answer = answers[j]
                    });
                }
            }

            questions[i] = questionEntity;
        }

        return questions;
    }
}
