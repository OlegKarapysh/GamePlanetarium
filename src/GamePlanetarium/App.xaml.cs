using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows;
using AutoMapper;
using GamePlanetarium.Domain.Entities;
using GamePlanetarium.Domain.Entities.Statistics;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Mappings;
using GamePlanetarium.Domain.Statistics;
using GamePlanetarium.Services;
using GamePlanetarium.ViewModels;

namespace GamePlanetarium;

public partial class App
{
    private const string SettingsFileName = "appsettings.json";
    private Mutex? _appMutex;
    private bool _ownsMutex;
    private string? _connectionString;
    private Mapper? _mapper;
    private MainWindowViewModel? _mainWindowViewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        _appMutex = new Mutex(true, "CheckYourKnowledgeGame", out _ownsMutex);
        if (!_ownsMutex)
        {
            Shutdown();
            return;
        }

        _connectionString = LoadConnectionString();
        _mapper = CreateConfiguredMapper();
        var gameFactory = TryLoadFactoryFromDb() ?? GameFactory.CreateDefault();
        var supportedLanguages = gameFactory.LocalizedContent.Keys.ToArray();
        var initialLanguage = supportedLanguages.Contains(GameLanguage.Uk)
            ? GameLanguage.Uk
            : supportedLanguages[0];
        var localization = new LocalizationService(initialLanguage, supportedLanguages);

        _mainWindowViewModel = new MainWindowViewModel(
            gameFactory, localization, _mapper, TrySaveGameStatistics);
        MainWindow = new MainWindow(_mainWindowViewModel);
        MainWindow.Show();

        base.OnStartup(e);
    }

    private static string? LoadConnectionString()
    {
        var settingsPath = Path.Combine(AppContext.BaseDirectory, SettingsFileName);
        if (!File.Exists(settingsPath))
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(settingsPath);
            using var document = JsonDocument.Parse(stream);
            if (document.RootElement.TryGetProperty("ConnectionStrings", out var connectionStrings) &&
                connectionStrings.TryGetProperty("DefaultConnection", out var defaultConnection))
            {
                return defaultConnection.GetString();
            }
        }
        catch
        {
            return null;
        }

        return null;
    }

    private static Mapper CreateConfiguredMapper()
    {
        return new Mapper(new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<QuestionStatisticsProfile>();
            cfg.AddProfile<GameStatisticsProfile>();
            cfg.AddProfile<QuestionImageProfile>();
            cfg.AddProfile<AnswerProfile>();
            cfg.AddProfile<QuestionProfile>();
        }));
    }

    private IGameFactory? TryLoadFactoryFromDb()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return null;
        }

        try
        {
            using var db = new GameDb(_connectionString);
            GameDbSeeder.EnsureSeeded(db);
            return GameDataLoader.LoadFromDb(db, _mapper!);
        }
        catch
        {
            return null;
        }
    }

    private void TrySaveGameStatistics(GameStatisticsDataCollector statistics)
    {
        if (string.IsNullOrWhiteSpace(_connectionString) || _mapper is null)
        {
            return;
        }

        try
        {
            using var db = new GameDb(_connectionString);
            db.GameStatistics.Add(_mapper.Map<GameStatisticsDataEntity>(statistics)!);
            db.SaveChanges();
        }
        catch
        {
        }
    }

    private void App_OnExit(object sender, ExitEventArgs e)
    {
        if (_mainWindowViewModel is not null && _mainWindowViewModel.Game.Questions.Any(q => q.IsAnswered))
        {
            _mainWindowViewModel.SaveGameStatistics();
        }

        if (_ownsMutex)
        {
            _appMutex?.ReleaseMutex();
        }
        _appMutex?.Dispose();
    }
}
