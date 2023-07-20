using AutoMapper;
using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.Mappings;

public class QuestionProfile : Profile
{
    public QuestionProfile()
    {
        CreateMap<Question.Question, QuestionEntity>()!
            .ForMember(d => d.Answers, s => s.MapFrom(f => f.Answers))!
            .ForMember(d => d.Translations, s => s.MapFrom((src, _, _, ctx) => new List<QuestionTranslationEntity>
            {
                new()
                {
                    LanguageCode = ResolveLanguageCode(ctx),
                    QuestionText = src.Text,
                    QuestionImage = ctx.Mapper.Map<QuestionImageEntity>(src.QuestionImage)
                }
            }));

        CreateMap<QuestionEntity, SingleAnswerQuestion>()!
            .ForMember(d => d.Text, s => s.MapFrom((src, _, _, ctx) => ResolveTranslation(src, ctx).QuestionText))!
            .ForMember(d => d.Answers, s => s.MapFrom(f => f.Answers.OrderBy(a => a.AnswerOrder).ToArray()))!
            .ForMember(d => d.QuestionImage, s => s.MapFrom((src, _, _, ctx) => ResolveTranslation(src, ctx).QuestionImage));
    }

    private static QuestionTranslationEntity ResolveTranslation(QuestionEntity source, ResolutionContext context)
    {
        var languageCode = ResolveLanguageCode(context);
        return source.Translations.FirstOrDefault(
                   t => string.Equals(t.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase))
               ?? source.Translations.First();
    }

    private static string ResolveLanguageCode(ResolutionContext context)
    {
        if (context.TryGetItems(out var items) &&
            items.TryGetValue(AnswerProfile.LanguageCodeContextKey, out var value) &&
            value is string languageCode &&
            !string.IsNullOrWhiteSpace(languageCode))
        {
            return languageCode;
        }

        return GameLanguage.Uk.ToCode();
    }
}
