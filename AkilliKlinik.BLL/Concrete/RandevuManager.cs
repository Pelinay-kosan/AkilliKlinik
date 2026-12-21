using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Concrete;

public class RandevuManager : ManagerTemel, IRandevuService
{
    /// <summary>Hastalar en fazla bu kadar gün sonrasına randevu alabilir.</summary>
    public const int EnFazlaIleriGun = 30;
    /// <summary>Randevuya bu süreden az kala hasta iptal edemez (yönetici edebilir).</summary>
    public static readonly TimeSpan IptalSiniri = TimeSpan.FromHours(2);

    /// <summary>Randevu iptal edilince bekleme listesindeki sıradaki hastaya haber verir. Testlerde değiştirilebilir.</summary>
    public static Func<int, string?> SlotBosaldiKancasi { get; set; } = id => new HastaHizmetManager().SlotBosaldi(id);

    private readonly IRandevuRepository _randevular;
    private readonly ILogRepository _log;

    public RandevuManager() : this(new RandevuRepository(), new LogRepository()) { }

    public RandevuManager(IRandevuRepository randevular, ILogRepository log)
    {
        _randevular = randevular;
        _log = log;
    }

    public IslemSonucu<List<MusaitSlotDto>> MusaitSlotlar(int doktorId, DateTime tarih) => Calistir(() =>
    {
        Oturum.YetkiGerekli();
        if (tarih.Date < DateTime.Today) return IslemSonucu<List<MusaitSlotDto>>.Hata("Geçmiş bir tarih seçilemez.");
        if (tarih.Date > DateTime.Today.AddDays(EnFazlaIleriGun))
            return IslemSonucu<List<MusaitSlotDto>>.Hata($"En fazla {EnFazlaIleriGun} gün sonrasına randevu alınabilir.");

        var slotlar = _randevular.MusaitSlotlar(doktorId, tarih);
        var mesaj = slotlar.Count == 0
            ? "Doktor bu gün çalışmıyor veya izinli."
            : $"{slotlar.Count(s => !s.Dolu)} boş saat var.";
        return IslemSonucu<List<MusaitSlotDto>>.Tamam(slotlar, mesaj);
    });

