using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AkilliKlinik.BLL.YapayZeka;

/// <summary>Uygulamanın yapay zekâdan istediği iki iş: anlamsal triyaj ve muayene notu özeti. İstemler ve yanıt ayrıştırma burada.</summary>
public static class YapayZekaIslemleri
{
    public record TriyajOnerisi(string Poliklinik, int Uyum, string Gerekce);
    public record TriyajYaniti(List<TriyajOnerisi> Oneriler, bool Acil, string? AcilNedeni);

    public static string TriyajIstemi(string sikayet, IEnumerable<string> poliklinikler) => $$"""
        Sen bir hastanenin randevu sistemindeki triyaj asistanısın. Teşhis koymazsın; yalnızca hastanın hangi polikliniğe
        başvurması gerektiğini önerirsin.

        Mevcut poliklinikler (SADECE bu adları aynen kullan): {{string.Join(", ", poliklinikler)}}

        Hastanın şikâyeti: "{{sikayet.Replace("\"", "'")}}"

        Görev: En uygun 1 ila 3 polikliniği uygunluk sırasıyla öner. Her biri için 0-100 arası uyum puanı ve
        hastaya gösterilecek, Türkçe, en fazla 15 kelimelik kısa bir gerekçe yaz. Şikâyet acil müdahale gerektirebilecek
        bir durum gösteriyorsa (ör. ani ve şiddetli göğüs ağrısı, nefes darlığı, bilinç kaybı, felç belirtileri, ağır kanama)
        "acil": true yap ve nedenini tek cümleyle yaz.

        Yalnızca şu biçimde JSON döndür:
        {"oneriler":[{"poliklinik":"...","uyum":85,"gerekce":"..."}],"acil":false,"acilNedeni":null}
        """;

    /// <summary>Model yanıtını ayrıştırır; listede olmayan poliklinik adlarını atar. Kullanılabilir öneri yoksa null döner.</summary>
    public static TriyajYaniti? TriyajAyristir(string json, IEnumerable<string> poliklinikler)
    {
        var tr = new CultureInfo("tr-TR");
        var gecerli = poliklinikler.ToList();
        JsonNode? kok;
        try { kok = JsonNode.Parse(JsonTemizle(json)); }
        catch (JsonException) { return null; }
        if (kok == null) return null;

        var liste = new List<TriyajOnerisi>();
        foreach (var o in kok["oneriler"]?.AsArray() ?? new JsonArray())
        {
            var ad = o?["poliklinik"]?.ToString()?.Trim();
            if (string.IsNullOrEmpty(ad)) continue;
            var eslesen = gecerli.FirstOrDefault(p => string.Compare(p, ad, tr, CompareOptions.IgnoreCase) == 0);
            if (eslesen == null || liste.Any(x => x.Poliklinik == eslesen)) continue;
            int uyum = 0;
            int.TryParse(o?["uyum"]?.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out uyum);
            liste.Add(new TriyajOnerisi(eslesen, Math.Clamp(uyum, 0, 100), o?["gerekce"]?.ToString()?.Trim() ?? ""));
            if (liste.Count == 3) break;
        }
        if (liste.Count == 0) return null;

        bool acil = kok["acil"]?.GetValueKind() == JsonValueKind.True;
        var neden = kok["acilNedeni"]?.GetValueKind() == JsonValueKind.String ? kok["acilNedeni"]!.ToString() : null;
        return new TriyajYaniti(liste.OrderByDescending(x => x.Uyum).ToList(), acil, neden);
    }

    public static string OzetIstemi(string? sikayet, string? bulgular, string? notlar, IEnumerable<string> tanilar, IEnumerable<string> ilaclar) => $"""
        Aşağıdaki muayene kaydından doktor için kısa bir klinik özet çıkar. Türkçe yaz, en fazla 5 madde,
        her madde "• " ile başlasın. Bilgi uydurma; kayıtta olmayanı yazma. Son maddede varsa takip/kontrol önerisini belirt.

        Şikâyet: {sikayet}
        Bulgular: {bulgular}
        Doktor notları: {notlar}
        Tanılar: {string.Join("; ", tanilar)}
        Reçete: {string.Join("; ", ilaclar)}
        """;

    /// <summary>Bazı modeller JSON'u ```json ... ``` bloğu içinde döndürür; çevreyi temizler.</summary>
    private static string JsonTemizle(string s)
    {
        s = s.Trim();
        if (s.StartsWith("```"))
        {
            int ilk = s.IndexOf('\n');
            int son = s.LastIndexOf("```", StringComparison.Ordinal);
            if (ilk > 0 && son > ilk) s = s[(ilk + 1)..son];
        }
        return s.Trim();
    }
}
