namespace GamePlanetarium.Domain.Localization;

public enum GameLanguage
{
    Uk = 0,
    En = 1
}

public static class GameLanguageExtensions
{
    public static string ToCode(this GameLanguage language) => language switch
    {
        GameLanguage.Uk => "uk",
        GameLanguage.En => "en",
        _ => throw new ArgumentOutOfRangeException(nameof(language))
    };

    public static string ToDisplayName(this GameLanguage language) => language switch
    {
        GameLanguage.Uk => "Українська",
        GameLanguage.En => "English",
        _ => throw new ArgumentOutOfRangeException(nameof(language))
    };

    public static GameLanguage ParseCode(string? code) => code?.Trim().ToLowerInvariant() switch
    {
        "en" or "en-us" or "en-gb" => GameLanguage.En,
        _ => GameLanguage.Uk
    };
}
