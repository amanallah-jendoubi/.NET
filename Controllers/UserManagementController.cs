using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tp_git.Models;
using tp_git.ViewModels;

namespace tp_git.Controllers;

[Authorize(Roles = "Admin")]
public sealed class UserManagementController(UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await userManager.Users
            .OrderBy(user => user.Email)
            .Select(user => new UserListItemVm
            {
                Email = user.Email ?? string.Empty,
                City = user.City
            })
            .ToListAsync(cancellationToken);

        return View(users);
    }
}
