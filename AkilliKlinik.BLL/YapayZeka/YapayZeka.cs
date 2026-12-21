using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AkilliKlinik.BLL.YapayZeka;

/// <summary>Metin üreten bir yapay zekâ servisi. Gerçekte Gemini; testlerde sahte bir uygulama kullanılır.</summary>
public interface IYapayZeka
{
    /// <summary>Anahtar girilmiş ve kullanıma hazır mı?</summary>
    bool Hazir { get; }

    /// <summary>İstemi gönderir, modelin metin yanıtını döner. jsonYanit=true ise model yalnızca JSON üretmeye zorlanır.</summary>
    string Uret(string istem, bool jsonYanit = false);
}

/// <summary>
/// Yapay zekâ ayarları: Google AI Studio API anahtarı ve model adı.
/// Kodda anahtar YOKTUR; kullanıcı Yönetici › Sistem ekranından girer ve %AppData%\AkilliKlinik\yapayzeka.json dosyasına
/// (yalnızca o Windows kullanıcısının erişebildiği klasör) kaydedilir. GEMINI_API_KEY ortam değişkeni de kabul edilir.
/// </summary>
public class YapayZekaAyarlari
{
    /// <summary>
    /// Google'ın "her zaman güncel Flash" takma adı: Google modelleri emekliye ayırdıkça otomatik olarak yenisine yönlenir.
    /// Bu ad da bulunamazsa istemci hesabınızda açık olan modelleri listeleyip en uygun Flash modelini kendisi seçer.
    /// </summary>
    public const string VarsayilanModel = "gemini-flash-latest";

    /// <summary>Eski sürümlerin varsayılanı; kayıtlı ayarda görülürse yeni varsayılana çevrilir.</summary>
    private static readonly string[] EskiVarsayilanlar = { "gemini-2.5-flash", "gemini-2.0-flash", "gemini-1.5-flash" };

    public string? ApiAnahtari { get; set; }
    public string Model { get; set; } = VarsayilanModel;
    public bool Etkin { get; set; } = true;

    /// <summary>Dosyadan yüklenen ayarda true: otomatik seçilen yeni model dosyaya da yazılır.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool DosyadanYuklendi { get; private set; }

    public static string Dosya => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AkilliKlinik", "yapayzeka.json");

    public static YapayZekaAyarlari Yukle()
    {
        var a = new YapayZekaAyarlari();
        a.DosyadanYuklendi = true;
        try
        {
            if (File.Exists(Dosya))
                a = JsonSerializer.Deserialize<YapayZekaAyarlari>(File.ReadAllText(Dosya)) ?? a;
            a.DosyadanYuklendi = true;
        }
        catch { /* bozuk dosya: varsayılanlar */ }
        if (string.IsNullOrWhiteSpace(a.ApiAnahtari))
            a.ApiAnahtari = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (string.IsNullOrWhiteSpace(a.Model) || EskiVarsayilanlar.Contains(a.Model.Trim())) a.Model = VarsayilanModel;
        return a;
    }

    public void Kaydet()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Dosya)!);
        File.WriteAllText(Dosya, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}

/// <summary>
/// Google Gemini API istemcisi (generateContent REST uç noktası). Ağ hatası, zaman aşımı veya kota aşımında
/// YapayZekaHatasi fırlatır; çağıran taraf bu durumda yapay zekâsız yönteme (ör. anahtar kelime triyajı) döner.
/// </summary>
public class GeminiIstemcisi : IYapayZeka
{
    private const string Uc = "https://generativelanguage.googleapis.com/v1beta/models/";

    /// <summary>Asıl model yoğunluk (503), kota (429) veya zaman aşımı yüzünden yanıt vermezse bir kez denenen hafif model.</summary>
    public const string YedekModel = "gemini-flash-lite-latest";
    private readonly YapayZekaAyarlari _ayar;
    private readonly HttpClient _http;

    public GeminiIstemcisi() : this(YapayZekaAyarlari.Yukle()) { }

