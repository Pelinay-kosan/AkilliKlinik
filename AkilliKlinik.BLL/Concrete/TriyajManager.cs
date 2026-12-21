using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Dtos;

namespace AkilliKlinik.BLL.Concrete;

/// <summary>
/// Akıllı şikayet yönlendirme. Asıl puanlama sp_TriyajOner'da (semptom anahtar kelimeleri × poliklinik ağırlıkları);
/// bu sınıf girdiyi doğrular, hiç eşleşme yoksa varsayılan olarak Dahiliye'yi önerir ve her polikliniğe doktorlarını ekler.
/// </summary>
public class TriyajManager : ManagerTemel, ITriyajService
{
    public const string VarsayilanPoliklinik = "Dahiliye";

    private readonly ITriyajRepository _triyaj;
    private readonly IDoktorRepository _doktorlar;
    private readonly IPoliklinikRepository _poliklinikler;
    private readonly IYapayZeka? _yz;

    public TriyajManager() : this(new TriyajRepository(), new DoktorRepository(), new PoliklinikRepository(), new GeminiIstemcisi()) { }

    public TriyajManager(ITriyajRepository triyaj, IDoktorRepository doktorlar, IPoliklinikRepository poliklinikler, IYapayZeka? yapayZeka = null)
    {
        _triyaj = triyaj;
        _doktorlar = doktorlar;
        _poliklinikler = poliklinikler;
        _yz = yapayZeka;
    }

    /// <summary>
    /// Yapay zekâ anahtarı girilmişse şikâyet anlamına göre değerlendirilir (Gemini); anahtar yoksa, internet yoksa
    /// veya yanıt kullanılamazsa sessizce anahtar kelime eşleştirmesine (sp_TriyajOner) dönülür.
    /// </summary>
    private (List<TriyajSonucDto> Oneriler, string Mesaj)? YapayZekaIleOner(string sikayet, out string? yedekNedeni)
    {
        yedekNedeni = null;
        if (_yz is not { Hazir: true }) return null;
        try
        {
            var aktifler = _poliklinikler.Listele();
            var yanit = YapayZekaIslemleri.TriyajAyristir(
                _yz.Uret(YapayZekaIslemleri.TriyajIstemi(sikayet, aktifler.Select(p => p.Ad)), jsonYanit: true),
                aktifler.Select(p => p.Ad));
            if (yanit == null) { yedekNedeni = "yapay zekâ yanıtı kullanılamadı"; return null; }

            var oneriler = yanit.Oneriler.Select(o => new TriyajSonucDto
            {
                PoliklinikId = aktifler.First(p => p.Ad == o.Poliklinik).PoliklinikId,
                Poliklinik = o.Poliklinik,
                UyumYuzdesi = o.Uyum,
                EslesenSemptomlar = o.Gerekce,
                YapayZeka = true
            }).ToList();

            var mesaj = $"✨ Yapay zekâ değerlendirmesi: en uygun poliklinik {oneriler[0].Poliklinik} (%{oneriler[0].UyumYuzdesi:0} uyum). {yanit.Oneriler[0].Gerekce}";
            if (yanit.Acil)
            {
                oneriler.ForEach(o => o.AcilUyari = true);
                mesaj = "⚠ Belirtileriniz acil bir durumu gösterebilir" + (string.IsNullOrWhiteSpace(yanit.AcilNedeni) ? "" : $" ({yanit.AcilNedeni.TrimEnd('.')})") +
                        ". Randevu beklemeden en yakın acil servise başvurun veya 112'yi arayın.\n" + mesaj;
            }
            return (oneriler, mesaj);
        }
        catch (YapayZekaHatasi ex)
        {
            yedekNedeni = ex.Message;
            return null;
        }
    }

    public IslemSonucu<List<TriyajSonucDto>> Oner(string sikayet) => Calistir(() =>
    {
        sikayet = (sikayet ?? "").Trim();
        if (sikayet.Length < 5)
            return IslemSonucu<List<TriyajSonucDto>>.Hata("Lütfen şikayetinizi birkaç kelimeyle anlatın (ör. \"iki gündür başım ağrıyor\").");
        if (sikayet.Length > 1000) sikayet = sikayet[..1000];

        var yz = YapayZekaIleOner(sikayet, out var yedekNedeni);
        List<TriyajSonucDto> oneriler;
        string mesaj;

        if (yz != null)
        {
            (oneriler, mesaj) = yz.Value;
        }
        else if ((oneriler = _triyaj.Oner(sikayet)).Count == 0)
        {
            var dahiliye = _poliklinikler.GetirAdIle(VarsayilanPoliklinik);
            if (dahiliye != null)
                oneriler.Add(new TriyajSonucDto
                {
                    PoliklinikId = dahiliye.PoliklinikId,
                    Poliklinik = dahiliye.Ad,
                    UyumYuzdesi = 0,
                    VarsayilanOneri = true
                });
            mesaj = "Şikayetinizle eşleşen bir belirti bulunamadı. Genel değerlendirme için Dahiliye öneriliyor; isterseniz polikliniği kendiniz seçebilirsiniz.";
        }
        else
        {
            mesaj = $"Şikayetinize göre en uygun poliklinik: {oneriler[0].Poliklinik} (%{oneriler[0].UyumYuzdesi:0} uyum).";
        }

        if (yedekNedeni != null) mesaj += $"\n(Yapay zekâ kullanılamadı: {yedekNedeni} Anahtar kelime eşleştirmesi kullanıldı.)";

        foreach (var oneri in oneriler)
            oneri.Doktorlar = _doktorlar.Listele(oneri.PoliklinikId);

        return IslemSonucu<List<TriyajSonucDto>>.Tamam(oneriler, mesaj);
    });
}
