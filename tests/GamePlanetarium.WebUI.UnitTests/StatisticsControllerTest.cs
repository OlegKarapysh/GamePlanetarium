using GamePlanetarium.Domain.Entities;
using GamePlanetarium.Domain.Entities.Statistics;
using GamePlanetarium.WebUI.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GamePlanetarium.WebUI.UnitTests;

public class StatisticsControllerTest
{
    private static GameDb CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<GameDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new GameDb(options);
    }

    [Fact]
    public async Task GameStatistics_ShouldReturnEmptyArray_WhenNoStatisticsExist()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var sut = new StatisticsController(db);

        // Act
        var result = await sut.GameStatistics();

        // Assert
        var viewResult = result.Should()!.BeOfType<ViewResult>().Subject;
        var model = viewResult.Model.Should()!.BeOfType<GameStatisticsDataEntity[]>().Subject;
        model.Should()!.BeEmpty();
    }

    [Fact]
    public async Task GameStatistics_ShouldReturnRecordsOrderedByDateDescendingThenIdDescending()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        db.GameStatistics.AddRange(
            new GameStatisticsDataEntity
            {
                DateStamp = new DateOnly(2023, 7, 10),
                IsGameEnded = true,
                QuestionsAnsweredCount = 15,
                QuestionsStatistics = new List<QuestionStatisticsDataEntity>()
            },
            new GameStatisticsDataEntity
            {
                DateStamp = new DateOnly(2023, 7, 15),
                IsGameEnded = false,
                QuestionsAnsweredCount = 4,
                QuestionsStatistics = new List<QuestionStatisticsDataEntity>()
            },
            new GameStatisticsDataEntity
            {
                DateStamp = new DateOnly(2023, 7, 15),
                IsGameEnded = true,
                QuestionsAnsweredCount = 15,
                QuestionsStatistics = new List<QuestionStatisticsDataEntity>()
            });
        await db.SaveChangesAsync();
        var sut = new StatisticsController(db);

        // Act
        var result = await sut.GameStatistics();

        // Assert
        var viewResult = result.Should()!.BeOfType<ViewResult>().Subject;
        var model = viewResult.Model.Should()!.BeOfType<GameStatisticsDataEntity[]>().Subject;
        model.Should()!.HaveCount(3);
        model[0].DateStamp.Should()!.Be(new DateOnly(2023, 7, 15));
        model[0].QuestionsAnsweredCount.Should()!.Be(15);
        model[2].DateStamp.Should()!.Be(new DateOnly(2023, 7, 10));
    }

    [Fact]
    public async Task GameStatisticsDetails_ShouldReturnGameWithQuestionStatisticsIncluded_WhenFound()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var entity = new GameStatisticsDataEntity
        {
            DateStamp = new DateOnly(2023, 7, 17),
            IsGameEnded = true,
            QuestionsAnsweredCount = 1,
            QuestionsStatistics = new List<QuestionStatisticsDataEntity>
            {
                new()
                {
                    QuestionNumber = 3,
                    LanguageCode = "en",
                    QuestionOrder = 1,
                    IncorrectAnswersCount = 2,
                    FirstAnswerText = "First attempt"
                }
            }
        };
        db.GameStatistics.Add(entity);
        await db.SaveChangesAsync();
        var sut = new StatisticsController(db);

        // Act
        var result = await sut.GameStatisticsDetails(entity.Id);

        // Assert
        var viewResult = result.Should()!.BeOfType<ViewResult>().Subject;
        var model = viewResult.Model.Should()!.BeOfType<GameStatisticsDataEntity>().Subject;
        model.Id.Should()!.Be(entity.Id);
        model.QuestionsStatistics.Should()!.ContainSingle(q => q.QuestionNumber == 3 && q.LanguageCode == "en");
    }

    [Fact]
    public async Task GameStatisticsDetails_ShouldReturnNotFound_WhenMissing()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var sut = new StatisticsController(db);

        // Act
        var result = await sut.GameStatisticsDetails(42);

        // Assert
        result.Should()!.BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DeleteGameStatistics_ShouldRemoveRecordWithChildrenAndRedirect()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var entity = new GameStatisticsDataEntity
        {
            DateStamp = new DateOnly(2023, 7, 16),
            IsGameEnded = true,
            QuestionsAnsweredCount = 1,
            QuestionsStatistics = new List<QuestionStatisticsDataEntity>
            {
                new()
                {
                    QuestionNumber = 1,
                    LanguageCode = "uk",
                    QuestionOrder = 1,
                    IncorrectAnswersCount = 0,
                    FirstAnswerText = "Так"
                }
            }
        };
        db.GameStatistics.Add(entity);
        await db.SaveChangesAsync();
        var sut = new StatisticsController(db);

        // Act
        var deleteResult = await sut.DeleteGameStatistics(entity.Id);

        // Assert
        var redirect = deleteResult.Should()!.BeOfType<RedirectToActionResult>().Subject;
        redirect.ActionName.Should()!.Be("GameStatistics");
        (await db.GameStatistics.CountAsync()).Should()!.Be(0);
        (await db.QuestionStatistics.CountAsync()).Should()!.Be(0);
    }
}
