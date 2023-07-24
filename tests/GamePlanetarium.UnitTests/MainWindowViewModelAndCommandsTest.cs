using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AutoMapper;
using GamePlanetarium.Domain.Game;
using GamePlanetarium.Domain.GameSeeds;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Mappings;
using GamePlanetarium.Domain.Question;
using GamePlanetarium.Domain.Statistics;
using GamePlanetarium.Services;
using GamePlanetarium.ViewModels;

namespace GamePlanetarium.UnitTests;

public class MainWindowViewModelAndCommandsTest
{
    private static byte[] CreateValidPngBytes(byte red, byte green, byte blue)
    {
        var bitmap = BitmapSource.Create(
            1, 1, 96, 96, PixelFormats.Rgb24, null, new[] { red, green, blue }, 3);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static GameFactory CreateStubGameFactory()
    {
        var ukImages = Enumerable.Range(1, GameObservable.QuestionsCount)
            .Select(i => new QuestionImage(
                $"{i}.png",
                CreateValidPngBytes((byte)i, 0, 0),
                CreateValidPngBytes((byte)i, 100, 0)))
            .ToArray();
        var enImages = Enumerable.Range(1, GameObservable.QuestionsCount)
            .Select(i => new QuestionImage(
                $"{i}-en.png",
                CreateValidPngBytes(0, (byte)i, 0),
                CreateValidPngBytes(0, (byte)i, 100)))
            .ToArray();

        var localizedContent = new Dictionary<GameLanguage, LocalizedGameContent>
        {
            [GameLanguage.Uk] = new(
                GameLanguage.Uk,
                new QuestionTextSeed(new QuestionsSeedUkr().QuestionsText),
                ukImages),
            [GameLanguage.En] = new(
                GameLanguage.En,
                new QuestionTextSeed(new QuestionsSeedEng().QuestionsText),
                enImages)
        };

        return new GameFactory(localizedContent, QuestionsSeed.DefaultCorrectAnswers);
    }

    private static Mapper CreateMapper()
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

    private static void RunOnStaThread(Action action)
    {
        Exception? capturedException = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                capturedException = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (capturedException is not null)
        {
            throw capturedException;
        }
    }

    private static void PumpDispatcherUntil(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new DispatcherOperationCallback(_ =>
                {
                    frame.Continue = false;
                    return null;
                }),
                null);
            Dispatcher.PushFrame(frame);
        }
    }

    [Fact]
    public void Constructor_ShouldInitializeGameStatisticsAndAllEnabledQuestionImages()
    {
        // Arrange
        var factory = CreateStubGameFactory();
        var localization = new LocalizationService(GameLanguage.Uk);

        // Act
        var sut = new MainWindowViewModel(factory, localization, CreateMapper());

        // Assert
        sut.Game.CurrentLanguage.Should()!.Be(GameLanguage.Uk);
        sut.GameStatistics.QuestionsAnsweredCount.Should()!.Be(0);
        sut.QuestionImages.Should()!.HaveCount(GameObservable.QuestionsCount);
        sut.QuestionImages.Should()!.OnlyContain(q => q.IsEnabled);
        sut.QuestionImages[0].ImageSource.Should()!.BeSameAs(sut.BitmapImagesByLanguage[GameLanguage.Uk][0].BlackWhite);
    }

    [Fact]
    public void ChangeLocalizationCommand_ShouldSwitchLanguageAndPreserveAnsweredImageStates()
    {
        // Arrange
        var factory = CreateStubGameFactory();
        var localization = new LocalizationService(GameLanguage.Uk);
        var sut = new MainWindowViewModel(factory, localization, CreateMapper());
        sut.Game.TryAnswerQuestion(0, QuestionsSeed.DefaultCorrectAnswers[0][0]);
        sut.QuestionImages[0].IsEnabled = false;
        sut.QuestionImages[0].ImageSource = sut.CurrentBitmapImages[0].Colored;

        // Act
        var canExecute = sut.ChangeLocalizationCommand.CanExecute(null);
        sut.ChangeLocalizationCommand.Execute(null);

        // Assert
        canExecute.Should()!.BeTrue();
        sut.Localization.CurrentLanguage.Should()!.Be(GameLanguage.En);
        sut.Game.CurrentLanguage.Should()!.Be(GameLanguage.En);
        sut.Game.Questions[0].Text.Should()!.Be(new QuestionsSeedEng().QuestionsText[0].QuestionText);
        sut.QuestionImages[0].ImageSource.Should()!.BeSameAs(sut.BitmapImagesByLanguage[GameLanguage.En][0].Colored);
        sut.QuestionImages[1].ImageSource.Should()!.BeSameAs(sut.BitmapImagesByLanguage[GameLanguage.En][1].BlackWhite);
    }

    [Fact]
    public void ChangeLocalizationCommand_ShouldSwitchBackToUkrainianOnSecondExecution()
    {
        // Arrange
        var factory = CreateStubGameFactory();
        var localization = new LocalizationService(GameLanguage.Uk);
        var sut = new MainWindowViewModel(factory, localization, CreateMapper());

        // Act
        sut.ChangeLocalizationCommand.Execute(null);
        sut.ChangeLocalizationCommand.Execute(null);

        // Assert
        sut.Localization.CurrentLanguage.Should()!.Be(GameLanguage.Uk);
        sut.Game.CurrentLanguage.Should()!.Be(GameLanguage.Uk);
        sut.Game.Questions[0].Text.Should()!.Be(new QuestionsSeedUkr().QuestionsText[0].QuestionText);
        sut.QuestionImages[0].ImageSource.Should()!.BeSameAs(sut.BitmapImagesByLanguage[GameLanguage.Uk][0].BlackWhite);
    }

    [Fact]
    public void ShowQuestionImageCommand_CanExecute_ShouldReturnTrueForUnansweredAndFalseForAnsweredQuestion()
    {
        // Arrange
        var factory = CreateStubGameFactory();
        var localization = new LocalizationService(GameLanguage.Uk);
        var sut = new MainWindowViewModel(factory, localization, CreateMapper());

        // Act
        var canExecuteBeforeAnswer = sut.ShowQuestionImageCommand.CanExecute((byte)0);
        sut.Game.TryAnswerQuestion(0, QuestionsSeed.DefaultCorrectAnswers[0][0]);
        var canExecuteAfterAnswer = sut.ShowQuestionImageCommand.CanExecute((byte)0);

        // Assert
        canExecuteBeforeAnswer.Should()!.BeTrue();
        canExecuteAfterAnswer.Should()!.BeFalse();
    }

    [Fact]
    public void SaveGameStatistics_ShouldInvokeSaveCallbackOncePerGameSession()
    {
        // Arrange
        var savedSessions = new List<GameStatisticsDataCollector>();
        var factory = CreateStubGameFactory();
        var localization = new LocalizationService(GameLanguage.Uk);
        var sut = new MainWindowViewModel(factory, localization, CreateMapper(), s => savedSessions.Add(s));
        sut.Game.TryAnswerQuestion(0, QuestionsSeed.DefaultCorrectAnswers[0][0]);

        // Act
        sut.SaveGameStatistics();
        sut.SaveGameStatistics();

        // Assert
        savedSessions.Should()!.ContainSingle();
        savedSessions[0].QuestionsAnsweredCount.Should()!.Be(1);
    }

    [Fact]
    public void RestartGameCommand_ShouldDoNothing_WhenNoQuestionsHaveBeenAnswered()
    {
        RunOnStaThread(() =>
        {
            // Arrange
            var saveCount = 0;
            var factory = CreateStubGameFactory();
            var localization = new LocalizationService(GameLanguage.Uk);
            var sut = new MainWindowViewModel(factory, localization, CreateMapper(), _ => saveCount++);
            var initialGame = sut.Game;
            var progressBar = new ProgressBar { Visibility = Visibility.Hidden };

            // Act
            sut.RestartGameCommand.Execute(progressBar);

            // Assert
            saveCount.Should()!.Be(0);
            sut.Game.Should()!.BeSameAs(initialGame);
            progressBar.Visibility.Should()!.Be(Visibility.Hidden);
        });
    }

    [Fact]
    public void RestartGameCommand_ShouldSaveStatisticsResetGameAndPreserveLanguage()
    {
        RunOnStaThread(() =>
        {
            // Arrange
            var savedGames = new List<GameStatisticsDataCollector>();
            var factory = CreateStubGameFactory();
            var localization = new LocalizationService(GameLanguage.En);
            var sut = new MainWindowViewModel(factory, localization, CreateMapper(), s => savedGames.Add(s));
            sut.Game.TryAnswerQuestion(0, QuestionsSeed.DefaultCorrectAnswers[0][0]);
            sut.QuestionImages[0].IsEnabled = false;
            sut.QuestionImages[0].ImageSource = sut.CurrentBitmapImages[0].Colored;
            var progressBar = new ProgressBar();

            // Act
            sut.RestartGameCommand.Execute(progressBar);
            PumpDispatcherUntil(() => progressBar.Visibility == Visibility.Hidden && !sut.IsRestarting, TimeSpan.FromSeconds(5));
            sut.Game.TryAnswerQuestion(1, QuestionsSeed.DefaultCorrectAnswers[1][0]);
            sut.SaveGameStatistics();

            // Assert
            sut.Game.CurrentLanguage.Should()!.Be(GameLanguage.En);
            sut.QuestionImages[0].IsEnabled.Should()!.BeTrue();
            sut.QuestionImages[0].ImageSource.Should()!.BeSameAs(sut.BitmapImagesByLanguage[GameLanguage.En][0].BlackWhite);
            savedGames.Should()!.HaveCount(2);
            savedGames[0].QuestionsStatistics.Should()!.ContainKey(0);
            savedGames[1].QuestionsStatistics.Should()!.ContainKey(1);
        });
    }
}
