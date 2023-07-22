using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GamePlanetarium.Domain.Statistics;
using GamePlanetarium.ViewModels;

namespace GamePlanetarium.Commands;

public class RestartGameCommand : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    private readonly MainWindowViewModel _mainWindow;
    private bool _isExecuting;

    public RestartGameCommand(MainWindowViewModel mainWindow) => _mainWindow = mainWindow;

    public bool CanExecute(object? parameter) => !_isExecuting && !_mainWindow.IsRestarting;

    public void Execute(object? parameter)
    {
        if (_isExecuting || _mainWindow.IsRestarting || _mainWindow.Game.Questions.All(q => !q.IsAnswered))
        {
            return;
        }

        _isExecuting = true;
        _mainWindow.IsRestarting = true;
        CommandManager.InvalidateRequerySuggested();
        var progressBar = (ProgressBar)parameter!;
        var dispatcher = progressBar.Dispatcher;
        progressBar.Value = 0;
        progressBar.Visibility = Visibility.Visible;
        var currentLanguage = _mainWindow.Localization.CurrentLanguage;
        var statisticsToSave = _mainWindow.GameStatistics;
        var backgroundWorker = new BackgroundWorker { WorkerReportsProgress = true };
        backgroundWorker.DoWork += (sender, _) =>
        {
            var worker = (sender as BackgroundWorker)!;
            worker.ReportProgress(15);
            _mainWindow.SaveGameStatistics(statisticsToSave);
            worker.ReportProgress(50);

            var bitmapImages = _mainWindow.BitmapImagesByLanguage[currentLanguage];
            var newGame = _mainWindow.GameFactory.GetGame(currentLanguage);
            var newStatistics = new GameStatisticsDataCollector(newGame);
            dispatcher.Invoke(() =>
            {
                _mainWindow.Game = newGame;
                _mainWindow.GameStatistics = newStatistics;
                for (int i = 0; i < _mainWindow.QuestionImages.Count; i++)
                {
                    _mainWindow.QuestionImages[i].ImageSource = bitmapImages[i].BlackWhite;
                    _mainWindow.QuestionImages[i].IsEnabled = true;
                }
            });
            worker.ReportProgress(100);
        };
        backgroundWorker.ProgressChanged += (_, args) =>
        {
            dispatcher.BeginInvoke(() => progressBar.Value = args.ProgressPercentage);
        };
        backgroundWorker.RunWorkerCompleted += (_, _) =>
        {
            dispatcher.BeginInvoke(() =>
            {
                progressBar.Visibility = Visibility.Hidden;
                progressBar.Value = 0;
                _isExecuting = false;
                _mainWindow.IsRestarting = false;
                CommandManager.InvalidateRequerySuggested();
            });
        };
        backgroundWorker.RunWorkerAsync();
    }
}
