using Microsoft.EntityFrameworkCore;
using tp_git.Models;
using tp_git.Repositories;
using tp_git.ViewModels;

namespace tp_git.Services;

public sealed class MovieService(
    IMovieRepository movies,
    IGenreRepository genres,
    IRentalRepository rentals,
    ICustomerRepository customers,
    ILogger<MovieService> logger) : IMovieService
{
    public Task<IReadOnlyList<Movie>> GetMoviesByGenreAsync(
        int genreId,
        CancellationToken cancellationToken = default)
        => movies.GetByGenreAsync(genreId, cancellationToken);

    public Task<IReadOnlyList<Movie>> GetMoviesByGenreIdAsync(
        int genreId,
        CancellationToken cancellationToken = default)
        => movies.GetByGenreAsync(genreId, cancellationToken);

    public async Task<IReadOnlyList<Movie>> GetMoviesSortedAsync(
        CancellationToken cancellationToken = default)
        => await movies.Query()
            .Include(movie => movie.Genre)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<MovieListItemVm>> GetAvailableMoviesByGenreAsync(
        int genreId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = movies.Query()
            .Where(movie => movie.GenreId == genreId && movie.IsAvailable)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .Select(movie => new MovieListItemVm
            {
                Id = movie.Id,
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            });

        var totalItems = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        var pageQuery = query.Skip((page - 1) * pageSize).Take(pageSize);
        logger.LogInformation("Available movie page SQL:{NewLine}{Sql}",
            Environment.NewLine, pageQuery.ToQueryString());

        return new PagedResult<MovieListItemVm>(
            await pageQuery.ToListAsync(cancellationToken),
            page,
            pageSize,
            totalItems);
    }

    public async Task<PagedResult<MovieListItemVm>> GetMovieListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = movies.Query()
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .Select(movie => new MovieListItemVm
            {
                Id = movie.Id,
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            });
        var totalItems = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        return new PagedResult<MovieListItemVm>(
            await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken),
            page,
            pageSize,
            totalItems);
    }

    public async Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync(
        CancellationToken cancellationToken = default)
        => await genres.Query()
            .OrderBy(genre => genre.Name)
            .GroupJoin(
                movies.Query(),
                genre => genre.Id,
                movie => movie.GenreId,
                (genre, genreMovies) => new GenreMovieCountVm
                {
                    GenreId = genre.Id,
                    GenreName = genre.Name,
                    MovieCount = genreMovies.Count()
                })
            .OrderByDescending(item => item.MovieCount)
            .ThenBy(item => item.GenreName)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MovieListItemVm>> SearchAsync(
        string? keyword,
        int? genreId,
        bool onlyAvailable,
        CancellationToken cancellationToken = default)
    {
        var query = movies.Query();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var normalizedKeyword = keyword.Trim().ToUpperInvariant();
            query = query.Where(movie => movie.Name.ToUpper().Contains(normalizedKeyword));
        }

        if (genreId.HasValue)
            query = query.Where(movie => movie.GenreId == genreId.Value);
        if (onlyAvailable)
            query = query.Where(movie => movie.IsAvailable);

        return await query
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .Select(movie => new MovieListItemVm
            {
                Id = movie.Id,
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> CanDeleteGenreAsync(
        int genreId,
        CancellationToken cancellationToken = default)
    {
        var genreExists = await genres.Query()
            .AnyAsync(genre => genre.Id == genreId, cancellationToken);
        return genreExists && await movies.Query()
            .AllAsync(movie => movie.GenreId != genreId, cancellationToken);
    }

    public async Task<IReadOnlyList<MovieRentalCountVm>> GetMostRentedMoviesAsync(
        int top,
        CancellationToken cancellationToken = default)
    {
        top = Math.Clamp(top, 1, 100);
        var rentalCounts = await rentals.Query()
            .GroupBy(rental => rental.MovieId)
            .Select(group => new { MovieId = group.Key, Count = group.Count() })
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.MovieId)
            .Take(top)
            .ToListAsync(cancellationToken);
        if (rentalCounts.Count == 0)
            return [];

        var movieIds = rentalCounts.Select(item => item.MovieId).ToArray();
        var titles = await movies.Query()
            .Where(movie => movieIds.Contains(movie.Id))
            .Select(movie => new { movie.Id, movie.Name })
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name, cancellationToken);

        return rentalCounts
            .Where(item => titles.ContainsKey(item.MovieId))
            .Select(item => new MovieRentalCountVm
            {
                MovieId = item.MovieId,
                MovieName = titles[item.MovieId],
                RentalCount = item.Count
            })
            .ToList();
    }

    public async Task<IReadOnlyList<MovieListItemVm>> GetNeverRentedMoviesAsync(
        CancellationToken cancellationToken = default)
    {
        var rentedMovieIds = await rentals.Query()
            .Select(rental => rental.MovieId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return await movies.Query()
            .Where(movie => !rentedMovieIds.Contains(movie.Id))
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .Select(movie => new MovieListItemVm
            {
                Id = movie.Id,
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<double> GetAverageRentalsPerCustomerAsync(
        CancellationToken cancellationToken = default)
        => await customers.Query()
            .Select(customer => (double?)rentals.Query()
                .Count(rental => rental.CustomerId == customer.Id))
            .AverageAsync(cancellationToken) ?? 0;

    public Task<Movie?> GetMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default)
        => movies.GetWithGenreAsync(movieId, cancellationToken);

    public async Task AddMovieAsync(Movie movie, CancellationToken cancellationToken = default)
    {
        await movies.AddAsync(movie, cancellationToken);
        await movies.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateMovieAsync(
        Movie movie,
        CancellationToken cancellationToken = default)
    {
        var existing = await movies.GetByIdAsync(movie.Id, cancellationToken);
        if (existing is null)
            return false;

        existing.Name = movie.Name;
        existing.GenreId = movie.GenreId;
        try
        {
            await movies.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task DeleteMovieAsync(int movieId, CancellationToken cancellationToken = default)
    {
        var movie = await movies.GetByIdAsync(movieId, cancellationToken);
        if (movie is null)
            return;

        movies.Remove(movie);
        await movies.SaveChangesAsync(cancellationToken);
    }
}
