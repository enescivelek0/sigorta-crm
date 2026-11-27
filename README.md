# SigortaCRM

🔗 **Canlı demo:** https://sigortacrm.runasp.net · http://sigortacrm.runasp.net

Sigorta acenteleri için örnek bir CRM uygulaması. Müşteri, teklif, poliçe, yenileme ve hasar süreçlerini tek bir ekrandan yönetir.

**Ne işe yarar?**
- Bir teklif talebini 3 sigorta şirketinin SOAP servisine aynı anda gönderir, gelen teklifleri karşılaştırır ve seçilen teklifi poliçeye dönüştürür.
- Yenilemesi yaklaşan poliçeleri ve hasar dosyalarını takip eder.
- Kişisel verileri KVKK'ya uygun şekilde maskeler. Açık veriyi görmek yetki ve gerekçe ister; her erişim loglanır.
- Dış sistemler için REST API sunar ([/swagger](https://sigortacrm.runasp.net/swagger)).

**Ne değildir?**
Gerçek bir ürün değil, portföy amaçlı bir demodur. Sigorta şirketi servisleri simülasyondur ve tüm müşteri verileri sahtedir.

## Ekran Görüntüleri

| Acente paneli | Teklif karşılaştırma (SOAP) |
|---|---|
| ![Panel](docs/screenshots/panel.png) | ![Teklif karşılaştırma](docs/screenshots/teklif-karsilastirma.png) |
| **Müşteri detayı – KVKK maskeleme** | **KVKK erişim logu** |
| ![Müşteri](docs/screenshots/musteri-kvkk.png) | ![KVKK log](docs/screenshots/kvkk-log.png) |
| **Poliçeler** | **REST API (Swagger)** |
| ![Poliçeler](docs/screenshots/policeler.png) | ![Swagger](docs/screenshots/swagger.png) |

**Teknolojiler:** C# · ASP.NET Core MVC (.NET 10) · EF Core · SQLite · SOAP/XML · REST · xUnit · GitHub Actions · IIS
