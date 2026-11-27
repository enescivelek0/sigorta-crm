using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SigortaCRM.Web.Data;
using SigortaCRM.Web.Infrastructure;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Web.Controllers;

public class DashboardViewModel
{
    public int CustomerCount { get; set; }
    public int ActivePolicyCount { get; set; }
    public decimal TotalPremium { get; set; }
    public int OpenClaimCount { get; set; }
    public List<Policy> UpcomingRenewals { get; set; } = new();
    public List<(string Product, int Count, decimal Premium)> ByProduct { get; set; } = new();
    public List<QuoteRequest> RecentQuotes { get; set; } = new();
}

public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var active = db.Policies.Where(p => p.Status == PolicyStatus.Active);
        var limit = DateTime.Today.AddDays(30);

        var byProduct = await active.GroupBy(p => p.Product)
            .Select(g => new { g.Key, Count = g.Count(), Premium = g.Sum(p => p.Premium) })
            .ToListAsync();

        var vm = new DashboardViewModel
        {
            CustomerCount = await db.Customers.CountAsync(),
            ActivePolicyCount = await active.CountAsync(),
            TotalPremium = byProduct.Sum(x => x.Premium),
            OpenClaimCount = await db.Claims.CountAsync(c => c.Status == ClaimStatus.Open || c.Status == ClaimStatus.InReview),
            UpcomingRenewals = await active.Include(p => p.Customer)
                .Where(p => p.EndDate >= DateTime.Today && p.EndDate <= limit)
                .OrderBy(p => p.EndDate).Take(8).ToListAsync(),
            ByProduct = byProduct.OrderByDescending(x => x.Premium)
                .Select(x => (x.Key.DisplayName(), x.Count, x.Premium)).ToList(),
            RecentQuotes = await db.QuoteRequests.Include(q => q.Customer).Include(q => q.Quotes)
                .OrderByDescending(q => q.Id).Take(5).ToListAsync()
        };
        return View(vm);
    }

    /// <summary>Demo rol değiştirici (KVKK yetki farkını göstermek için).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult SetRole(string role, string? returnUrl)
    {
        Response.Cookies.Append(CurrentUser.CookieName, role == "manager" ? "manager" : "agent",
            new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, IsEssential = true });
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }

    public IActionResult About() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
