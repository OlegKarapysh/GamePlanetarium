using System.Text;
using System.Text.Json;
using GamePlanetarium.Domain.Entities;
using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.WebUI.Controllers;
using GamePlanetarium.WebUI.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;

namespace GamePlanetarium.WebUI.UnitTests;

public class QuestionsControllerTest
{
    private static readonly byte[] ValidPngBytes1 =
    {
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
        0x08, 0x02, 0x00, 0x00, 0x00, 0x90, 0x77, 0x53,
        0xDE, 0x00, 0x00, 0x00, 0x0C, 0x49, 0x44, 0x41,
        0x54, 0x08, 0xD7, 0x63, 0xF8, 0xCF, 0xC0, 0x00,
        0x00, 0x03, 0x01, 0x01, 0x00, 0x18, 0xDD, 0x8D,
        0xB0, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E,
        0x44, 0xAE, 0x42, 0x60, 0x82
    };

    private static readonly byte[] ValidPngBytes2 =
    {
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
        0x08, 0x02, 0x00, 0x00, 0x00, 0x90, 0x77, 0x53,
        0xDE, 0x00, 0x00, 0x00, 0x0C, 0x49, 0x44, 0x41,
        0x54, 0x08, 0xD7, 0x63, 0x60, 0xF8, 0xCF, 0x00,
        0x00, 0x03, 0x01, 0x01, 0x00, 0x18, 0xDD, 0x8D,
        0xB0, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E,
        0x44, 0xAE, 0x42, 0x60, 0x82
    };

