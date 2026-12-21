using AkilliKlinik.BLL.Abstract;
using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.BLL.Validation;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Concrete;

public class AuthManager : ManagerTemel, IAuthService
{
    private readonly IKullaniciRepository _kullanicilar;
    private readonly IHastaRepository _hastalar;
    private readonly IDoktorRepository _doktorlar;
    private readonly ILogRepository _log;

    public AuthManager() : this(new KullaniciRepository(), new HastaRepository(), new DoktorRepository(), new LogRepository()) { }

    public AuthManager(IKullaniciRepository kullanicilar, IHastaRepository hastalar, IDoktorRepository doktorlar, ILogRepository log)
    {
        _kullanicilar = kullanicilar;
        _hastalar = hastalar;
        _doktorlar = doktorlar;
        _log = log;
    }

    public IslemSonucu<Kullanici> GirisYap(string eposta, string sifre) => Calistir(() =>
    {
        eposta = (eposta ?? "").Trim().ToLowerInvariant();
        if (eposta.Length == 0 || string.IsNullOrEmpty(sifre))
            return IslemSonucu<Kullanici>.Hata("E-posta ve şifre boş bırakılamaz.");

        var kullanici = _kullanicilar.GetirEpostaIle(eposta);
        // Kullanıcı yok / şifre yanlış ayrımı bilerek yapılmaz: hangi e-postaların kayıtlı olduğu sızmasın
        if (kullanici == null || !SifreHasher.Dogrula(sifre, kullanici.SifreHash, kullanici.SifreSalt))
        {
            _log.Ekle(kullanici?.KullaniciId, "HataliGiris", eposta);
            return IslemSonucu<Kullanici>.Hata("E-posta veya şifre hatalı.");
        }
        if (!kullanici.AktifMi)
            return IslemSonucu<Kullanici>.Hata("Hesabınız pasif durumda. Lütfen yönetici ile iletişime geçin.");

        int? hastaId = kullanici.RolId == Rol.Hasta ? _hastalar.GetirKullaniciIdIle(kullanici.KullaniciId)?.HastaId : null;
        int? doktorId = kullanici.RolId == Rol.Doktor ? _doktorlar.GetirKullaniciIdIle(kullanici.KullaniciId)?.DoktorId : null;

        int? stajyerId = null;
        if (kullanici.RolId == Rol.Stajyer)
        {
            stajyerId = new StajyerRepository().GetirKullaniciIdIle(kullanici.KullaniciId)?.StajyerId;
            if (stajyerId == null) return IslemSonucu<Kullanici>.Hata("Asistan kaydınız bulunamadı. Lütfen yönetici ile iletişime geçin.");
        }

        Oturum.Ac(kullanici, hastaId, doktorId, stajyerId);
        _kullanicilar.SonGirisGuncelle(kullanici.KullaniciId);
        _log.Ekle(kullanici.KullaniciId, "Giris");
        return IslemSonucu<Kullanici>.Tamam(kullanici, $"Hoş geldiniz, {kullanici.AdSoyad}.");
    });

    public IslemSonucu<int> HastaKayit(HastaKayitDto k) => Calistir(() =>
    {
        var hata = OrtakAlanHatasi(k.TcKimlikNo, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.Sifre);
        if (hata != null) return IslemSonucu<int>.Hata(hata);
        if (k.Sifre != k.SifreTekrar) return IslemSonucu<int>.Hata("Şifreler birbiriyle eşleşmiyor.");
        if (k.DogumTarihi.Date > DateTime.Today || k.DogumTarihi.Year < 1900) return IslemSonucu<int>.Hata("Geçerli bir doğum tarihi girin.");
        if (k.Cinsiyet is not ("K" or "E")) return IslemSonucu<int>.Hata("Cinsiyet seçin.");

        var kullanici = KullaniciOlustur(k.TcKimlikNo, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.Sifre, Rol.Hasta);
        var hasta = new Hasta
        {
            DogumTarihi = k.DogumTarihi.Date,
            Cinsiyet = k.Cinsiyet,
            KanGrubu = string.IsNullOrWhiteSpace(k.KanGrubu) ? null : k.KanGrubu,
            Adres = string.IsNullOrWhiteSpace(k.Adres) ? null : k.Adres.Trim()
        };
        var hastaId = _kullanicilar.HastaKaydet(kullanici, hasta);
        _log.Ekle(hasta.KullaniciId, "HastaKayit");
        return IslemSonucu<int>.Tamam(hastaId, "Kaydınız oluşturuldu. Şimdi giriş yapabilirsiniz.");
    });

    public IslemSonucu<int> DoktorHesabiOlustur(DoktorKayitDto k) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        var hata = OrtakAlanHatasi(k.TcKimlikNo, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.Sifre);
        if (hata != null) return IslemSonucu<int>.Hata(hata);
        if (k.PoliklinikId <= 0) return IslemSonucu<int>.Hata("Poliklinik seçin.");
        if (k.MuayeneSuresiDk is < 5 or > 60) return IslemSonucu<int>.Hata("Muayene süresi 5-60 dakika arasında olmalıdır.");

