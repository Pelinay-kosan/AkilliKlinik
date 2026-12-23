# Akıllı Klinik – Sunum Hazırlık Notu

Hocanın sunumda sorabileceği sorular ve kısa cevapları. Cevaplar projedeki gerçek koda dayanır; dosya adları parantez içinde verilmiştir, gerekirse ekranda açıp gösterebilirsin.

---

## 1. Kullanılan DevExpress bileşenleri

Proje DevExpress WinForms 26.1 ile yazıldı. Tema: **WXI** (açık için "Freshness", koyu için "Darkness" paleti).

| Bileşen | Ne işe yarıyor | Nerede kullanıldı |
| --- | --- | --- |
| **XtraForm** | Temalı form penceresi (tüm formların taban sınıfı) | FrmGiris, FrmKayit, FrmMuayene, FrmDegerlendirme, FrmHesapEkle, FrmPanelTemel |
| **XtraUserControl** | Temalı kullanıcı denetimi; her ekran bundan türer | UcTemel (tüm `Uc...` ekranların atası), Kart, UcAnaSayfa |
| **AccordionControl** | Sol taraftaki gruplu, açılır-kapanır menü | FrmPanelTemel (her rolün paneli) |
| **SearchControl** | Üst çubuktaki "Ekran ara (Ctrl+K)" kutusu; yazdıkça menüyü süzer | FrmPanelTemel |
| **GridControl + GridView** | Tüm listeler: arama paneli, otomatik filtre satırı, sütuna göre gruplama, Excel/PDF dışa aktarma | Randevular, Kullanıcılar, İşlem kaydı, Doktorlar, Poliklinikler, SMS, Bugünkü hastalar, Randevularım, Sağlık bilgilerim, Muayene (GridYardimci ortak ayarlar) |
| **SchedulerControl + SchedulerDataStorage** | Doktorun gün/hafta/ay görünümlü randevu takvimi | UcTakvim |
| **ChartControl** (XtraCharts) | Grafikler: spline alan (günlük trend), halka (durum dağılımı), çubuk (poliklinik yoğunluğu), yığılmış çubuk (gelmeme oranı) | UcDashboard, UcHaftalikOzet |
| **XtraReport + ReportPrintTool** (XtraReports) | PDF reçete / muayene raporu tasarımı ve önizlemesi | MuayeneRaporu |
| **LayoutControl** | Form alanlarını otomatik hizalayan yerleşim (etiket + kutu) | FrmGiris, FrmKayit, FrmMuayene, FrmHesapEkle, UcDoktorlar, UcPoliklinikler, UcSifreDegistir, UcYapayZekaAyari |
| **TextEdit, MemoEdit** | Tek satır ve çok satırlı metin girişi | Giriş, kayıt, şikâyet, bulgular, notlar |
| **DateEdit** | Tarih seçici | Kayıt (doğum tarihi), Dashboard, Randevular, İşlem kaydı, Duyurular, SMS |
| **LookUpEdit** | Listeden seçim (değer + görünen ad) | Randevu al (poliklinik/doktor), Randevular, Doktorlar, Asistanlarım, Semptom eşleştirme |
| **SearchLookUpEdit** | Arama yapılabilen açılır liste | Muayene ekranında ICD-10 tanı ve ilaç seçimi |
| **ComboBoxEdit, ImageComboBoxEdit** | Sabit seçenekli liste; ikonlu liste | Cinsiyet, unvan, duyuru hedefi; randevu durumu filtresi |
| **SpinEdit** | Sayı girişi (artır/azalt) | Muayene süresi (dakika), ilaç adedi |
| **CheckEdit** | Onay kutusu | Şifre göster, aktif/pasif, yapay zekâ aç/kapa |
| **ColorPickEdit** | Renk seçici | Poliklinik takvim/grafik rengi |
| **TrackBarControl** | Kaydırma çubuğu | Semptom–poliklinik ağırlığı (1–10) |
| **CheckedListBoxControl** | İşaretlenebilir liste | Muayene ekranı |
| **XtraTabControl** | Sekmeler | Muayene ekranı; Doktorlar (Bilgiler / Haftalık çalışma saatleri / İzinler) |
| **SplitContainerControl** | Boyutlandırılabilir iki bölmeli ekran | Muayene, Doktorlar, Poliklinikler, Sağlık bilgilerim |
| **XtraScrollableControl** | Kaydırılabilir içerik alanı | Ana sayfa, Dashboard, Randevu al, Semptom eşleştirme, Sağlık geçmişim vb. |
| **PanelControl, GroupControl** | Gruplama panelleri | Çeşitli ekranlar |
| **LabelControl, HyperlinkLabelControl** | HTML biçimli etiket ve tıklanabilir bağlantı | Her yerde |
| **SimpleButton** | Düğmeler (SVG ikonlu) | Her yerde |
| **RepositoryItem...** (SpinEdit, TimeEdit, SearchLookUpEdit, MemoEdit, ComboBox) | Grid hücresi içinde düzenleyici | Çalışma saatleri tablosu (saat), reçete ilaç satırları |
| **DXValidationProvider, DXErrorProvider** | Form doğrulama; hatalı alanın yanında uyarı ikonu | FrmKayit (T.C., e-posta, telefon, şifre) |
| **XtraMessageBox** | Temalı mesaj kutuları (Türkçeleştirildi) | Mesaj yardımcı sınıfı |
| **AlertControl** | Sağ alttan kayan bildirim (toast) | Animasyon.Bildirim (ör. "Hoş geldiniz") |
| **SplashScreenManager** | "Lütfen bekleyin" bekleme formu | Veritabanı kurulumu (Program.cs) |
| **ToolTipController, DXPopupMenu** | İpuçları; zil simgesinin bildirim menüsü | FrmPanelTemel, FrmGiris |
| **UserLookAndFeel / Skins** | Açık-koyu tema değiştirme | Tema.cs |
| **SVG ikon kütüphanesi** (ImageResourceCache) | Hazır DevExpress SVG ikonları | Ikon.cs |
| **Localizer, GridLocalizer** | DevExpress'in kendi metinlerini Türkçeleştirme (Tamam, İptal, Bul...) | TurkceYerellestirme.cs |

