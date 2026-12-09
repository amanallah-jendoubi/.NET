using tp_git.Models;

namespace tp_git.Services;

public interface IReviewService
{
    Task<IReadOnlyList<MovieReview>> GetReviewsForMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default);

    Task AddReviewAsync(MovieReview review, CancellationToken cancellationToken = default);

    Task<double?> GetAverageRatingAsync(int movieId, CancellationToken cancellationToken = default);
}
