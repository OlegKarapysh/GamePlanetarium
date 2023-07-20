using AutoMapper;
using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Localization;

namespace GamePlanetarium.Domain.Mappings;

public class AnswerProfile : Profile
{
    public const string LanguageCodeContextKey = "LanguageCode";

    public AnswerProfile()
    {
        CreateMap<Answer.Answer, AnswerEntity>()!
            .ForMember(d => d.IsCorrect, s => s.MapFrom(f => f.IsCorrect))!
            .ForMember(d => d.AnswerOrder, s => s.MapFrom(f => (int)f.Number))!
            .ForMember(d => d.Translations, s => s.MapFrom((src, _, _, ctx) => new List<AnswerTranslationEntity>
            {
                new()
                {
                    LanguageCode = ResolveLanguageCode(ctx),
                    AnswerText = src.Text
                }
            }));

        CreateMap<AnswerEntity, Answer.Answer>()!
            .ForMember(d => d.IsCorrect, s => s.MapFrom(f => f.IsCorrect))!
            .ForMember(d => d.Number, s => s.MapFrom(f => (Answers)f.AnswerOrder))!
            .ForMember(d => d.Text, s => s.MapFrom((src, _, _, ctx) =>
            {
                var languageCode = ResolveLanguageCode(ctx);
                var translation = src.Translations.FirstOrDefault(
                                      t => string.Equals(t.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase))
                                  ?? src.Translations.First();
                return translation.AnswerText;
            }));
    }

    private static string ResolveLanguageCode(ResolutionContext context)
    {
        if (context.TryGetItems(out var items) &&
            items.TryGetValue(LanguageCodeContextKey, out var value) &&
            value is string languageCode &&
            !string.IsNullOrWhiteSpace(languageCode))
        {
            return languageCode;
        }

        return GameLanguage.Uk.ToCode();
    }
}
