using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using AutoMapper;
using GamePlanetarium.Commands;
using GamePlanetarium.Components;
using GamePlanetarium.Converters;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;
using GamePlanetarium.Domain.Statistics;
using GamePlanetarium.Services;

namespace GamePlanetarium.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    public GameObservable Game { get; set; }
    public GameStatisticsDataCollector GameStatistics { get; set; }
    public IGameFactory GameFactory { get; }
    public LocalizationService Localization { get; }
    public Mapper Mapper { get; }
    public IReadOnlyDictionary<GameLanguage, List<(BitmapImage BlackWhite, BitmapImage Colored)>> BitmapImagesByLanguage { get; }
    public List<(BitmapImage BlackWhite, BitmapImage Colored)> CurrentBitmapImages =>
        BitmapImagesByLanguage[Localization.CurrentLanguage];
    public ICommand ShowQuestionImageCommand { get; }
    public ICommand RestartGameCommand { get; }
    public ICommand ChangeLocalizationCommand { get; }
    public ObservableCollection<QuestionImageViewModel> QuestionImages { get; }
    public bool IsRestarting { get; internal set; }

    private readonly QuestionImageViewModel.QuestionImagePosition[] _questionImagePositions;
    private readonly Action<GameStatisticsDataCollector>? _saveGameStatistics;
    private readonly object _saveLock = new();
    private GameStatisticsDataCollector? _lastSavedStatistics;

    public MainWindowViewModel(
        IGameFactory gameFactory,
        LocalizationService localization,
        Mapper mapper,
        Action<GameStatisticsDataCollector>? saveGameStatistics = null)
    {
        GameFactory = gameFactory;
        Localization = localization;
        GameFactory.OnGameEnded = (_, _) =>
        {
            if (Application.Current is not null)
            {
                Application.Current.Dispatcher.BeginInvoke(ShowVictoryWindow);
            }
            else
            {
                ShowVictoryWindow();
            }
        };
        Mapper = mapper;
        _saveGameStatistics = saveGameStatistics;
        Game = gameFactory.GetGame(localization.CurrentLanguage);
        GameStatistics = new GameStatisticsDataCollector(Game);
        _questionImagePositions = new QuestionImageViewModel.QuestionImagePosition[]
        {
            new(5, 530, 11),
            new(0, 850, -5),
            new(10, 1150, 21),
            new(15, 1480, 25),
            new(230, 360, -29),
            new(230, 650, -15, 330),
            new(320, 1020, -2),
            new(305, 1270, -15),
            new(330, 1530, 12),
            new(590, 1420, 12),
            new(580, 1150, 3),
            new(580, 900, -4),
            new(580, 600, 15),
            new(550, 320, -9),
            new(470, 40, 18)
        };
        BitmapImagesByLanguage = gameFactory.LocalizedContent.ToDictionary(
            kvp => kvp.Key,
            kvp => InitBitmapImages(kvp.Value.QuestionImages));
        QuestionImages = InitQuestionImageViewModels(
            CurrentBitmapImages.Select(i => i.BlackWhite).ToArray(), _questionImagePositions);

        ShowQuestionImageCommand = new ShowQuestionWindowCommand(this);
        RestartGameCommand = new RestartGameCommand(this);
        ChangeLocalizationCommand = new ChangeLocalizationCommand(this);
    }

    public void SaveGameStatistics(GameStatisticsDataCollector? statistics = null)
    {
        var target = statistics ?? GameStatistics;
        lock (_saveLock)
        {
            if (ReferenceEquals(_lastSavedStatistics, target))
            {
                return;
            }

            _lastSavedStatistics = target;
        }

        _saveGameStatistics?.Invoke(target);
    }

    private static List<(BitmapImage BlackWhite, BitmapImage Colored)> InitBitmapImages(QuestionImage[] imageSeed)
    {
        var result = new List<(BitmapImage BlackWhite, BitmapImage Colored)>();
        foreach (var questionImage in imageSeed)
        {
            var blackWhiteImage =
                BitmapImageConverter.ConvertBytesToImage(questionImage.BlackWhiteImageSource);
            var coloredImage =
                BitmapImageConverter.ConvertBytesToImage(questionImage.ColoredImageSource);
            result.Add((blackWhiteImage, coloredImage));
        }

        return result;
    }

    private static ObservableCollection<QuestionImageViewModel> InitQuestionImageViewModels(
        BitmapImage[] images, QuestionImageViewModel.QuestionImagePosition[] positions)
    {
        var result = new ObservableCollection<QuestionImageViewModel>();
        for (int i = 0; i < images.Length; i++)
        {
            result.Add(new QuestionImageViewModel((byte)i, images[i], positions[i]));
        }

        return result;
    }

    private void ShowVictoryWindow() => new InfoWindow(new InfoWindowViewModel(
        InfoWindowViewModel.MessageType.GameVictory, Localization)).ShowDialog();
}
