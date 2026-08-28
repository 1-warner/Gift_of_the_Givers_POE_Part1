using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GiftOfTheGiversApp.Data;
using GiftOfTheGiversApp.Models;

namespace GiftOfTheGiversApp.Controllers;

[Authorize(Roles = SeedData.EmployeeRole)]
public class EmployeeController : Controller
{
    private readonly ApplicationDbContext _db;

    public EmployeeController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Dashboard()
    {
        ViewBag.Volunteers = await _db.Volunteers.OrderByDescending(v => v.RegisteredAt).ToListAsync();
        ViewBag.Projects = await _db.ReliefProjects.ToListAsync();
        ViewBag.Updates = await _db.ProjectUpdates.Include(u => u.Project)
            .OrderByDescending(u => u.PostedAt).ToListAsync();
        ViewBag.DonationCount = await _db.Donations.CountAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PostUpdate(int projectId, string body)
    {
        if (projectId > 0 && !string.IsNullOrWhiteSpace(body))
        {
            _db.ProjectUpdates.Add(new ProjectUpdate
            {
                ProjectId = projectId,
                Body = body,
                AuthorName = User.Identity?.Name,
                PostedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Dashboard));
    }
}
