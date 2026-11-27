using SigortaCRM.Web.Infrastructure;
using SigortaCRM.Web.Integrations;
using SigortaCRM.Web.Models;

namespace SigortaCRM.Tests;

public class KvkkTests
{
    [Theory]
    [InlineData("10000000146", true)]
    [InlineData("10000000147", false)]
    [InlineData("01234567890", false)]
    [InlineData("123", false)]
    public void TcKimlik_validates(string tc, bool expected) => Assert.Equal(expected, TcKimlik.IsValid(tc));

    [Fact]
    public void Generated_TcKimlik_numbers_are_valid()
    {
        var rnd = new Random(1);
        for (int i = 0; i < 500; i++) Assert.True(TcKimlik.IsValid(TcKimlik.Generate(rnd)));
    }

    [Fact]
    public void Masks_personal_data()
    {
        Assert.Equal("100******46", KvkkMasker.MaskNationalId("10000000146"));
        Assert.Equal("0532 *** ** 67", KvkkMasker.MaskPhone("0532 123 45 67"));
        Assert.Equal("a***t@ornek.com", KvkkMasker.MaskEmail("ahmet@ornek.com"));
    }
}

public class SoapTests
{
    private static readonly QuoteRequestDto Request = new("TKL-1", ProductType.Kasko, "10000000146", 2020, 1_000_000m, 35);

    [Fact]
    public async Task Mock_service_returns_parsable_quote()
    {
        var xml = SoapEnvelope.BuildGetQuoteRequest(Request, "acente", "demo123");
        var (status, response) = await new MockInsurerSoapService().HandleAsync("ANDG", xml, default);

        Assert.Equal(200, status);
        var (reference, premium, _) = SoapEnvelope.ParseGetQuoteResponse(response);
        Assert.StartsWith("ANDG-", reference);
        Assert.Equal(21_000m, premium); // 1.000.000 * %2,1 * 1.00
    }

    [Fact]
    public async Task Wrong_credentials_return_soap_fault()
    {
        var xml = SoapEnvelope.BuildGetQuoteRequest(Request, "acente", "yanlis");
        var (_, response) = await new MockInsurerSoapService().HandleAsync("ANDG", xml, default);
        var ex = Assert.Throws<SoapFaultException>(() => SoapEnvelope.ParseGetQuoteResponse(response));
        Assert.Contains("Authentication", ex.FaultCode);
    }

    [Fact]
    public async Task Old_vehicle_is_rejected_by_underwriting()
    {
        var xml = SoapEnvelope.BuildGetQuoteRequest(Request with { VehicleYear = 2005 }, "acente", "demo123");
        var (_, response) = await new MockInsurerSoapService().HandleAsync("EGEK", xml, default);
        Assert.Throws<SoapFaultException>(() => SoapEnvelope.ParseGetQuoteResponse(response));
    }
}
