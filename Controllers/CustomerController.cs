using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using tp_git.Models;
using tp_git.ViewModels;

namespace tp_git.Controllers;

public class CustomerController(RentalDbContext db, ILogger<CustomerController> logger) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var includeQuery = db.Customers
            .AsNoTracking()
            .Include(customer => customer.MembershipType)
            .OrderBy(customer => customer.Name);
        logger.LogInformation("Customer Include query:{NewLine}{Sql}",
            Environment.NewLine, includeQuery.ToQueryString());

        var projectionQuery = db.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.Name)
            .Select(customer => new CustomerIndexViewModel
            {
                Id = customer.Id,
                Name = customer.Name,
                Email = customer.Email,
                MembershipTypeName = customer.MembershipType!.Name,
                DiscountPercent = customer.MembershipType.DiscountPercent
            });
        logger.LogInformation("Customer projection query:{NewLine}{Sql}",
            Environment.NewLine, projectionQuery.ToQueryString());

        return View(await projectionQuery.ToListAsync(cancellationToken));
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var customer = await db.Customers
            .AsNoTracking()
            .Include(candidate => candidate.MembershipType)
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        return customer is null ? NotFound() : View(customer);
    }

    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await LoadMembershipsAsync(cancellationToken: cancellationToken);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer customer, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid &&
            !await db.MembershipTypes.AnyAsync(
                membership => membership.Id == customer.MembershipTypeId,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(customer.MembershipTypeId),
                "Le type d'abonnement sélectionné n'existe pas.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .ToList();
            await LoadMembershipsAsync(customer.MembershipTypeId, cancellationToken);
            return View(customer);
        }

        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync(
        int? selectedId = null,
        CancellationToken cancellationToken = default)
    {
        var memberships = await db.MembershipTypes
            .AsNoTracking()
            .OrderBy(membership => membership.Name)
            .ToListAsync(cancellationToken);
        ViewBag.Memberships = new SelectList(memberships, "Id", "Name", selectedId);
    }
}
