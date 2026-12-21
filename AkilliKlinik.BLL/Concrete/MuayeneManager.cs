using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Concrete;

public class MuayeneManager : ManagerTemel, IMuayeneService
{
    private readonly IMuayeneRepository _muayeneler;
    private readonly IRandevuRepository _randevular;
    private readonly IHastaRepository _hastalar;
    private readonly ILogRepository _log;

    public MuayeneManager() : this(new MuayeneRepository(), new RandevuRepository(), new HastaRepository(), new LogRepository()) { }

    public MuayeneManager(IMuayeneRepository muayeneler, IRandevuRepository randevular, IHastaRepository hastalar, ILogRepository log)
    {
        _muayeneler = muayeneler;
        _randevular = randevular;
        _hastalar = hastalar;
        _log = log;
    }

    public List<Tani> Tanilar() => _muayeneler.Tanilar();
    public List<Ilac> Ilaclar() => _muayeneler.Ilaclar();

    public IslemSonucu<MuayeneEkranVerisi> EkranVerisi(int randevuId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        var randevu = _randevular.GetirDetay(randevuId);
        if (randevu == null) return IslemSonucu<MuayeneEkranVerisi>.Hata("Randevu bulunamadı.");
        if (randevu.DoktorId != Oturum.DoktorId) return IslemSonucu<MuayeneEkranVerisi>.Hata("Bu randevu size ait değil.");
        if (randevu.DurumId == RandevuDurum.IptalEdildi) return IslemSonucu<MuayeneEkranVerisi>.Hata("İptal edilmiş randevu için muayene açılamaz.");

        var saglik = _hastalar.SaglikBilgileri(randevu.HastaId);
        var mevcut = _muayeneler.GetirRandevuIdIle(randevuId);
        var veri = new MuayeneEkranVerisi
        {
            Randevu = randevu,
            Hasta = _hastalar.GetirListeDto(randevu.HastaId)!,
            KronikHastaliklar = saglik.Where(s => s.Tur == nameof(SaglikBilgiTuru.Kronik)).ToList(),
            Alerjiler = saglik.Where(s => s.Tur == nameof(SaglikBilgiTuru.Alerji)).ToList(),
            Gecmis = _muayeneler.HastaGecmisi(randevu.HastaId),
            MevcutMuayene = mevcut,
            MevcutTanilar = mevcut == null ? new() : _muayeneler.MuayeneTanilari(mevcut.MuayeneId),
            MevcutRecete = mevcut == null ? new() : _muayeneler.ReceteSatirlari(mevcut.MuayeneId)
        };
        return IslemSonucu<MuayeneEkranVerisi>.Tamam(veri);
    });

    /// <summary>Muayene ekranındaki "Yapay zekâ ile özetle" düğmesi: girilen notlardan madde madde kısa klinik özet.</summary>
    public IslemSonucu<string> YapayZekaOzeti(MuayeneKayitDto k, IEnumerable<string> tanilar, IEnumerable<string> ilaclar, IYapayZeka? yz = null) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        yz ??= new GeminiIstemcisi();
        if (!yz.Hazir)
            return IslemSonucu<string>.Hata("Yapay zekâ anahtarı girilmemiş. Yönetici › Sistem › Yapay zekâ ayarı ekranından Gemini anahtarını girin.");
        var toplam = (k.Sikayet?.Length ?? 0) + (k.Bulgular?.Length ?? 0) + (k.Notlar?.Length ?? 0);
        if (toplam < 15)
            return IslemSonucu<string>.Hata("Özetlenecek kadar bilgi yok. Önce şikâyet, bulgu veya notları doldurun.");
        try
        {
            var ozet = yz.Uret(YapayZekaIslemleri.OzetIstemi(k.Sikayet, k.Bulgular, k.Notlar, tanilar, ilaclar));
            return IslemSonucu<string>.Tamam(ozet, "Özet hazır. Kontrol edip notlara ekleyebilirsiniz.");
        }
        catch (YapayZekaHatasi ex)
        {
            return IslemSonucu<string>.Hata(ex.Message);
        }
    });

    public IslemSonucu<int> Kaydet(MuayeneKayitDto k) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        var randevu = _randevular.GetirIdIle(k.RandevuId);
        if (randevu == null) return IslemSonucu<int>.Hata("Randevu bulunamadı.");
        if (randevu.DoktorId != Oturum.DoktorId) return IslemSonucu<int>.Hata("Bu randevu size ait değil.");
        if (randevu.DurumId == RandevuDurum.IptalEdildi) return IslemSonucu<int>.Hata("İptal edilmiş randevu için muayene kaydedilemez.");
        if (randevu.BaslangicZamani.Date > DateTime.Today) return IslemSonucu<int>.Hata("İleri tarihli bir randevu için muayene kaydedilemez.");
        if (k.TaniIdleri.Count == 0) return IslemSonucu<int>.Hata("En az bir tanı seçmelisiniz.");
        if (k.AnaTaniId != null && !k.TaniIdleri.Contains(k.AnaTaniId.Value)) k.AnaTaniId = k.TaniIdleri[0];
        k.AnaTaniId ??= k.TaniIdleri[0];

        foreach (var s in k.ReceteSatirlari)
        {
            if (s.IlacId <= 0) return IslemSonucu<int>.Hata("Reçetedeki her satır için ilaç seçin.");
            if (string.IsNullOrWhiteSpace(s.Doz) || string.IsNullOrWhiteSpace(s.KullanimSekli))
                return IslemSonucu<int>.Hata($"{s.IlacAdi} için doz ve kullanım şekli girin.");
            if (s.Adet == 0) return IslemSonucu<int>.Hata($"{s.IlacAdi} için kutu adedi en az 1 olmalıdır.");
        }

        // Reçete numarası: RX-YYYYAAGG-SIRA
        string? receteNo = k.ReceteSatirlari.Count == 0
            ? null
            : $"RX-{DateTime.Today:yyyyMMdd}-{_muayeneler.BugunkuReceteSayisi() + 1:0000}";

        var muayeneId = _muayeneler.Kaydet(k, receteNo);
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "MuayeneKaydet", $"RandevuId={k.RandevuId}, MuayeneId={muayeneId}");
        return IslemSonucu<int>.Tamam(muayeneId, "Muayene kaydedildi, randevu 'Tamamlandı' olarak işaretlendi.");
    });

    public IslemSonucu<MuayeneOzetiDto> Ozet(int muayeneId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor, Rol.Yonetici);
        var ozet = _muayeneler.Ozet(muayeneId);
        return ozet == null ? IslemSonucu<MuayeneOzetiDto>.Hata("Muayene bulunamadı.") : IslemSonucu<MuayeneOzetiDto>.Tamam(ozet);
    });
}
