# Akıllı Klinik Yönetim Sistemi

Fırat Üniversitesi Teknoloji Fakültesi Yazılım Mühendisliği, **YMH219 Nesne Tabanlı Programlama** dönem projesi.
Geliştiren: **Pelinay Koşan (250542002)**

Bir polikliniğin randevu, muayene, reçete, SMS hatırlatma ve raporlama süreçlerini tek uygulamada toplayan masaüstü sistem.
Hasta şikâyetini yazar, sistem uygun polikliniği önerir; doktor muayene ve reçeteyi yazar; yönetici tüm kliniği panodan izler.

**Teknolojiler:** C# / .NET 10 WinForms, DevExpress 26.1 (WXI teması), SQL Server / LocalDB, ADO.NET, xUnit, Google Gemini (isteğe bağlı).

## Özellikler

| Rol | Neler yapabilir |
| --- | --- |
| Hasta | Kayıt olur, şikâyetini yazıp poliklinik önerisi alır, boş saatlerden randevu alır veya bekleme listesine yazılır, randevusunu iptal eder ve değerlendirir, sağlık bilgilerini ve geçmişini görür |
| Doktor | Takvimini ve günün hastalarını görür, muayene yazar (ICD-10 tanı, ilaç, reçete şablonu), PDF reçete üretir, hasta arar, haftalık özetini ve asistanlarını yönetir |
| Asistan | Danışman doktorun hasta dosyalarını salt okunur inceler, çalışma notu tutar, doktorun notlarını okur |
| Yönetici | Dashboard, randevular, SMS simülasyonu, duyurular, kullanıcılar, doktor çalışma saatleri ve izinleri, poliklinikler, semptom eşleştirme, işlem kaydı, yapay zekâ ayarı |

Öne çıkanlar:
- **Akıllı triyaj:** Şikâyet metni semptom anahtar kelimeleriyle ağırlıklı olarak eşleştirilir; yapay zekâ açıksa Gemini anlamına göre değerlendirir. Acil belirtilerde 112 uyarısı gösterilir.
- **Çakışmasız randevu:** `sp_RandevuOlustur` saati kilitleyerek mesai, öğle arası, izin ve çakışmayı veritabanında yeniden denetler.
- **SMS hatırlatma:** `ISmsGonderici` arayüzü; sunumda telefon görünümlü simülasyon (GELİYORUM / İPTAL yanıtı randevuyu günceller).
- **Güvenlik:** PBKDF2 (100.000 tur) şifre özeti, rol bazlı yetki, tüm işlemlerin kaydı. Yapay zekâya hasta adı, T.C. veya telefon gönderilmez.
- **Yapay zekâ panelleri:** muayene öncesi özet, hasta geçmişi özeti, haftalık yorum, pano yorumu, duyuru taslağı, vaka açıklaması ve çalışma soruları. İnternet yoksa kurala dayalı yedek metin.

## Ekran görüntüleri

### Giriş ve kayıt
| Giriş | Hasta kaydı |
| --- | --- |
| ![Giriş](docs/ekran/giris.jpg) | ![Kayıt](docs/ekran/kayit.jpg) |

### Hasta paneli
| Ana sayfa | Şikâyetimi yaz, randevu al |
| --- | --- |
| ![Hasta ana sayfa](docs/ekran/hasta_ana.jpg) | ![Randevu al](docs/ekran/hasta_randevu.jpg) |
| **Randevularım** | **Randevu değerlendirme** |
| ![Randevularım](docs/ekran/hasta_randevularim.jpg) | ![Değerlendirme](docs/ekran/hasta_degerlendirme.jpg) |
| **Sağlık bilgilerim** | **Sağlık geçmişim** |
| ![Sağlık bilgilerim](docs/ekran/hasta_saglik.jpg) | ![Sağlık geçmişim](docs/ekran/hasta_gecmis.jpg) |

