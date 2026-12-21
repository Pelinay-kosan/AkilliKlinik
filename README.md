# Akıllı Klinik Yönetim Sistemi

C# / .NET 10 WinForms, katmanlı mimari, SQL Server, DevExpress.

## Klasör yapısı

| Proje | Görev |
| --- | --- |
| `Database/` | SQL scriptleri (01 → 04 sırasıyla çalıştırılır), bkz. `Database/README.md` |
| `AkilliKlinik.Entities` | Tablo sınıfları, enum'lar, DTO'lar (hiçbir katmana bağımlı değil) |
| `AkilliKlinik.DAL` | ADO.NET + Repository deseni. Tüm SQL burada. `DbHelper` bağlantı, parametre ve nesne eşlemeyi yapar |
| `AkilliKlinik.BLL` | İş kuralları, yetki kontrolü, PBKDF2 şifre hash, triyaj, randevu, muayene, SMS servisi, raporlar |
| `AkilliKlinik.Tests` | xUnit birim ve entegrasyon testleri |
| `AkilliKlinik.UI` | DevExpress WinForms arayüzü (4. adımda eklenecek) |

Bağımlılık yönü: **UI → BLL → DAL → Entities**. UI, DAL'a doğrudan erişmez.

## Testleri çalıştırma

```powershell
# Sadece birim testleri
dotnet test

# Veritabanı testleri de dahil (önce Database scriptlerini çalıştırın)
$env:AKILLIKLINIK_TEST_DB = "Server=.\SQLEXPRESS;Database=AkilliKlinikDB;Integrated Security=True;TrustServerCertificate=True"
dotnet test
```

Entegrasyon testleri veritabanına kayıt ekler; sunumdan önce `Database` scriptlerini yeniden çalıştırarak demo verisini sıfırlayın.
