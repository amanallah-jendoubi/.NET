using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using tp_git.Models;
using tp_git.Services;
using tp_git.ViewModels;

namespace tp_git.Controllers;

public sealed class MovieController(
    IMovieService movieService,
    IGenreService genreService,
    IReviewService reviewService) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index(int page = 1, int pageSize = 5, CancellationToken cancellationToken = default)
    {
        var movies = await movieService.GetMovieListAsync(page, pageSize, cancellationToken);
        return View(movies);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var movie = await movieService.GetMovieAsync(id, cancellationToken);
        if (movie is null)
            return NotFound();

        return View(await BuildDetailsViewModelAsync(movie, cancellationToken));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await LoadGenresAsync(cancellationToken: cancellationToken);
        return View();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,GenreId")] Movie movie,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid &&
            await genreService.GetByIdAsync(movie.GenreId, cancellationToken) is null)
            ModelState.AddModelError(nameof(movie.GenreId), "Le genre sélectionné n'existe pas.");

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId, cancellationToken);
            return View(movie);
        }

        movie.IsAvailable = true;
        await movieService.AddMovieAsync(movie, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
            return NotFound();

        var movie = await movieService.GetMovieAsync(id.Value, cancellationToken);
        if (movie is null)
            return NotFound();

        await LoadGenresAsync(movie.GenreId, cancellationToken);
        return View(movie);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,GenreId")] Movie movie,
        CancellationToken cancellationToken)
    {
        if (id != movie.Id)
            return NotFound();

        if (ModelState.IsValid &&
            await genreService.GetByIdAsync(movie.GenreId, cancellationToken) is null)
            ModelState.AddModelError(nameof(movie.GenreId), "Le genre sélectionné n'existe pas.");

        if (ModelState.IsValid)
        {
            if (await movieService.UpdateMovieAsync(movie, cancellationToken))
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError(string.Empty,
                "Le film a été modifié entre-temps. Rechargez la page avant de réessayer.");
        }

        await LoadGenresAsync(movie.GenreId, cancellationToken);
        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
            return NotFound();

        var movie = await movieService.GetMovieAsync(id.Value, cancellationToken);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        await movieService.DeleteMovieAsync(id, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Search(
        string? keyword,
        int? genreId,
        bool onlyAvailable,
        CancellationToken cancellationToken)
    {
        ViewBag.Genres = new SelectList(
            await genreService.GetAllAsync(cancellationToken), "Id", "Name", genreId);
        ViewBag.Keyword = keyword;
        ViewBag.GenreId = genreId;
        ViewBag.OnlyAvailable = onlyAvailable;
        return View(await movieService.SearchAsync(keyword, genreId, onlyAvailable, cancellationToken));
    }

    [AllowAnonymous]
    public async Task<IActionResult> AvailableByGenre(
        int genreId,
        int page = 1,
        int pageSize = 5,
        CancellationToken cancellationToken = default)
    {
        var genre = await genreService.GetByIdAsync(genreId, cancellationToken);
        if (genre is null)
            return NotFound();

        ViewBag.GenreName = genre.Name;
        ViewBag.GenreId = genreId;
        return View(await movieService.GetAvailableMoviesByGenreAsync(
            genreId, page, pageSize, cancellationToken));
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(
        MovieReviewInputModel reviewInput,
        CancellationToken cancellationToken)
    {
        var movie = await movieService.GetMovieAsync(reviewInput.MovieId, cancellationToken);
        if (movie is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildDetailsViewModelAsync(movie, cancellationToken);
            invalidModel.NewReview = reviewInput;
            return View("Details", invalidModel);
        }

        await reviewService.AddReviewAsync(new MovieReview
        {
            MovieId = movie.Id,
            ReviewerName = reviewInput.ReviewerName.Trim(),
            Rating = reviewInput.Rating,
            Comment = reviewInput.Comment,
            Tags = (reviewInput.Tags ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList(),
            Spoiler = reviewInput.Spoiler,
            Language = reviewInput.Language,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        TempData["ReviewMessage"] = "Votre avis a été enregistré.";
        return RedirectToAction(nameof(Details), new { id = movie.Id });
    }

    private async Task<MovieDetailsViewModel> BuildDetailsViewModelAsync(
        Movie movie,
        CancellationToken cancellationToken)
        => new()
        {
            Movie = movie,
            Reviews = await reviewService.GetReviewsForMovieAsync(movie.Id, cancellationToken),
            AverageRating = await reviewService.GetAverageRatingAsync(movie.Id, cancellationToken),
            NewReview = new MovieReviewInputModel { MovieId = movie.Id }
        };

    private async Task LoadGenresAsync(
        int? selectedGenreId = null,
        CancellationToken cancellationToken = default)
    {
        var genres = await genreService.GetAllAsync(cancellationToken);
        ViewData["GenreId"] = new SelectList(genres, "Id", "Name", selectedGenreId);
    }
}