### Doktor paneli
| Ana sayfa | Takvimim |
| --- | --- |
| ![Doktor ana sayfa](docs/ekran/doktor_ana.jpg) | ![Takvim](docs/ekran/doktor_takvim.jpg) |
| **Bugünkü hastalarım** | **Muayene** |
| ![Bugünkü hastalar](docs/ekran/doktor_bugun.jpg) | ![Muayene](docs/ekran/doktor_muayene.jpg) |
| **Reçete önizleme** | **Hasta ara** |
| ![Reçete](docs/ekran/doktor_recete.jpg) | ![Hasta ara](docs/ekran/doktor_ara.jpg) |
| **Haftalık özetim** | **Asistanlarım** |
| ![Haftalık özet](docs/ekran/doktor_ozet.jpg) | ![Asistanlarım](docs/ekran/doktor_asistan.jpg) |

### Asistan paneli
| Ana sayfa | Hasta dosyaları | Danışmanımın notları |
| --- | --- | --- |
| ![Asistan ana sayfa](docs/ekran/asistan_ana.jpg) | ![Hasta dosyaları](docs/ekran/asistan_dosya.jpg) | ![Notlar](docs/ekran/asistan_not.jpg) |

### Yönetici paneli
| Ana sayfa | Dashboard |
| --- | --- |
| ![Yönetici ana sayfa](docs/ekran/yonetici_ana.jpg) | ![Dashboard](docs/ekran/yonetici_dashboard.jpg) |
| **Randevular** | **SMS simülasyonu** |
| ![Randevular](docs/ekran/yonetici_randevu.jpg) | ![SMS](docs/ekran/yonetici_sms.jpg) |
| **Duyurular** | **Kullanıcılar** |
| ![Duyurular](docs/ekran/yonetici_duyuru.jpg) | ![Kullanıcılar](docs/ekran/yonetici_kullanici.jpg) |
| **Doktorlar ve çalışma saatleri** | **Poliklinikler** |
| ![Doktorlar](docs/ekran/yonetici_doktor.jpg) | ![Poliklinikler](docs/ekran/yonetici_poliklinik.jpg) |
| **Semptom eşleştirme ve canlı triyaj testi** | **İşlem kaydı** |
| ![Semptom eşleştirme](docs/ekran/yonetici_semptom.jpg) | ![İşlem kaydı](docs/ekran/yonetici_log.jpg) |
| **Yapay zekâ ayarı** | **Demo verisini sıfırla** |
| ![Yapay zekâ ayarı](docs/ekran/yonetici_yz.jpg) | ![Demo verisi](docs/ekran/yonetici_sistem.jpg) |

### Yapay zekâ ile pano yorumu
![Pano yorumu](docs/ekran/ortak_yz.jpg)

## Mimari

| Proje | Görev |
| --- | --- |
| `Database/` | SQL betikleri. 01–04 kurulum ve demo verisi; 05 ve sonrası mevcut veritabanını veriye dokunmadan günceller. Ayrıntı: `Database/README.md` |
| `AkilliKlinik.Entities` | Tablo sınıfları, enum'lar, DTO'lar (hiçbir katmana bağımlı değil) |
| `AkilliKlinik.DAL` | ADO.NET + Repository deseni. Tüm SQL burada; `DbHelper` bağlantı, parametre ve nesne eşlemeyi yapar |
| `AkilliKlinik.BLL` | İş kuralları, yetki kontrolü (`ManagerTemel`), PBKDF2, triyaj, randevu, muayene, SMS, raporlar, yapay zekâ. Sonuçlar `IslemSonucu<T>` ile döner |
| `AkilliKlinik.UI` | DevExpress WinForms arayüzü: rol başına panel (`FrmPanelTemel`), ekranlar `UcTemel` kullanıcı denetimleri |
| `AkilliKlinik.Tests` | xUnit birim ve entegrasyon testleri |

Bağımlılık yönü: **UI → BLL → DAL → Entities**. Arayüz veritabanına doğrudan erişmez.

