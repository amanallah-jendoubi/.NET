using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using tp_git.Models;
using tp_git.Services;
using tp_git.ViewModels;

namespace tp_git.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly RentalDbContext _rentalContext;
    private readonly RentalService _rentalService;
    private readonly IReviewService _reviewService;

    public MovieController(
        ApplicationDbContext context,
        RentalDbContext rentalContext,
        RentalService rentalService,
        IReviewService reviewService)
    {
        _context = context;
        _rentalContext = rentalContext;
        _rentalService = rentalService;
        _reviewService = reviewService;
    }

    // GET: /Movie?sortOrder=name_desc&page=2&pageSize=5
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        ViewData["CurrentSort"] = sortOrder;
        ViewData["PageSize"] = pageSize;
        ViewData["IdSort"] = sortOrder == "id" ? "id_desc" : "id";
        ViewData["NameSort"] = sortOrder == "name" ? "name_desc" : "name";

        IQueryable<Movie> query = _context.Movies
            .AsNoTracking()
            .Include(m => m.Genre);

        query = sortOrder switch
        {
            "id"        => query.OrderBy(m => m.Id),
            "id_desc"   => query.OrderByDescending(m => m.Id),
            "name"      => query.OrderBy(m => m.Name),
            "name_desc" => query.OrderByDescending(m => m.Name),
            _           => query.OrderBy(m => m.Id)
        };

        var totalItems = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(totalPages, 1)));

        var movies = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewData["Page"] = page;
        ViewData["TotalPages"] = totalPages;

        return View(movies);
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var movie = await _context.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (movie == null) return NotFound();

        return View(await BuildDetailsViewModelAsync(movie, cancellationToken));
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (ModelState.IsValid && !await _context.Genres.AnyAsync(genre => genre.Id == movie.GenreId))
            ModelState.AddModelError(nameof(movie.GenreId), "Le genre sélectionné n'existe pas.");

        if (ModelState.IsValid)
        {
            movie.IsAvailable = true;
            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _context.Movies.FindAsync(id);
        if (movie == null) return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
    {
        if (id != movie.Id) return NotFound();

        if (ModelState.IsValid && !await _context.Genres.AnyAsync(genre => genre.Id == movie.GenreId))
            ModelState.AddModelError(nameof(movie.GenreId), "Le genre sélectionné n'existe pas.");

        if (ModelState.IsValid)
        {
            try
            {
                var existingMovie = await _context.Movies.FindAsync(id);
                if (existingMovie is null) return NotFound();
                existingMovie.Name = movie.Name;
                existingMovie.GenreId = movie.GenreId;
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Movies.AnyAsync(m => m.Id == id))
                    return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    // GET: /Movie/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _context.Movies
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null) return NotFound();

        return View(movie);
    }

    // POST: /Movie/DeleteConfirmed/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _context.Movies.FindAsync(id);
        if (movie != null)
        {
            _context.Movies.Remove(movie);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int movieId, int customerId, CancellationToken cancellationToken)
    {
        var result = await _rentalService.RentAsync(movieId, customerId, cancellationToken);
        TempData["RentalMessage"] = result.Message;
        TempData["RentalSucceeded"] = result.Succeeded;
        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(
        MovieReviewInputModel reviewInput,
        CancellationToken cancellationToken)
    {
        var movie = await _context.Movies
            .AsNoTracking()
            .Include(candidate => candidate.Genre)
            .SingleOrDefaultAsync(candidate => candidate.Id == reviewInput.MovieId, cancellationToken);
        if (movie is null) return NotFound();

        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildDetailsViewModelAsync(movie, cancellationToken);
            invalidModel.NewReview = reviewInput;
            return View("Details", invalidModel);
        }

        await _reviewService.AddReviewAsync(new MovieReview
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
    {
        var reviews = await _reviewService.GetReviewsForMovieAsync(movie.Id, cancellationToken);
        var average = await _reviewService.GetAverageRatingAsync(movie.Id, cancellationToken);
        var customers = await _rentalContext.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.Name)
            .Select(customer => new CustomerRentalOption { Id = customer.Id, Name = customer.Name })
            .ToListAsync(cancellationToken);

        return new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = reviews,
            AverageRating = average,
            Customers = customers,
            NewReview = new MovieReviewInputModel { MovieId = movie.Id }
        };
    }

    private async Task LoadGenresAsync(int? selectedGenreId = null)
    {
        var genres = await _context.Genres
            .AsNoTracking()
            .OrderBy(genre => genre.Name)
            .ToListAsync();
        ViewData["GenreId"] = new SelectList(genres, "Id", "Name", selectedGenreId);
    }
}