using System.Net;
using System.Text;
using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.Tests;

/// <summary>Gemini entegrasyonu: internete çıkmadan, sahte HTTP yanıtları ve sahte depolarla.</summary>
public class YapayZekaTestleri
{
    private static readonly string[] Polikler = { "Dahiliye", "Kardiyoloji", "Nöroloji", "Göz Hastalıkları" };

    [Fact]
    public void TriyajYaniti_ListedekiPolikliniklerleEslenir_BilinmeyenAtilir()
    {
        var json = """
            ```json
            {"oneriler":[{"poliklinik":"kardiyoloji","uyum":90,"gerekce":"Göğüs ağrısı kalp kaynaklı olabilir"},
                         {"poliklinik":"Uzay Tıbbı","uyum":80,"gerekce":"x"},
                         {"poliklinik":"Dahiliye","uyum":40,"gerekce":"Genel değerlendirme"}],
             "acil":true,"acilNedeni":"Şiddetli göğüs ağrısı"}
            ```
            """;
        var y = YapayZekaIslemleri.TriyajAyristir(json, Polikler)!;
        Assert.Equal(new[] { "Kardiyoloji", "Dahiliye" }, y.Oneriler.Select(o => o.Poliklinik));
        Assert.Equal(90, y.Oneriler[0].Uyum);
        Assert.True(y.Acil);
    }

    [Theory]
    [InlineData("bozuk json")]
    [InlineData("""{"oneriler":[{"poliklinik":"Uzay Tıbbı","uyum":80}]}""")]
    public void TriyajYaniti_KullanilamazsaNull(string json) => Assert.Null(YapayZekaIslemleri.TriyajAyristir(json, Polikler));

