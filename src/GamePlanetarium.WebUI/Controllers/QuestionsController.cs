using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Entities;
using GamePlanetarium.Domain.Entities.GameData;
using GamePlanetarium.Domain.Localization;
using GamePlanetarium.Domain.Question;
using GamePlanetarium.WebUI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GamePlanetarium.WebUI.Controllers;

public class QuestionsController : Controller
{
    private const int MinTextLength = 2;
    private const int MaxTextLength = 1024;
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private readonly GameDb _db;

    public QuestionsController(GameDb db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Index(string? lang = null)
    {
        var currentLanguage = GameLanguageExtensions.ParseCode(lang);
        var questions = await _db.Questions
                                 .Include(q => q.Translations)
                                 .OrderBy(q => q.QuestionNumber)
                                 .ToArrayAsync();

        var viewModel = new QuestionsListViewModel
        {
            CurrentLanguage = currentLanguage,
            AvailableLanguages = Enum.GetValues<GameLanguage>(),
            Questions = questions
        };
        return View("Questions", viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> EditQuestion(int qid)
    {
        var question = await _db.Questions
                                .Include(q => q.Translations).ThenInclude(t => t.QuestionImage)
                                .Include(q => q.Answers).ThenInclude(a => a.Translations)
                                .FirstOrDefaultAsync(q => q.Id == qid);
        if (question is null)
        {
            return NotFound();
        }

        question.Answers = question.Answers.OrderBy(a => a.AnswerOrder).ToArray();
        return View(question);
    }

    [HttpPost]
    public async Task<IActionResult> EditQuestion()
    {
        var form = HttpContext.Request.Form;
        if (!int.TryParse(form["Id"], out var id))
        {
            return Json(new
            {
                success = false,
                errorMessage = "Некоректний ідентифікатор питання!"
            });
        }

        var existingQuestion = await _db.Questions
                                        .Include(q => q.Translations)
                                            .ThenInclude(t => t.QuestionImage)
                                                .ThenInclude(i => i.QuestionTranslations)
                                        .Include(q => q.Answers).ThenInclude(a => a.Translations)
                                        .FirstOrDefaultAsync(q => q.Id == id);
        if (existingQuestion is null)
        {
            return Json(new
            {
                success = false,
                errorMessage = "Питання не знайдено!"
            });
        }

        var answerCount = Enum.GetValues(typeof(Answers)).Length;
        var correctAnswerOrders = new HashSet<int>();
        foreach (var rawValue in form["CorrectAnswers"])
        {
            if (int.TryParse(rawValue, out var order) && order >= 0 && order < answerCount)
            {
                correctAnswerOrders.Add(order);
            }
        }
        if (correctAnswerOrders.Count == 0)
        {
            return Json(new
            {
                success = false,
                errorMessage = "Оберіть принаймні одну правильну відповідь!"
            });
        }

        var languages = Enum.GetValues<GameLanguage>();
        var pendingUpdates = new Dictionary<GameLanguage, (string QuestionText, string[] AnswerTexts, byte[]? BlackWhite, byte[]? Colored)>();

        foreach (var language in languages)
        {
            var langCode = language.ToCode();
            var questionText = (form[$"Translations[{langCode}].QuestionText"].ToString() ?? string.Empty).Trim();
            if (questionText.Length < MinTextLength || questionText.Length > MaxTextLength)
            {
                return Json(new
                {
                    success = false,
                    errorMessage = $"Довжина питання ({language.ToDisplayName()}) повинна бути від 2 до 1024 символів!"
                });
            }

            var answerTexts = new string[answerCount];
            for (int i = 0; i < answerCount; i++)
            {
                var answerText = (form[$"Answers[{i}].Translations[{langCode}]"].ToString() ?? string.Empty).Trim();
                if (answerText.Length < MinTextLength || answerText.Length > MaxTextLength)
                {
                    return Json(new
                    {
                        success = false,
                        errorMessage = $"Довжина кожної відповіді ({language.ToDisplayName()}) повинна бути від 2 до 1024 символів!"
                    });
                }
                answerTexts[i] = answerText;
            }

            var (blackWhiteValid, blackWhiteBytes) = await TryReadOptionalPngAsync(form.Files[$"blackWhiteImage_{langCode}"]);
            var (coloredValid, coloredBytes) = await TryReadOptionalPngAsync(form.Files[$"coloredImage_{langCode}"]);
            if (!blackWhiteValid || !coloredValid)
            {
                return Json(new
                {
                    success = false,
                    errorMessage = $"Картинки питання ({language.ToDisplayName()}) повинні бути валідними файлами у форматі png!"
                });
            }

            pendingUpdates[language] = (questionText, answerTexts, blackWhiteBytes, coloredBytes);
        }

        var orderedAnswers = existingQuestion.Answers.OrderBy(a => a.AnswerOrder).ToArray();
        for (int i = 0; i < orderedAnswers.Length && i < answerCount; i++)
        {
            orderedAnswers[i].IsCorrect = correctAnswerOrders.Contains(orderedAnswers[i].AnswerOrder);
        }

        foreach (var (language, update) in pendingUpdates)
        {
            var langCode = language.ToCode();
            var questionTranslation = existingQuestion.Translations.FirstOrDefault(
                t => string.Equals(t.LanguageCode, langCode, StringComparison.OrdinalIgnoreCase));
            if (questionTranslation is null)
            {
                var fallbackImage = existingQuestion.Translations.FirstOrDefault()?.QuestionImage;
                if (fallbackImage is null)
                {
                    if (update.BlackWhite is null || update.Colored is null)
                    {
                        return Json(new
                        {
                            success = false,
                            errorMessage = $"Завантажте обидві картинки питання ({language.ToDisplayName()})!"
                        });
                    }

                    var imageName = $"{existingQuestion.QuestionNumber}-{langCode}{QuestionImage.ImageExtension}";
                    var createdImage = new QuestionImage(imageName, update.BlackWhite, update.Colored);
                    fallbackImage = new QuestionImageEntity
                    {
                        ImageName = imageName,
                        BlackWhiteImageSource = update.BlackWhite,
                        ColoredImageSource = update.Colored,
                        HashCode = createdImage.GetHashCode()
                    };
                }

                questionTranslation = new QuestionTranslationEntity
                {
                    QuestionId = existingQuestion.Id,
                    LanguageCode = langCode,
                    QuestionText = update.QuestionText,
                    Question = existingQuestion,
                    QuestionImage = fallbackImage
                };
                existingQuestion.Translations.Add(questionTranslation);
                fallbackImage.QuestionTranslations.Add(questionTranslation);

                if ((update.BlackWhite is not null || update.Colored is not null) &&
                    fallbackImage.QuestionTranslations.Count > 1)
                {
                    ApplyImageUpdate(questionTranslation, langCode, update.BlackWhite, update.Colored);
                }
            }
            else
            {
                questionTranslation.QuestionText = update.QuestionText;
                if (update.BlackWhite is not null || update.Colored is not null)
                {
                    ApplyImageUpdate(questionTranslation, langCode, update.BlackWhite, update.Colored);
                }
            }

            for (int i = 0; i < orderedAnswers.Length && i < answerCount; i++)
            {
                var answerTranslation = orderedAnswers[i].Translations.FirstOrDefault(t => t.LanguageCode == langCode);
                if (answerTranslation is not null)
                {
                    answerTranslation.AnswerText = update.AnswerTexts[i];
                }
                else
                {
                    orderedAnswers[i].Translations.Add(new AnswerTranslationEntity
                    {
                        AnswerId = orderedAnswers[i].Id,
                        LanguageCode = langCode,
                        AnswerText = update.AnswerTexts[i]
                    });
                }
            }
        }

        await _db.SaveChangesAsync();
        return Json(new
        {
            success = true,
            redirect = $"/Questions/DetailsQuestion/{existingQuestion.Id}"
        });
    }

    [HttpGet]
    public async Task<IActionResult> DetailsQuestion(int id, string? lang = null)
    {
        var requestedQuestion = await _db.Questions
                                         .Include(q => q.Translations).ThenInclude(t => t.QuestionImage)
                                         .Include(q => q.Answers).ThenInclude(a => a.Translations)
                                         .FirstOrDefaultAsync(q => q.Id == id);
        if (requestedQuestion is null)
        {
            return NotFound();
        }

        requestedQuestion.Answers = requestedQuestion.Answers.OrderBy(a => a.AnswerOrder).ToArray();
        ViewData["SelectedLanguage"] = GameLanguageExtensions.ParseCode(lang);
        return View(requestedQuestion);
    }

    [NonAction]
    private static void ApplyImageUpdate(
        QuestionTranslationEntity translation,
        string langCode,
        byte[]? blackWhiteBytes,
        byte[]? coloredBytes)
    {
        var currentImage = translation.QuestionImage;
        var newBlackWhite = blackWhiteBytes ?? currentImage.BlackWhiteImageSource;
        var newColored = coloredBytes ?? currentImage.ColoredImageSource;
        var isSharedImage = currentImage.QuestionTranslations.Count > 1;

        if (isSharedImage)
        {
            currentImage.QuestionTranslations.Remove(translation);
            var baseName = Path.GetFileNameWithoutExtension(currentImage.ImageName);
            var newName = $"{baseName}-{langCode}{QuestionImage.ImageExtension}";
            var updatedImage = new QuestionImage(newName, newBlackWhite, newColored);
            var newImageEntity = new QuestionImageEntity
            {
                ImageName = newName,
                BlackWhiteImageSource = newBlackWhite,
                ColoredImageSource = newColored,
                HashCode = updatedImage.GetHashCode()
            };
            newImageEntity.QuestionTranslations.Add(translation);
            translation.QuestionImage = newImageEntity;
        }
        else
        {
            currentImage.BlackWhiteImageSource = newBlackWhite;
            currentImage.ColoredImageSource = newColored;
            var updatedImage = new QuestionImage(currentImage.ImageName, newBlackWhite, newColored);
            currentImage.HashCode = updatedImage.GetHashCode();
        }
    }

    [NonAction]
    private static async Task<(bool IsValid, byte[]? Bytes)> TryReadOptionalPngAsync(IFormFile? file)
    {
        if (file is null)
        {
            return (true, null);
        }

        if (file.Length == 0 ||
            !string.Equals(Path.GetExtension(file.FileName), QuestionImage.ImageExtension, StringComparison.OrdinalIgnoreCase))
        {
            return (false, null);
        }

        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);
        var bytes = memoryStream.ToArray();
        if (bytes.Length < PngSignature.Length ||
            !bytes.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature))
        {
            return (false, null);
        }

        return (true, bytes);
    }
}
