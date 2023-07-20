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

    public static GameLanguage ParseCode(string? code)
    {
        var normalized = code?.Trim().ToLowerInvariant();
        if (normalized == "en" ||
            (normalized is not null && (normalized.StartsWith("en-") || normalized.StartsWith("en_"))))
        {
            return GameLanguage.En;
        }

        return GameLanguage.Uk;
    }
}
