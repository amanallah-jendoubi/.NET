using tp_git.Models;
using tp_git.Repositories;

namespace tp_git.Services;

public sealed class MongoReviewService(IReviewRepository reviews) : IReviewService
{
    public Task<IReadOnlyList<MovieReview>> GetReviewsForMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default)
        => reviews.GetReviewsForMovieAsync(movieId, cancellationToken);

    public Task AddReviewAsync(MovieReview review, CancellationToken cancellationToken = default)
        => reviews.AddAsync(review, cancellationToken);

    public Task<double?> GetAverageRatingAsync(
        int movieId,
        CancellationToken cancellationToken = default)
        => reviews.GetAverageRatingAsync(movieId, cancellationToken);
}
