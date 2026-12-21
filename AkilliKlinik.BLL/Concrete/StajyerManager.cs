using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Concrete;

/// <summary>
/// Stajyer işlemleri. Doktor yalnızca kendi stajyerlerine not yazar; stajyer yalnızca danışman doktorunun
/// hastalarını (salt okunur) görür ve onlar için kendi çalışma notunu tutar. T.C. numarası maskelenir.
/// </summary>
public class StajyerManager : ManagerTemel
{
    public const int KonuSiniri = 100, DoktorNotuSiniri = 2000, CalismaNotuSiniri = 4000;

    private readonly IStajyerRepository _stajyerler;
    private readonly IHastaRepository _hastalar;
    private readonly IMuayeneRepository _muayeneler;
    private readonly ILogRepository _log;

    public StajyerManager() : this(new StajyerRepository(), new HastaRepository(), new MuayeneRepository(), new LogRepository()) { }

    public StajyerManager(IStajyerRepository stajyerler, IHastaRepository hastalar, IMuayeneRepository muayeneler, ILogRepository log)
    {
        _stajyerler = stajyerler;
        _hastalar = hastalar;
        _muayeneler = muayeneler;
        _log = log;
    }

    // ---------------- Doktor ----------------

    public IslemSonucu<List<StajyerListeDto>> Stajyerlerim() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        return IslemSonucu<List<StajyerListeDto>>.Tamam(_stajyerler.DoktorunStajyerleri(Oturum.DoktorId!.Value));
    });

    public IslemSonucu<List<StajyerDoktorNotuDto>> DoktorNotlari(int stajyerId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        if (!BenimStajyerimMi(stajyerId)) return IslemSonucu<List<StajyerDoktorNotuDto>>.Hata("Bu asistan size bağlı değil.");
        return IslemSonucu<List<StajyerDoktorNotuDto>>.Tamam(_stajyerler.DoktorNotlari(stajyerId));
    });

    public IslemSonucu<int> DoktorNotuEkle(int stajyerId, int? hastaId, string konu, string icerik) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        konu = (konu ?? "").Trim();
        icerik = (icerik ?? "").Trim();
        if (!BenimStajyerimMi(stajyerId)) return IslemSonucu<int>.Hata("Bu asistan size bağlı değil.");
        if (konu.Length == 0) return IslemSonucu<int>.Hata("Notun konusunu yazın (ör. hastalık adı).");
        if (konu.Length > KonuSiniri) return IslemSonucu<int>.Hata($"Konu en fazla {KonuSiniri} karakter olabilir.");
        if (icerik.Length == 0) return IslemSonucu<int>.Hata("Not boş bırakılamaz.");
        if (icerik.Length > DoktorNotuSiniri) return IslemSonucu<int>.Hata($"Not en fazla {DoktorNotuSiniri} karakter olabilir.");
        if (hastaId is int h && !DoktorunHastasiMi(Oturum.DoktorId!.Value, h))
            return IslemSonucu<int>.Hata("Seçilen hasta sizin hastalarınız arasında değil.");

        var id = _stajyerler.DoktorNotuEkle(new StajyerDoktorNotu { StajyerId = stajyerId, HastaId = hastaId, Konu = konu, Icerik = icerik });
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "StajyerNotuEkle", $"Asistan #{stajyerId}: {konu}");
        return IslemSonucu<int>.Tamam(id, "Not eklendi.");
    });

    public IslemSonucu DoktorNotuSil(int notId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        return _stajyerler.DoktorNotuSil(notId, Oturum.DoktorId!.Value) > 0
            ? IslemSonucu.Tamam("Not silindi.")
            : IslemSonucu.Hata("Not bulunamadı veya silme yetkiniz yok.");
    });

    /// <summary>Doktorun not yazarken vaka olarak seçebileceği kendi hastaları.</summary>
    public IslemSonucu<List<StajyerHastaDto>> DoktorunHastalari() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        return IslemSonucu<List<StajyerHastaDto>>.Tamam(_stajyerler.DoktorHastalari(Oturum.DoktorId!.Value, null));
    });

    // ---------------- Stajyer ----------------

    public IslemSonucu<StajyerListeDto> Profilim() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Stajyer);
        var s = _stajyerler.GetirIdIle(Oturum.StajyerId!.Value);
        return s == null ? IslemSonucu<StajyerListeDto>.Hata("Asistan kaydı bulunamadı.") : IslemSonucu<StajyerListeDto>.Tamam(s);
    });

    public IslemSonucu<List<StajyerHastaDto>> Hastalar() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Stajyer);
        var ben = _stajyerler.GetirIdIle(Oturum.StajyerId!.Value);
        if (ben == null) return IslemSonucu<List<StajyerHastaDto>>.Hata("Asistan kaydı bulunamadı.");
        return IslemSonucu<List<StajyerHastaDto>>.Tamam(_stajyerler.DoktorHastalari(ben.DoktorId, ben.StajyerId));
    });

    public IslemSonucu<StajyerHastaDosyasi> HastaDosyasi(int hastaId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Stajyer);
        var ben = _stajyerler.GetirIdIle(Oturum.StajyerId!.Value);
        var hasta = ben == null ? null : _stajyerler.DoktorHastalari(ben.DoktorId, ben.StajyerId).FirstOrDefault(x => x.HastaId == hastaId);
        if (hasta == null) return IslemSonucu<StajyerHastaDosyasi>.Hata("Bu hastanın dosyasını görme yetkiniz yok.");

        var saglik = _hastalar.SaglikBilgileri(hastaId);
        return IslemSonucu<StajyerHastaDosyasi>.Tamam(new StajyerHastaDosyasi
        {
            Hasta = hasta,
            KronikHastaliklar = saglik.Where(x => x.Tur == "Kronik").ToList(),
            Alerjiler = saglik.Where(x => x.Tur == "Alerji").ToList(),
            Gecmis = _muayeneler.HastaGecmisi(hastaId),
            DanismanNotlari = _stajyerler.DoktorNotlari(ben!.StajyerId).Where(n => n.HastaId == hastaId).ToList()
        });
    });

    public IslemSonucu CalismaNotuKaydet(int hastaId, string? icerik) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Stajyer);
        icerik = icerik?.Trim();
        if (icerik?.Length > CalismaNotuSiniri) return IslemSonucu.Hata($"Not en fazla {CalismaNotuSiniri} karakter olabilir.");
        var ben = _stajyerler.GetirIdIle(Oturum.StajyerId!.Value);
        if (ben == null || !DoktorunHastasiMi(ben.DoktorId, hastaId)) return IslemSonucu.Hata("Bu hasta için not alma yetkiniz yok.");
        _stajyerler.CalismaNotuKaydet(ben.StajyerId, hastaId, icerik);
        return IslemSonucu.Tamam(string.IsNullOrEmpty(icerik) ? "Çalışma notu silindi." : "Çalışma notu kaydedildi.");
    });

    /// <summary>Danışman doktorun bu stajyer hakkında yazdığı tüm notlar.</summary>
    public IslemSonucu<List<StajyerDoktorNotuDto>> DanismanNotlarim() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Stajyer);
        return IslemSonucu<List<StajyerDoktorNotuDto>>.Tamam(_stajyerler.DoktorNotlari(Oturum.StajyerId!.Value));
    });

    // ---------------- Yönetici ----------------

    public IslemSonucu<List<StajyerListeDto>> TumStajyerler() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        return IslemSonucu<List<StajyerListeDto>>.Tamam(_stajyerler.Listele());
    });

    // ---------------- yardımcılar ----------------

    private bool BenimStajyerimMi(int stajyerId)
        => _stajyerler.GetirIdIle(stajyerId)?.DoktorId == Oturum.DoktorId;

    private bool DoktorunHastasiMi(int doktorId, int hastaId)
        => _stajyerler.DoktorHastalari(doktorId, null).Any(x => x.HastaId == hastaId);
}

/// <summary>Stajyerin hasta dosyası ekranında gördüğü her şey (salt okunur).</summary>
public class StajyerHastaDosyasi
{
    public StajyerHastaDto Hasta { get; set; } = new();
    public List<HastaSaglikBilgisi> KronikHastaliklar { get; set; } = new();
    public List<HastaSaglikBilgisi> Alerjiler { get; set; } = new();
    public List<HastaGecmisDto> Gecmis { get; set; } = new();
    public List<StajyerDoktorNotuDto> DanismanNotlari { get; set; } = new();
}
