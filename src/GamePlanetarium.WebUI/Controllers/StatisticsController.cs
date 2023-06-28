using GamePlanetarium.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GamePlanetarium.WebUI.Controllers;

public class StatisticsController : Controller
{
    private readonly GameDb _db;

    public StatisticsController(GameDb db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GameStatistics()
    {
        return View(await _db.GameStatistics
                             .OrderByDescending(g => g.DateStamp)
                             .ThenByDescending(g => g.Id)
                             .ToArrayAsync());
    }

    [HttpGet]
    public async Task<IActionResult> GameStatisticsDetails(int id)
    {
        var gameStatistics = await _db.GameStatistics
                                      .Include(g => g.QuestionsStatistics)
                                      .FirstOrDefaultAsync(g => g.Id == id);
        if (gameStatistics is null)
        {
            return NotFound();
        }

        return View(gameStatistics);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteGameStatistics(int id)
    {
        var gameStatistics = await _db.GameStatistics.FirstOrDefaultAsync(g => g.Id == id);
        if (gameStatistics is null)
        {
            return NotFound();
        }

        _db.GameStatistics.Remove(gameStatistics);
        await _db.SaveChangesAsync();
        return RedirectToAction("GameStatistics");
    }
}
