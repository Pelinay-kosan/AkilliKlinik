using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.BLL.Sms;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Concrete;

public class SmsManager : ManagerTemel, ISmsService
{
    private readonly ISmsRepository _sms;
    private readonly IRandevuRepository _randevular;
    private readonly ISmsGonderici _gonderici;

    public SmsManager() : this(new SmsRepository(), new RandevuRepository(), SimuleSmsGonderici.Ornek) { }

    public SmsManager(ISmsRepository sms, IRandevuRepository randevular, ISmsGonderici gonderici)
    {
        _sms = sms;
        _randevular = randevular;
        _gonderici = gonderici;
    }

    /// <summary>Verilen gündeki 'Beklemede' randevulara hatırlatma/teyit SMS'i gönderir, durumlarını 'SMS Gönderildi' yapar.</summary>
    public IslemSonucu<int> HatirlatmalariGonder(DateTime gun) => Calistir(() =>
    {
        var bekleyenler = _randevular.SmsBekleyenler(gun);
        int adet = 0;
        foreach (var r in bekleyenler)
        {
            var mesaj = $"Sayın {r.HastaAdSoyad}, {r.BaslangicZamani:dd.MM.yyyy HH:mm} tarihinde {r.Poliklinik} " +
                        $"polikliniğinde {r.DoktorAdSoyad} ile randevunuz bulunmaktadır. " +
                        "Geleceğinizi onaylamak için GELIYORUM, iptal etmek için IPTAL yazarak yanıtlayınız. - Akıllı Klinik";

            if (!_gonderici.Gonder(r.HastaTelefon, mesaj)) continue;
            _sms.Ekle(new SmsKaydi { RandevuId = r.RandevuId, Telefon = r.HastaTelefon, Tur = "Hatirlatma", MesajMetni = mesaj });
            _randevular.DurumGuncelle(r.RandevuId, RandevuDurum.SmsGonderildi);
            adet++;
        }
        return IslemSonucu<int>.Tamam(adet, adet == 0
            ? $"{gun:dd.MM.yyyy} için SMS bekleyen randevu yok."
            : $"{adet} hastaya hatırlatma SMS'i gönderildi.");
    });

    /// <summary>Hastanın SMS yanıtını işler. Randevu durumu ve doktor bildirimi sp_SmsYanitIsle içinde tek transaction'da güncellenir.</summary>
    public IslemSonucu<RandevuDurum> YanitIsle(int smsId, SmsYaniti yanit) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        var yeniDurum = _sms.YanitIsle(smsId, yanit);
        string? haberVerilen = null;
        if (yanit == SmsYaniti.Iptal && _sms.RandevuIdGetir(smsId) is int randevuId)
            haberVerilen = RandevuManager.SlotBosaldiKancasi(randevuId);
        return IslemSonucu<RandevuDurum>.Tamam(yeniDurum, yanit == SmsYaniti.Geliyorum
            ? "Hasta randevusunu onayladı. Doktora bildirim gönderildi."
            : "Hasta randevusunu iptal etti. Saat yeniden boşa çıktı, doktora bildirim gönderildi."
              + (haberVerilen == null ? "" : $" Bekleme listesindeki {haberVerilen} adlı hastaya SMS gönderildi."));
    });

    public IslemSonucu<List<SmsKaydi>> Listele(DateTime gun) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        return IslemSonucu<List<SmsKaydi>>.Tamam(_sms.Listele(gun.Date, gun.Date.AddDays(1)));
    });
}
