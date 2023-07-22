using System;
using System.Windows.Input;
using GamePlanetarium.ViewModels;

namespace GamePlanetarium.Commands;

public class ChangeLocalizationCommand : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    private readonly MainWindowViewModel _mainWindow;

    public ChangeLocalizationCommand(MainWindowViewModel mainWindow) => _mainWindow = mainWindow;

    public bool CanExecute(object? parameter) =>
        _mainWindow is { IsRestarting: false, Localization.SupportedLanguages.Count: > 1 };

    public void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
        {
            return;
        }

        var nextLanguage = _mainWindow.Localization.SwitchToNextLanguage();
        var localizedContent = _mainWindow.GameFactory.LocalizedContent[nextLanguage];
        _mainWindow.Game.CurrentLanguage = nextLanguage;
        _mainWindow.Game.ChangeQuestionsTextBySeed(localizedContent.QuestionTextSeed);

        var bitmapImages = _mainWindow.BitmapImagesByLanguage[nextLanguage];
        for (int i = 0; i < _mainWindow.QuestionImages.Count; i++)
        {
            _mainWindow.QuestionImages[i].ImageSource =
                _mainWindow.QuestionImages[i].IsEnabled
                    ? bitmapImages[i].BlackWhite
                    : bitmapImages[i].Colored;
        }
    }
}
