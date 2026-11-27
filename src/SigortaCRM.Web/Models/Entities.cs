using System.ComponentModel.DataAnnotations;
using SigortaCRM.Web.Infrastructure;

namespace SigortaCRM.Web.Models;

public enum ProductType
{
    [Display(Name = "Trafik")] Trafik = 1,
    [Display(Name = "Kasko")] Kasko = 2,
    [Display(Name = "DASK")] Dask = 3,
    [Display(Name = "Tamamlayıcı Sağlık")] Saglik = 4
}

public enum PolicyStatus
{
    [Display(Name = "Aktif")] Active = 1,
    [Display(Name = "İptal")] Cancelled = 2,
    [Display(Name = "Süresi Doldu")] Expired = 3
}

public enum ClaimStatus
{
    [Display(Name = "Açık")] Open = 1,
    [Display(Name = "İncelemede")] InReview = 2,
    [Display(Name = "Onaylandı")] Approved = 3,
    [Display(Name = "Reddedildi")] Rejected = 4,
    [Display(Name = "Ödendi")] Paid = 5
}

public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur"), StringLength(50), Display(Name = "Ad")]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Soyad zorunludur"), StringLength(50), Display(Name = "Soyad")]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "TC Kimlik No zorunludur"), TcKimlikNo, Display(Name = "TC Kimlik No")]
    public string NationalId { get; set; } = "";

    [Required(ErrorMessage = "Telefon zorunludur"), Phone, StringLength(20), Display(Name = "Telefon")]
    public string Phone { get; set; } = "";

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin"), StringLength(100), Display(Name = "E-posta")]
    public string? Email { get; set; }

    [StringLength(40), Display(Name = "Şehir")]
    public string? City { get; set; }

    [DataType(DataType.Date), Display(Name = "Doğum Tarihi")]
    public DateTime? BirthDate { get; set; }

    [Display(Name = "KVKK Açık Rıza")]
    public bool KvkkConsent { get; set; }
    public DateTime? KvkkConsentAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Policy> Policies { get; set; } = new();
    public List<QuoteRequest> QuoteRequests { get; set; } = new();

    public string FullName => $"{FirstName} {LastName}";
}

public class QuoteRequest
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public ProductType Product { get; set; }

    [StringLength(12)] public string? VehiclePlate { get; set; }
    public int? VehicleYear { get; set; }
    public decimal? AssetValue { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Quote> Quotes { get; set; } = new();
}

/// <summary>Bir sigorta şirketinin SOAP servisinden dönen tek teklif.</summary>
public class Quote
{
    public int Id { get; set; }
    public int QuoteRequestId { get; set; }
    public QuoteRequest? QuoteRequest { get; set; }

    public string InsurerCode { get; set; } = "";
    public string InsurerName { get; set; } = "";
    public bool Success { get; set; }
    public decimal? Premium { get; set; }
    public string? CoverageSummary { get; set; }
    public string? ExternalReference { get; set; }
    public string? ErrorMessage { get; set; }
    public int ResponseMs { get; set; }
}

public class Policy
{
    public int Id { get; set; }
    public string PolicyNo { get; set; } = "";
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public ProductType Product { get; set; }
    public string InsurerName { get; set; } = "";
    public decimal Premium { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public PolicyStatus Status { get; set; } = PolicyStatus.Active;
    public int? SourceQuoteId { get; set; }
    public List<Claim> Claims { get; set; } = new();

    public int DaysToExpiry => (EndDate.Date - DateTime.Today).Days;
}

public class Claim
{
    public int Id { get; set; }
    public string ClaimNo { get; set; } = "";
    public int PolicyId { get; set; }
    public Policy? Policy { get; set; }

    [Required, DataType(DataType.Date), Display(Name = "Olay Tarihi")]
    public DateTime IncidentDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Açıklama zorunludur"), StringLength(500), Display(Name = "Açıklama")]
    public string Description { get; set; } = "";

    [Range(0, 10_000_000), Display(Name = "Tahmini Tutar (₺)")]
    public decimal EstimatedAmount { get; set; }

    public ClaimStatus Status { get; set; } = ClaimStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>KVKK: kişisel veriye erişim ve değişiklik kayıtları.</summary>
public class AuditLog
{
    public long Id { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
    public string User { get; set; } = "";
    public string Action { get; set; } = "";
    public string Entity { get; set; } = "";
    public string? EntityId { get; set; }
    public string? Detail { get; set; }
    public string? IpAddress { get; set; }
}
