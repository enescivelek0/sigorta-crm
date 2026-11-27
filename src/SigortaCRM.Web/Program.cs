using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using SigortaCRM.Web.Data;
using SigortaCRM.Web.Infrastructure;
using SigortaCRM.Web.Integrations;
using SigortaCRM.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o => o.SwaggerDoc("v1", new() { Title = "SigortaCRM API", Version = "v1" }));

// Veritabanı: SQLite dosyası (App_Data altında). Ücretsiz hostingte ek kurulum gerektirmez.
var dataDir = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(dataDir);
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite($"Data Source={Path.Combine(dataDir, "sigortacrm.db")}"));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<QuoteService>();
builder.Services.AddSingleton<MockInsurerSoapService>();
builder.Services.AddTransient<InProcessSoapHandler>();

var http = builder.Services.AddHttpClient<InsurerSoapClient>(c =>
    c.BaseAddress = new Uri(builder.Configuration["Insurers:BaseUrl"] ?? "http://localhost/"));
if (builder.Configuration.GetValue("Insurers:UseInProcessTransport", true))
    http.ConfigurePrimaryHttpMessageHandler<InProcessSoapHandler>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    await SeedData.InitializeAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());

var tr = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(tr),
    SupportedCultures = [tr],
    SupportedUICultures = [tr]
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI(o => o.DocumentTitle = "SigortaCRM API");

app.MapStaticAssets();

// Sahte sigorta şirketi SOAP uç noktası (Postman/SoapUI ile de denenebilir)
app.MapPost("/soap/{insurerCode}", async (string insurerCode, HttpRequest req, MockInsurerSoapService svc, CancellationToken ct) =>
{
    using var reader = new StreamReader(req.Body);
    var (status, xml) = await svc.HandleAsync(insurerCode, await reader.ReadToEndAsync(ct), ct);
    return Results.Content(xml, "text/xml; charset=utf-8", statusCode: status);
}).ExcludeFromDescription();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}")
   .WithStaticAssets();

app.Run();

public partial class Program;
