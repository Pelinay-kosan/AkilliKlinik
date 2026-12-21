using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Concrete;

/// <summary>Yönetici tanım ekranları: poliklinik, doktor, çalışma saati, izin, semptom eşleştirme, kullanıcı ve hasta bilgileri.</summary>
public class YonetimManager : ManagerTemel
{
    private readonly IPoliklinikRepository _poliklinikler;
    private readonly IDoktorRepository _doktorlar;
    private readonly ITriyajRepository _triyaj;
    private readonly IKullaniciRepository _kullanicilar;
    private readonly IHastaRepository _hastalar;

    public YonetimManager() : this(new PoliklinikRepository(), new DoktorRepository(), new TriyajRepository(),
                                   new KullaniciRepository(), new HastaRepository()) { }

    public YonetimManager(IPoliklinikRepository poliklinikler, IDoktorRepository doktorlar, ITriyajRepository triyaj,
                          IKullaniciRepository kullanicilar, IHastaRepository hastalar)
    {
        _poliklinikler = poliklinikler;
        _doktorlar = doktorlar;
        _triyaj = triyaj;
        _kullanicilar = kullanicilar;
        _hastalar = hastalar;
    }

    // ---------- Herkesin okuyabildiği listeler ----------
    public List<Poliklinik> Poliklinikler(bool sadeceAktif = true) => _poliklinikler.Listele(sadeceAktif);
    public List<DoktorListeDto> Doktorlar(int? poliklinikId = null, bool sadeceAktif = true) => _doktorlar.Listele(poliklinikId, sadeceAktif);

