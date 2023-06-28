using GamePlanetarium.Domain.Answer;
using GamePlanetarium.Domain.Entities;
using GamePlanetarium.Domain.Question;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GamePlanetarium.WebUI.Controllers;

public class QuestionsController : Controller
{
    private const int MinTextLength = 2;
    private const int MaxTextLength = 1024;
    private readonly GameDb _db;

    public QuestionsController(GameDb db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> QuestionsUkr()
    {
        ViewData["CurrentQuestionsLocalIsUkr"] = true;
        return View("Questions", await _db.Questions
                                          .Where(q => q.IsUkr)
                                          .OrderBy(q => q.QuestionNumber)
                                          .ToArrayAsync());
    }

    [HttpGet]
    public async Task<IActionResult> QuestionsEng()
    {
        ViewData["CurrentQuestionsLocalIsUkr"] = false;
        return View("Questions", await _db.Questions
                                          .Where(q => !q.IsUkr)
                                          .OrderBy(q => q.QuestionNumber)
                                          .ToArrayAsync());
    }

    [HttpGet]
    public async Task<IActionResult> EditQuestion(int qid)
    {
        var question = await _db.Questions
                                .Include(q => q.Answers).Include(q => q.QuestionImage)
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
                                        .Include(q => q.Answers).Include(q => q.QuestionImage)
                                        .FirstOrDefaultAsync(q => q.Id == id);
        if (existingQuestion is null)
        {
            return Json(new
            {
                success = false,
                errorMessage = "Питання не знайдено!"
            });
        }

        var questionText = (form["QuestionText"].ToString() ?? string.Empty).Trim();
        if (questionText.Length < MinTextLength || questionText.Length > MaxTextLength)
        {
            return Json(new
            {
                success = false,
                errorMessage = "Довжина питання повинна бути від 2 до 1024 символів!"
            });
        }

        var answerCount = Enum.GetValues(typeof(Answers)).Length;
        if (!int.TryParse(form["CorrectAnswer"], out var correctAnswerNumber) ||
            correctAnswerNumber < 0 || correctAnswerNumber >= answerCount)
        {
            return Json(new
            {
                success = false,
                errorMessage = "Оберіть правильну відповідь!"
            });
        }

        var orderedAnswers = existingQuestion.Answers.OrderBy(a => a.AnswerOrder).ToArray();
        var updatedAnswerTexts = new string[answerCount];
        for (int i = 0; i < answerCount; i++)
        {
            var answerText = (form[$"Answers[{i}].AnswerText"].ToString() ?? string.Empty).Trim();
            if (answerText.Length < MinTextLength || answerText.Length > MaxTextLength)
            {
                return Json(new
                {
                    success = false,
                    errorMessage = "Довжина кожної відповіді повинна бути від 2 до 1024 символів!"
                });
            }
            updatedAnswerTexts[i] = answerText;
        }

        var blackWhiteImage = form.Files["blackWhiteImage"];
        var coloredImage = form.Files["coloredImage"];
        var (blackWhiteValid, blackWhiteBytes) = await TryReadOptionalPngAsync(blackWhiteImage);
        var (coloredValid, coloredBytes) = await TryReadOptionalPngAsync(coloredImage);
        if (!blackWhiteValid || !coloredValid)
        {
            return Json(new
            {
                success = false,
                errorMessage = "Картинки питання повинні бути валідними файлами у форматі png!"
            });
        }

        existingQuestion.QuestionText = questionText;
        for (int i = 0; i < orderedAnswers.Length && i < answerCount; i++)
        {
            orderedAnswers[i].AnswerText = updatedAnswerTexts[i];
            orderedAnswers[i].IsCorrect = orderedAnswers[i].AnswerOrder == correctAnswerNumber;
        }

        if (blackWhiteBytes is not null)
        {
            existingQuestion.QuestionImage.BlackWhiteImageSource = blackWhiteBytes;
        }
        if (coloredBytes is not null)
        {
            existingQuestion.QuestionImage.ColoredImageSource = coloredBytes;
        }
        if (blackWhiteBytes is not null || coloredBytes is not null)
        {
            var updatedImage = new QuestionImage(
                existingQuestion.QuestionImage.ImageName,
                existingQuestion.QuestionImage.BlackWhiteImageSource,
                existingQuestion.QuestionImage.ColoredImageSource);
            existingQuestion.QuestionImage.HashCode = updatedImage.GetHashCode();
        }

        await _db.SaveChangesAsync();
        return Json(new
        {
            success = true,
            redirect = $"/Questions/DetailsQuestion/{existingQuestion.Id}"
        });
    }

    [HttpGet]
    public async Task<IActionResult> DetailsQuestion(int id)
    {
        var requestedQuestion = await _db.Questions
                                         .Include(q => q.QuestionImage).Include(q => q.Answers)
                                         .FirstOrDefaultAsync(q => q.Id == id);
        if (requestedQuestion is null)
        {
            return NotFound();
        }

        requestedQuestion.Answers = requestedQuestion.Answers.OrderBy(a => a.AnswerOrder).ToArray();
        return View(requestedQuestion);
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
        return (true, memoryStream.ToArray());
    }
}
