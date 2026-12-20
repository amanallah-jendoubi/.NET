using tp_git.Models;

namespace tp_git.Repositories;

public interface IReviewRepository
{
    Task<IReadOnlyList<MovieReview>> GetReviewsForMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default);
    Task AddAsync(MovieReview review, CancellationToken cancellationToken = default);
    Task<double?> GetAverageRatingAsync(
        int movieId,
        CancellationToken cancellationToken = default);
}