    public GeminiIstemcisi(YapayZekaAyarlari ayar, HttpMessageHandler? isleyici = null)
    {
        _ayar = ayar;
        _http = isleyici == null ? new HttpClient() : new HttpClient(isleyici);
        _http.Timeout = TimeSpan.FromSeconds(12);
    }

    public bool Hazir => _ayar.Etkin && !string.IsNullOrWhiteSpace(_ayar.ApiAnahtari);

    /// <summary>Son çağrıda kullanılan model (otomatik seçim yapıldıysa yeni model adı).</summary>
    public string KullanilanModel => _ayar.Model;

    public string Uret(string istem, bool jsonYanit = false)
    {
        if (!Hazir) throw new YapayZekaHatasi("Yapay zekâ anahtarı girilmemiş.");
        try
        {
            return Gonder(_ayar.Model, istem, jsonYanit);
        }
        catch (GeciciHata) when (_ayar.Model != YedekModel)
        {
            // Google'ın sunucusu geçici olarak yoğun: hafif modelle bir kez daha dene (kayıtlı ayar değişmez)
            try { return Gonder(YedekModel, istem, jsonYanit); }
            catch (GeciciHata ex) { throw new YapayZekaHatasi(ex.Message); }
            catch (ModelBulunamadi) { throw new YapayZekaHatasi("Google'ın yapay zekâ sunucusu şu an çok yoğun; biraz sonra tekrar deneyin."); }
        }
        catch (GeciciHata ex)
        {
            throw new YapayZekaHatasi(ex.Message);
        }
        catch (ModelBulunamadi)
        {
            // Model emekliye ayrılmış olabilir: hesapta açık modellerden en uygun Flash modelini bul, kaydet, tekrar dene
            var yeni = EnUygunModel(Modeller());
            if (yeni == null || yeni == _ayar.Model)
                throw new YapayZekaHatasi($"\"{_ayar.Model}\" modeli bulunamadı ve kullanılabilir başka bir Gemini modeli de bulunamadı.");
            _ayar.Model = yeni;
            if (_ayar.DosyadanYuklendi) try { _ayar.Kaydet(); } catch { /* kaydedilemese de bu oturumda yeni model kullanılır */ }
            return Gonder(yeni, istem, jsonYanit);
        }
    }

    private string Gonder(string model, string istem, bool jsonYanit)
    {
        var govde = new JsonObject
        {
            ["contents"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = new JsonArray(new JsonObject { ["text"] = istem })
            }),
            ["generationConfig"] = new JsonObject
            {
                ["temperature"] = 0.2,
                ["responseMimeType"] = jsonYanit ? "application/json" : "text/plain"
            }
        };

        using var istek = new HttpRequestMessage(HttpMethod.Post, $"{Uc}{Uri.EscapeDataString(model)}:generateContent")
        {
            Content = new StringContent(govde.ToJsonString(), Encoding.UTF8, "application/json")
        };
        var metin = Calistir(istek, model);

