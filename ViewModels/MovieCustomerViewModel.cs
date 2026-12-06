using tp_git.Models;

namespace tp_git.ViewModels;

public class MovieCustomerViewModel
{
    public Customer Customer { get; set; } = new();
    public List<Movie> Movies { get; set; } = new();
}