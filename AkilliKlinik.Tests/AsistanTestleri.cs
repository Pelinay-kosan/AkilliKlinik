using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.Tests;

/// <summary>Doktor / stajyer / yönetici yapay zekâ asistanı: Gemini yanıtı ve internetsiz yedek davranışı (ağa çıkmadan).</summary>
public class AsistanTestleri
{
    private static readonly List<Tani> Tanilar = new()
    {
        new() { TaniId = 1, IcdKodu = "J02.9", Ad = "Akut farenjit" },
        new() { TaniId = 2, IcdKodu = "G43.9", Ad = "Migren" },
        new() { TaniId = 3, IcdKodu = "M54.5", Ad = "Bel ağrısı" },
    };

    private static readonly List<Ilac> Ilaclar = new()
    {
        new() { IlacId = 1, Ad = "Parol 500 mg", EtkenMadde = "Parasetamol" },
        new() { IlacId = 2, Ad = "Augmentin 1000 mg", EtkenMadde = "Amoksisilin + klavulanik asit" },
    };

    private static readonly string[] Polikler = { "Dahiliye", "Kardiyoloji", "Nöroloji", "Ortopedi", "Kulak Burun Boğaz" };

    private static List<HastaGecmisDto> Gecmis() => new()
    {
        new() { MuayeneTarihi = DateTime.Today.AddDays(-10), Poliklinik = "Nöroloji", Tanilar = "Migren", Notlar = "Aura yok" },
        new() { MuayeneTarihi = DateTime.Today.AddDays(-40), Poliklinik = "Nöroloji", Tanilar = "Migren" },
        new() { MuayeneTarihi = DateTime.Today.AddDays(-200), Poliklinik = "Dahiliye", Tanilar = "Akut farenjit" },
    };

    [Fact]
    public void HastaOzeti_YapayZekaYanitiniDoner_KimlikBilgisiGondermez()
    {
        var yz = new SahteYz("• Özet");
        var c = new Asistan(yz).HastaOzeti(34, "kadın", new[] { new HastaSaglikBilgisi { Ad = "Astım" } },
            new[] { new HastaSaglikBilgisi { Ad = "Penisilin" } }, Gecmis());
        Assert.True(c.YapayZekaIle);
        Assert.Equal("• Özet", c.Metin);
        Assert.Contains("Penisilin", yz.SonIstem);
        Assert.Contains("34 yaşında", yz.SonIstem);
    }

    [Fact]
    public void HastaOzeti_InternetYoksa_KuralTabanliOzet()
    {
        var c = new Asistan(new SahteYz(null)).HastaOzeti(34, "Kadın", Array.Empty<HastaSaglikBilgisi>(),
            new[] { new HastaSaglikBilgisi { Ad = "Penisilin" } }, Gecmis(), egitim: true);
        Assert.False(c.YapayZekaIle);
        Assert.Contains("Servise ulaşılamadı", c.Not);
        Assert.Contains("alerji: Penisilin", c.Metin);
        Assert.Contains("Migren (2 kez)", c.Metin);
        Assert.Contains("Çalışılacak konular", c.Metin);
    }

    [Fact]
    public void HastaOzeti_AnahtarYoksa_YedekCalisir()
    {
        var c = new Asistan(new SahteYz("x", hazir: false)).HastaOzeti(50, "Erkek", Array.Empty<HastaSaglikBilgisi>(), Array.Empty<HastaSaglikBilgisi>(), new List<HastaGecmisDto>());
        Assert.False(c.YapayZekaIle);
        Assert.Contains("anahtar", c.Not);
        Assert.Contains("0 muayene", c.Metin);
    }

    [Fact]
    public void TaniRecete_YalnizcaKatalogdakiler_AlerjiliIlacElenir()
    {
        var json = """{"tanilar":["J02.9","Z99 Uydurma"],"ilaclar":["Augmentin 1000 mg","Parol 500 mg","Uydurma ilaç"],"aciklama":"Boğaz ağrısı ve ateş"}""";
        var o = new Asistan(new SahteYz(json)).TaniReceteOner("boğazım ağrıyor", "tonsiller hiperemik", null, Tanilar, Ilaclar, new[] { "Amoksisilin" });
        Assert.True(o.YapayZekaIle);
        Assert.Equal(new[] { "J02.9" }, o.Tanilar.Select(t => t.IcdKodu));
        Assert.Equal(new[] { "Parol 500 mg" }, o.Ilaclar.Select(i => i.Ad));   // amoksisilin alerjisi: Augmentin önerilmez
    }

    [Fact]
    public void TaniRecete_Cevrimdisi_NotlardakiKelimelerleEslesir()
    {
        var o = new Asistan(new SahteYz(null)).TaniReceteOner("şiddetli migren atağı", null, "bulantı eşlik ediyor", Tanilar, Ilaclar, Array.Empty<string>());
        Assert.False(o.YapayZekaIle);
        Assert.Equal("G43.9", o.Tanilar.Single().IcdKodu);
        Assert.Empty(o.Ilaclar);
    }

