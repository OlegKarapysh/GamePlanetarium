using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Localization;

namespace GamePlanetarium.WebUI.Models;

public class QuestionsListViewModel
{
    public required GameLanguage CurrentLanguage { get; init; }
    public required GameLanguage[] AvailableLanguages { get; init; }
    public required QuestionEntity[] Questions { get; init; }
}
