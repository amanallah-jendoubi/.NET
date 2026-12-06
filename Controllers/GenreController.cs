using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tp_git.Models;

namespace tp_git.Controllers;

public class GenreController : Controller
{
    private readonly ApplicationDbContext _db;

    public GenreController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _db.Genres.ToListAsync());
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Genre genre)
    {
        _db.Genres.Add(genre);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}