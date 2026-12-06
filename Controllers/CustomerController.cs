using tp_git.Models;
using Microsoft.AspNetCore.Mvc;

namespace tp_git.Controllers;

public class CustomerController : Controller
{
    private static readonly List<Customer> _customers = new()
    {
        new Customer { Id = 1, Name = "Customer 1" },
        new Customer { Id = 2, Name = "Customer 2" },
    };

    public IActionResult Details(int id)
    {
        var customer = _customers.FirstOrDefault(c => c.Id == id);
        if (customer == null) return NotFound();
        return View(customer);
    }
}