    private static GameDb CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<GameDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new GameDb(options);
    }

    private static QuestionEntity SeedQuestion(
        GameDb db,
        int questionNumber = 12,
        bool reverseAnswerInsertionOrder = false)
    {
        var sharedImage = new QuestionImageEntity
        {
            ImageName = $"{questionNumber}.png",
            HashCode = 12345,
            BlackWhiteImageSource = ValidPngBytes1,
            ColoredImageSource = ValidPngBytes1
        };

        var question = new QuestionEntity
        {
            QuestionNumber = questionNumber
        };
        question.Translations.Add(new QuestionTranslationEntity
        {
            LanguageCode = "uk",
            QuestionText = "Українське питання",
            Question = question,
            QuestionImage = sharedImage
        });
        question.Translations.Add(new QuestionTranslationEntity
        {
            LanguageCode = "en",
            QuestionText = "English question",
            Question = question,
            QuestionImage = sharedImage
        });

        var orders = reverseAnswerInsertionOrder ? new[] { 2, 0, 1 } : new[] { 0, 1, 2 };
        foreach (var order in orders)
        {
            var answer = new AnswerEntity
            {
                AnswerOrder = order,
                IsCorrect = order == 0,
                Question = question
            };
            answer.Translations.Add(new AnswerTranslationEntity
            {
                LanguageCode = "uk",
                AnswerText = $"Відповідь {order + 1}",
                Answer = answer
            });
            answer.Translations.Add(new AnswerTranslationEntity
            {
                LanguageCode = "en",
                AnswerText = $"Answer {order + 1}",
                Answer = answer
            });
            question.Answers.Add(answer);
        }

        db.Questions.Add(question);
        db.SaveChanges();
        return question;
    }

    private static QuestionsController CreateControllerWithForm(
        GameDb db,
        Dictionary<string, StringValues> formValues,
        IFormFileCollection? files = null)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Form = new FormCollection(formValues, files ?? new FormFileCollection());
        return new QuestionsController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    private static Dictionary<string, StringValues> CreateValidEditForm(int questionId) => new()
    {
        ["Id"] = questionId.ToString(),
        ["CorrectAnswers"] = new StringValues(new[] { "0", "2" }),
        ["Translations[uk].QuestionText"] = "Оновлене українське питання",
        ["Translations[en].QuestionText"] = "Updated English question",
        ["Answers[0].Translations[uk]"] = "Нова відповідь 1",
        ["Answers[1].Translations[uk]"] = "Нова відповідь 2",
        ["Answers[2].Translations[uk]"] = "Нова відповідь 3",
        ["Answers[0].Translations[en]"] = "New answer 1",
        ["Answers[1].Translations[en]"] = "New answer 2",
        ["Answers[2].Translations[en]"] = "New answer 3"
    };

    private static IFormFile CreateFormFile(string fieldName, string fileName, byte[] content)
    {
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, content.Length, fieldName, fileName);
    }

    private static (bool Success, string? ErrorMessage, string? Redirect) ParseJsonResult(IActionResult result)
    {
        var jsonResult = result.Should()!.BeOfType<JsonResult>().Subject;
        var json = JsonSerializer.Serialize(jsonResult.Value);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var success = root.GetProperty("success").GetBoolean();
        var error = root.TryGetProperty("errorMessage", out var errProp) ? errProp.GetString() : null;
        var redirect = root.TryGetProperty("redirect", out var redProp) ? redProp.GetString() : null;
        return (success, error, redirect);
    }

    [Fact]
    public async Task Index_ShouldReturnOrderedQuestionsAndDefaultUkrainianLanguage()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        SeedQuestion(db, 2);
        SeedQuestion(db, 1);
        var sut = new QuestionsController(db);

        // Act
        var result = await sut.Index();

        // Assert
        var viewResult = result.Should()!.BeOfType<ViewResult>().Subject;
        viewResult.ViewName.Should()!.Be("Questions");
        var model = viewResult.Model.Should()!.BeOfType<QuestionsListViewModel>().Subject;
        model.CurrentLanguage.Should()!.Be(GameLanguage.Uk);
        model.Questions.Select(q => q.QuestionNumber).Should()!.Equal(1, 2);
    }

    [Fact]
    public async Task Index_ShouldReturnOrderedQuestionsAndRequestedLanguage()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        SeedQuestion(db, 3);
        SeedQuestion(db, 1);
        var sut = new QuestionsController(db);

        // Act
        var result = await sut.Index("en");

        // Assert
        var viewResult = result.Should()!.BeOfType<ViewResult>().Subject;
        viewResult.ViewName.Should()!.Be("Questions");
        var model = viewResult.Model.Should()!.BeOfType<QuestionsListViewModel>().Subject;
        model.CurrentLanguage.Should()!.Be(GameLanguage.En);
        model.Questions.Select(q => q.QuestionNumber).Should()!.Equal(1, 3);
    }

    [Fact]
    public async Task DetailsQuestion_ShouldReturnOrderedAnswersAndSelectedLanguage()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var seeded = SeedQuestion(db, 7, reverseAnswerInsertionOrder: true);
        var sut = new QuestionsController(db);

        // Act
        var result = await sut.DetailsQuestion(seeded.Id, "en");

        // Assert
        var viewResult = result.Should()!.BeOfType<ViewResult>().Subject;
        var model = viewResult.Model.Should()!.BeOfType<QuestionEntity>().Subject;
        model.Answers.Select(a => a.AnswerOrder).Should()!.Equal(0, 1, 2);
        sut.ViewData["SelectedLanguage"].Should()!.Be(GameLanguage.En);
    }

    [Fact]
    public async Task EditQuestion_Get_ShouldReturnQuestionWithAnswersOrderedByAnswerOrder()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var seeded = SeedQuestion(db, 4, reverseAnswerInsertionOrder: true);
        var sut = new QuestionsController(db);

        // Act
        var result = await sut.EditQuestion(seeded.Id);

        // Assert
        var viewResult = result.Should()!.BeOfType<ViewResult>().Subject;
        var model = viewResult.Model.Should()!.BeOfType<QuestionEntity>().Subject;
        model.Answers.Select(a => a.AnswerOrder).Should()!.Equal(0, 1, 2);
    }

    [Fact]
    public async Task DetailsAndEditGet_ShouldReturnNotFound_WhenQuestionDoesNotExist()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var sut = new QuestionsController(db);

        // Act
        var detailsResult = await sut.DetailsQuestion(999);
        var editResult = await sut.EditQuestion(999);

        // Assert
        detailsResult.Should()!.BeOfType<NotFoundResult>();
        editResult.Should()!.BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task EditQuestion_Post_ShouldUpdateBothTranslationsAndSaveCorrectAnswers()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var seeded = SeedQuestion(db);
        var sut = CreateControllerWithForm(db, CreateValidEditForm(seeded.Id));

        // Act
        var result = await sut.EditQuestion();
        var (success, _, redirect) = ParseJsonResult(result);

        // Assert
        success.Should()!.BeTrue();
        redirect.Should()!.Be($"/Questions/DetailsQuestion/{seeded.Id}");
        var updated = await db.Questions
            .Include(q => q.Translations)
            .Include(q => q.Answers).ThenInclude(a => a.Translations)
            .SingleAsync(q => q.Id == seeded.Id);
        updated.Translations.Single(t => t.LanguageCode == "uk").QuestionText.Should()!.Be("Оновлене українське питання");
        updated.Translations.Single(t => t.LanguageCode == "en").QuestionText.Should()!.Be("Updated English question");
        updated.Answers.OrderBy(a => a.AnswerOrder).Select(a => a.IsCorrect).Should()!.Equal(true, false, true);
    }

    [Fact]
    public async Task EditQuestion_Post_ShouldUpdateSingleLanguageImageWithoutAffectingOtherLanguage()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var seeded = SeedQuestion(db, 12);
        var files = new FormFileCollection
        {
            CreateFormFile("blackWhiteImage_uk", "12-uk.png", ValidPngBytes2)
        };
        var sut = CreateControllerWithForm(db, CreateValidEditForm(seeded.Id), files);

        // Act
        var result = await sut.EditQuestion();
        var (success, _, _) = ParseJsonResult(result);

        // Assert
        success.Should()!.BeTrue();
        var updated = await db.Questions
            .Include(q => q.Translations).ThenInclude(t => t.QuestionImage)
            .SingleAsync(q => q.Id == seeded.Id);
        var ukImage = updated.Translations.Single(t => t.LanguageCode == "uk").QuestionImage;
        var enImage = updated.Translations.Single(t => t.LanguageCode == "en").QuestionImage;
        ukImage.Id.Should()!.NotBe(enImage.Id);
        ukImage.BlackWhiteImageSource.Should()!.Equal(ValidPngBytes2);
        ukImage.ColoredImageSource.Should()!.Equal(ValidPngBytes1);
        enImage.BlackWhiteImageSource.Should()!.Equal(ValidPngBytes1);
        enImage.ColoredImageSource.Should()!.Equal(ValidPngBytes1);
    }

    [Fact]
    public async Task EditQuestion_Post_ShouldUpdateImagesForBothLanguagesWithoutLeavingOrphans()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var seeded = SeedQuestion(db, 12);
        var files = new FormFileCollection
        {
            CreateFormFile("blackWhiteImage_uk", "12-uk.png", ValidPngBytes2),
            CreateFormFile("blackWhiteImage_en", "12-en.png", ValidPngBytes2)
        };
        var sut = CreateControllerWithForm(db, CreateValidEditForm(seeded.Id), files);

        // Act
        var result = await sut.EditQuestion();
        var (success, _, _) = ParseJsonResult(result);

        // Assert
        success.Should()!.BeTrue();
        var allImages = await db.QuestionImages.Include(i => i.QuestionTranslations).ToListAsync();
        allImages.Should()!.HaveCount(2);
        allImages.Should()!.OnlyContain(i => i.QuestionTranslations.Count > 0);
    }

    [Fact]
    public async Task EditQuestion_Post_ShouldRejectInvalidPngFile()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var seeded = SeedQuestion(db, 1);
        var fakePngBytes = Encoding.UTF8.GetBytes("this is plain text pretending to be a png");
        var files = new FormFileCollection
        {
            CreateFormFile("blackWhiteImage_uk", "fake.png", fakePngBytes)
        };
        var sut = CreateControllerWithForm(db, CreateValidEditForm(seeded.Id), files);

        // Act
        var result = await sut.EditQuestion();
        var (success, errorMessage, _) = ParseJsonResult(result);

        // Assert
        success.Should()!.BeFalse();
        errorMessage.Should()!.NotBeNullOrWhiteSpace();
        var imageInDb = await db.QuestionImages.SingleAsync();
        imageInDb.BlackWhiteImageSource.Should()!.Equal(ValidPngBytes1);
    }

    [Fact]
    public async Task EditQuestion_Post_ShouldReturnError_WhenNoCorrectAnswersSelected()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var seeded = SeedQuestion(db, 2);
        var form = CreateValidEditForm(seeded.Id);
        form.Remove("CorrectAnswers");
        var sut = CreateControllerWithForm(db, form);

        // Act
        var result = await sut.EditQuestion();
        var (success, errorMessage, _) = ParseJsonResult(result);

        // Assert
        success.Should()!.BeFalse();
        errorMessage.Should()!.NotBeNullOrWhiteSpace();
    }
}
