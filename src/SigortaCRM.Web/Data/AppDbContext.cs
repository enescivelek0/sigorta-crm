using Microsoft.EntityFrameworkCore;
using SigortaCRM.Web.Infrastructure;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<QuoteRequest> QuoteRequests => Set<QuoteRequest>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // SQLite decimal üzerinde sıralama/toplama yapamadığı için double olarak saklıyoruz.
        // SQL Server'a geçişte bu satır kaldırılıp decimal(18,2) kullanılabilir.
        builder.Properties<decimal>().HaveConversion<double>();
        builder.Properties<decimal?>().HaveConversion<double?>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Customer>(e =>
        {
            e.HasIndex(x => x.NationalId).IsUnique();
            e.Property(x => x.NationalId).HasMaxLength(11);
        });

        b.Entity<Policy>(e =>
        {
            e.HasIndex(x => x.PolicyNo).IsUnique();
            e.HasIndex(x => x.EndDate);
            e.HasOne(x => x.Customer).WithMany(c => c.Policies).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Claim>().HasIndex(x => x.ClaimNo).IsUnique();
        b.Entity<AuditLog>().HasIndex(x => x.At);
    }
}

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Customers.AnyAsync()) return;

        var rnd = new Random(42);
        string[] first = ["Ahmet", "Ayşe", "Mehmet", "Zeynep", "Mustafa", "Elif", "Can", "Selin", "Burak", "Deniz", "Emre", "Gizem"];
        string[] last = ["Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Öztürk", "Aydın", "Arslan", "Doğan", "Koç"];
        string[] cities = ["İstanbul", "Ankara", "İzmir", "Bursa", "Antalya", "Kocaeli"];
        string[] insurers = ["Anadolu Güven Sigorta", "Marmara Sigorta", "Ege Kalkan Sigorta"];

        var customers = Enumerable.Range(0, 14).Select(i =>
        {
            var fn = first[rnd.Next(first.Length)];
            var ln = last[rnd.Next(last.Length)];
            return new Customer
            {
                FirstName = fn,
                LastName = ln,
                NationalId = TcKimlik.Generate(rnd),
                Phone = $"05{rnd.Next(30, 60)}{rnd.Next(1000000, 9999999)}",
                Email = $"{Ascii(fn)}.{Ascii(ln)}{i}@ornek.com",
                City = cities[rnd.Next(cities.Length)],
                BirthDate = DateTime.Today.AddYears(-rnd.Next(22, 65)).AddDays(-rnd.Next(365)),
                KvkkConsent = rnd.NextDouble() > 0.15,
                KvkkConsentAt = DateTime.UtcNow.AddDays(-rnd.Next(10, 400)),
                CreatedAt = DateTime.UtcNow.AddDays(-rnd.Next(10, 400))
            };
        }).ToList();
        db.Customers.AddRange(customers);
        await db.SaveChangesAsync();

        int policySeq = 1000;
        foreach (var c in customers)
        {
            for (int k = 0; k < rnd.Next(1, 3); k++)
            {
                var product = (ProductType)rnd.Next(1, 5);
                // Bir kısmı önümüzdeki 30 gün içinde yenilemeye düşsün
                var start = DateTime.Today.AddDays(-rnd.Next(300, 360) + (rnd.NextDouble() > 0.5 ? 0 : 200));
                var p = new Policy
                {
                    PolicyNo = $"POL-{DateTime.Today:yyyy}-{++policySeq}",
                    Customer = c,
                    Product = product,
                    InsurerName = insurers[rnd.Next(insurers.Length)],
                    Premium = Math.Round((decimal)(rnd.Next(2500, 25000) + rnd.NextDouble()), 2),
                    StartDate = start,
                    EndDate = start.AddYears(1),
                    Status = PolicyStatus.Active
                };
                db.Policies.Add(p);
                if (rnd.NextDouble() > 0.7)
                {
                    p.Claims.Add(new Claim
                    {
                        ClaimNo = $"HSR-{p.PolicyNo[^4..]}-{rnd.Next(10, 99)}",
                        IncidentDate = start.AddDays(rnd.Next(10, 200)),
                        Description = product switch
                        {
                            ProductType.Trafik or ProductType.Kasko => "Kavşakta arkadan çarpma, tampon ve far hasarı.",
                            ProductType.Dask => "Deprem sonrası duvarda çatlak tespiti.",
                            _ => "Özel hastanede ayakta tedavi masrafı."
                        },
                        EstimatedAmount = rnd.Next(3000, 60000),
                        Status = (ClaimStatus)rnd.Next(1, 6)
                    });
                }
            }
        }
        await db.SaveChangesAsync();
    }

    private static string Ascii(string s) => s.ToLowerInvariant()
        .Replace('ı', 'i').Replace('ş', 's').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('ç', 'c')
        .Replace('İ', 'i').Replace('Ş', 's').Replace('Ç', 'c').Replace('Ö', 'o').Replace('Ü', 'u');
}