**Kısa cevap (ezber için):** "Menü için AccordionControl, listeler için GridControl/GridView, doktor takvimi için SchedulerControl, grafikler için ChartControl, PDF reçete için XtraReports, form düzeni için LayoutControl, kayıt formunda DXValidationProvider kullandım. Giriş kutuları olarak TextEdit, MemoEdit, DateEdit, LookUpEdit, SearchLookUpEdit, SpinEdit, ColorPickEdit ve TrackBarControl; bildirimler için AlertControl, tema için WXI skin ve UserLookAndFeel."

---

## 2. Nesne tabanlı programlama soruları

**S: Projede kalıtım (inheritance) nerede?**
C: Üç soyut taban sınıf var. `FrmPanelTemel : XtraForm` dört rol panelinin (Hasta, Doktor, Asistan, Yönetici) atası; üst çubuk, menü, bildirimler ve çıkış burada bir kez yazıldı. `UcTemel : XtraUserControl` bütün ekranların atası (düğme çubuğu, içerik alanı). BLL'de `ManagerTemel` tüm manager'ların atası; hata yakalama ve mesaj çevirme orada.

**S: Soyutlama (abstraction) ve arayüz (interface) örneği?**
C: `FrmPanelTemel` soyut ve `MenuOlustur()` soyut metodunu her panel kendine göre yazıyor. DAL'da her repository bir arayüzün arkasında (`IRandevuRepository`, `IRaporRepository`...), manager'lar arayüze bağımlı; testte sahte (mock) nesne verilebiliyor. SMS için `ISmsGonderici` arayüzü var; şu an `SimuleSmsGonderici` kullanılıyor, gerçek firma eklenince yalnızca yeni bir sınıf yazılır. Ekranlar `IYenilenebilir` arayüzünü uygular; F5'e basınca açık ekran hangisi olursa olsun `Yenile()` çağrılır.

