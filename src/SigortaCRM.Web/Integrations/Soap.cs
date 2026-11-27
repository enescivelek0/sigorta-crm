using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using System.Xml.Linq;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Web.Integrations;

public record InsurerInfo(string Code, string Name, decimal BaseRate, int LatencyMs);

public record QuoteRequestDto(string RequestId, ProductType Product, string NationalId, int? VehicleYear, decimal? AssetValue, int? Age);

public record InsurerQuoteResult(string InsurerCode, string InsurerName, bool Success, decimal? Premium,
    string? Coverage, string? Reference, string? Error, int ElapsedMs);

public static class Insurers
{
    public static readonly IReadOnlyList<InsurerInfo> All =
    [
        new("ANDG", "Anadolu Güven Sigorta", 1.00m, 350),
        new("MRMR", "Marmara Sigorta", 0.93m, 700),
        new("EGEK", "Ege Kalkan Sigorta", 1.08m, 200),
    ];

    public static InsurerInfo? Find(string code) =>
        All.FirstOrDefault(i => i.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// SOAP 1.1 zarf (envelope) üretimi ve ayrıştırması. Gerçek sigorta şirketi servislerinde
/// genelde WSDL'den proxy üretilir; burada XML'i elle kurarak protokolün kendisini gösteriyoruz.
/// </summary>
public static class SoapEnvelope
{
    public static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";
    public static readonly XNamespace Ins = "http://sigortacrm.demo/insurer/v1";
    public const string GetQuoteAction = "http://sigortacrm.demo/insurer/v1/GetQuote";

    public static string BuildGetQuoteRequest(QuoteRequestDto r, string username, string password) =>
        new XDocument(new XElement(Soap + "Envelope",
            new XAttribute(XNamespace.Xmlns + "soap", Soap),
            new XAttribute(XNamespace.Xmlns + "ins", Ins),
            new XElement(Soap + "Header",
                new XElement(Ins + "Auth",
                    new XElement(Ins + "Username", username),
                    new XElement(Ins + "Password", password))),
            new XElement(Soap + "Body",
                new XElement(Ins + "GetQuote",
                    new XElement(Ins + "RequestId", r.RequestId),
                    new XElement(Ins + "Product", r.Product.ToString().ToUpperInvariant()),
                    new XElement(Ins + "NationalId", r.NationalId),
                    r.VehicleYear is null ? null : new XElement(Ins + "VehicleYear", r.VehicleYear),
                    r.AssetValue is null ? null : new XElement(Ins + "AssetValue", r.AssetValue.Value.ToString(CultureInfo.InvariantCulture)),
                    r.Age is null ? null : new XElement(Ins + "InsuredAge", r.Age))))
        ).ToString(SaveOptions.DisableFormatting);

    public static string BuildGetQuoteResponse(string reference, decimal premium, string coverage) =>
        new XDocument(new XElement(Soap + "Envelope",
            new XAttribute(XNamespace.Xmlns + "soap", Soap),
            new XElement(Soap + "Body",
                new XElement(Ins + "GetQuoteResponse",
                    new XElement(Ins + "QuoteReference", reference),
                    new XElement(Ins + "GrossPremium", premium.ToString("0.00", CultureInfo.InvariantCulture)),
                    new XElement(Ins + "Currency", "TRY"),
                    new XElement(Ins + "Coverage", coverage))))
        ).ToString(SaveOptions.DisableFormatting);

    public static string BuildFault(string code, string message) =>
        new XDocument(new XElement(Soap + "Envelope",
            new XAttribute(XNamespace.Xmlns + "soap", Soap),
            new XElement(Soap + "Body",
                new XElement(Soap + "Fault",
                    new XElement("faultcode", "soap:" + code),
                    new XElement("faultstring", message))))
        ).ToString(SaveOptions.DisableFormatting);

    /// <summary>Yanıtı ayrıştırır; SOAP Fault gelirse SoapFaultException fırlatır.</summary>
    public static (string Reference, decimal Premium, string Coverage) ParseGetQuoteResponse(string xml)
    {
        var doc = XDocument.Parse(xml);
        var body = doc.Root?.Element(Soap + "Body") ?? throw new FormatException("SOAP Body bulunamadı");
        var fault = body.Element(Soap + "Fault");
        if (fault is not null)
            throw new SoapFaultException((string?)fault.Element("faultcode") ?? "", (string?)fault.Element("faultstring") ?? "Bilinmeyen hata");

        var resp = body.Element(Ins + "GetQuoteResponse") ?? throw new FormatException("GetQuoteResponse bulunamadı");
        return (
            (string?)resp.Element(Ins + "QuoteReference") ?? "",
            decimal.Parse((string?)resp.Element(Ins + "GrossPremium") ?? "0", CultureInfo.InvariantCulture),
            (string?)resp.Element(Ins + "Coverage") ?? "");
    }
}

public class SoapFaultException(string code, string message) : Exception(message)
{
    public string FaultCode { get; } = code;
}

/// <summary>
/// Sahte sigorta şirketi SOAP servisi. /soap/{insurerCode} adresinden de HTTP ile çağrılabilir.
/// Her şirketin kendi fiyatlama kuralı ve kendi hata senaryoları var.
/// </summary>
public class MockInsurerSoapService
{
    public async Task<(int Status, string Xml)> HandleAsync(string insurerCode, string requestXml, CancellationToken ct)
    {
        var insurer = Insurers.Find(insurerCode);
        if (insurer is null) return (404, SoapEnvelope.BuildFault("Client", "Bilinmeyen sigorta şirketi"));

        XDocument doc;
        try { doc = XDocument.Parse(requestXml); }
        catch { return (400, SoapEnvelope.BuildFault("Client", "Geçersiz XML")); }

        var ns = SoapEnvelope.Ins;
        var auth = doc.Root?.Element(SoapEnvelope.Soap + "Header")?.Element(ns + "Auth");
        if ((string?)auth?.Element(ns + "Username") != "acente" || (string?)auth?.Element(ns + "Password") != "demo123")
            return (500, SoapEnvelope.BuildFault("Client.Authentication", "Kullanıcı adı veya şifre hatalı"));

        var q = doc.Root?.Element(SoapEnvelope.Soap + "Body")?.Element(ns + "GetQuote");
        if (q is null) return (500, SoapEnvelope.BuildFault("Client", "GetQuote operasyonu bekleniyordu"));

        await Task.Delay(insurer.LatencyMs + Random.Shared.Next(0, 250), ct);

        var product = Enum.Parse<ProductType>((string?)q.Element(ns + "Product") ?? "Trafik", ignoreCase: true);
        var year = (int?)q.Element(ns + "VehicleYear");
        var value = (decimal?)q.Element(ns + "AssetValue");
        var age = (int?)q.Element(ns + "InsuredAge");

        // Şirketlere özgü kabul kuralları (underwriting)
        if (insurer.Code == "EGEK" && year is not null && DateTime.Today.Year - year > 15)
            return (500, SoapEnvelope.BuildFault("Server.Underwriting", "15 yaşından büyük araçlar için teklif verilmemektedir"));
        if (insurer.Code == "MRMR" && product == ProductType.Saglik && age > 60)
            return (500, SoapEnvelope.BuildFault("Server.Underwriting", "60 yaş üstü için tamamlayıcı sağlık teklifi verilmemektedir"));

        decimal basePremium = product switch
        {
            ProductType.Trafik => 6200m + Math.Max(0, (DateTime.Today.Year - (year ?? DateTime.Today.Year))) * 90m,
            ProductType.Kasko => (value ?? 900_000m) * 0.021m,
            ProductType.Dask => (value ?? 1_500_000m) * 0.0018m,
            ProductType.Saglik => 4800m + Math.Max(0, (age ?? 35) - 25) * 140m,
            _ => 5000m
        };
        var premium = Math.Round(basePremium * insurer.BaseRate, 2);
        var coverage = product switch
        {
            ProductType.Trafik => "Kişi başı tedavi 2.700.000 ₺, maddi hasar 300.000 ₺",
            ProductType.Kasko => insurer.Code == "ANDG" ? "Genişletilmiş kasko + ikame araç 15 gün" : "Standart kasko, anlaşmalı servis",
            ProductType.Dask => "Zorunlu deprem sigortası, azami teminat limitinde",
            _ => insurer.Code == "MRMR" ? "Yatarak + ayakta 10 vizit" : "Yatarak tedavi, ayakta 6 vizit"
        };
        return (200, SoapEnvelope.BuildGetQuoteResponse($"{insurer.Code}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}", premium, coverage));
    }
}

/// <summary>
/// Paylaşımlı hostinglerde uygulamanın kendi URL'ine HTTP isteği atması engellenebildiği için
/// istekleri ağa çıkmadan sahte servise yönlendiren HttpMessageHandler. İstemci kodu değişmez:
/// yine gerçek HttpClient, gerçek SOAP XML'i ve gerçek HTTP başlıkları kullanılır.
/// Gerçek bir sigorta şirketine bağlanırken sadece bu handler kaldırılır.
/// </summary>
public class InProcessSoapHandler(MockInsurerSoapService service) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var code = request.RequestUri!.Segments.Last().Trim('/');
        var xml = await request.Content!.ReadAsStringAsync(ct);
        var (status, body) = await service.HandleAsync(code, xml, ct);
        return new HttpResponseMessage((HttpStatusCode)status)
        {
            Content = new StringContent(body, Encoding.UTF8, "text/xml"),
            RequestMessage = request
        };
    }
}

