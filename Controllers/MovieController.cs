using Microsoft.AspNetCore.Mvc;
using tp_git.Models;

namespace tp_git.Controllers;

public class MovieController : Controller
{
    // GET: /Movie
    public IActionResult Index()
    {
        Movie movie = new Movie
        {
            Id = 1,
            Name = "Movie 1"
        };

        List<Movie> movies = new List<Movie>()
        {
            new Movie { Id = 2, Name = "Movie 2" },
            new Movie { Id = 3, Name = "Movie 3" },
            new Movie { Id = 4, Name = "Movie 4" },
        };

        return View(movies);
    }
}