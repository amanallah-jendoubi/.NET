using tp_git.Models;

namespace tp_git.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();
    public IReadOnlyList<MovieReview> Reviews { get; set; } = [];
    public double? AverageRating { get; set; }
    public MovieReviewInputModel NewReview { get; set; } = new();
}
