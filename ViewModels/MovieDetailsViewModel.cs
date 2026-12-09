using tp_git.Models;

namespace tp_git.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();
    public IReadOnlyList<MovieReview> Reviews { get; set; } = [];
    public double? AverageRating { get; set; }
    public IReadOnlyList<CustomerRentalOption> Customers { get; set; } = [];
    public int SelectedCustomerId { get; set; }
    public MovieReviewInputModel NewReview { get; set; } = new();
}

public class CustomerRentalOption
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