    [Fact]
    public void HaftalikYorum_Cevrimdisi_KarsilastirmaVeGelmemeOrani()
    {
        var o = new HaftalikOzetDto
        {
            HaftaBasi = new DateTime(2026, 12, 14),
            GecenHaftaToplam = 10,
            Gunler = new()
            {
                new() { Gun = new DateTime(2026, 12, 14), Toplam = 8, Tamamlanan = 5, Gelmedi = 3 },
                new() { Gun = new DateTime(2026, 12, 15), Toplam = 4, Tamamlanan = 4 },
            },
            EnSikTanilar = new() { new() { Ad = "Migren", Sayi = 4 } }
        };
        var c = new Asistan(new SahteYz(null)).HaftalikYorum(o);
        Assert.False(c.YapayZekaIle);
        Assert.Contains("%20 artış", c.Metin);           // 12 / 10
        Assert.Contains("Gelmeme oranı %25", c.Metin);   // 3 / 12
        Assert.Contains("Migren", c.Metin);
    }

    [Fact]
    public void CalismaSorulari_Cevrimdisi_TanilardanBesSoru()
    {
        var c = new Asistan(new SahteYz(null)).CalismaSorulari("aura nedir?", new[] { "Migren" }, Array.Empty<string>());
        Assert.False(c.YapayZekaIle);
        Assert.Equal(5, c.Metin.Split('\n').Length);
        Assert.StartsWith("1. Migren", c.Metin);
    }

    [Fact]
    public void PanoYorumu_Cevrimdisi_EnYogunVeIptalOrani()
    {
        var v = new DashboardVerisi
        {
            PoliklinikYogunluk = new() { new() { Poliklinik = "Dahiliye", RandevuSayisi = 60 }, new() { Poliklinik = "Göz", RandevuSayisi = 15 } },
            GelmemeOrani = new() { new() { Poliklinik = "Göz", Gelen = 8, Gelmeyen = 4, GelmemeYuzdesi = 33 } },
        };
        var durumlar = new List<AdSayiDto> { new() { Ad = "Tamamlandı", Sayi = 60 }, new() { Ad = "İptal edildi", Sayi = 15 } };
        var c = new Asistan(new SahteYz(null)).PanoYorumu(v, DateTime.Today.AddDays(-30), DateTime.Today, durumlar);
        Assert.Contains("En yoğun poliklinik Dahiliye", c.Metin);
        Assert.Contains("%20'i iptal", c.Metin);
        Assert.Contains("Göz randevularına", c.Metin);
    }

    [Fact]
    public void DuyuruTaslagi_YapayZeka_VeYedek()
    {
        var yz = new Asistan(new SahteYz("""{"baslik":"Yılbaşı çalışma saatleri","metin":"31 Aralık'ta 13:00'e kadar açığız."}"""))
            .DuyuruYaz("31 aralıkta yarım gün", "Hastalar", "Bilgi");
        Assert.True(yz.YapayZekaIle);
        Assert.Equal("Yılbaşı çalışma saatleri", yz.Baslik);

        var yedek = new Asistan(new SahteYz(null)).DuyuruYaz("31 aralıkta yarım gün çalışılacak", "Hastalar", "Önemli");
        Assert.False(yedek.YapayZekaIle);
        Assert.StartsWith("Değerli hastalarımız", yedek.Metin);
        Assert.Contains("31 aralıkta yarım gün", yedek.Metin);
    }

    [Fact]
    public void SemptomEsle_ListeDisiPoliklinikAtilir_YedekSozlukCalisir()
    {
        var json = """{"kelimeler":["Kulağım ağrıyor","kulak çınlaması"],"poliklinikler":[{"ad":"kulak burun boğaz","agirlik":9},{"ad":"Uzay Tıbbı","agirlik":7}]}""";
        var o = new Asistan(new SahteYz(json)).SemptomEsle("Kulak ağrısı", Polikler);
        Assert.True(o.YapayZekaIle);
        Assert.Equal(("Kulak Burun Boğaz", (byte)9), o.Poliklinikler.Single());
        Assert.Contains("kulağım ağrıyor", o.Kelimeler);

        var y = new Asistan(new SahteYz(null)).SemptomEsle("Göğüs ağrısı", Polikler);
        Assert.False(y.YapayZekaIle);
        Assert.Equal("Kardiyoloji", y.Poliklinikler.First().Poliklinik);
    }

    private sealed class SahteYz(string? yanit, bool hazir = true) : IYapayZeka
    {
        public string SonIstem { get; private set; } = "";
        public bool Hazir => hazir;
        public string Uret(string istem, bool jsonYanit = false)
        {
            SonIstem = istem;
            return yanit ?? throw new YapayZekaHatasi("Servise ulaşılamadı.");
        }
    }
}
