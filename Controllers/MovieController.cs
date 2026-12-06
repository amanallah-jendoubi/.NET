using Microsoft.AspNetCore.Mvc;
using tp_git.Models;
using tp_git.ViewModels;


namespace tp_git.Controllers;

public class MovieController : Controller
{
    private static readonly List<Movie> _movies = new()
    {
        new Movie { Id = 1, Name = "Movie 1" },
        new Movie { Id = 2, Name = "Movie 2" },
        new Movie { Id = 3, Name = "Movie 3" },
        new Movie { Id = 4, Name = "Movie 4" },
    };

    public IActionResult Index()
    {
        var vm = new MovieCustomerViewModel
        {
            Customer = new Customer { Id = 1, Name = "Customer 1" },
            Movies = _movies
        };
        return View(vm);
    }

    public IActionResult Details(int id)
    {
        var movie = _movies.FirstOrDefault(m => m.Id == id);
        if (movie == null) return NotFound();
        return View(movie);
    }


}