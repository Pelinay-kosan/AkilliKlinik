using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;

namespace AkilliKlinik.UI.Forms.Yonetici;

public class FrmYoneticiPanel : FrmPanelTemel
{
    public FrmYoneticiPanel() : base("Yönetici") { }

    protected override void MenuOlustur()
    {
        var genel = Grup("Genel");
        Oge(genel, "Ana sayfa", Ikon.Ev, () => new UcAnaSayfa(("Dashboard", Ikon.Grafik), ("SMS simülasyonu", Ikon.Sms), ("Randevular", Ikon.Randevu), ("Kullanıcılar", Ikon.Kullanicilar), ("Duyurular", Ikon.Zil), ("İşlem kaydı", Ikon.Liste), ("Yapay zekâ ayarı", Ikon.YapayZeka), ("Demo verisini sıfırla", Ikon.Yenile)));
        Oge(genel, "Dashboard", Ikon.Grafik, () => new UcDashboard());
        Oge(genel, "Randevular", Ikon.Randevu, () => new UcRandevular());
        Oge(genel, "SMS simülasyonu", Ikon.Sms, () => new UcSmsSimulasyon());
        Oge(genel, "Duyurular", Ikon.Zil, () => new UcDuyurular());

        var tanim = Grup("Tanımlar");
        Oge(tanim, "Kullanıcılar", Ikon.Kullanicilar, () => new UcKullanicilar());
        Oge(tanim, "Doktorlar ve çalışma saatleri", Ikon.Kullanici, () => new UcDoktorlar());
        Oge(tanim, "Poliklinikler", Ikon.Bina, () => new UcPoliklinikler());
        Oge(tanim, "Semptom eşleştirme", Ikon.Ayar, () => new UcSemptomEslestirme());

        var sistem = Grup("Sistem");
        Oge(sistem, "İşlem kaydı", Ikon.Liste, () => new UcIslemKaydi());
        Oge(sistem, "Yapay zekâ ayarı", Ikon.YapayZeka, () => new UcYapayZekaAyari());
        Oge(sistem, "Demo verisini sıfırla", Ikon.Yenile, () => new UcSistem());
    }
}
