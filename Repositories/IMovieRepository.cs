using tp_git.Models;

namespace tp_git.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    Task<IReadOnlyList<Movie>> GetByGenreAsync(
        int genreId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movie>> GetAvailableAsync(CancellationToken cancellationToken = default);
    Task<Movie?> GetWithGenreAsync(int movieId, CancellationToken cancellationToken = default);
    Task<int> RestoreAvailabilityAsync(
        int movieId,
        byte[] expectedRowVersion,
        CancellationToken cancellationToken = default);
}
