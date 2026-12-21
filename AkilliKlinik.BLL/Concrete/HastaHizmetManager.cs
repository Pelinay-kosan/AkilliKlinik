using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.BLL.Sms;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Concrete;

/// <summary>
/// Hastaya yönelik ek hizmetler: dolu güne bekleme listesi (iptal olunca siradakine otomatik SMS),
/// tamamlanan randevuyu puanlama ve muayene geçmişinden raporu yeniden indirme.
/// </summary>
public class HastaHizmetManager : ManagerTemel
{
    public const int YorumSiniri = 500;

    private readonly IHastaHizmetRepository _hizmet;
    private readonly IRandevuRepository _randevular;
    private readonly IMuayeneRepository _muayeneler;
    private readonly ISmsRepository _sms;
    private readonly IBildirimRepository _bildirim;
    private readonly ISmsGonderici _gonderici;
    private readonly ILogRepository _log;

    public HastaHizmetManager() : this(new HastaHizmetRepository(), new RandevuRepository(), new MuayeneRepository(),
        new SmsRepository(), new BildirimRepository(), SimuleSmsGonderici.Ornek, new LogRepository()) { }

    public HastaHizmetManager(IHastaHizmetRepository hizmet, IRandevuRepository randevular, IMuayeneRepository muayeneler,
        ISmsRepository sms, IBildirimRepository bildirim, ISmsGonderici gonderici, ILogRepository log)
    {
        _hizmet = hizmet; _randevular = randevular; _muayeneler = muayeneler;
        _sms = sms; _bildirim = bildirim; _gonderici = gonderici; _log = log;
    }

    // ---------------- Bekleme listesi ----------------