    [Fact]
    public void GeminiIstemcisi_AnahtarBaslikta_YanitMetniniDoner()
    {
        HttpRequestMessage? giden = null;
        var isleyici = new SahteHttp(r =>
        {
            giden = r;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"candidates":[{"content":{"parts":[{"text":"• Özet"}]}}]}""", Encoding.UTF8, "application/json")
            };
        });
        var g = new GeminiIstemcisi(new YapayZekaAyarlari { ApiAnahtari = "TEST" }, isleyici);
        Assert.Equal("• Özet", g.Uret("merhaba"));
        Assert.Equal("TEST", giden!.Headers.GetValues("x-goog-api-key").Single());
        Assert.Contains("gemini-flash-latest:generateContent", giden.RequestUri!.ToString());
        Assert.DoesNotContain("TEST", giden.RequestUri!.ToString());   // anahtar URL'de görünmez
    }

    [Fact]
    public void GeminiIstemcisi_KotaAsimi_AnlasilirHata()
    {
        var g = new GeminiIstemcisi(new YapayZekaAyarlari { ApiAnahtari = "TEST" }, new SahteHttp(_ => new HttpResponseMessage((HttpStatusCode)429)));
        var ex = Assert.Throws<YapayZekaHatasi>(() => g.Uret("x"));
        Assert.Contains("sınırı", ex.Message);
    }

    [Fact]
    public void AnahtarYoksa_HazirDegil() =>
        Assert.False(new GeminiIstemcisi(new YapayZekaAyarlari { ApiAnahtari = " " }).Hazir);

    [Fact]
    public void Triyaj_YapayZekaVarsa_OnuKullanir()
    {
        var yz = new SahteYz("""{"oneriler":[{"poliklinik":"Nöroloji","uyum":88,"gerekce":"Baş dönmesi ve uyuşma"}],"acil":false}""");
        var m = new TriyajManager(new SahteTriyaj(), new SahteDoktor(), new SahtePoliklinik(), yz);
        var s = m.Oner("başım dönüyor ve kolum uyuşuyor");
        Assert.True(s.Basarili);
        Assert.Equal("Nöroloji", s.Veri![0].Poliklinik);
        Assert.True(s.Veri[0].YapayZeka);
        Assert.Contains("Yapay zekâ", s.Mesaj);
    }

    [Fact]
    public void Triyaj_YapayZekaHataVerirse_AnahtarKelimeyeDoner()
    {
        var yz = new SahteYz(null);   // her çağrıda hata
        var m = new TriyajManager(new SahteTriyaj(), new SahteDoktor(), new SahtePoliklinik(), yz);
        var s = m.Oner("göğsümde ağrı var");
        Assert.True(s.Basarili);
        Assert.Equal("Kardiyoloji", s.Veri![0].Poliklinik);
        Assert.False(s.Veri[0].YapayZeka);
        Assert.Contains("Anahtar kelime", s.Mesaj);
    }

    // ---- sahteler ----
    [Fact]
    public void EnUygunModel_GuncelFlashiSecer()
    {
        var liste = new[] { "gemini-2.5-flash-lite", "gemini-3.6-flash", "gemini-3.8-flash", "gemini-3.8-flash-preview-09", "gemini-3.8-pro", "gemini-embedding-001" };
        Assert.Equal("gemini-3.8-flash", GeminiIstemcisi.EnUygunModel(liste));
        Assert.Equal("gemini-flash-latest", GeminiIstemcisi.EnUygunModel(liste.Append("gemini-flash-latest")));
        Assert.Null(GeminiIstemcisi.EnUygunModel(Array.Empty<string>()));
    }

    [Fact]
    public void ModelBulunamazsa_ListedenYenisiniSecipTekrarDener()
    {
        var istenen = new List<string>();
        var isleyici = new SahteHttp(r =>
        {
            var yol = r.RequestUri!.AbsolutePath;
            istenen.Add(yol);
            if (r.Method == HttpMethod.Get)
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"models\":[{\"name\":\"models/gemini-3.8-flash\",\"supportedGenerationMethods\":[\"generateContent\"]},{\"name\":\"models/gemini-embedding-001\",\"supportedGenerationMethods\":[\"embedContent\"]}]}")
                };
            if (yol.Contains("gemini-2.5-flash")) return new HttpResponseMessage(HttpStatusCode.NotFound);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"tamam\"}]}}]}")
            };
        });
        var ayar = new YapayZekaAyarlari { ApiAnahtari = "TEST", Model = "gemini-2.5-flash" };
        var g = new GeminiIstemcisi(ayar, isleyici);

        Assert.Equal("tamam", g.Uret("deneme"));
        Assert.Equal("gemini-3.8-flash", g.KullanilanModel);
        Assert.Equal(3, istenen.Count);   // eski model (404) → model listesi → yeni model
    }

    [Fact]
    public void GeminiIstemcisi_Yogunlukta_HafifModeleGecer()
    {
        var istenen = new List<string>();
        var g = new GeminiIstemcisi(new YapayZekaAyarlari { ApiAnahtari = "TEST" }, new SahteHttp(r =>
        {
            istenen.Add(r.RequestUri!.AbsolutePath);
            return r.RequestUri!.AbsolutePath.Contains(GeminiIstemcisi.YedekModel)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"candidates":[{"content":{"parts":[{"text":"tamam"}]}}]}""", Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        }));
        Assert.Equal("tamam", g.Uret("deneme"));
        Assert.Equal(2, istenen.Count);
        Assert.Equal("gemini-flash-latest", g.KullanilanModel);   // kayıtlı model değişmez
    }

    [Fact]
    public void GeminiIstemcisi_IkisiDeYogunsa_AnlasilirHata()
    {
        var g = new GeminiIstemcisi(new YapayZekaAyarlari { ApiAnahtari = "TEST" }, new SahteHttp(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        var ex = Assert.Throws<YapayZekaHatasi>(() => g.Uret("deneme"));
        Assert.Contains("yoğun", ex.Message);
    }

    private sealed class SahteHttp(Func<HttpRequestMessage, HttpResponseMessage> f) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c) => Task.FromResult(f(r));
    }

    private sealed class SahteYz(string? yanit) : IYapayZeka
    {
        public bool Hazir => true;
        public string Uret(string istem, bool jsonYanit = false) => yanit ?? throw new YapayZekaHatasi("Servise ulaşılamadı.");
    }

    private sealed class SahtePoliklinik : IPoliklinikRepository
    {
        public List<Poliklinik> Listele(bool sadeceAktif = true) =>
            Polikler.Select((a, i) => new Poliklinik { PoliklinikId = i + 1, Ad = a }).ToList();
        public Poliklinik? GetirAdIle(string ad) => Listele().FirstOrDefault(p => p.Ad == ad);
        public int Ekle(Poliklinik p) => 0;
        public void Guncelle(Poliklinik p) { }
    }

    private sealed class SahteTriyaj : ITriyajRepository
    {
        public List<TriyajSonucDto> Oner(string s) => new() { new TriyajSonucDto { PoliklinikId = 2, Poliklinik = "Kardiyoloji", UyumYuzdesi = 100 } };
        public List<Semptom> Semptomlar() => new();
        public List<SemptomAnahtarKelime> AnahtarKelimeler(int id) => new();
        public List<SemptomPoliklinik> Eslesmeler(int id) => new();
        public int SemptomEkle(string ad) => 0;
        public void SemptomSil(int id) { }
        public void SemptomTanimKaydet(int id, IEnumerable<string> k, IEnumerable<SemptomPoliklinik> e) { }
    }

    private sealed class SahteDoktor : IDoktorRepository
    {
        public Doktor? GetirKullaniciIdIle(int id) => null;
        public Doktor? GetirIdIle(int id) => null;
        public DoktorListeDto? GetirListeDto(int id) => null;
        public List<DoktorListeDto> Listele(int? p = null, bool a = true) => new();
        public void Guncelle(Doktor d) { }
        public List<DoktorCalismaSaati> CalismaSaatleri(int id) => new();
        public void CalismaSaatleriKaydet(int id, IEnumerable<DoktorCalismaSaati> s) { }
        public List<DoktorIzni> Izinler(int id) => new();
        public int IzinEkle(DoktorIzni i) => 0;
        public void IzinSil(int id) { }
    }
}
