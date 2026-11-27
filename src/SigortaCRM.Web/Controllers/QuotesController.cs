using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SigortaCRM.Web.Data;
using SigortaCRM.Web.Models;
using SigortaCRM.Web.Services;

namespace SigortaCRM.Web.Controllers;

public class QuoteFormModel
{
    [Required(ErrorMessage = "Müşteri seçin"), Display(Name = "Müşteri")]
    public int? CustomerId { get; set; }

    [Required, Display(Name = "Ürün")]
    public ProductType Product { get; set; } = ProductType.Kasko;

    [StringLength(12), Display(Name = "Plaka")]
    public string? VehiclePlate { get; set; }

    [Range(1980, 2030, ErrorMessage = "Geçerli bir model yılı girin"), Display(Name = "Model Yılı")]
    public int? VehicleYear { get; set; }

    [Range(0, 100_000_000), Display(Name = "Araç / Konut Değeri (₺)")]
    public decimal? AssetValue { get; set; }
}

public class QuotesController(AppDbContext db, QuoteService quotes) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.QuoteRequests.Include(q => q.Customer).Include(q => q.Quotes)
            .OrderByDescending(q => q.Id).Take(50).ToListAsync());

    public async Task<IActionResult> Create(int? customerId)
    {
        await FillCustomers();
        return View(new QuoteFormModel { CustomerId = customerId, VehicleYear = 2019, AssetValue = 950_000 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QuoteFormModel form, CancellationToken ct)
    {
        if (form.Product is ProductType.Trafik or ProductType.Kasko && form.VehicleYear is null)
            ModelState.AddModelError(nameof(form.VehicleYear), "Araç ürünlerinde model yılı zorunludur");
        if (!ModelState.IsValid) { await FillCustomers(); return View(form); }

        var request = await quotes.RequestQuotesAsync(new QuoteRequest
        {
            CustomerId = form.CustomerId!.Value,
            Product = form.Product,
            VehiclePlate = form.VehiclePlate?.ToUpperInvariant(),
            VehicleYear = form.Product is ProductType.Trafik or ProductType.Kasko ? form.VehicleYear : null,
            AssetValue = form.AssetValue
        }, ct);
        return RedirectToAction(nameof(Details), new { id = request.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var r = await db.QuoteRequests.Include(q => q.Customer).Include(q => q.Quotes)
            .FirstOrDefaultAsync(q => q.Id == id);
        if (r is null) return NotFound();
        var quoteIds = r.Quotes.Select(q => q.Id).ToList();
        ViewBag.PolicyByQuote = await db.Policies.Where(p => p.SourceQuoteId != null && quoteIds.Contains(p.SourceQuoteId.Value))
            .ToDictionaryAsync(p => p.SourceQuoteId!.Value, p => p.Id);
        return View(r);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Convert(int quoteId)
    {
        try
        {
            var policy = await quotes.ConvertToPolicyAsync(quoteId);
            TempData["ok"] = $"{policy.PolicyNo} numaralı poliçe oluşturuldu.";
            return RedirectToAction("Details", "Policies", new { id = policy.Id });
        }
        catch (InvalidOperationException ex)
        {
            TempData["error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    private async Task FillCustomers() =>
        ViewBag.Customers = new SelectList(
            await db.Customers.OrderBy(c => c.FirstName).Select(c => new { c.Id, Name = c.FirstName + " " + c.LastName }).ToListAsync(),
            "Id", "Name");
}
