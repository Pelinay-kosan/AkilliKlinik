using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.DAL.Infrastructure;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.Tests;

[Collection("Veritabani")]
public class StajyerTestleri
{
    private const string Sifre = "Demo123!";

    private static void Giris(string eposta)
    {
        var s = new AuthManager().GirisYap(eposta, Sifre);
        Assert.True(s.Basarili, s.Mesaj);
    }

    [VeritabaniFact]
    public void Guncelleme_TekrarCalistirilabilir()
    {
        var klasor = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../Database"));
        VeritabaniKurulum.Guncelle(klasor);
        var calisan = VeritabaniKurulum.Guncelle(klasor);
        Assert.Contains("05_Stajyerler.sql", calisan);
        Assert.Equal(5, DbHelper.Skaler<int>("SELECT COUNT(*) FROM dbo.Stajyerler s JOIN dbo.Kullanicilar k ON k.KullaniciId = s.KullaniciId WHERE k.Eposta LIKE '%@klinik.com' AND k.RolId = 4 AND k.TcKimlikNo LIKE '4000000%'"));
    }

    [VeritabaniFact]
    public void Doktor_StajyerlerineNotYazarVeSiler()
    {
        Giris("mehmet.yilmaz@klinik.com");
        try
        {
            var m = new StajyerManager();
            var stajyerler = m.Stajyerlerim();
            Assert.True(stajyerler.Basarili, stajyerler.Mesaj);
            Assert.True(stajyerler.Veri!.Count >= 5);
            var ilk = stajyerler.Veri![0];

            var hasta = m.DoktorunHastalari().Veri!.First();
            Assert.False(m.DoktorNotuEkle(ilk.StajyerId, null, "", "x").Basarili);
            var ekle = m.DoktorNotuEkle(ilk.StajyerId, hasta.HastaId, "Test konusu", "Test notu");
            Assert.True(ekle.Basarili, ekle.Mesaj);
            Assert.Contains(m.DoktorNotlari(ilk.StajyerId).Veri!, n => n.NotId == ekle.Veri && n.HastaAdSoyad == hasta.AdSoyad);
            Assert.True(m.DoktorNotuSil(ekle.Veri).Basarili);
            Assert.DoesNotContain(m.DoktorNotlari(ilk.StajyerId).Veri!, n => n.NotId == ekle.Veri);
        }
        finally { new AuthManager().CikisYap(); }
    }

    [VeritabaniFact]
    public void BaskaDoktor_StajyereErisemez()
    {
        Giris("mehmet.yilmaz@klinik.com");
        var stajyerId = new StajyerManager().Stajyerlerim().Veri![0].StajyerId;
        new AuthManager().CikisYap();

        Giris("zeynep.kaya@klinik.com");
        try
        {
            var m = new StajyerManager();
            Assert.Empty(m.Stajyerlerim().Veri!);
            Assert.False(m.DoktorNotlari(stajyerId).Basarili);
            Assert.False(m.DoktorNotuEkle(stajyerId, null, "Konu", "Not").Basarili);
        }
        finally { new AuthManager().CikisYap(); }
    }

    [VeritabaniFact]
    public void Stajyer_HastaDosyasiniGorurVeCalismaNotuTutar()
    {
        Giris("burak.aksoy@klinik.com");
        try
        {
            Assert.Equal(Rol.Stajyer, Oturum.Rol);
            Assert.NotNull(Oturum.StajyerId);
            var m = new StajyerManager();
            Assert.Equal("Mehmet Yılmaz", m.Profilim().Veri!.DoktorAdSoyad);

            var hastalar = m.Hastalar();
            Assert.True(hastalar.Basarili, hastalar.Mesaj);
            Assert.NotEmpty(hastalar.Veri!);
            var h = hastalar.Veri![0];
            Assert.Contains("*****", h.MaskeliTc);

            var dosya = m.HastaDosyasi(h.HastaId);
            Assert.True(dosya.Basarili, dosya.Mesaj);

            Assert.True(m.CalismaNotuKaydet(h.HastaId, "Çalışma notu testi").Basarili);
            Assert.Equal("Çalışma notu testi", m.Hastalar().Veri!.First(x => x.HastaId == h.HastaId).CalismaNotu);
            Assert.True(m.CalismaNotuKaydet(h.HastaId, "Güncellendi").Basarili);
            Assert.Equal("Güncellendi", m.HastaDosyasi(h.HastaId).Veri!.Hasta.CalismaNotu);

            // Danışmanın hastası olmayan biri: yetki yok
            var yabanci = DbHelper.Skaler<int>(@"SELECT TOP 1 h.HastaId FROM dbo.Hastalar h
                WHERE NOT EXISTS (SELECT 1 FROM dbo.Randevular r JOIN dbo.Stajyerler s ON s.DoktorId = r.DoktorId
                                  WHERE r.HastaId = h.HastaId AND s.StajyerId = @id)", new { id = Oturum.StajyerId });
            if (yabanci > 0)
            {
                Assert.False(m.HastaDosyasi(yabanci).Basarili);
                Assert.False(m.CalismaNotuKaydet(yabanci, "x").Basarili);
            }
            Assert.NotEmpty(m.DanismanNotlarim().Veri!);
            // Doktor işlemi yapamaz
            Assert.False(m.Stajyerlerim().Basarili);
        }
        finally { new AuthManager().CikisYap(); }
    }
}