## Veritabanı şeması

30 tablo, 3. normal form. Şemalar `Database/` betiklerinden üretildi: kutularda tüm alanlar ve SQL tipleri, (PK)/(FK) işaretleri ve kaz ayağı ilişkiler var. Tipin sonundaki `?` alanın boş bırakılabildiğini gösterir.

![Veritabanı şeması](docs/veritabani/sema_tum.png)

Modül modül daha okunaklı hâlleri: [kullanıcı, hasta, asistan](docs/veritabani/sema_kullanici_hasta_asistan.png) · [poliklinik, doktor, triyaj](docs/veritabani/sema_doktor_poliklinik_triyaj.png) · [randevu, muayene, reçete](docs/veritabani/sema_randevu_muayene_recete.png) (SVG sürümleri aynı klasörde).

Tanıtım videosu (4 dk, tüm roller): [docs/video/AkilliKlinik_Demo.mp4](docs/video/AkilliKlinik_Demo.mp4)

Sunum hazırlığı için soru–cevap notu: [docs/Sunum_Soru_Cevap.md](docs/Sunum_Soru_Cevap.md) (kullanılan DevExpress bileşenleri dahil).

Proje raporu: [docs/rapor/AkilliKlinik_Proje_Raporu.pdf](docs/rapor/AkilliKlinik_Proje_Raporu.pdf). Kurulum notu: [docs/KURULUM.txt](docs/KURULUM.txt).

UML diyagramları `docs/uml/` klasöründedir: [use-case](docs/uml/usecase.png), [sınıf](docs/uml/sinif.png), [etkinlik](docs/uml/aktivite.png), [sıralama](docs/uml/sekans.png), [etkileşim](docs/uml/etkilesim.png), [ER](docs/uml/er.png), [GANT](docs/uml/gantt.png).

## Çalıştırma

1. Visual Studio 2022+ ve .NET 10 SDK, DevExpress WinForms 26.1 ve SQL Server Express LocalDB kurulu olmalıdır (`sqllocaldb info` ile kontrol edilir).
2. `AkilliKlinik.sln` açılır, `AkilliKlinik.UI` başlangıç projesi yapılıp çalıştırılır.
3. İlk açılışta veritabanı bulunamazsa uygulama kurmayı önerir; **Evet** denince betikler çalışır ve demo verisi yüklenir.
4. Bağlantı cümlesi `AkilliKlinik.UI/App.config` içindeki `AkilliKlinikDB` kaydıdır (varsayılan LocalDB).

Demo hesapları (şifre hepsinde `Demo123!`):

| Rol | E-posta |
| --- | --- |
| Yönetici | selin.aydin@klinik.com |
| Doktor | mehmet.yilmaz@klinik.com |
| Asistan | burak.aksoy@klinik.com |
| Hasta | pelin.yildiz@klinik.com |

**Yapay zekâ (isteğe bağlı):** Yönetici > Sistem > Yapay zekâ ayarı ekranından kendi Gemini API anahtarınızı girin. Anahtar yalnızca o bilgisayarda (`%AppData%\AkilliKlinik\yapayzeka.json`) saklanır, depoda yer almaz. Anahtar yoksa uygulama yapay zekâsız çalışır.

## Testler

```powershell
# Sadece birim testleri
dotnet test

# Veritabanı testleri de dahil
$env:AKILLIKLINIK_TEST_DB = "Server=(localdb)\MSSQLLocalDB;Database=AkilliKlinikDB;Integrated Security=True;TrustServerCertificate=True"
dotnet test
```

Entegrasyon testleri veritabanına kayıt ekler; sunumdan önce Yönetici > Demo verisini sıfırla ile demo verisini yenileyin.

## Lisans notu

Arayüz DevExpress deneme lisansıyla geliştirilmiştir. DevExpress kütüphaneleri bu depoda yer almaz; derlemek için kendi DevExpress kurulumunuz gerekir.
