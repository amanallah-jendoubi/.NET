using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp_git.Models;
using tp_git.Services;

namespace tp_git.Controllers;

public sealed class GenreController(IGenreService genreService) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
        => View(await genreService.GetAllAsync(cancellationToken));

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View();

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name")] Genre genre,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(genre);

        await genreService.AddAsync(genre, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!await genreService.DeleteAsync(id, cancellationToken))
            TempData["GenreError"] = "Le genre est introuvable ou contient encore des films.";

        return RedirectToAction(nameof(Index));
    }
}
