using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using tp_git.Models;
using tp_git.Services;

namespace tp_git.Controllers;

[Authorize]
public sealed class RentalController(
    UserManager<ApplicationUser> userManager,
    IRentalService rentalService) : Controller
{
    [HttpPost("/Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId, CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
            return Challenge();
        if (user.CustomerId is not int customerId)
            return Forbid();

        var result = await rentalService.RentAsync(movieId, customerId, cancellationToken);
        TempData["RentalMessage"] = result.Message;
        TempData["RentalSucceeded"] = result.Succeeded;
        return RedirectToAction(nameof(MesLocations));
    }

    [HttpGet("/Rental/MesLocations")]
    public async Task<IActionResult> MesLocations(CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
            return Challenge();
        if (user.CustomerId is not int customerId)
            return Forbid();

        return View(await rentalService.GetRentalHistoryAsync(customerId, cancellationToken));
    }

    [HttpGet("/Rental/Details/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
            return Challenge();
        if (user.CustomerId is not int customerId)
            return Forbid();

        var rental = await rentalService.GetRentalDetailsAsync(id, customerId, cancellationToken);
        if (rental is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        return View(rental);
    }

    private async Task<ApplicationUser?> GetCurrentUserAsync()
    {
        var userId = userManager.GetUserId(User);
        return userId is null ? null : await userManager.FindByIdAsync(userId);
    }
}
