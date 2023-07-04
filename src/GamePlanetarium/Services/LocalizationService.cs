using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Resources;
using GamePlanetarium.Domain.Localization;

namespace GamePlanetarium.Services;

public class LocalizationService : INotifyPropertyChanged
{
    private const string ResourceBaseName = "GamePlanetarium.Resources.Strings";
    private readonly ResourceManager _resourceManager;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<GameLanguage>? LanguageChanged;

    public IReadOnlyList<GameLanguage> SupportedLanguages { get; }
    public GameLanguage CurrentLanguage { get; private set; }
    public CultureInfo CurrentCulture { get; private set; }

    public string this[string key] => _resourceManager.GetString(key, CurrentCulture) ?? key;

    public LocalizationService(GameLanguage initialLanguage = GameLanguage.Uk, IReadOnlyList<GameLanguage>? supportedLanguages = null)
    {
        _resourceManager = new ResourceManager(ResourceBaseName, typeof(LocalizationService).Assembly);
        SupportedLanguages = supportedLanguages ?? Enum.GetValues<GameLanguage>();
        CurrentLanguage = initialLanguage;
        CurrentCulture = CultureInfo.GetCultureInfo(initialLanguage.ToCode());
    }

    public void SetLanguage(GameLanguage language)
    {
        if (CurrentLanguage == language)
        {
            return;
        }

        CurrentLanguage = language;
        CurrentCulture = CultureInfo.GetCultureInfo(language.ToCode());
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentCulture)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        LanguageChanged?.Invoke(this, language);
    }

    public GameLanguage SwitchToNextLanguage()
    {
        var currentIndex = 0;
        for (int i = 0; i < SupportedLanguages.Count; i++)
        {
            if (SupportedLanguages[i] == CurrentLanguage)
            {
                currentIndex = i;
                break;
            }
        }

        var nextLanguage = SupportedLanguages[(currentIndex + 1) % SupportedLanguages.Count];
        SetLanguage(nextLanguage);
        return nextLanguage;
    }
}