        try
        {
            var kok = JsonNode.Parse(metin);
            var parcalar = kok?["candidates"]?[0]?["content"]?["parts"]?.AsArray();
            var sonuc = string.Concat(parcalar?.Select(p => p?["text"]?.GetValue<string>() ?? "") ?? Array.Empty<string>()).Trim();
            if (sonuc.Length == 0) throw new YapayZekaHatasi("Yapay zekâ boş yanıt döndü.");
            return sonuc;
        }
        catch (JsonException ex)
        {
            throw new YapayZekaHatasi("Yapay zekâ yanıtı okunamadı.", ex);
        }
    }

    /// <summary>Anahtarın erişebildiği, metin üretebilen (generateContent) Gemini modellerinin adları.</summary>
    public List<string> Modeller()
    {
        if (string.IsNullOrWhiteSpace(_ayar.ApiAnahtari)) throw new YapayZekaHatasi("Yapay zekâ anahtarı girilmemiş.");
        using var istek = new HttpRequestMessage(HttpMethod.Get, Uc.TrimEnd('/') + "?pageSize=1000");
        var metin = Calistir(istek, null);
        try
        {
            var liste = JsonNode.Parse(metin)?["models"]?.AsArray() ?? new JsonArray();
            return liste
                .Where(m => m?["supportedGenerationMethods"]?.AsArray().Any(x => x?.GetValue<string>() == "generateContent") == true)
                .Select(m => (m?["name"]?.GetValue<string>() ?? "").Replace("models/", ""))
                .Where(ad => ad.StartsWith("gemini", StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            throw new YapayZekaHatasi("Model listesi okunamadı.", ex);
        }
    }

    /// <summary>
    /// Listeden en uygun modeli seçer: "flash" içeren, "lite/preview/exp/image/tts/live/audio" olmayan, sürüm numarası en yüksek model.
    /// Böyle bir model yoksa herhangi bir flash, o da yoksa listedeki ilk model.
    /// </summary>
    public static string? EnUygunModel(IEnumerable<string> modeller)
    {
        var liste = modeller.ToList();
        if (liste.Count == 0) return null;
        string[] istenmeyen = { "lite", "preview", "exp", "image", "tts", "live", "audio", "embedding", "thinking", "8b" };
        static double Surum(string ad)
        {
            var m = System.Text.RegularExpressions.Regex.Match(ad, @"(\d+(?:\.\d+)?)");
            return m.Success && double.TryParse(m.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
        }
        var flash = liste.Where(a => a.Contains("flash", StringComparison.OrdinalIgnoreCase)).ToList();
        if (flash.Contains("gemini-flash-latest")) return "gemini-flash-latest";
        var temiz = flash.Where(a => !istenmeyen.Any(i => a.Contains(i, StringComparison.OrdinalIgnoreCase))).ToList();
        return (temiz.Count > 0 ? temiz : flash.Count > 0 ? flash : liste)
            .OrderByDescending(Surum).ThenBy(a => a.Length).First();
    }

    private string Calistir(HttpRequestMessage istek, string? model)
    {
        istek.Headers.Add("x-goog-api-key", _ayar.ApiAnahtari);
        HttpResponseMessage yanit;
        try
        {
            yanit = _http.SendAsync(istek).GetAwaiter().GetResult();
        }
        catch (TaskCanceledException) when (model != null)
        {
            throw new GeciciHata("Yapay zekâ servisi zamanında yanıt vermedi (Google tarafı yoğun olabilir).");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new YapayZekaHatasi("Yapay zekâ servisine ulaşılamadı (internet bağlantısını kontrol edin).", ex);
        }

        var metin = yanit.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (yanit.IsSuccessStatusCode) return metin;
        int kod = (int)yanit.StatusCode;
        if (kod == 404 && model != null) throw new ModelBulunamadi(model);
        if (model != null && kod is 503 or 500 or 429)
            throw new GeciciHata(kod == 429
                ? "Ücretsiz kullanım sınırı doldu; biraz sonra tekrar deneyin."
                : "Google'ın yapay zekâ sunucusu şu an çok yoğun; biraz sonra tekrar deneyin.");
        // Bazı emekli modeller 404 yerine 400 "not found / not supported" döner
        if (kod == 400 && model != null && (metin.Contains("not found", StringComparison.OrdinalIgnoreCase) || metin.Contains("is not supported", StringComparison.OrdinalIgnoreCase)))
            throw new ModelBulunamadi(model);
        var neden = kod switch
        {
            400 or 403 => "API anahtarı geçersiz ya da bu model için yetki yok.",
            404 => "Servis adresi bulunamadı.",
            429 => "Ücretsiz kullanım sınırı doldu; biraz sonra tekrar deneyin.",
            _ => $"Servis hata döndü ({kod})."
        };
        throw new YapayZekaHatasi(neden);
    }

    /// <summary>Yoğunluk, kota veya zaman aşımı: başka modelle denemeye değer.</summary>
    private sealed class GeciciHata : Exception
    {
        public GeciciHata(string mesaj) : base(mesaj) { }
    }

    private sealed class ModelBulunamadi : Exception
    {
        public ModelBulunamadi(string model) : base(model) { }
    }
}

public class YapayZekaHatasi : Exception
{
    public YapayZekaHatasi(string mesaj, Exception? ic = null) : base(mesaj, ic) { }
}
