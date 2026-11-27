# SigortaCRM

Sigorta acenteleri için **müşteri → teklif → poliçe → yenileme → hasar** akışını tek yerde yöneten örnek bir CRM uygulaması.
ASP.NET Core MVC, Entity Framework Core ve **SOAP/XML entegrasyonu** ile yazıldı.

🔗 **Canlı demo:** _https://BURAYA-LINK.runasp.net_ · 📘 **API:** `/swagger`

> Tüm müşteri verileri sahtedir. TC Kimlik numaraları algoritmaya uygun ama rastgele üretilmiştir.

---

## Özellikler

| Alan | Ne yapıyor? |
|---|---|
| **Teklif karşılaştırma** | Bir teklif talebi 3 sigorta şirketinin SOAP servisine `Task.WhenAll` ile **paralel** gönderilir. Teklifler fiyat sırasıyla listelenir, en uygunu işaretlenir ve tek tıkla poliçeye dönüştürülür. |
| **SOAP/XML entegrasyonu** | SOAP 1.1 zarfı `XDocument` ile oluşturulur ve ayrıştırılır. `SOAPAction` başlığı, header'da kimlik doğrulama, **SOAP Fault** yakalama, zaman aşımı ve şirket bazında kabul (underwriting) kuralları var. |
| **REST API** | `/api/customers`, `/api/policies?expiringInDays=30`, `/api/policies/{no}/claims` uç noktaları Swagger ile belgelendi. API'de kişisel veriler her zaman maskeli döner. |
| **Poliçe yönetimi** | Ürüne ve duruma göre filtreleme, 30 gün içinde yenilenecek poliçe takibi, poliçe iptali |
| **Hasar yönetimi** | Poliçeye bağlı hasar dosyası açma ve durum akışı: Açık → İncelemede → Onay/Red → Ödendi |
| **KVKK** | TC, telefon ve e-posta maskelenir. Açık veriyi yalnızca *Yönetici* görebilir, bunun için **gerekçe yazması** gerekir ve erişim **audit log**'a kaydedilir. Açık rıza alınmadan müşteri kaydı açılamaz. Logdaki IP adresleri de maskelenir. |
| **Doğrulama** | TC Kimlik No resmi algoritmayla, form alanları DataAnnotations ile doğrulanır. Tekil TC kontrolü yapılır. |
| **Kalite** | xUnit testleri ve her push'ta build+test çalıştıran GitHub Actions CI |

## Mimari

```
Tarayıcı ──► MVC Controller'lar ──► QuoteService ──► InsurerSoapClient (HttpClient)
                 │                       │                    │  SOAP 1.1 XML
                 ▼                       ▼                    ▼
          Razor View'lar          AppDbContext (EF Core)   /soap/{ANDG|MRMR|EGEK}
                                         │                 MockInsurerSoapService
           /api/* (REST + Swagger)       ▼
                                   SQLite (App_Data)
```

- `Integrations/Soap.cs`: SOAP zarfı, sahte sigorta şirketi servisi ve istemci
- `Services/QuoteService.cs`: paralel teklif toplama ve teklifi poliçeye dönüştürme
- `Infrastructure/Kvkk.cs`: maskeleme ve TC Kimlik doğrulama
- `Infrastructure/CurrentUser.cs`: demo rol seçimi ve audit servisi

> **Not:** Paylaşımlı hostinglerde uygulamanın kendi adresine HTTP isteği atması engellenebiliyor. Bu yüzden SOAP istekleri varsayılan olarak `InProcessSoapHandler` üzerinden doğrudan sahte servise gidiyor. İstemci yine gerçek `HttpClient` kullanıyor ve gerçek XML üretiyor. `Insurers:UseInProcessTransport=false` ayarı ve gerçek bir `BaseUrl` verildiğinde istekler ağ üzerinden gider. SOAP ucu Postman veya SoapUI ile de çağrılabilir: `POST /soap/ANDG`

## Denemek için

1. Sağ üstteki rol **Temsilci** iken bir müşteri açın. Kişisel veriler maskeli görünür.
2. Rolü **Yönetici** yapın, gerekçe yazıp veriyi açın. Ardından **KVKK Log** sayfasına bakın.
3. **Teklif Al** ekranında 2010 veya daha eski model bir araç için Kasko isteyin. Ege Kalkan *SOAP Fault* döner.
4. En uygun teklifi poliçeleştirin, sonra poliçe üzerinden hasar dosyası açın.

## Lokal çalıştırma

Gereken: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
dotnet run --project src/SigortaCRM.Web
dotnet test
```

Veritabanı ilk açılışta `App_Data/sigortacrm.db` olarak oluşturulur ve örnek verilerle doldurulur.

## Yayına alma (IIS / MonsterASP.NET)

```powershell
.\publish.ps1     # publish\SigortaCRM.zip üretir
```

Oluşan zip'i MonsterASP'deki sitenin **File Manager** bölümünden `wwwroot` klasörüne yükleyip açmanız yeterli. Uygulama IIS üzerinde `web.config` (ASP.NET Core Module) ile çalışır.

## Teknolojiler

C# · .NET 10 · ASP.NET Core MVC · Entity Framework Core · SQLite · SOAP/XML (System.Xml.Linq) · REST · Swagger · Bootstrap 5 · xUnit · GitHub Actions · IIS