        var kullanici = KullaniciOlustur(k.TcKimlikNo, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.Sifre, Rol.Doktor);
        var doktorId = _kullanicilar.DoktorKaydet(kullanici, new Doktor
        {
            PoliklinikId = k.PoliklinikId,
            Unvan = k.Unvan.Trim(),
            MuayeneSuresiDk = k.MuayeneSuresiDk
        });
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "DoktorHesabiOlustur", kullanici.Eposta);
        return IslemSonucu<int>.Tamam(doktorId, "Doktor hesabı oluşturuldu. Varsayılan çalışma saatleri hafta içi 09:00-17:00.");
    });

    public IslemSonucu<int> YoneticiHesabiOlustur(string tc, string ad, string soyad, string eposta, string telefon, string sifre) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        var hata = OrtakAlanHatasi(tc, ad, soyad, eposta, telefon, sifre);
        if (hata != null) return IslemSonucu<int>.Hata(hata);
        var id = _kullanicilar.YoneticiKaydet(KullaniciOlustur(tc, ad, soyad, eposta, telefon, sifre, Rol.Yonetici));
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "YoneticiHesabiOlustur", eposta);
        return IslemSonucu<int>.Tamam(id, "Yönetici hesabı oluşturuldu.");
    });

    public IslemSonucu<int> StajyerHesabiOlustur(StajyerKayitDto k) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        var hata = OrtakAlanHatasi(k.TcKimlikNo, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.Sifre);
        if (hata != null) return IslemSonucu<int>.Hata(hata);
        if (k.DoktorId <= 0) return IslemSonucu<int>.Hata("Asistanın danışman doktorunu seçin.");
        if (string.IsNullOrWhiteSpace(k.Okul)) return IslemSonucu<int>.Hata("Okul / fakülte bilgisini girin.");

        var kullanici = KullaniciOlustur(k.TcKimlikNo, k.Ad, k.Soyad, k.Eposta, k.Telefon, k.Sifre, Rol.Stajyer);
        var id = new StajyerRepository().Kaydet(kullanici, new Stajyer
        {
            DoktorId = k.DoktorId,
            Okul = k.Okul.Trim(),
            Donem = string.IsNullOrWhiteSpace(k.Donem) ? null : k.Donem.Trim(),
            BaslangicTarihi = DateTime.Today
        });
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "StajyerHesabiOlustur", kullanici.Eposta);
        return IslemSonucu<int>.Tamam(id, "Asistan hesabı oluşturuldu.");
    });

    public IslemSonucu SifreDegistir(string eskiSifre, string yeniSifre, string yeniSifreTekrar) => Calistir(() =>
    {
        Oturum.YetkiGerekli();
        var kullanici = _kullanicilar.GetirIdIle(Oturum.Kullanici!.KullaniciId)!;
        if (!SifreHasher.Dogrula(eskiSifre, kullanici.SifreHash, kullanici.SifreSalt))
            return IslemSonucu.Hata("Mevcut şifreniz hatalı.");
        if (yeniSifre != yeniSifreTekrar) return IslemSonucu.Hata("Yeni şifreler birbiriyle eşleşmiyor.");
        var hata = Dogrulayici.SifreHatasi(yeniSifre);
        if (hata != null) return IslemSonucu.Hata(hata);

        var (hash, salt) = SifreHasher.Olustur(yeniSifre);
        _kullanicilar.SifreGuncelle(kullanici.KullaniciId, hash, salt);
        _log.Ekle(kullanici.KullaniciId, "SifreDegistir");
        return IslemSonucu.Tamam("Şifreniz değiştirildi.");
    });

    public void CikisYap()
    {
        if (Oturum.Kullanici != null) _log.Ekle(Oturum.Kullanici.KullaniciId, "Cikis");
        Oturum.Kapat();
    }

    // ---------------- yardımcılar ----------------

    private string? OrtakAlanHatasi(string tc, string ad, string soyad, string eposta, string telefon, string sifre)
    {
        if (string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(soyad)) return "Ad ve soyad boş bırakılamaz.";
        if (!Dogrulayici.TcKimlikGecerliMi(tc?.Trim())) return "Geçerli bir T.C. kimlik numarası girin.";
        if (!Dogrulayici.EpostaGecerliMi(eposta?.Trim())) return "Geçerli bir e-posta adresi girin.";
        if (!Dogrulayici.TelefonGecerliMi(Dogrulayici.TelefonNormallestir(telefon ?? ""))) return "Telefon 05XXXXXXXXX biçiminde olmalıdır.";
        var sifreHatasi = Dogrulayici.SifreHatasi(sifre);
        if (sifreHatasi != null) return sifreHatasi;
        if (_kullanicilar.TcVarMi(tc!.Trim())) return "Bu T.C. kimlik numarası ile kayıtlı bir kullanıcı var.";
        if (_kullanicilar.EpostaVarMi(eposta!.Trim().ToLowerInvariant())) return "Bu e-posta adresi ile kayıtlı bir kullanıcı var.";
        return null;
    }

    private static Kullanici KullaniciOlustur(string tc, string ad, string soyad, string eposta, string telefon, string sifre, Rol rol)
    {
        var (hash, salt) = SifreHasher.Olustur(sifre);
        return new Kullanici
        {
            TcKimlikNo = tc.Trim(),
            Ad = BasHarfBuyuk(ad),
            Soyad = BasHarfBuyuk(soyad),
            Eposta = eposta.Trim().ToLowerInvariant(),
            Telefon = Dogrulayici.TelefonNormallestir(telefon),
            SifreHash = hash,
            SifreSalt = salt,
            RolId = rol
        };
    }

    private static readonly System.Globalization.CultureInfo Tr = new("tr-TR");

    private static string BasHarfBuyuk(string metin)
        => string.Join(' ', metin.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(k => char.ToUpper(k[0], Tr) + k[1..].ToLower(Tr)));
}
