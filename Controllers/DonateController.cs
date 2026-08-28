using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GiftOfTheGiversApp.Data;
using GiftOfTheGiversApp.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GiftOfTheGiversApp.Controllers;

public class DonateController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public DonateController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Projects = await _db.ReliefProjects.Where(p => p.Status == "Active").ToListAsync();
        return View(new Donation { Amount = 100 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(Donation model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Projects = await _db.ReliefProjects.Where(p => p.Status == "Active").ToListAsync();
            return View(model);
        }

        // Link to the signed-in donor if there is one; otherwise it is an anonymous guest donation.
        if (User.Identity?.IsAuthenticated == true)
        {
            model.DonorUserId = _userManager.GetUserId(User);
            model.DonorName = User.Identity.Name;
        }
        else
        {
            model.DonorName = string.IsNullOrWhiteSpace(model.DonorName) ? "Anonymous Guest" : model.DonorName;
        }

        model.DonatedAt = DateTime.UtcNow;
        model.ReferenceNo = $"GOTG-TAX-{DateTime.UtcNow:yyyy}-{Random.Shared.Next(1000, 9999)}";

        _db.Donations.Add(model);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Certificate), new { id = model.DonationId });
    }

    [HttpGet]
    public async Task<IActionResult> Certificate(int id)
    {
        var donation = await _db.Donations.Include(d => d.Project).FirstOrDefaultAsync(d => d.DonationId == id);
        if (donation == null) return NotFound();
        return View(donation);
    }

    [HttpGet]
    public async Task<IActionResult> CertificatePdf(int id)
    {
        var donation = await _db.Donations.Include(d => d.Project).FirstOrDefaultAsync(d => d.DonationId == id);
        if (donation == null) return NotFound();

        var pdf = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(t => t.FontSize(12).FontColor(Colors.Grey.Darken3));

                page.Header().Column(col =>
                {
                    col.Item().Text("Gift of the Givers Foundation").FontSize(20).Bold().FontColor("#C0392B");
                    col.Item().Text("Section 18A Tax Certificate (Placeholder — prototype)").FontSize(11).FontColor(Colors.Grey.Medium);
                    col.Item().PaddingTop(6).LineHorizontal(1).LineColor("#C0392B");
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Spacing(10);
                    col.Item().Text("This certifies receipt of the following donation:").Bold();
                    col.Item().Text($"Certificate reference: {donation.ReferenceNo}");
                    col.Item().Text($"Donor: {donation.DonorName}");
                    col.Item().Text($"Amount: {donation.Amount:0.00} {donation.Currency}");
                    col.Item().Text($"Type: {donation.Frequency}");
                    col.Item().Text($"Project: {(donation.Project != null ? donation.Project.Name : "General fund")}");
                    col.Item().Text($"Date: {donation.DonatedAt:dd MMMM yyyy}");
                    col.Item().PaddingTop(20).Text("Thank you for supporting disaster relief across South Africa and beyond.")
                        .Italic().FontColor(Colors.Grey.Darken1);
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Gift of the Givers — Portfolio of Evidence prototype. ");
                    t.Span("Values are symbolic and not valid for SARS purposes.").FontColor(Colors.Grey.Medium);
                });
            });
        }).GeneratePdf();

        return File(pdf, "application/pdf", $"TaxCertificate-{donation.ReferenceNo}.pdf");
    }
}
