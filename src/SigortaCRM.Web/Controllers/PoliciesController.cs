using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SigortaCRM.Web.Data;
using SigortaCRM.Web.Infrastructure;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Web.Controllers;

public class PoliciesController(AppDbContext db, AuditService audit) : Controller
{
    public async Task<IActionResult> Index(ProductType? product, PolicyStatus? status, bool renewals = false)
    {
        var q = db.Policies.Include(p => p.Customer).AsNoTracking();
        if (product is not null) q = q.Where(p => p.Product == product);
        if (status is not null) q = q.Where(p => p.Status == status);
        if (renewals)
        {
            var limit = DateTime.Today.AddDays(30);
            q = q.Where(p => p.Status == PolicyStatus.Active && p.EndDate >= DateTime.Today && p.EndDate <= limit);
        }
        ViewBag.Product = product;
        ViewBag.Status = status;
        ViewBag.Renewals = renewals;
        return View(await q.OrderBy(p => p.EndDate).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var p = await db.Policies.Include(x => x.Customer).Include(x => x.Claims).FirstOrDefaultAsync(x => x.Id == id);
        return p is null ? NotFound() : View(p);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var p = await db.Policies.FindAsync(id);
        if (p is null) return NotFound();
        p.Status = PolicyStatus.Cancelled;
        await db.SaveChangesAsync();
        await audit.LogAsync("Poliçe iptal edildi", nameof(Policy), id, p.PolicyNo);
        TempData["ok"] = "Poliçe iptal edildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddClaim(int id, Claim claim)
    {
        var p = await db.Policies.FindAsync(id);
        if (p is null) return NotFound();
        if (string.IsNullOrWhiteSpace(claim.Description))
        {
            TempData["error"] = "Hasar açıklaması zorunludur.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (claim.IncidentDate < p.StartDate || claim.IncidentDate > p.EndDate)
        {
            TempData["error"] = "Olay tarihi poliçe süresi içinde olmalıdır.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var count = await db.Claims.CountAsync(c => c.PolicyId == id);
        db.Claims.Add(new Claim
        {
            PolicyId = id,
            ClaimNo = $"HSR-{p.Id:D4}-{count + 1:D2}",
            IncidentDate = claim.IncidentDate,
            Description = claim.Description.Trim(),
            EstimatedAmount = claim.EstimatedAmount
        });
        await db.SaveChangesAsync();
        await audit.LogAsync("Hasar dosyası açıldı", nameof(Claim), id, p.PolicyNo);
        TempData["ok"] = "Hasar dosyası açıldı.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ClaimStatus(int claimId, ClaimStatus status)
    {
        var c = await db.Claims.FindAsync(claimId);
        if (c is null) return NotFound();
        var old = c.Status;
        c.Status = status;
        await db.SaveChangesAsync();
        await audit.LogAsync("Hasar durumu değişti", nameof(Claim), c.Id, $"{c.ClaimNo}: {old.DisplayName()} → {status.DisplayName()}");
        return RedirectToAction(nameof(Details), new { id = c.PolicyId });
    }
}

public class AuditController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.AuditLogs.AsNoTracking().OrderByDescending(a => a.Id).Take(200).ToListAsync());
}
