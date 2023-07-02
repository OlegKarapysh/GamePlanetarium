using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;

namespace GamePlanetarium.Domain.GameSeeds;

public class LocalizedGameContent
{
    public GameLanguage Language { get; }
    public QuestionTextSeed QuestionTextSeed { get; }
    public QuestionImage[] QuestionImages { get; }

    public LocalizedGameContent(GameLanguage language, QuestionTextSeed questionTextSeed, QuestionImage[] questionImages)
    {
        ArgumentNullException.ThrowIfNull(questionTextSeed);
        ArgumentNullException.ThrowIfNull(questionImages);
        Language = language;
        QuestionTextSeed = questionTextSeed;
        QuestionImages = questionImages;
    }
}
