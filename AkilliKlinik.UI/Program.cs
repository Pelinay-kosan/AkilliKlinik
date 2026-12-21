using System.Configuration;
using System.IO;
using System.Globalization;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Forms.Doktor;
using AkilliKlinik.UI.Forms.Giris;
using AkilliKlinik.UI.Forms.Hasta;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Forms.Stajyer;
using AkilliKlinik.UI.Forms.Yonetici;
using AkilliKlinik.UI.Helpers;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;

namespace AkilliKlinik.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Tarih, saat ve para biçimleri Türkçe
        var tr = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = tr;
        CultureInfo.DefaultThreadCurrentUICulture = tr;
        Thread.CurrentThread.CurrentCulture = tr;
        Thread.CurrentThread.CurrentUICulture = tr;

        ApplicationConfiguration.Initialize();
        WindowsFormsSettings.EnableFormSkins();
        Tema.Uygula();   // yazı tipi + kullanıcının son seçtiği tema (varsayılan: açık klinik)
        TurkceYerellestirme.Uygula();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            HataKaydi.Yaz(e.Exception, "Genel");
            Mesaj.Hata("Beklenmeyen bir hata oluştu:\n" + e.Exception.Message + "\n\nAyrıntı hatalar.log dosyasına yazıldı.");
        };

        DbHelper.BaglantiCumlesi = ConfigurationManager.ConnectionStrings["AkilliKlinikDB"]?.ConnectionString
                                   ?? DbHelper.BaglantiCumlesi;
        // Donma teşhisi: 300 ms'yi aşan sorgular performans.log dosyasına yazılır
        DbHelper.YavasSorgu = (aciklama, ms) => PerformansKaydi.Yaz("YAVAŞ SORGU: " + aciklama, ms);
        if (!DbHelper.BaglantiTest(out var hata) && VeritabaniKurulum.VeritabaniEksikMi())
        {
            // İlk çalıştırma: sunucu var ama AkilliKlinikDB yok -> scriptlerle kur
            if (!Mesaj.Onay("AkilliKlinikDB veritabanı bulunamadı.\n\nŞimdi oluşturulsun ve demo verisi yüklensin mi? (Yaklaşık 10 saniye sürer.)"))
                return;
            if (!VeritabaniKur(sifirla: false)) return;
            DbHelper.BaglantiTest(out hata);
        }
        if (!DbHelper.BaglantiTest(out hata))
        {
            Mesaj.Hata("Veritabanına bağlanılamadı.\n\nApp.config içindeki bağlantı cümlesini ve SQL Server'ın çalıştığını kontrol edin.\n\n" + hata);
            return;
        }

        // Yeni sürümle gelen tabloları (ör. stajyerler) mevcut veritabanına ekle; veriye dokunmaz
        try { VeritabaniKurulum.Guncelle(Path.Combine(AppContext.BaseDirectory, "Database")); }
        catch (Exception ex)
        {
            HataKaydi.Yaz(ex, "Veritabanı güncelleme");
            Mesaj.Uyari("Veritabanı güncellemesi uygulanamadı; bazı yeni ekranlar çalışmayabilir.\n\n" + ex.Message);
        }

        // Çıkış yapan kullanıcı tekrar giriş ekranına döner
        while (true)
        {
            using (var giris = new FrmGiris())
            {
                if (giris.ShowDialog() != DialogResult.OK) break;
            }

            using FrmPanelTemel panel = Oturum.Rol switch
            {
                Rol.Hasta => new FrmHastaPanel(),
                Rol.Doktor => new FrmDoktorPanel(),
                Rol.Stajyer => new FrmStajyerPanel(),
                _ => new FrmYoneticiPanel()
            };
            panel.HandleCreated += (_, _) => PerformansKaydi.IzlemeyiBaslat(panel);
            Application.Run(panel);
            if (!panel.CikisYapildi) break;
        }
    }

    /// <summary>Database klasöründeki scriptleri çalıştırır. Yönetici panelindeki "Demo verisini sıfırla" da bunu kullanır.</summary>
    public static bool VeritabaniKur(bool sifirla)
    {
        var klasor = Path.Combine(AppContext.BaseDirectory, "Database");
        try
        {
            DevExpress.XtraSplashScreen.SplashScreenManager.ShowDefaultWaitForm("Lütfen bekleyin", "Veritabanı kuruluyor...");
            VeritabaniKurulum.Kur(klasor, sifirla);
            DevExpress.XtraSplashScreen.SplashScreenManager.CloseDefaultWaitForm();
            Mesaj.Bilgi("Veritabanı hazır. Demo kullanıcıların şifresi: Demo123!");
            return true;
        }
        catch (Exception ex)
        {
            DevExpress.XtraSplashScreen.SplashScreenManager.CloseDefaultWaitForm();
            Mesaj.Hata("Veritabanı kurulamadı:\n" + ex.Message);
            return false;
        }
    }
}
