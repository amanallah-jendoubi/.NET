using MongoDB.Driver;
using tp_git.Models;

namespace tp_git.Services;

public class MongoReviewService : IReviewService
{
    private readonly IMongoCollection<MovieReview> _reviews;

    public MongoReviewService(IMongoDatabase database)
    {
        _reviews = database.GetCollection<MovieReview>("MovieReviews");
    }

    public async Task<IReadOnlyList<MovieReview>> GetReviewsForMovieAsync(
        int movieId,
        CancellationToken cancellationToken = default)
        => await _reviews.Find(review => review.MovieId == movieId)
            .SortByDescending(review => review.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task AddReviewAsync(MovieReview review, CancellationToken cancellationToken = default)
        => _reviews.InsertOneAsync(review, cancellationToken: cancellationToken);

    public async Task<double?> GetAverageRatingAsync(
        int movieId,
        CancellationToken cancellationToken = default)
    {
        var result = await _reviews.Aggregate()
            .Match(review => review.MovieId == movieId)
            .Group(_ => 1, group => new { AverageRating = group.Average(review => review.Rating) })
            .FirstOrDefaultAsync(cancellationToken);

        return result?.AverageRating;
    }
}
