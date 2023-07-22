using System;
using System.Windows.Input;
using GamePlanetarium.Components;
using GamePlanetarium.ViewModels;

namespace GamePlanetarium.Commands;

public class ShowQuestionWindowCommand : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    private readonly MainWindowViewModel _mainWindow;

    public ShowQuestionWindowCommand(MainWindowViewModel mainWindow) => _mainWindow = mainWindow;

    public bool CanExecute(object? parameter) =>
        !_mainWindow.IsRestarting &&
        parameter is byte imageNumber &&
        imageNumber < _mainWindow.Game.Questions.Length &&
        !_mainWindow.Game.Questions[imageNumber].IsAnswered;

    public void Execute(object? parameter)
    {
        if (parameter is not byte imageNumber || !CanExecute(imageNumber))
        {
            return;
        }

        new QuestionWindow(_mainWindow.Game, imageNumber, _mainWindow.Localization).ShowDialog();
        if (!_mainWindow.Game.Questions[imageNumber].IsAnswered)
        {
            return;
        }

        _mainWindow.QuestionImages[imageNumber].ImageSource = _mainWindow.CurrentBitmapImages[imageNumber].Colored;
        _mainWindow.QuestionImages[imageNumber].IsEnabled = false;
        CommandManager.InvalidateRequerySuggested();
    }
}
