using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SigortaCRM.Web.Data;
using SigortaCRM.Web.Infrastructure;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Web.Controllers.Api;

public record CustomerDto(int Id, string FullName, string NationalIdMasked, string PhoneMasked, string? City, int PolicyCount);
public record PolicyDto(int Id, string PolicyNo, string Product, string Insurer, decimal Premium,
    DateOnly StartDate, DateOnly EndDate, string Status, int CustomerId, string CustomerName);
public record ClaimDto(int Id, string ClaimNo, string PolicyNo, DateOnly IncidentDate, decimal EstimatedAmount, string Status);

/// <summary>Dış sistemlerin (mobil uygulama, web sitesi, raporlama) tüketebileceği REST API.
/// Kişisel veriler API'de daima maskeli döner.</summary>
[ApiController]
[Route("api/customers")]
[Produces("application/json")]
public class CustomersApiController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<CustomerDto>> Get([FromQuery] string? city) =>
        (await db.Customers.AsNoTracking().Include(c => c.Policies)
            .Where(c => city == null || c.City == city).OrderBy(c => c.Id).ToListAsync())
        .Select(ToDto);

    [HttpGet("{id:int}")]
    [ProducesResponseType<CustomerDto>(200), ProducesResponseType(404)]
    public async Task<ActionResult<CustomerDto>> GetById(int id)
    {
        var c = await db.Customers.AsNoTracking().Include(x => x.Policies).FirstOrDefaultAsync(x => x.Id == id);
        return c is null ? NotFound() : ToDto(c);
    }

    [HttpGet("{id:int}/policies")]
    public async Task<ActionResult<IEnumerable<PolicyDto>>> GetPolicies(int id)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == id)) return NotFound();
        var list = await db.Policies.AsNoTracking().Include(p => p.Customer).Where(p => p.CustomerId == id).ToListAsync();
        return Ok(list.Select(PoliciesApiController.ToDto));
    }

    private static CustomerDto ToDto(Customer c) =>
        new(c.Id, c.FullName, KvkkMasker.MaskNationalId(c.NationalId), KvkkMasker.MaskPhone(c.Phone), c.City, c.Policies.Count);
}

[ApiController]
[Route("api/policies")]
[Produces("application/json")]
public class PoliciesApiController(AppDbContext db) : ControllerBase
{
    /// <summary>Poliçeleri listeler. expiringInDays verilirse o gün sayısı içinde biten aktif poliçeler döner.</summary>
    [HttpGet]
    public async Task<IEnumerable<PolicyDto>> Get([FromQuery] ProductType? product, [FromQuery] int? expiringInDays)
    {
        var q = db.Policies.AsNoTracking().Include(p => p.Customer).AsQueryable();
        if (product is not null) q = q.Where(p => p.Product == product);
        if (expiringInDays is not null)
        {
            var limit = DateTime.Today.AddDays(expiringInDays.Value);
            q = q.Where(p => p.Status == PolicyStatus.Active && p.EndDate >= DateTime.Today && p.EndDate <= limit);
        }
        return (await q.OrderBy(p => p.EndDate).ToListAsync()).Select(ToDto);
    }

    [HttpGet("{policyNo}")]
    [ProducesResponseType<PolicyDto>(200), ProducesResponseType(404)]
    public async Task<ActionResult<PolicyDto>> GetByNo(string policyNo)
    {
        var p = await db.Policies.AsNoTracking().Include(x => x.Customer).FirstOrDefaultAsync(x => x.PolicyNo == policyNo);
        return p is null ? NotFound() : ToDto(p);
    }

    [HttpGet("{policyNo}/claims")]
    public async Task<ActionResult<IEnumerable<ClaimDto>>> GetClaims(string policyNo)
    {
        var p = await db.Policies.AsNoTracking().Include(x => x.Claims).FirstOrDefaultAsync(x => x.PolicyNo == policyNo);
        if (p is null) return NotFound();
        return Ok(p.Claims.Select(c => new ClaimDto(c.Id, c.ClaimNo, p.PolicyNo, DateOnly.FromDateTime(c.IncidentDate),
            c.EstimatedAmount, c.Status.DisplayName())));
    }

    internal static PolicyDto ToDto(Policy p) => new(p.Id, p.PolicyNo, p.Product.DisplayName(), p.InsurerName, p.Premium,
        DateOnly.FromDateTime(p.StartDate), DateOnly.FromDateTime(p.EndDate), p.Status.DisplayName(),
        p.CustomerId, p.Customer?.FullName ?? "");
}