    public IslemSonucu<int> RandevuAl(int doktorId, DateTime baslangic, string? sikayet, int? onerilenPoliklinikId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Hasta);
        return Olustur(Oturum.HastaId!.Value, doktorId, baslangic, sikayet, onerilenPoliklinikId);
    });

    /// <summary>Sekreter telefonla arayan hasta için randevu açar.</summary>
    public IslemSonucu<int> RandevuAlHastaAdina(int hastaId, int doktorId, DateTime baslangic, string? sikayet) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        return Olustur(hastaId, doktorId, baslangic, sikayet, null);
    });

    private IslemSonucu<int> Olustur(int hastaId, int doktorId, DateTime baslangic, string? sikayet, int? onerilenPoliklinikId)
    {
        if (baslangic <= DateTime.Now) return IslemSonucu<int>.Hata("Geçmiş bir saate randevu alınamaz.");
        if (baslangic.Date > DateTime.Today.AddDays(EnFazlaIleriGun))
            return IslemSonucu<int>.Hata($"En fazla {EnFazlaIleriGun} gün sonrasına randevu alınabilir.");

        // Kurallar (çalışma saati, öğle arası, izin, çakışma) sp_RandevuOlustur içinde kilitli olarak kontrol edilir
        var id = _randevular.Olustur(hastaId, doktorId, baslangic, sikayet?.Trim(), onerilenPoliklinikId);
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "RandevuAl", $"RandevuId={id}");
        return IslemSonucu<int>.Tamam(id, $"Randevunuz {baslangic:dd MMMM yyyy dddd HH:mm} için oluşturuldu.");
    }

    public IslemSonucu<List<RandevuDetayDto>> Randevularim() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Hasta);
        var liste = _randevular.HastaRandevulari(Oturum.HastaId!.Value);
        try
        {
            var puanlar = new DAL.Concrete.HastaHizmetRepository().HastaPuanlari(Oturum.HastaId!.Value);
            foreach (var r in liste) if (puanlar.TryGetValue(r.RandevuId, out var p)) r.Puan = p;
        }
        catch (DAL.Infrastructure.VeriTabaniHatasi) { /* değerlendirme tablosu henüz yoksa puansız göster */ }
        return IslemSonucu<List<RandevuDetayDto>>.Tamam(liste);
    });

    public IslemSonucu<List<RandevuDetayDto>> DoktorTakvimi(DateTime baslangic, DateTime bitis, int? doktorId = null) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor, Rol.Yonetici);
        // Doktor yalnızca kendi takvimini görebilir
        var id = Oturum.Rol == Rol.Doktor ? Oturum.DoktorId!.Value : doktorId ?? 0;
        return IslemSonucu<List<RandevuDetayDto>>.Tamam(_randevular.DoktorRandevulari(id, baslangic, bitis));
    });

    public IslemSonucu<List<RandevuDetayDto>> Listele(DateTime baslangic, DateTime bitis, int? poliklinikId = null, RandevuDurum? durum = null) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        return IslemSonucu<List<RandevuDetayDto>>.Tamam(_randevular.Listele(baslangic, bitis, poliklinikId, durum));
    });

    public IslemSonucu Iptal(int randevuId, string neden) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Hasta, Rol.Yonetici);
        var r = _randevular.GetirIdIle(randevuId);
        if (r == null) return IslemSonucu.Hata("Randevu bulunamadı.");
        if (Oturum.Rol == Rol.Hasta && r.HastaId != Oturum.HastaId) return IslemSonucu.Hata("Bu randevu size ait değil.");
        if (r.DurumId is RandevuDurum.IptalEdildi or RandevuDurum.Tamamlandi or RandevuDurum.Gelmedi)
            return IslemSonucu.Hata("Bu randevu artık iptal edilemez.");
        if (Oturum.Rol == Rol.Hasta && r.BaslangicZamani - DateTime.Now < IptalSiniri)
            return IslemSonucu.Hata($"Randevuya {IptalSiniri.TotalHours:0} saatten az kaldığı için iptal edilemez. Lütfen kliniği arayın.");

        _randevular.DurumGuncelle(randevuId, RandevuDurum.IptalEdildi, string.IsNullOrWhiteSpace(neden) ? "Belirtilmedi" : neden.Trim());
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "RandevuIptal", $"RandevuId={randevuId}");
        var haberVerilen = SlotBosaldiKancasi(randevuId);
        return IslemSonucu.Tamam(haberVerilen == null ? "Randevu iptal edildi." : $"Randevu iptal edildi. Bekleme listesindeki {haberVerilen} adlı hastaya SMS ile haber verildi.");
    });

    public IslemSonucu DurumDegistir(int randevuId, RandevuDurum durum) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor, Rol.Yonetici);
        var r = _randevular.GetirIdIle(randevuId);
        if (r == null) return IslemSonucu.Hata("Randevu bulunamadı.");
        if (Oturum.Rol == Rol.Doktor && r.DoktorId != Oturum.DoktorId) return IslemSonucu.Hata("Bu randevu size ait değil.");
        if (durum == RandevuDurum.Gelmedi && r.BaslangicZamani > DateTime.Now)
            return IslemSonucu.Hata("Saati gelmemiş bir randevu 'Gelmedi' olarak işaretlenemez.");

        _randevular.DurumGuncelle(randevuId, durum);
        if (durum == RandevuDurum.IptalEdildi) SlotBosaldiKancasi(randevuId);
        return IslemSonucu.Tamam("Randevu durumu güncellendi.");
    });

    public IslemSonucu<int> GelmeyenleriIsaretle() => Calistir(() =>
    {
        var adet = _randevular.GelmeyenleriIsaretle();
        return IslemSonucu<int>.Tamam(adet, $"{adet} randevu 'Gelmedi' olarak işaretlendi.");
    });
}
