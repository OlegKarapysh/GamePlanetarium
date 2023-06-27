using AutoMapper;
using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Entities;

public static class GameDbSeeder
{
    public static void EnsureSeeded(GameDb db, IMapper mapper, string? imagesBaseDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(mapper);

        db.Database.EnsureCreated();
        if (db.Questions.Any())
        {
            return;
        }

        var correctAnswers = QuestionsSeed.DefaultCorrectAnswers;
        var factoryUkr = new GameFactory(
            new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText),
            new ImageSeedUkr(imagesBaseDirectory).QuestionImages,
            correctAnswers);
        var factoryEng = new GameFactory(
            new QuestionTextSeed(new QuestionsSeedEng().QuestionsText),
            new ImageSeedEng(imagesBaseDirectory).QuestionImages,
            correctAnswers);

        SeedQuestions(db, mapper, factoryUkr.GetGameBySeed().Questions, isUkr: true);
        SeedQuestions(db, mapper, factoryEng.GetGameBySeed().Questions, isUkr: false);
        db.SaveChanges();
    }

    private static void SeedQuestions(GameDb db, IMapper mapper, IQuestion[] questions, bool isUkr)
    {
        for (int i = 0; i < questions.Length; i++)
        {
            var questionEntity = mapper.Map<QuestionEntity>((SingleAnswerQuestion)questions[i]);
            questionEntity.QuestionNumber = i + 1;
            questionEntity.IsUkr = isUkr;
            db.Questions.Add(questionEntity);
        }
    }
}
