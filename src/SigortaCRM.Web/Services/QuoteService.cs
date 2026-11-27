using Microsoft.EntityFrameworkCore;
using SigortaCRM.Web.Data;
using SigortaCRM.Web.Infrastructure;
using SigortaCRM.Web.Integrations;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Web.Services;

public class QuoteService(AppDbContext db, InsurerSoapClient client, AuditService audit)
{
    /// <summary>Tüm sigorta şirketlerinden paralel teklif alır ve sonuçları kaydeder.</summary>
    public async Task<QuoteRequest> RequestQuotesAsync(QuoteRequest request, CancellationToken ct)
    {
        var customer = await db.Customers.FindAsync([request.CustomerId], ct)
            ?? throw new InvalidOperationException("Müşteri bulunamadı");

        db.QuoteRequests.Add(request);
        await db.SaveChangesAsync(ct);

        int? age = customer.BirthDate is { } b ? (int)((DateTime.Today - b).TotalDays / 365.25) : null;
        var dto = new QuoteRequestDto($"TKL-{request.Id}", request.Product, customer.NationalId,
            request.VehicleYear, request.AssetValue, age);

        var results = await Task.WhenAll(Insurers.All.Select(i => client.GetQuoteAsync(i, dto, ct)));

        request.Quotes.AddRange(results.Select(r => new Quote
        {
            InsurerCode = r.InsurerCode,
            InsurerName = r.InsurerName,
            Success = r.Success,
            Premium = r.Premium,
            CoverageSummary = r.Coverage,
            ExternalReference = r.Reference,
            ErrorMessage = r.Error,
            ResponseMs = r.ElapsedMs
        }));
        await db.SaveChangesAsync(ct);

        await audit.LogAsync("Teklif alındı", nameof(QuoteRequest), request.Id,
            $"{request.Product.DisplayName()} – {results.Count(r => r.Success)}/{results.Length} şirket yanıt verdi");
        return request;
    }

    /// <summary>Seçilen teklifi poliçeye dönüştürür.</summary>
    public async Task<Policy> ConvertToPolicyAsync(int quoteId)
    {
        var quote = await db.Quotes.Include(q => q.QuoteRequest).FirstOrDefaultAsync(q => q.Id == quoteId)
            ?? throw new InvalidOperationException("Teklif bulunamadı");
        if (!quote.Success || quote.Premium is null)
            throw new InvalidOperationException("Başarısız teklif poliçeleştirilemez");

        var existing = await db.Policies.FirstOrDefaultAsync(p => p.SourceQuoteId == quoteId);
        if (existing is not null) return existing;

        var nextNo = await db.Policies.CountAsync() + 1001;
        var policy = new Policy
        {
            PolicyNo = $"POL-{DateTime.Today:yyyy}-{nextNo}-{quote.InsurerCode}",
            CustomerId = quote.QuoteRequest!.CustomerId,
            Product = quote.QuoteRequest.Product,
            InsurerName = quote.InsurerName,
            Premium = quote.Premium.Value,
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddYears(1),
            SourceQuoteId = quote.Id
        };
        db.Policies.Add(policy);
        await db.SaveChangesAsync();
        await audit.LogAsync("Poliçe oluşturuldu", nameof(Policy), policy.Id, $"{policy.PolicyNo} ({quote.ExternalReference})");
        return policy;
    }
}