    // ---------- Poliklinik ----------
    public IslemSonucu PoliklinikKaydet(Poliklinik p) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        if (string.IsNullOrWhiteSpace(p.Ad)) return IslemSonucu.Hata("Poliklinik adı boş olamaz.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(p.Renk ?? "", "^#[0-9A-Fa-f]{6}$")) p.Renk = "#4F81BD";
        p.Ad = p.Ad.Trim();
        if (p.PoliklinikId == 0) _poliklinikler.Ekle(p); else _poliklinikler.Guncelle(p);
        return IslemSonucu.Tamam("Poliklinik kaydedildi.");
    });

    // ---------- Doktor ----------
    public IslemSonucu DoktorGuncelle(Doktor d) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        if (d.MuayeneSuresiDk is < 5 or > 60) return IslemSonucu.Hata("Muayene süresi 5-60 dakika arasında olmalıdır.");
        _doktorlar.Guncelle(d);
        return IslemSonucu.Tamam("Doktor bilgileri güncellendi.");
    });

    public List<DoktorCalismaSaati> CalismaSaatleri(int doktorId) => _doktorlar.CalismaSaatleri(doktorId);

    public IslemSonucu CalismaSaatleriKaydet(int doktorId, List<DoktorCalismaSaati> saatler) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        if (saatler.Select(s => s.Gun).Distinct().Count() != saatler.Count) return IslemSonucu.Hata("Aynı gün birden fazla kez girilmiş.");
        foreach (var s in saatler)
        {
            var gun = GunAdi(s.Gun);
            if (s.Gun is < 1 or > 7) return IslemSonucu.Hata("Gün 1 (Pazartesi) ile 7 (Pazar) arasında olmalıdır.");
            if (s.BitisSaati <= s.BaslangicSaati) return IslemSonucu.Hata($"{gun}: bitiş saati başlangıçtan sonra olmalıdır.");
            if ((s.OgleArasiBaslangic == null) != (s.OgleArasiBitis == null))
                return IslemSonucu.Hata($"{gun}: öğle arası başlangıç ve bitişi birlikte girilmelidir.");
            if (s.OgleArasiBaslangic != null &&
                (s.OgleArasiBaslangic < s.BaslangicSaati || s.OgleArasiBitis > s.BitisSaati || s.OgleArasiBitis <= s.OgleArasiBaslangic))
                return IslemSonucu.Hata($"{gun}: öğle arası çalışma saatleri içinde olmalıdır.");
        }
        _doktorlar.CalismaSaatleriKaydet(doktorId, saatler);
        return IslemSonucu.Tamam("Çalışma saatleri kaydedildi. Mevcut randevular etkilenmez.");
    });

    public List<DoktorIzni> Izinler(int doktorId) => _doktorlar.Izinler(doktorId);

    public IslemSonucu IzinEkle(DoktorIzni izin) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        if (izin.BitisTarihi.Date < izin.BaslangicTarihi.Date) return IslemSonucu.Hata("İzin bitişi başlangıçtan önce olamaz.");
        _doktorlar.IzinEkle(izin);
        return IslemSonucu.Tamam("İzin eklendi. İzinli günlerde yeni randevu alınamaz.");
    });

    public IslemSonucu IzinSil(int izinId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        _doktorlar.IzinSil(izinId);
        return IslemSonucu.Tamam("İzin silindi.");
    });

    // ---------- Semptom eşleştirme ----------
    public List<Semptom> Semptomlar() => _triyaj.Semptomlar();
    public List<SemptomAnahtarKelime> AnahtarKelimeler(int semptomId) => _triyaj.AnahtarKelimeler(semptomId);
    public List<SemptomPoliklinik> Eslesmeler(int semptomId) => _triyaj.Eslesmeler(semptomId);

    public IslemSonucu<int> SemptomEkle(string ad) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        if (string.IsNullOrWhiteSpace(ad)) return IslemSonucu<int>.Hata("Semptom adı boş olamaz.");
        ad = ad.Trim();
        // Veritabanı Turkish_CI_AS ile büyük/küçük harf duyarsız karşılaştırır; aynı kuralı burada uygulayıp anlaşılır mesaj veriyoruz.
        var tr = new System.Globalization.CultureInfo("tr-TR");
        var mevcut = _triyaj.Semptomlar().FirstOrDefault(s => string.Compare(s.Ad, ad, tr, System.Globalization.CompareOptions.IgnoreCase) == 0);
        if (mevcut != null)
            return IslemSonucu<int>.Hata($"\"{mevcut.Ad}\" adlı semptom zaten var. Listeden seçip anahtar ifadelerini düzenleyebilirsiniz.");
        return IslemSonucu<int>.Tamam(_triyaj.SemptomEkle(ad), "Semptom eklendi.");
    });

    public IslemSonucu SemptomSil(int semptomId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        _triyaj.SemptomSil(semptomId);
        return IslemSonucu.Tamam("Semptom silindi.");
    });

    public IslemSonucu SemptomTanimKaydet(int semptomId, IEnumerable<string> kelimeler, List<SemptomPoliklinik> eslesmeler) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        var tr = new System.Globalization.CultureInfo("tr-TR");
        var temiz = kelimeler.Select(k => k.Trim().ToLower(tr)).Where(k => k.Length >= 2).Distinct().ToList();
        if (temiz.Count == 0) return IslemSonucu.Hata("En az bir anahtar kelime girin (en az 2 harf).");
        if (eslesmeler.Count == 0) return IslemSonucu.Hata("Semptomu en az bir polikliniğe bağlayın.");
        if (eslesmeler.Any(e => e.Agirlik is < 1 or > 10)) return IslemSonucu.Hata("Ağırlık 1-10 arasında olmalıdır.");
        if (eslesmeler.Select(e => e.PoliklinikId).Distinct().Count() != eslesmeler.Count) return IslemSonucu.Hata("Aynı poliklinik iki kez eklenmiş.");
        _triyaj.SemptomTanimKaydet(semptomId, temiz, eslesmeler);
        return IslemSonucu.Tamam("Semptom eşleştirmesi kaydedildi.");
    });

    // ---------- Kullanıcılar ----------
    public IslemSonucu<List<KullaniciListeDto>> Kullanicilar(Rol? rol = null) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        return IslemSonucu<List<KullaniciListeDto>>.Tamam(_kullanicilar.Listele(rol));
    });

    public IslemSonucu AktiflikDegistir(int kullaniciId, bool aktif) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        if (kullaniciId == Oturum.Kullanici!.KullaniciId && !aktif) return IslemSonucu.Hata("Kendi hesabınızı pasif yapamazsınız.");
        _kullanicilar.AktiflikDegistir(kullaniciId, aktif);
        return IslemSonucu.Tamam(aktif ? "Hesap aktif edildi." : "Hesap pasif yapıldı; kullanıcı artık giriş yapamaz.");
    });

    // ---------- Hasta ve sağlık bilgileri ----------
    public IslemSonucu<List<HastaListeDto>> Hastalar() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici, Rol.Doktor);
        return IslemSonucu<List<HastaListeDto>>.Tamam(_hastalar.Listele());
    });

    public List<HastaSaglikBilgisi> SaglikBilgileri(int hastaId)
    {
        Oturum.YetkiGerekli();
        // Hasta yalnızca kendi bilgilerini görebilir
        if (Oturum.Rol == Rol.Hasta && Oturum.HastaId != hastaId) return new();
        return _hastalar.SaglikBilgileri(hastaId);
    }

    public IslemSonucu SaglikBilgisiEkle(HastaSaglikBilgisi b) => Calistir(() =>
    {
        Oturum.YetkiGerekli();
        if (Oturum.Rol == Rol.Hasta) b.HastaId = Oturum.HastaId!.Value;
        if (b.Tur is not ("Kronik" or "Alerji")) return IslemSonucu.Hata("Tür 'Kronik' veya 'Alerji' olmalıdır.");
        if (string.IsNullOrWhiteSpace(b.Ad)) return IslemSonucu.Hata("Hastalık / alerji adı boş olamaz.");
        b.Ad = b.Ad.Trim();
        _hastalar.SaglikBilgisiEkle(b);
        return IslemSonucu.Tamam("Sağlık bilgisi eklendi.");
    });

    public IslemSonucu SaglikBilgisiSil(int bilgiId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor, Rol.Yonetici);
        _hastalar.SaglikBilgisiSil(bilgiId);
        return IslemSonucu.Tamam("Sağlık bilgisi silindi.");
    });

    public static string GunAdi(byte gun) => gun switch
    {
        1 => "Pazartesi", 2 => "Salı", 3 => "Çarşamba", 4 => "Perşembe", 5 => "Cuma", 6 => "Cumartesi", 7 => "Pazar", _ => "?"
    };
}
