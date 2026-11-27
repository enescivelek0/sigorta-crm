using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SigortaCRM.Web.Data;
using SigortaCRM.Web.Infrastructure;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Web.Controllers;

public class CustomersController(AppDbContext db, AuditService audit, CurrentUser user) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        var query = db.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(c => (c.FirstName + " " + c.LastName).Contains(q) || c.NationalId == q || c.City!.Contains(q));
        }
        ViewBag.Query = q;
        var list = await query.Include(c => c.Policies).OrderBy(c => c.FirstName).ThenBy(c => c.LastName).ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var c = await db.Customers
            .Include(x => x.Policies).ThenInclude(p => p.Claims)
            .Include(x => x.QuoteRequests).ThenInclude(r => r.Quotes)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();
        ViewBag.Revealed = TempData["revealed"] as int? == id;
        return View(c);
    }

    /// <summary>KVKK: Açık kişisel veri görüntüleme yalnızca yöneticiye açık ve her seferinde loglanır.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reveal(int id, string reason)
    {
        if (!user.IsManager) return Forbid();
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["error"] = "Kişisel veriyi görüntülemek için gerekçe girmelisiniz.";
            return RedirectToAction(nameof(Details), new { id });
        }
        await audit.LogAsync("Kişisel veri görüntülendi", nameof(Customer), id, $"Gerekçe: {reason}");
        TempData["revealed"] = id;
        return RedirectToAction(nameof(Details), new { id });
    }

    public IActionResult Create() => View(new Customer { KvkkConsent = true });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer model)
    {
        if (await db.Customers.AnyAsync(c => c.NationalId == model.NationalId))
            ModelState.AddModelError(nameof(Customer.NationalId), "Bu TC Kimlik No ile kayıtlı müşteri zaten var");
        if (!model.KvkkConsent)
            ModelState.AddModelError(nameof(Customer.KvkkConsent), "KVKK aydınlatma metni onayı olmadan kayıt açılamaz");
        if (!ModelState.IsValid) return View(model);

        model.KvkkConsentAt = DateTime.UtcNow;
        model.CreatedAt = DateTime.UtcNow;
        db.Customers.Add(model);
        await db.SaveChangesAsync();
        await audit.LogAsync("Müşteri oluşturuldu", nameof(Customer), model.Id);
        TempData["ok"] = "Müşteri kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var c = await db.Customers.FindAsync(id);
        return c is null ? NotFound() : View(c);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Customer model)
    {
        var c = await db.Customers.FindAsync(id);
        if (c is null) return NotFound();
        // TC Kimlik No düzenlenemez; formdan gelse bile mevcut değeri koruyoruz
        ModelState.Remove(nameof(Customer.NationalId));
        if (!ModelState.IsValid) { model.NationalId = c.NationalId; return View(model); }

        c.FirstName = model.FirstName;
        c.LastName = model.LastName;
        c.Phone = model.Phone;
        c.Email = model.Email;
        c.City = model.City;
        c.BirthDate = model.BirthDate;
        if (c.KvkkConsent != model.KvkkConsent)
        {
            c.KvkkConsent = model.KvkkConsent;
            c.KvkkConsentAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        await audit.LogAsync("Müşteri güncellendi", nameof(Customer), id);
        TempData["ok"] = "Müşteri güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
