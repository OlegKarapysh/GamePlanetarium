using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;

namespace GamePlanetarium.Domain.Game;

public interface IGameFactory
{
    IReadOnlyDictionary<GameLanguage, LocalizedGameContent> LocalizedContent { get; }
    Answers[][] CorrectAnswers { get; }
    EventHandler? OnGameEnded { get; set; }

    GameObservable GetGame(GameLanguage language);
    GameObservable GetGameBySeed();
}
