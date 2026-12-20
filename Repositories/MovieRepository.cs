using Microsoft.EntityFrameworkCore;
using tp_git.Models;

namespace tp_git.Repositories;

public sealed class MovieRepository(ApplicationDbContext context)
    : GenericRepository<Movie, ApplicationDbContext>(context), IMovieRepository
{
    public async Task<IReadOnlyList<Movie>> GetByGenreAsync(
        int genreId,
        CancellationToken cancellationToken = default)
        => await Query()
            .Where(movie => movie.GenreId == genreId)
            .Include(movie => movie.Genre)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Movie>> GetAvailableAsync(
        CancellationToken cancellationToken = default)
        => await Query()
            .Where(movie => movie.IsAvailable)
            .Include(movie => movie.Genre)
            .ToListAsync(cancellationToken);

    public Task<Movie?> GetWithGenreAsync(
        int movieId,
        CancellationToken cancellationToken = default)
        => Query()
            .Include(movie => movie.Genre)
            .SingleOrDefaultAsync(movie => movie.Id == movieId, cancellationToken);

    public Task<int> RestoreAvailabilityAsync(
        int movieId,
        byte[] expectedRowVersion,
        CancellationToken cancellationToken = default)
        => Context.Set<Movie>()
            .Where(movie =>
                movie.Id == movieId &&
                !movie.IsAvailable &&
                movie.RowVersion == expectedRowVersion)
            .ExecuteUpdateAsync(
                updates => updates.SetProperty(movie => movie.IsAvailable, true),
                cancellationToken);
}
