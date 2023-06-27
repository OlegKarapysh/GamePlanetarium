using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows;
using AutoMapper;
using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Entities;
using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Entities.Statistics;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Mappings;
using GamePlanetarium.Domain.Question;
using GamePlanetarium.Domain.Statistics;
using GamePlanetarium.ViewModels;
using Microsoft.EntityFrameworkCore;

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
        var (gameFactoryUkr, gameFactoryEng) = TryLoadFactoriesFromDb() ?? CreateFallbackFactories();
        _mainWindowViewModel = new MainWindowViewModel(
            gameFactoryUkr, gameFactoryEng, _mapper, TrySaveGameStatistics);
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

    private Mapper CreateConfiguredMapper()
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

    private (IGameFactory Ukr, IGameFactory Eng)? TryLoadFactoriesFromDb()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return null;
        }

        try
        {
            using var db = new GameDb(_connectionString);
            GameDbSeeder.EnsureSeeded(db, _mapper!);
            var (questionTextSeedUkr, questionImagesUkr, correctAnswersUkr) = GetGameSeedsFromDb(
                db, q => q.QuestionNumber <= GameObservable.QuestionsCount && q.IsUkr);
            var (questionTextSeedEng, questionImagesEng, correctAnswersEng) = GetGameSeedsFromDb(
                db, q => q.QuestionNumber <= GameObservable.QuestionsCount && !q.IsUkr);
            if (questionTextSeedUkr.Data.Length != GameObservable.QuestionsCount ||
                questionTextSeedEng.Data.Length != GameObservable.QuestionsCount)
            {
                return null;
            }

            return (
                new GameFactory(questionTextSeedUkr, questionImagesUkr, correctAnswersUkr),
                new GameFactory(questionTextSeedEng, questionImagesEng, correctAnswersEng)
            );
        }
        catch
        {
            return null;
        }
    }

    private static (IGameFactory Ukr, IGameFactory Eng) CreateFallbackFactories()
    {
        var correctAnswers = QuestionsSeed.DefaultCorrectAnswers;
        var gameFactoryUkr = new GameFactory(
            new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText),
            new ImageSeedUkr().QuestionImages,
            correctAnswers);
        var gameFactoryEng = new GameFactory(
            new QuestionTextSeed(new QuestionsSeedEng().QuestionsText),
            new ImageSeedEng().QuestionImages,
            correctAnswers);
        return (gameFactoryUkr, gameFactoryEng);
    }

    private (QuestionTextSeed, QuestionImage[], Answers[][]) GetGameSeedsFromDb(
        GameDb db, Func<QuestionEntity, bool> gameQuestionsPredicate)
    {
        var game = new GameObservable(db.Questions
                                        .Include(q => q.Answers).Include(q => q.QuestionImage)
                                        .Where(gameQuestionsPredicate)
                                        .OrderBy(q => q.QuestionNumber)
                                        .ToArray()
                                        .Select(q => _mapper!.Map<SingleAnswerQuestion>(q)).ToArray());
        return (game.GetQuestionTextSeed(), game.GetQuestionImages(), game.GetAllCorrectAnswers());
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
