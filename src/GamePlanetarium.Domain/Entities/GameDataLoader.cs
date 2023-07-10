using AutoMapper;
using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Mappings;
using GamePlanetarium.Domain.Question;
using Microsoft.EntityFrameworkCore;

namespace GamePlanetarium.Domain.Entities;

public static class GameDataLoader
{
    public static GameFactory? LoadFromDb(GameDb db, IMapper mapper)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(mapper);

        var entities = db.Questions
                         .Include(q => q.Answers).ThenInclude(a => a.Translations)
                         .Include(q => q.Translations).ThenInclude(t => t.QuestionImage)
                         .Where(q => q.QuestionNumber <= GameObservable.QuestionsCount)
                         .OrderBy(q => q.QuestionNumber)
                         .ToArray();

        return LoadFromEntities(entities, mapper);
    }

    public static GameFactory? LoadFromEntities(IEnumerable<QuestionEntity> entities, IMapper mapper)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(mapper);

        var orderedEntities = entities
            .OrderBy(q => q.QuestionNumber)
            .Take(GameObservable.QuestionsCount)
            .ToArray();

        if (orderedEntities.Length != GameObservable.QuestionsCount)
        {
            return null;
        }

        var localizedContent = new Dictionary<GameLanguage, LocalizedGameContent>();
        Answer.Answers[][]? correctAnswers = null;

        foreach (var language in Enum.GetValues<GameLanguage>())
        {
            var languageCode = language.ToCode();
            var questions = orderedEntities
                .Select(q => mapper.Map<SingleAnswerQuestion>(
                    q, opt => opt.Items[AnswerProfile.LanguageCodeContextKey] = languageCode))
                .ToArray();
            var game = new GameObservable(questions, language);
            localizedContent[language] = new LocalizedGameContent(
                language, game.GetQuestionTextSeed(), game.GetQuestionImages());
            correctAnswers ??= game.GetAllCorrectAnswers();
        }

        return new GameFactory(localizedContent, correctAnswers!);
    }
}
