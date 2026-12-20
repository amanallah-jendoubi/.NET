using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using tp_git.Models;
using tp_git.Services;

namespace tp_git.Controllers;

[Authorize(Roles = "Admin")]
public sealed class CustomerController(ICustomerService customerService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
        => View(await customerService.GetAllAsync(cancellationToken));

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var customer = await customerService.GetByIdAsync(id, cancellationToken);
        return customer is null ? NotFound() : View(customer);
    }

    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await LoadMembershipsAsync(cancellationToken);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        Customer customer,
        CancellationToken cancellationToken)
    {
        var memberships = await customerService.GetMembershipTypesAsync(cancellationToken);
        if (ModelState.IsValid &&
            memberships.All(membership => membership.Id != customer.MembershipTypeId))
            ModelState.AddModelError(
                nameof(customer.MembershipTypeId), "Le type d'abonnement sélectionné n'existe pas.");

        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .ToList();
            ViewBag.Memberships = new SelectList(
                memberships, "Id", "Name", customer.MembershipTypeId);
            return View(customer);
        }

        await customerService.AddAsync(customer, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync(CancellationToken cancellationToken)
    {
        var memberships = await customerService.GetMembershipTypesAsync(cancellationToken);
        ViewBag.Memberships = new SelectList(memberships, "Id", "Name");
    }
}