    public IslemSonucu<int> BeklemeListesineEkle(int doktorId, DateTime tarih) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Hasta);
        tarih = tarih.Date;
        if (tarih < DateTime.Today) return IslemSonucu<int>.Hata("Geçmiş bir gün için bekleme listesine girilemez.");
        if (tarih > DateTime.Today.AddDays(RandevuManager.EnFazlaIleriGun))
            return IslemSonucu<int>.Hata($"En fazla {RandevuManager.EnFazlaIleriGun} gün sonrası için bekleme listesine girilebilir.");
        var hastaId = Oturum.HastaId!.Value;
        if (_hizmet.BeklemeVarMi(hastaId, doktorId, tarih)) return IslemSonucu<int>.Hata("Bu gün için zaten bekleme listesindesiniz.");

        var id = _hizmet.BeklemeEkle(hastaId, doktorId, tarih);
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "BeklemeListesi", $"Doktor #{doktorId}, {tarih:dd.MM.yyyy}");
        int sira = _hizmet.Bekleyenler(doktorId, tarih).FindIndex(b => b.KayitId == id) + 1;
        return IslemSonucu<int>.Tamam(id, $"Bekleme listesine eklendiniz (sıranız: {sira}). O gün bir randevu iptal edilirse size SMS ile haber vereceğiz.");
    });

    public IslemSonucu<List<BeklemeKaydiDto>> BeklemeListem() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Hasta);
        return IslemSonucu<List<BeklemeKaydiDto>>.Tamam(_hizmet.HastaBeklemeleri(Oturum.HastaId!.Value));
    });

    public IslemSonucu BeklemedenCik(int kayitId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Hasta);
        var k = _hizmet.BeklemeGetir(kayitId);
        if (k == null || k.HastaId != Oturum.HastaId) return IslemSonucu.Hata("Kayıt bulunamadı.");
        _hizmet.BeklemeDurum(kayitId, 2);
        return IslemSonucu.Tamam("Bekleme listesinden çıktınız.");
    });

    /// <summary>
    /// Bir randevu iptal edildiğinde çağrılır: aynı doktor ve gün için siradaki hastaya SMS ve bildirim gönderir.
    /// İptal işleminin kendisini bozmamak için hata fırlatmaz; haber verilen hastanın adını döndürür.
    /// </summary>
    public string? SlotBosaldi(int randevuId)
    {
        try
        {
            var r = _randevular.GetirDetay(randevuId);
            if (r == null || r.BaslangicZamani <= DateTime.Now) return null;
            var siradaki = _hizmet.Bekleyenler(r.DoktorId, r.BaslangicZamani.Date).FirstOrDefault();
            if (siradaki == null) return null;

            var mesaj = $"Sayın {siradaki.HastaAdSoyad}, beklediğiniz {r.BaslangicZamani:dd.MM.yyyy} günü {r.BaslangicZamani:HH:mm} için " +
                        $"{r.DoktorAdSoyad} ({r.Poliklinik}) randevusu boşaldı. Hemen almak için Akıllı Klinik'e giriş yapın. - Akıllı Klinik";
            if (_gonderici.Gonder(siradaki.HastaTelefon, mesaj))
                _sms.Ekle(new SmsKaydi { RandevuId = randevuId, Telefon = siradaki.HastaTelefon, Tur = "Bilgi", MesajMetni = mesaj });
            _bildirim.Ekle(new Bildirim
            {
                AliciKullaniciId = siradaki.HastaKullaniciId,
                Baslik = "Beklediğiniz saat boşaldı",
                Mesaj = $"{r.BaslangicZamani:dd MMMM HH:mm} · {r.DoktorAdSoyad}. Randevu almak için 'Şikayetimi yaz, randevu al' ekranını kullanın."
            });
            _hizmet.BeklemeDurum(siradaki.KayitId, 1, r.BaslangicZamani);
            _log.Ekle(Oturum.Kullanici?.KullaniciId, "BeklemeBildirimi", $"Kayıt #{siradaki.KayitId}, Randevu #{randevuId}");
            return siradaki.HastaAdSoyad;
        }
        catch
        {
            return null;
        }
    }

    // ---------------- Değerlendirme ----------------

    public IslemSonucu Degerlendir(int randevuId, int puan, string? yorum) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Hasta);
        var r = _randevular.GetirIdIle(randevuId);
        if (r == null || r.HastaId != Oturum.HastaId) return IslemSonucu.Hata("Randevu bulunamadı.");
        if (r.DurumId != RandevuDurum.Tamamlandi) return IslemSonucu.Hata("Yalnızca tamamlanan randevular değerlendirilebilir.");
        if (puan is < 1 or > 5) return IslemSonucu.Hata("1 ile 5 arasında bir puan seçin.");
        yorum = string.IsNullOrWhiteSpace(yorum) ? null : yorum.Trim();
        if (yorum?.Length > YorumSiniri) return IslemSonucu.Hata($"Yorum en fazla {YorumSiniri} karakter olabilir.");
        if (_hizmet.Degerlendirme(randevuId) != null) return IslemSonucu.Hata("Bu randevuyu zaten değerlendirdiniz.");

        _hizmet.DegerlendirmeKaydet(randevuId, (byte)puan, yorum);
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "Degerlendirme", $"Randevu #{randevuId}: {puan}/5");
        return IslemSonucu.Tamam("Değerlendirmeniz için teşekkür ederiz.");
    });

    public Dictionary<int, byte> Puanlarim()
    {
        Oturum.YetkiGerekli(Rol.Hasta);
        return _hizmet.HastaPuanlari(Oturum.HastaId!.Value);
    }

    // ---------------- Sağlık geçmişi ----------------

    public IslemSonucu<List<HastaGecmisDto>> SaglikGecmisim() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Hasta);
        return IslemSonucu<List<HastaGecmisDto>>.Tamam(_muayeneler.HastaGecmisi(Oturum.HastaId!.Value));
    });

    /// <summary>Hastanın kendi muayenesinin raporu (PDF için). Başkasının muayenesi açılamaz.</summary>
    public IslemSonucu<MuayeneOzetiDto> MuayeneRaporum(int muayeneId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Hasta);
        var ozet = _muayeneler.Ozet(muayeneId);
        if (ozet == null || ozet.HastaId != Oturum.HastaId) return IslemSonucu<MuayeneOzetiDto>.Hata("Muayene bulunamadı.");
        return IslemSonucu<MuayeneOzetiDto>.Tamam(ozet);
    });
}