public class InsurerSoapClient(HttpClient http, IConfiguration config, ILogger<InsurerSoapClient> logger)
{
    public async Task<InsurerQuoteResult> GetQuoteAsync(InsurerInfo insurer, QuoteRequestDto dto, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var xml = SoapEnvelope.BuildGetQuoteRequest(dto,
                config["Insurers:Username"] ?? "acente", config["Insurers:Password"] ?? "demo123");

            using var req = new HttpRequestMessage(HttpMethod.Post, $"soap/{insurer.Code}")
            {
                Content = new StringContent(xml, Encoding.UTF8, "text/xml")
            };
            req.Headers.Add("SOAPAction", $"\"{SoapEnvelope.GetQuoteAction}\"");

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(config.GetValue("Insurers:TimeoutSeconds", 5)));

            using var res = await http.SendAsync(req, timeout.Token);
            var body = await res.Content.ReadAsStringAsync(timeout.Token);
            var (reference, premium, coverage) = SoapEnvelope.ParseGetQuoteResponse(body);
            return new(insurer.Code, insurer.Name, true, premium, coverage, reference, null, (int)sw.ElapsedMilliseconds);
        }
        catch (SoapFaultException ex)
        {
            logger.LogInformation("{Insurer} SOAP Fault: {Code} {Message}", insurer.Code, ex.FaultCode, ex.Message);
            return new(insurer.Code, insurer.Name, false, null, null, null, ex.Message, (int)sw.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new(insurer.Code, insurer.Name, false, null, null, null, "Servis zaman aşımına uğradı", (int)sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "{Insurer} teklif hatası", insurer.Code);
            return new(insurer.Code, insurer.Name, false, null, null, null, "Servise ulaşılamadı", (int)sw.ElapsedMilliseconds);
        }
    }
}
