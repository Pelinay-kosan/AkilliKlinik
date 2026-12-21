using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.BLL.YapayZeka;

/// <summary>Asistan yanıtı. YapayZekaIle=false ise metin kural tabanlı yedek yöntemle üretilmiştir; Not nedenini söyler.</summary>
public record AsistanCevabi(string Metin, bool YapayZekaIle, string? Not = null);

/// <summary>Muayene notlarından önerilen tanı ve ilaçlar (yalnızca sistem kataloğundakiler).</summary>
public record TaniReceteOnerisi(List<Tani> Tanilar, List<Ilac> Ilaclar, string Aciklama, bool YapayZekaIle, string? Not = null);

/// <summary>Yeni bir semptom için önerilen anahtar kelimeler ve poliklinik ağırlıkları (1-10).</summary>
public record SemptomOnerisi(List<string> Kelimeler, List<(string Poliklinik, byte Agirlik)> Poliklinikler, bool YapayZekaIle, string? Not = null);

public record DuyuruTaslagi(string Baslik, string Metin, bool YapayZekaIle, string? Not = null);

/// <summary>
/// Doktor, stajyer ve yönetici ekranlarının yapay zekâ yardımcısı. Her işlem önce Gemini'yi dener; anahtar yoksa,
/// internet yoksa ya da yanıt kullanılamazsa aynı işi kural tabanlı olarak yapar. Böylece düğmeler çevrimdışıyken de çalışır.
/// KVKK: modele ad, soyad, T.C. no, telefon gibi kimlik bilgileri GÖNDERİLMEZ; yalnızca yaş, cinsiyet ve klinik bilgiler gider.
/// Bu sınıf ağ çağrısı yaptığı için arayüzde her zaman Task.Run ile arka planda çağrılmalıdır.
/// </summary>
public class Asistan
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private IYapayZeka? _yz;

    public Asistan(IYapayZeka? yz = null) => _yz = yz;

    private IYapayZeka Yz => _yz ??= new GeminiIstemcisi();

    /// <summary>Kural tabanlı yanıtın altına eklenen açıklama.</summary>
    public static string YedekNotu(string neden) => $"Yapay zekâ kullanılamadı ({neden.TrimEnd('.')}). Bu metin sistemdeki kayıtlardan otomatik hazırlandı.";

    /// <summary>Modeli dener; başarısızsa null döner ve nedeni bildirir.</summary>
    private string? Dene(string istem, bool json, out string neden)
    {
        neden = "";
        try
        {
            if (!Yz.Hazir) { neden = "anahtar girilmemiş"; return null; }
            var y = Yz.Uret(istem, json)?.Trim();
            if (string.IsNullOrWhiteSpace(y)) { neden = "boş yanıt"; return null; }
            return y;
        }
        catch (YapayZekaHatasi ex) { neden = ex.Message; }
        catch (Exception ex) { neden = "beklenmeyen hata: " + ex.Message; }
        return null;
    }

    private AsistanCevabi Metin(string istem, Func<string> yedek)
    {
        var y = Dene(istem, false, out var neden);
        return y != null ? new AsistanCevabi(y, true) : new AsistanCevabi(yedek(), false, YedekNotu(neden));
    }

    // ===================================================== DOKTOR / STAJYER: hasta özeti

    /// <summary>
    /// Hasta geçmişi özeti. egitim=false: doktor için muayene öncesi kısa özet. egitim=true: stajyer için vaka açıklaması
    /// (hastalıkların kısa anlatımı, dikkat edilecek noktalar, çalışılacak konular).
    /// </summary>
    public AsistanCevabi HastaOzeti(int yas, string cinsiyet, IEnumerable<HastaSaglikBilgisi> kronik, IEnumerable<HastaSaglikBilgisi> alerji,
        IEnumerable<HastaGecmisDto> gecmis, bool egitim = false, string? sonSikayet = null)
    {
        var k = kronik.Select(x => x.Ad).Distinct().ToList();
        var a = alerji.Select(x => x.Ad).Distinct().ToList();
        var g = gecmis.OrderByDescending(x => x.MuayeneTarihi).ToList();

        var veri = new StringBuilder();
        veri.AppendLine($"Hasta: {yas} yaşında, {cinsiyet}");
        veri.AppendLine($"Kronik hastalıklar: {(k.Count == 0 ? "yok" : string.Join(", ", k))}");
        veri.AppendLine($"Alerjiler: {(a.Count == 0 ? "yok" : string.Join(", ", a))}");
        if (!string.IsNullOrWhiteSpace(sonSikayet)) veri.AppendLine($"Son şikâyet: {sonSikayet}");
        veri.AppendLine($"Geçmiş muayeneler (en yeni önce, {g.Count} kayıt):");
        foreach (var m in g.Take(12))
            veri.AppendLine($"- {m.MuayeneTarihi:dd.MM.yyyy} | {m.Poliklinik} | Tanı: {m.Tanilar ?? "-"} | Not: {Kisalt(m.Notlar, 160)} | İlaç sayısı: {m.IlacSayisi}");

        var istem = egitim
            ? $"""
              Sen tıp fakültesi stajyerlerine vaka anlatan bir eğitici hekimsin. Aşağıdaki (anonimleştirilmiş) hasta dosyasını
              stajyere açıkla. Türkçe yaz, en fazla 180 kelime. Şu başlıkları kullan, her biri 1-3 madde ("• " ile):
              Vaka özeti / Hastalıklar ne anlama geliyor / Dikkat edilecekler (alerji, ilaç etkileşimi) / Çalışılacak konular.
              Kayıtta olmayan bilgi uydurma, kesin teşhis koyma.

              {veri}
              """
            : $"""
              Sen bir doktorun asistanısın. Doktor birazdan bu hastayı muayene edecek. Aşağıdaki kayıtlardan muayene öncesi
              okunacak kısa bir özet çıkar. Türkçe, en fazla 6 madde, her madde "• " ile başlasın. Alerjileri ve tekrarlayan
              şikâyet/tanıları mutlaka belirt; son muayeneden bu yana geçen süreyi yaz. Kayıtta olmayanı uydurma.

              {veri}
              """;

        return Metin(istem, () => HastaOzetiYedek(yas, cinsiyet, k, a, g, egitim));
    }

    internal static string HastaOzetiYedek(int yas, string cinsiyet, List<string> k, List<string> a, List<HastaGecmisDto> g, bool egitim)
    {
        var s = new StringBuilder();
        s.AppendLine($"• {yas} yaşında {cinsiyet.ToLower(Tr)} hasta, sistemde {g.Count} muayene kaydı var.");
        s.AppendLine(a.Count == 0 ? "• Kayıtlı alerji yok." : $"• DİKKAT, alerji: {string.Join(", ", a)}.");
        if (k.Count > 0) s.AppendLine($"• Kronik hastalıklar: {string.Join(", ", k)}.");
        if (g.Count > 0)
        {
            var son = g[0];
            var gun = (DateTime.Today - son.MuayeneTarihi.Date).Days;
            s.AppendLine($"• Son muayene {son.MuayeneTarihi:dd.MM.yyyy} ({GecenSure(gun)}), {son.Poliklinik}: {son.Tanilar ?? "tanı yok"}.");
            var tekrar = TaniSayilari(g).Where(x => x.Sayi > 1).Take(3).ToList();
            if (tekrar.Count > 0)
                s.AppendLine($"• Tekrarlayan tanılar: {string.Join(", ", tekrar.Select(x => $"{x.Ad} ({x.Sayi} kez)"))}.");
            var son90 = g.Count(x => x.MuayeneTarihi >= DateTime.Today.AddDays(-90));
            if (son90 >= 3) s.AppendLine($"• Son 3 ayda {son90} kez başvurmuş; sık başvuru.");
        }
        if (egitim)
        {
            var konular = k.Concat(TaniSayilari(g).Select(x => x.Ad)).Distinct().Take(4).ToList();
            if (konular.Count > 0) s.AppendLine($"• Çalışılacak konular: {string.Join(", ", konular)} (tanı kriterleri, ilk basamak tedavi, takip).");
            if (a.Count > 0) s.AppendLine("• Reçete okurken alerjilerle çapraz reaksiyon riskini kontrol edin.");
        }
        return s.ToString().TrimEnd();
    }

    // ===================================================== DOKTOR: tanı / reçete önerisi

    public TaniReceteOnerisi TaniReceteOner(string? sikayet, string? bulgular, string? notlar,
        IReadOnlyList<Tani> tanilar, IReadOnlyList<Ilac> ilaclar, IEnumerable<string> alerjiler)
    {
        var metin = $"{sikayet} {bulgular} {notlar}".Trim();
        var alerji = alerjiler.ToList();
        if (metin.Length < 5)
            return new TaniReceteOnerisi(new(), new(), "Öneri için önce şikâyet, bulgu veya not yazın.", false);

        var istem = $$"""
            Sen bir hekime yardımcı olan klinik karar destek asistanısın. Son kararı hekim verir.
            Muayene notuna göre aşağıdaki KATALOGLARDAN en olası 1-3 tanıyı (ICD koduyla) ve uygun 0-3 ilacı seç.
            Hastanın alerjisi olan ya da alerjisiyle çapraz reaksiyon riski taşıyan ilaçları ÖNERME.
            Katalogda olmayan bir şey yazma.

            Şikâyet: {{sikayet}}
            Bulgular: {{bulgular}}
            Notlar: {{notlar}}
            Alerjiler: {{(alerji.Count == 0 ? "yok" : string.Join(", ", alerji))}}

            Tanı kataloğu: {{string.Join("; ", tanilar.Select(t => $"{t.IcdKodu} {t.Ad}"))}}
            İlaç kataloğu: {{string.Join("; ", ilaclar.Select(i => $"{i.Ad} ({i.EtkenMadde})"))}}

            Yalnızca şu JSON'u döndür (aciklama Türkçe, en fazla 30 kelime):
            {"tanilar":["ICD"],"ilaclar":["ilaç adı"],"aciklama":"..."}
            """;

        var y = Dene(istem, true, out var neden);
        if (y != null)
        {
            var sonuc = TaniReceteAyristir(y, tanilar, ilaclar, alerji);
            if (sonuc != null && sonuc.Tanilar.Count > 0) return sonuc;
            neden = "yanıt katalogla eşleşmedi";
        }

        // Kural tabanlı: tanı adındaki anlamlı kelimeler notlarda geçiyorsa öner
        var kelimeler = Kelimeler(metin, 3).Select(w => w.ToLower(Tr)).ToList();
        var bulunan = tanilar
            .Select(t => (t, puan: Kelimeler(t.Ad, 3).Count(w => kelimeler.Any(k => k.StartsWith(Kok(w), StringComparison.Ordinal)))))
            .Where(x => x.puan > 0)
            .OrderByDescending(x => x.puan).ThenBy(x => x.t.Ad.Length)
            .Take(3).Select(x => x.t).ToList();
        var aciklama = bulunan.Count == 0
            ? "Notlarda katalogdaki bir tanıyla eşleşen ifade bulunamadı."
            : "Notlarda geçen ifadelere göre eşleşen tanılar. İlaç önerisi yalnızca yapay zekâ ile yapılır.";
        return new TaniReceteOnerisi(bulunan, new(), aciklama, false, YedekNotu(neden));
    }

    internal static TaniReceteOnerisi? TaniReceteAyristir(string json, IReadOnlyList<Tani> tanilar, IReadOnlyList<Ilac> ilaclar, List<string> alerjiler)
    {
        var kok = JsonOku(json);
        if (kok == null) return null;
        var t = new List<Tani>();
        foreach (var n in kok["tanilar"]?.AsArray() ?? new JsonArray())
        {
            var v = n?.ToString().Trim() ?? "";
            var e = tanilar.FirstOrDefault(x => string.Equals(x.IcdKodu, v, StringComparison.OrdinalIgnoreCase))
                    ?? tanilar.FirstOrDefault(x => v.StartsWith(x.IcdKodu + " ", StringComparison.OrdinalIgnoreCase))
                    ?? tanilar.FirstOrDefault(x => string.Compare(x.Ad, v, Tr, CompareOptions.IgnoreCase) == 0);
            if (e != null && !t.Contains(e)) t.Add(e);
        }
        var i = new List<Ilac>();
        foreach (var n in kok["ilaclar"]?.AsArray() ?? new JsonArray())
        {
            var v = n?.ToString().Trim() ?? "";
            var e = ilaclar.FirstOrDefault(x => string.Compare(x.Ad, v, Tr, CompareOptions.IgnoreCase) == 0)
                    ?? ilaclar.FirstOrDefault(x => v.StartsWith(x.Ad, true, Tr));
            if (e == null || i.Contains(e)) continue;
            // Güvenlik ağı: model alerjiyi gözden kaçırsa da alerjiyle aynı adı/etken maddeyi taşıyan ilaç önerilmez
            if (alerjiler.Any(al => AlerjiyleCakisir(al, e))) continue;
            i.Add(e);
        }
        return new TaniReceteOnerisi(t.Take(3).ToList(), i.Take(3).ToList(), kok["aciklama"]?.ToString().Trim() ?? "", true);
    }

    internal static bool AlerjiyleCakisir(string alerji, Ilac ilac)
    {
        var a = alerji.ToLower(Tr);
        bool Icerir(string? s) => !string.IsNullOrWhiteSpace(s) && (a.Contains(Kok(s.ToLower(Tr))) || s.ToLower(Tr).Contains(Kok(a)));
        return Icerir(ilac.EtkenMadde) || Icerir(ilac.Ad.Split(' ')[0]);
    }

    // ===================================================== DOKTOR: haftalık özet yorumu

    public AsistanCevabi HaftalikYorum(HaftalikOzetDto o)
    {
        var veri = new StringBuilder();
        veri.AppendLine($"Hafta başlangıcı: {o.HaftaBasi:dd.MM.yyyy}");
        foreach (var g in o.Gunler)
            veri.AppendLine($"- {g.Gun.ToString("dddd", Tr)}: {g.Toplam} randevu, {g.Tamamlanan} tamamlandı, {g.Gelmedi} gelmedi, {g.Iptal} iptal");
        veri.AppendLine($"Bu hafta toplam (iptal hariç) {o.Toplam}, geçen hafta {o.GecenHaftaToplam}.");
        veri.AppendLine($"En sık tanılar: {string.Join(", ", o.EnSikTanilar.Select(t => $"{t.Ad} ({t.Sayi})"))}");
        veri.AppendLine($"Hasta puanı ortalaması: {(o.OrtalamaPuan?.ToString("0.0", Tr) ?? "yok")} ({o.PuanSayisi} değerlendirme)");
        foreach (var y in o.SonYorumlar.Take(5).Where(y => !string.IsNullOrWhiteSpace(y.Yorum)))
            veri.AppendLine($"- Yorum ({y.Puan}/5): {Kisalt(y.Yorum, 140)}");

        var istem = $"""
            Bir doktorun haftalık çalışma özetini yorumla. Türkçe, samimi ama profesyonel, en fazla 5 madde ("• " ile).
            Geçen haftayla karşılaştır, en yoğun günü ve gelmeme oranını yorumla, hasta yorumlarından bir çıkarım yap,
            son maddede gelecek hafta için tek bir somut öneri ver. Sayıları uydurma.

            {veri}
            """;
        return Metin(istem, () => HaftalikYorumYedek(o));
    }

    internal static string HaftalikYorumYedek(HaftalikOzetDto o)
    {
        var s = new StringBuilder();
        if (o.GecenHaftaToplam > 0)
        {
            var fark = (o.Toplam - o.GecenHaftaToplam) * 100.0 / o.GecenHaftaToplam;
            s.AppendLine($"• Bu hafta {o.Toplam} randevu var; geçen haftaya göre %{Math.Abs(fark):0} {(fark >= 0 ? "artış" : "azalış")}.");
        }
        else s.AppendLine($"• Bu hafta {o.Toplam} randevu var.");
        var yogun = o.Gunler.Where(g => g.Toplam > 0).OrderByDescending(g => g.Toplam - g.Iptal).FirstOrDefault();
        if (yogun != null) s.AppendLine($"• En yoğun gün {yogun.Gun.ToString("dddd", Tr)} ({yogun.Toplam - yogun.Iptal} randevu).");
        var gelen = o.Tamamlanan + o.Gelmedi;
        if (gelen > 0)
        {
            var oran = o.Gelmedi * 100.0 / gelen;
            s.AppendLine($"• Gelmeme oranı %{oran:0}{(oran >= 15 ? ", yüksek: hatırlatma SMS'lerini öne almak faydalı olabilir" : "")}.");
        }
        if (o.EnSikTanilar.Count > 0) s.AppendLine($"• En sık tanı: {o.EnSikTanilar[0].Ad} ({o.EnSikTanilar[0].Sayi}).");
        if (o.OrtalamaPuan != null) s.AppendLine($"• Hasta memnuniyeti {o.OrtalamaPuan:0.0}/5 ({o.PuanSayisi} değerlendirme).");
        return s.ToString().TrimEnd();
    }

    // ===================================================== STAJYER: çalışma soruları

    public AsistanCevabi CalismaSorulari(string? notlar, IEnumerable<string> tanilar, IEnumerable<string> kronik)
    {
        var t = tanilar.Concat(kronik).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().Take(6).ToList();
        if (string.IsNullOrWhiteSpace(notlar) && t.Count == 0)
            return new AsistanCevabi("Soru üretmek için önce bu hasta için çalışma notu yazın.", false);

        var istem = $"""
            Bir tıp stajyeri bir hastanın dosyasını çalışıyor. Aşağıdaki tanılar ve stajyerin kendi notlarına göre
            kendini sınaması için 5 soru hazırla. Türkçe yaz; numaralandır (1. 2. ...). Sorular ayırıcı tanı,
            tanı kriterleri, tedavi ve takip konularını karışık kapsasın. Cevapları YAZMA; her sorunun sonunda parantez içinde
            tek kelimelik konu etiketi olsun.

            Tanılar / kronik hastalıklar: {string.Join(", ", t)}
            Stajyerin notları: {Kisalt(notlar, 1500)}
            """;
        return Metin(istem, () => CalismaSorulariYedek(t));
    }

    internal static string CalismaSorulariYedek(List<string> t)
    {
        if (t.Count == 0) t = new() { "hastanın başvuru şikâyeti" };
        string[] kalip =
        {
            "{0} için tanı kriterleri nelerdir? (tanı)",
            "{0} ayırıcı tanısında hangi durumları düşünürsünüz? (ayırıcı)",
            "{0} için ilk basamak tedavi nedir, hangi durumda sevk edilir? (tedavi)",
            "{0} hastasını takipte hangi tetkikleri ne sıklıkla istersiniz? (takip)",
            "{0} ile ilgili hastaya hangi yaşam tarzı önerilerini verirsiniz? (eğitim)"
        };
        var s = new StringBuilder();
        for (int i = 0; i < kalip.Length; i++) s.AppendLine($"{i + 1}. {string.Format(kalip[i], t[i % t.Count])}");
        return s.ToString().TrimEnd();
    }

    // ===================================================== YÖNETİCİ: pano yorumu

    /// <param name="durumlar">Dönemdeki randevuların durum dağılımı (ör. Tamamlandı 120, İptal edildi 14).</param>
    public AsistanCevabi PanoYorumu(DashboardVerisi v, DateTime bas, DateTime bit, IReadOnlyList<AdSayiDto>? durumlar = null)
    {
        durumlar ??= Array.Empty<AdSayiDto>();
        var veri = new StringBuilder();
        veri.AppendLine($"Dönem: {bas:dd.MM.yyyy} - {bit:dd.MM.yyyy}");
        veri.AppendLine($"Bugün {v.Ozet.BugunRandevu} randevu ({v.Ozet.BugunOnaylanan} onaylı), bu ay {v.Ozet.AyRandevu}, gelmeme %{v.Ozet.GelmemeYuzdesi:0.0}, aktif doktor {v.Ozet.AktifDoktor}, toplam hasta {v.Ozet.ToplamHasta}");
        veri.AppendLine("Poliklinik yoğunluğu: " + string.Join(", ", v.PoliklinikYogunluk.OrderByDescending(p => p.RandevuSayisi).Select(p => $"{p.Poliklinik} {p.RandevuSayisi}")));
        veri.AppendLine("Gelmeme oranları: " + string.Join(", ", v.GelmemeOrani.Select(g => $"{g.Poliklinik} %{g.GelmemeYuzdesi:0}")));
        if (durumlar.Count > 0)
            veri.AppendLine("Randevu durumları: " + string.Join(", ", durumlar.Select(d => $"{d.Ad} {d.Sayi}")));
        if (v.GunlukRandevu.Count > 0)
            veri.AppendLine("Günlük randevu: " + string.Join(", ", v.GunlukRandevu.OrderBy(g => g.Tarih).TakeLast(31).Select(g => $"{g.Tarih:dd.MM} {g.RandevuSayisi}")));

        var istem = $"""
            Bir hastanenin yöneticisine panodaki verileri yorumla. Türkçe, en fazla 6 madde ("• " ile), her madde tek cümle.
            En yoğun ve en sakin poliklinikleri, gelmeme oranı yüksek olanları, iptal oranını, günlük eğilimi (artış/azalış, en yoğun gün)
            belirt; son maddede uygulanabilir tek bir öneri ver (ör. doktor ataması, SMS hatırlatma). Sayıları uydurma.

            {veri}
            """;
        return Metin(istem, () => PanoYorumuYedek(v, durumlar));
    }

    internal static string PanoYorumuYedek(DashboardVerisi v, IReadOnlyList<AdSayiDto>? durumlar = null)
    {
        var s = new StringBuilder();
        var toplamRandevu = durumlar?.Sum(d => d.Sayi) ?? 0;
        var iptal = durumlar?.Where(d => d.Ad.Contains("ptal", StringComparison.OrdinalIgnoreCase)).Sum(d => d.Sayi) ?? 0;
        var sirali = v.PoliklinikYogunluk.OrderByDescending(p => p.RandevuSayisi).ToList();
        var toplam = sirali.Sum(p => p.RandevuSayisi);
        if (sirali.Count > 0 && toplam > 0)
        {
            s.AppendLine($"• En yoğun poliklinik {sirali[0].Poliklinik}: {sirali[0].RandevuSayisi} randevu (tümünün %{sirali[0].RandevuSayisi * 100.0 / toplam:0}).");
            if (sirali.Count > 1) s.AppendLine($"• En sakin poliklinik {sirali[^1].Poliklinik}: {sirali[^1].RandevuSayisi} randevu.");
        }
        var gelmeme = v.GelmemeOrani.Where(g => g.Gelen + g.Gelmeyen >= 5).OrderByDescending(g => g.GelmemeYuzdesi).FirstOrDefault();
        if (gelmeme != null) s.AppendLine($"• Gelmeme oranı en yüksek: {gelmeme.Poliklinik} (%{gelmeme.GelmemeYuzdesi:0}). Genel oran %{v.Ozet.GelmemeYuzdesi:0.0}.");
        if (toplamRandevu > 0 && iptal > 0)
            s.AppendLine($"• Randevuların %{iptal * 100.0 / toplamRandevu:0}'i iptal edildi ({iptal} / {toplamRandevu}).");
        var gunler = v.GunlukRandevu.OrderBy(g => g.Tarih).ToList();
        if (gunler.Count >= 4)
        {
            int yari = gunler.Count / 2;
            double ilk = gunler.Take(yari).Average(g => g.RandevuSayisi), ikinci = gunler.Skip(yari).Average(g => g.RandevuSayisi);
            var degisim = ilk == 0 ? 0 : (ikinci - ilk) * 100 / ilk;
            s.AppendLine($"• Dönemin ikinci yarısında günlük ortalama {ikinci:0.0} randevu; ilk yarıya göre %{Math.Abs(degisim):0} {(degisim >= 0 ? "artış" : "azalış")}.");
            var tepe = gunler.MaxBy(g => g.RandevuSayisi)!;
            s.AppendLine($"• En yoğun gün {tepe.Tarih:dd.MM.yyyy} ({tepe.RandevuSayisi} randevu).");
        }
        if (gelmeme != null && gelmeme.GelmemeYuzdesi >= 15)
            s.AppendLine($"• Öneri: {gelmeme.Poliklinik} randevularına bir gün önce SMS hatırlatması gönderin.");
        else if (sirali.Count > 0 && toplam > 0)
            s.AppendLine($"• Öneri: {sirali[0].Poliklinik} için çalışma saatlerini veya doktor sayısını gözden geçirin.");
        return s.Length == 0 ? "• Seçilen dönemde yorumlanacak veri yok." : s.ToString().TrimEnd();
    }

    // ===================================================== YÖNETİCİ: duyuru taslağı

    public DuyuruTaslagi DuyuruYaz(string konu, string hedef, string onem)
    {
        konu = (konu ?? "").Trim();
        if (konu.Length < 3) return new DuyuruTaslagi("", "", false, "Önce duyurunun konusunu birkaç kelimeyle yazın.");

        var istem = $$"""
            Bir kliniğin yönetim paneli için duyuru yaz. Hedef kitle: {{hedef}}. Önem: {{onem}}.
            Konu / notlar: "{{konu.Replace("\"", "'")}}"
            Türkçe, nazik ve net yaz. Başlık en fazla 8 kelime; metin 2-4 cümle, en fazla 60 kelime. Tarih veya saat
            uydurma; konuda verilmemişse yazma. Yalnızca şu JSON'u döndür: {"baslik":"...","metin":"..."}
            """;
        var y = Dene(istem, true, out var neden);
        if (y != null)
        {
            var kok = JsonOku(y);
            var b = kok?["baslik"]?.ToString().Trim();
            var m = kok?["metin"]?.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(b) && !string.IsNullOrWhiteSpace(m)) return new DuyuruTaslagi(Kisalt(b, 100)!, m!, true);
            neden = "yanıt okunamadı";
        }

        var baslik = Tr.TextInfo.ToTitleCase(Kisalt(konu.TrimEnd('.', '!'), 60)!.ToLower(Tr));
        var hitap = hedef switch { "Hastalar" => "Değerli hastalarımız", "Doktorlar" => "Değerli hekimlerimiz", "Asistanlar" => "Sevgili asistanlarımız", "Yöneticiler" => "Değerli yöneticilerimiz", _ => "Değerli kullanıcılarımız" };
        var son = onem switch { "Acil" => "Lütfen bu duyuruyu dikkate alın.", "Önemli" => "Bilginize önemle sunarız.", _ => "Bilginize sunarız." };
        var ilkHarf = konu.Length > 1 ? char.ToUpper(konu[0], Tr) + konu[1..] : konu.ToUpper(Tr);
        return new DuyuruTaslagi(baslik, $"{hitap},\n{ilkHarf.TrimEnd('.')}.\n{son}", false, YedekNotu(neden));
    }

    // ===================================================== YÖNETİCİ: semptom eşleme önerisi

    /// <summary>Kural tabanlı yedek için: ifade kökü → poliklinik adında geçen parça.</summary>
    private static readonly (string[] Kokler, string Poliklinik)[] Sozluk =
    {
        (new[] { "göğüs ağr", "çarpıntı", "tansiyon", "kalp", "nabız" }, "Kardiyoloji"),
        (new[] { "baş ağr", "migren", "uyuşma", "titreme", "nöbet", "bayılma", "unutkan", "baş dön" }, "Nöroloji"),
        (new[] { "eklem", "diz", "bel", "boyun", "kırık", "burkul", "omuz", "kas ağr", "sırt" }, "Ortopedi"),
        (new[] { "kulak", "boğaz", "burun", "bademcik", "ses kıs", "sinüz", "işitme", "çınlama" }, "Kulak Burun"),
        (new[] { "cilt", "kaşıntı", "döküntü", "sivilce", "leke", "saç dök", "tırnak", "egzama", "kurdeşen" }, "Dermatoloji"),
        (new[] { "göz", "görme", "bulanık", "kızarık göz", "çapak", "gözlük" }, "Göz"),
        (new[] { "öksürük", "nefes", "balgam", "hırıltı", "astım", "akciğer" }, "Göğüs"),
        (new[] { "ateş", "halsiz", "yorgun", "mide", "ishal", "kusma", "bulantı", "şeker", "idrar", "kilo", "karın" }, "Dahiliye"),
    };

    public SemptomOnerisi SemptomEsle(string semptom, IReadOnlyList<string> poliklinikler)
    {
        semptom = (semptom ?? "").Trim();
        if (semptom.Length < 2) return new SemptomOnerisi(new(), new(), false, "Önce semptom adını yazın.");

        var istem = $$"""
            Bir hastane randevu sisteminin triyaj tablosuna yeni semptom ekleniyor: "{{semptom.Replace("\"", "'")}}".
            1) Hastaların bu semptomu anlatırken kullanabileceği 4-8 Türkçe anahtar kelime/ifade öner (küçük harf, kısa).
            2) Aşağıdaki polikliniklerden bu semptomla ilgili olanları 1-10 arası ağırlıkla seç (10 = en ilgili; en fazla 3).
            Poliklinikler (SADECE bu adları aynen kullan): {{string.Join(", ", poliklinikler)}}
            Yalnızca şu JSON'u döndür: {"kelimeler":["..."],"poliklinikler":[{"ad":"...","agirlik":8}]}
            """;
        var y = Dene(istem, true, out var neden);
        if (y != null)
        {
            var s = SemptomAyristir(y, poliklinikler);
            if (s != null && s.Poliklinikler.Count > 0) return s;
            neden = "yanıt poliklinik listesiyle eşleşmedi";
        }
        return SemptomYedek(semptom, poliklinikler, YedekNotu(neden));
    }

    internal static SemptomOnerisi? SemptomAyristir(string json, IReadOnlyList<string> poliklinikler)
    {
        var kok = JsonOku(json);
        if (kok == null) return null;
        var kel = (kok["kelimeler"]?.AsArray() ?? new JsonArray())
            .Select(n => n?.ToString().Trim().ToLower(Tr) ?? "")
            .Where(k => k.Length is > 1 and <= 100).Distinct().Take(10).ToList();
        var pol = new List<(string, byte)>();
        foreach (var n in kok["poliklinikler"]?.AsArray() ?? new JsonArray())
        {
            var ad = n?["ad"]?.ToString().Trim() ?? "";
            var e = poliklinikler.FirstOrDefault(p => string.Compare(p, ad, Tr, CompareOptions.IgnoreCase) == 0);
            if (e == null || pol.Any(x => x.Item1 == e)) continue;
            int.TryParse(n?["agirlik"]?.ToString(), out var a);
            pol.Add((e, (byte)Math.Clamp(a, 1, 10)));
        }
        return new SemptomOnerisi(kel, pol.OrderByDescending(p => p.Item2).Take(3).ToList(), true);
    }

    internal static SemptomOnerisi SemptomYedek(string semptom, IReadOnlyList<string> poliklinikler, string? not)
    {
        var s = semptom.ToLower(Tr);
        var pol = new List<(string, byte)>();
        foreach (var (kokler, parca) in Sozluk)
        {
            var isabet = kokler.Count(k => s.Contains(k) || (k.Length >= 4 && k.Contains(s)));
            if (isabet == 0) continue;
            var ad = poliklinikler.FirstOrDefault(p => p.Contains(parca, StringComparison.CurrentCultureIgnoreCase));
            if (ad != null && pol.All(x => x.Item1 != ad)) pol.Add((ad, (byte)(pol.Count == 0 ? 9 : 6)));
        }
        var kel = new List<string> { s };
        kel.AddRange(Kelimeler(semptom).Select(w => w.ToLower(Tr)).Where(w => w != s));
        var aciklama = pol.Count == 0 ? (not == null ? "" : not + " ") + "Eşleşen poliklinik bulunamadı; elle seçin." : not;
        return new SemptomOnerisi(kel.Distinct().ToList(), pol.Take(3).ToList(), false, aciklama);
    }

    // ===================================================== yardımcılar

    private static string? Kisalt(string? s, int n) =>
        string.IsNullOrWhiteSpace(s) ? s : (s = s.Replace("\r", " ").Replace("\n", " ").Trim()).Length <= n ? s : s[..n] + "…";

    private static string GecenSure(int gun) => gun switch
    {
        <= 0 => "bugün",
        1 => "dün",
        < 30 => $"{gun} gün önce",
        < 365 => $"{gun / 30} ay önce",
        _ => $"{gun / 365} yıl önce"
    };

    private static List<AdSayiDto> TaniSayilari(IEnumerable<HastaGecmisDto> g) => g
        .SelectMany(x => (x.Tanilar ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .GroupBy(x => x, StringComparer.Create(Tr, true))
        .Select(x => new AdSayiDto { Ad = x.Key, Sayi = x.Count() })
        .OrderByDescending(x => x.Sayi).ToList();

    private static readonly HashSet<string> Dolgu = new(StringComparer.Create(Tr, true))
    { "tanımlanmamış", "akut", "kronik", "hastalığı", "hastalıkları", "sendromu", "primer", "esansiyel", "komplikasyonsuz", "ağrısı", "ağrı", "tipi", "ve", "ile", "var", "yok", "olan" };

    /// <summary>Bir ifadedeki anlamlı (en az enAz harfli, dolgu olmayan) kelimeler.</summary>
    private static IEnumerable<string> Kelimeler(string s, int enAz = 4) => s
        .Split(new[] { ' ', ',', '(', ')', '-', '/', '.', ';', ':', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)
        .Where(w => w.Length >= enAz && !Dolgu.Contains(w));

    /// <summary>Türkçe çekim eklerine karşı basit kök: ilk 5 harf (kısa kelimelerde tamamı).</summary>
    private static string Kok(string w)
    {
        w = w.ToLower(Tr);
        return w.Length <= 5 ? w : w[..5];
    }

    private static JsonNode? JsonOku(string s)
    {
        s = s.Trim();
        if (s.StartsWith("```"))
        {
            int ilk = s.IndexOf('\n'), son = s.LastIndexOf("```", StringComparison.Ordinal);
            if (ilk > 0 && son > ilk) s = s[(ilk + 1)..son];
        }
        try { return JsonNode.Parse(s.Trim()); }
        catch (JsonException) { return null; }
    }
}