**S: Çok biçimlilik (polymorphism)?**
C: `UcTemel.Yenile()` soyut (abstract) metot; her ekran `override` ederek kendi verisini yükler. Panel, açık ekranın türünü bilmeden `Yenile()` çağırır. `MenuOlustur()` da her panelde farklı çalışır.

**S: Kapsülleme (encapsulation)?**
C: Veritabanı erişimi yalnızca DAL'daki `DbHelper` üzerinden; bağlantı ve parametreler dışarıya açık değil. Şifre hash'leme `SifreHasher` sınıfının içinde, dışarıya yalnızca `Olustur` / `Dogrula` metotları açılıyor. Alanlar `private readonly`, dışarıya özellik (property) ile açılıyor.

**S: Generic kullandın mı?**
C: Evet. BLL'in her metodu `IslemSonucu<T>` döner (başarılı mı, mesaj, veri). `DbHelper.Listele<T>()` SQL sonucunu yansıma (reflection) ile istenen DTO listesine çevirir.

**S: Katmanlı mimari neden? Katmanlar ne yapıyor?**
C: UI → BLL → DAL → Entities. Arayüz veritabanını hiç bilmez; iş kuralları (yetki, randevu kuralları, triyaj) BLL'de, SQL yalnızca DAL'da. Böylece arayüzü değiştirmek (ör. web'e geçmek) iş kurallarını etkilemez ve BLL test edilebilir.

---

## 3. Veritabanı soruları

**S: Kaç tablo var, nasıl tasarladın?**
C: 30 tablo, 3. normal form. Kullanıcı ortak bilgileri `Kullanicilar`'da, role özgü bilgiler `Hastalar`, `Doktorlar`, `Stajyerler`'de (bire bir ilişki). Çoka çok ilişkiler ara tablolarla çözüldü: `SemptomPoliklinik`, `MuayeneTanilari`, `ReceteIlaclari`. Şema: `docs/veritabani/`.

**S: Veri bütünlüğünü nasıl sağladın?**
C: Birincil/yabancı anahtar, UNIQUE (T.C., e-posta) ve CHECK kısıtları (T.C. 11 hane ve 0 ile başlamaz, cinsiyet K/E, bitiş saati başlangıçtan sonra, öğle arası mesai içinde).

**S: Aynı saate iki kişi aynı anda randevu alırsa?**
C: `sp_RandevuOlustur` saklı yordamı transaction içinde `UPDLOCK, HOLDLOCK` ile o saati kilitleyip tekrar kontrol ediyor. İkinci kişi "Bu saat az önce doldu" mesajı alır. Mesai dışı, öğle arası, izinli gün ve geçmiş saat de burada engellenir.

**S: View, saklı yordam kullandın mı?**
C: Evet. `vw_RandevuDetay` (randevu + hasta + doktor + poliklinik bilgisi tek görünüm), `sp_RandevuOlustur`, `sp_TriyajOner`, `sp_MusaitSlotlar`, `sp_GelmeyenleriIsaretle`, SMS yanıtını işleyen `sp_SmsYanitIsle`.

**S: Neden Entity Framework değil ADO.NET?**
C: SQL'i ve saklı yordamları doğrudan görmek, kilitleme gibi kontrolleri kendim yazmak için. Tekrarı önlemek için ortak `DbHelper` yazdım: bağlantı, parametre ve nesne eşleme tek yerde.

---

## 4. Özellikler ve algoritmalar

**S: Triyaj (poliklinik önerisi) nasıl çalışıyor?**
C: Her semptomun anahtar kelimeleri ve polikliniklere 1–10 arası ağırlıkları var. Şikâyet metninde geçen semptomların ağırlıkları poliklinik bazında toplanır, en yüksek 3 poliklinik yüzdeyle önerilir (`sp_TriyajOner`). Eşleşme yoksa Dahiliye önerilir. Yapay zekâ açıksa Gemini şikâyeti anlamına göre değerlendirir; internet yoksa anahtar kelime yöntemine döner. Göğüs ağrısı gibi acil belirtilerde 112 uyarısı çıkar.

**S: Şifreleri nasıl saklıyorsun?**
C: Düz metin değil. PBKDF2-SHA256, 100.000 tur, her kullanıcıya rastgele 16 baytlık tuz (salt). Doğrulamada zamanlama saldırısına karşı `FixedTimeEquals` kullanılıyor.

**S: SMS gerçekten gidiyor mu?**
C: Hayır, simülasyon. Ücretli bir SMS firması hesabı gerektiği için `ISmsGonderici` arayüzü hazırlandı ve sunumda telefon görünümlü simülasyon kullanılıyor. Hasta GELİYORUM/İPTAL yanıtı verince randevu durumu otomatik güncelleniyor. Gerçek firma için yalnızca bu arayüzü uygulayan bir sınıf eklemek yeterli.

**S: Yapay zekâ ne yapıyor, hasta verisi gidiyor mu?**
C: Google Gemini (ücretsiz sürüm). Triyaj, muayene öncesi özet, haftalık yorum, pano yorumu, duyuru taslağı, asistana vaka açıklaması ve soru üretimi. Hasta adı, T.C. ve telefon gönderilmiyor; anahtar koda gömülü değil, yalnızca o bilgisayarda saklanıyor. Sonuçlar karar desteğidir, son karar kullanıcıda.

**S: Roller ve yetki nasıl kontrol ediliyor?**
C: Dört rol: Hasta, Doktor, Asistan, Yönetici. Her BLL metodunun başında `Oturum.YetkiGerekli(Rol...)` kontrolü var; arayüzde düğme gizlense bile yetkisiz çağrı BLL'de reddedilir. Tüm önemli işlemler `IslemLoglari` tablosuna yazılır.

**S: PDF nasıl üretiliyor?**
C: Reçete DevExpress XtraReports ile tasarlandı (`MuayeneRaporu`). Listeler GridControl'ün `ExportToXlsx` / `ExportToPdf` metotlarıyla, dashboard grafikleri de PDF'e aktarılıyor.

**S: Ekran donmasını nasıl önledin?**
C: Uzun işler (dashboard verisi, yapay zekâ çağrıları, triyaj) `async/await` ve `Task.Run` ile arka planda çalışıyor; arayüz iş parçacığı serbest kalıyor. Ekran geçişlerinde titremeyi önlemek için çizim kilidi kullandım. Yavaş sorgular `performans.log`'a yazılıyor; dashboard'daki yavaşlığı bu kayıtla bulup düzelttim.

**S: Test yazdın mı?**
C: Evet, xUnit ile 66 test: 44'ü birim testi (şifre, doğrulama, triyaj, yapay zekâ yedekleri vb.), 22'si veritabanı gerektiren entegrasyon testi.

---

## 5. Genel sorular

**S: En zorlandığın kısım?**
C: (Kendi cümlelerinle anlat.) Örnek: randevu çakışmasını veritabanı düzeyinde güvenli hale getirmek, DevExpress temasında açık/koyu geçişi ve ekranlar arası donmayı gidermek.

**S: Eksik kalan / geliştirilebilecek ne var?**
C: Gerçek SMS firması entegrasyonu, e-posta bildirimleri, web/mobil hasta portalı, e-Nabız/e-Reçete entegrasyonu. Ayrıca DevExpress deneme lisansı kullanıldı; dağıtım için lisans gerekir.

**S: Bu projeyi başka bilgisayara nasıl kurarsın?**
C: Kendi kendine yeten (self-contained) paket var; hedefte yalnızca SQL Server Express LocalDB gerekiyor. İlk açılışta veritabanı yoksa uygulama betikleri çalıştırıp demo verisiyle kuruyor.

**S: Demo hesapları?**
C: Yönetici selin.aydin@klinik.com, doktor mehmet.yilmaz@klinik.com, asistan burak.aksoy@klinik.com, hasta pelin.yildiz@klinik.com; şifre hepsinde Demo123!.

---

### Sunumdan önce

- Yönetici > Demo verisini sıfırla ile veriyi tazele (tarihler bugüne göre yeniden üretilir).
- İnternet yoksa yapay zekâ özellikleri yedek metinle çalışır; bunu sorulursa söyle.
- Bir randevu alma, muayene yazıp PDF reçete üretme ve dashboard akışını önceden bir kez dene.
