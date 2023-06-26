using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using GamePlanetarium.Domain.GameSeeds;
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
    private bool _isExecuting;

    public ChangeLocalizationCommand(MainWindowViewModel mainWindow) => _mainWindow = mainWindow;

    public bool CanExecute(object? parameter) => !_isExecuting;

    public void Execute(object? parameter)
    {
        if (_isExecuting)
        {
            return;
        }

        _isExecuting = true;
        CommandManager.InvalidateRequerySuggested();
        var progressBar = (ProgressBar)parameter!;
        var dispatcher = progressBar.Dispatcher;
        progressBar.Value = 0;
        progressBar.Visibility = Visibility.Visible;
        var backgroundWorker = new BackgroundWorker { WorkerReportsProgress = true };
        backgroundWorker.DoWork += (sender, _) =>
        {
            var currentProgressPercentage = 0;
            var progressStep = (int)Math.Ceiling(100m / _mainWindow.QuestionImages.Count);
            var worker = (sender as BackgroundWorker)!;
            worker.ReportProgress(currentProgressPercentage);

            QuestionTextSeed questionsSeed;
            List<(BitmapImage BlackWhite, BitmapImage Colored)> bitmapImages;
            if (_mainWindow.IsUkrLocalization)
            {
                questionsSeed = _mainWindow.GameFactoryEng.QuestionTextSeed;
                bitmapImages = _mainWindow.BitmapImagesEng;
            }
            else
            {
                questionsSeed = _mainWindow.GameFactoryUkr.QuestionTextSeed;
                bitmapImages = _mainWindow.BitmapImagesUkr;
            }
            _mainWindow.Game.ChangeQuestionsTextBySeed(questionsSeed);
            dispatcher.Invoke(_mainWindow.ChangeLocal);
            for (int i = 0; i < _mainWindow.QuestionImages.Count; i++)
            {
                var index = i;
                dispatcher.Invoke(() =>
                {
                    _mainWindow.QuestionImages[index].ImageSource =
                        _mainWindow.QuestionImages[index].IsEnabled
                            ? bitmapImages[index].BlackWhite
                            : bitmapImages[index].Colored;
                });
                worker.ReportProgress(Math.Min(100, currentProgressPercentage += progressStep));
                Thread.Sleep(1);
            }
        };
        backgroundWorker.ProgressChanged += (_, args) =>
        {
            progressBar.Value = args.ProgressPercentage;
        };
        backgroundWorker.RunWorkerCompleted += (_, _) =>
        {
            progressBar.Visibility = Visibility.Hidden;
            progressBar.Value = 0;
            _isExecuting = false;
            CommandManager.InvalidateRequerySuggested();
        };
        backgroundWorker.RunWorkerAsync();
    }
}
