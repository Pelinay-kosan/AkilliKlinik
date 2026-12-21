using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.Tests;

[Collection("Veritabani")]
public class DoktorYoneticiTestleri
{
    private const string Sifre = "Demo123!";
    private static void Giris(string eposta) => Assert.True(new AuthManager().GirisYap(eposta, Sifre).Basarili);
    private static void Cikis() => new AuthManager().CikisYap();

    [VeritabaniFact]
    public void Doktor_HastaAraVeKartiAc()
    {
        Giris("mehmet.yilmaz@klinik.com");
        try
        {
            var m = new DoktorAracManager();
            var bul = m.HastaAra("pelin");
            Assert.True(bul.Basarili, bul.Mesaj);
            var pelin = Assert.Single(bul.Veri!);
            Assert.Single(m.HastaAra("30000000182").Veri!);
            var kart = m.HastaKarti(pelin.HastaId);
            Assert.True(kart.Basarili, kart.Mesaj);
            Assert.NotEmpty(kart.Veri!.Randevular);
        }
        finally { Cikis(); }

        Giris("pelin.yildiz@klinik.com");
        try { Assert.False(new DoktorAracManager().HastaAra("a").Basarili); }
        finally { Cikis(); }
    }

    [VeritabaniFact]
    public void Doktor_ReceteSablonuKaydederKullanirSiler()
    {
        Giris("mehmet.yilmaz@klinik.com");
        try
        {
            var m = new DoktorAracManager();
            Assert.True(m.Sablonlarim().Veri!.Count >= 3);
            var ilac = new MuayeneManager().Ilaclar().First();
            Assert.False(m.SablonKaydet("Boş", new List<ReceteSatirDto>()).Basarili);
            var kaydet = m.SablonKaydet("Test şablonu", new[] { new ReceteSatirDto { IlacId = ilac.IlacId, Doz = "1 tablet", KullanimSekli = "Günde 2", Adet = 1, GunSayisi = 5 } });
            Assert.True(kaydet.Basarili, kaydet.Mesaj);
            var kullan = m.SablonuKullan(kaydet.Veri);
            Assert.Equal(ilac.Ad, Assert.Single(kullan.Veri!).IlacAdi);
            Assert.Equal(1, m.Sablonlarim().Veri!.Single(s => s.SablonId == kaydet.Veri).KullanimSayisi);
            Assert.True(m.SablonSil(kaydet.Veri).Basarili);
        }
        finally { Cikis(); }

        // Başka doktor Mehmet'in şablonunu kullanamaz
        Giris("mehmet.yilmaz@klinik.com");
        var mehmetinki = new DoktorAracManager().Sablonlarim().Veri!.First().SablonId;
        Cikis();
        Giris("zeynep.kaya@klinik.com");
        try
        {
            Assert.False(new DoktorAracManager().SablonuKullan(mehmetinki).Basarili);
            Assert.False(new DoktorAracManager().SablonSil(mehmetinki).Basarili);
        }
        finally { Cikis(); }
    }

    [VeritabaniFact]
    public void Doktor_HaftalikOzet()
    {
        Giris("mehmet.yilmaz@klinik.com");
        try
        {
            var o = new DoktorAracManager().HaftalikOzet(DateTime.Today.AddDays(-7));
            Assert.True(o.Basarili, o.Mesaj);
            Assert.Equal(7, o.Veri!.Gunler.Count);
            Assert.Equal(DayOfWeek.Monday, o.Veri.HaftaBasi.DayOfWeek);
            Assert.True(o.Veri.Toplam > 0);
        }
        finally { Cikis(); }
    }

    [VeritabaniFact]
    public void Duyuru_RoleGoreYayinlanirVeIslemKaydindaGorunur()
    {
        Giris("selin.aydin@klinik.com");
        int id;
        try
        {
            var m = new DuyuruManager();
            Assert.False(m.Kaydet(new DuyuruDto { Baslik = "", Icerik = "x", BaslangicTarihi = DateTime.Today, AktifMi = true }).Basarili);
            var k = m.Kaydet(new DuyuruDto { Baslik = "Test doktor duyurusu", Icerik = "Yalnızca doktorlar", HedefRolId = 2, BaslangicTarihi = DateTime.Today, AktifMi = true });
            Assert.True(k.Basarili, k.Mesaj);
            id = k.Veri;
            var log = m.IslemKaydi(DateTime.Today, DateTime.Today);
            Assert.Contains(log.Veri!, l => l.Islem == "DuyuruKaydet" && l.IslemAciklama.StartsWith("Duyuru"));
        }
        finally { Cikis(); }

        Giris("ahmet.demir@klinik.com");
        try { Assert.Contains(new DuyuruManager().Yayindakiler(), d => d.DuyuruId == id); }
        finally { Cikis(); }

        Giris("pelin.yildiz@klinik.com");
        try
        {
            var gorunen = new DuyuruManager().Yayindakiler();
            Assert.DoesNotContain(gorunen, d => d.DuyuruId == id);
            Assert.False(new DuyuruManager().Listele().Basarili);
        }
        finally { Cikis(); }

        Giris("selin.aydin@klinik.com");
        try { Assert.True(new DuyuruManager().Sil(id).Basarili); }
        finally { Cikis(); }
    }
}
