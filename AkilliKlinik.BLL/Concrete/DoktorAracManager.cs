using System.Globalization;
using AkilliKlinik.BLL.Results;
using AkilliKlinik.BLL.Security;
using AkilliKlinik.DAL.Abstract;
using AkilliKlinik.DAL.Concrete;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Concrete;

/// <summary>Doktorun araçları: hasta arama ve hasta kartı, reçete şablonları, haftalık özet.</summary>
public class DoktorAracManager : ManagerTemel
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly IDoktorAracRepository _arac;
    private readonly IHastaRepository _hastalar;
    private readonly IMuayeneRepository _muayeneler;
    private readonly IRandevuRepository _randevular;
    private readonly ILogRepository _log;

    public DoktorAracManager() : this(new DoktorAracRepository(), new HastaRepository(), new MuayeneRepository(), new RandevuRepository(), new LogRepository()) { }

    public DoktorAracManager(IDoktorAracRepository arac, IHastaRepository hastalar, IMuayeneRepository muayeneler, IRandevuRepository randevular, ILogRepository log)
    {
        _arac = arac; _hastalar = hastalar; _muayeneler = muayeneler; _randevular = randevular; _log = log;
    }

    // ---------------- Hasta arama / kart ----------------

    /// <summary>Ad, soyad, T.C. veya telefonla arar. En az 2 karakter; en fazla 50 sonuç.</summary>
    public IslemSonucu<List<HastaListeDto>> HastaAra(string? metin) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        metin = (metin ?? "").Trim();
        var tum = _hastalar.Listele();
        if (metin.Length < 2) return IslemSonucu<List<HastaListeDto>>.Tamam(tum.Take(50).ToList());
        var sonuc = tum.Where(h => Icerir(h.AdSoyad, metin) || h.TcKimlikNo.StartsWith(metin) || h.Telefon.Contains(metin)).Take(50).ToList();
        return IslemSonucu<List<HastaListeDto>>.Tamam(sonuc);
    });

    public IslemSonucu<HastaKartiVerisi> HastaKarti(int hastaId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        var h = _hastalar.GetirListeDto(hastaId);
        if (h == null) return IslemSonucu<HastaKartiVerisi>.Hata("Hasta bulunamadı.");
        var saglik = _hastalar.SaglikBilgileri(hastaId);
        var randevular = _randevular.HastaRandevulari(hastaId);
        return IslemSonucu<HastaKartiVerisi>.Tamam(new HastaKartiVerisi
        {
            Hasta = h,
            KronikHastaliklar = saglik.Where(x => x.Tur == "Kronik").ToList(),
            Alerjiler = saglik.Where(x => x.Tur == "Alerji").ToList(),
            Gecmis = _muayeneler.HastaGecmisi(hastaId),
            Randevular = randevular,
            BanaGelenSayisi = randevular.Count(r => r.DoktorId == Oturum.DoktorId && r.DurumId == RandevuDurum.Tamamlandi)
        });
    });

    // ---------------- Reçete şablonları ----------------

    public IslemSonucu<List<ReceteSablonuDto>> Sablonlarim() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        return IslemSonucu<List<ReceteSablonuDto>>.Tamam(_arac.Sablonlar(Oturum.DoktorId!.Value));
    });

    public IslemSonucu<int> SablonKaydet(string ad, IEnumerable<ReceteSatirDto> satirlar) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        ad = (ad ?? "").Trim();
        var liste = satirlar.Where(s => s.IlacId > 0).ToList();
        if (ad.Length == 0) return IslemSonucu<int>.Hata("Şablona bir ad verin (ör. Üst solunum yolu enfeksiyonu).");
        if (ad.Length > 80) return IslemSonucu<int>.Hata("Şablon adı en fazla 80 karakter olabilir.");
        if (liste.Count == 0) return IslemSonucu<int>.Hata("Şablona kaydedilecek ilaç yok. Önce reçeteye ilaç ekleyin.");
        if (liste.Any(s => string.IsNullOrWhiteSpace(s.Doz) || string.IsNullOrWhiteSpace(s.KullanimSekli) || s.Adet == 0))
            return IslemSonucu<int>.Hata("Her ilacın dozu, kullanım şekli ve kutu sayısı dolu olmalı.");

        var id = _arac.SablonKaydet(Oturum.DoktorId!.Value, ad, liste);
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "ReceteSablonu", ad);
        return IslemSonucu<int>.Tamam(id, $"\"{ad}\" şablonu kaydedildi ({liste.Count} ilaç).");
    });

    public IslemSonucu SablonSil(int sablonId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        return _arac.SablonSil(sablonId, Oturum.DoktorId!.Value) > 0 ? IslemSonucu.Tamam("Şablon silindi.") : IslemSonucu.Hata("Şablon bulunamadı.");
    });

    /// <summary>Şablonu reçeteye eklerken çağrılır; satırları döndürür ve kullanım sayısını artırır.</summary>
    public IslemSonucu<List<ReceteSatirDto>> SablonuKullan(int sablonId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        var s = _arac.Sablonlar(Oturum.DoktorId!.Value).FirstOrDefault(x => x.SablonId == sablonId);
        if (s == null) return IslemSonucu<List<ReceteSatirDto>>.Hata("Şablon bulunamadı.");
        _arac.SablonKullanildi(sablonId);
        return IslemSonucu<List<ReceteSatirDto>>.Tamam(s.Satirlar);
    });

    // ---------------- Haftalık özet ----------------

    public static DateTime HaftaBasi(DateTime gun) => gun.Date.AddDays(-(((int)gun.DayOfWeek + 6) % 7));

    public IslemSonucu<HaftalikOzetDto> HaftalikOzet(DateTime hafta) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Doktor);
        int d = Oturum.DoktorId!.Value;
        var bas = HaftaBasi(hafta);
        var bit = bas.AddDays(7);
        var gunler = _arac.GunlukOzet(d, bas, bit);
        // Randevusu olmayan günler de grafikte görünsün
        var tam = Enumerable.Range(0, 7).Select(i => bas.AddDays(i))
            .Select(g => gunler.FirstOrDefault(x => x.Gun.Date == g) ?? new GunlukDoktorOzetDto { Gun = g }).ToList();
        var gecen = _arac.GunlukOzet(d, bas.AddDays(-7), bas);
        var (ort, sayi) = _arac.PuanOzeti(d, bas.AddDays(-28), bit);   // puan için son 4 hafta (tek haftada az veri olur)
        return IslemSonucu<HaftalikOzetDto>.Tamam(new HaftalikOzetDto
        {
            HaftaBasi = bas,
            Gunler = tam,
            GecenHaftaToplam = gecen.Sum(g => g.Toplam - g.Iptal),
            GecenHaftaTamamlanan = gecen.Sum(g => g.Tamamlanan),
            EnSikTanilar = _arac.EnSikTanilar(d, bas, bit, 5),
            OrtalamaPuan = ort,
            PuanSayisi = sayi,
            SonYorumlar = _arac.SonYorumlar(d, 3)
        });
    });

    private static bool Icerir(string metin, string aranan)
        => Tr.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}

public class HastaKartiVerisi
{
    public HastaListeDto Hasta { get; set; } = new();
    public List<HastaSaglikBilgisi> KronikHastaliklar { get; set; } = new();
    public List<HastaSaglikBilgisi> Alerjiler { get; set; } = new();
    public List<HastaGecmisDto> Gecmis { get; set; } = new();
    public List<RandevuDetayDto> Randevular { get; set; } = new();
    public int BanaGelenSayisi { get; set; }
}

/// <summary>Duyurular (yönetici yayınlar, herkes kendi rolüne uygun olanları görür) ve işlem kaydı.</summary>
public class DuyuruManager : ManagerTemel
{
    private readonly IDuyuruRepository _duyurular;
    private readonly ILogOkumaRepository _loglar;
    private readonly ILogRepository _log;

    public DuyuruManager() : this(new DuyuruRepository(), new LogOkumaRepository(), new LogRepository()) { }

    public DuyuruManager(IDuyuruRepository duyurular, ILogOkumaRepository loglar, ILogRepository log)
    {
        _duyurular = duyurular; _loglar = loglar; _log = log;
    }

    /// <summary>Oturumdaki kullanıcının rolüne yayındaki duyurular. Hata olursa boş liste (ana sayfa bozulmasın).</summary>
    public List<DuyuruDto> Yayindakiler()
    {
        if (Oturum.Rol is not Rol rol) return new();
        try { return _duyurular.Yayindakiler((byte)rol); }
        catch { return new(); }
    }

    public IslemSonucu<List<DuyuruDto>> Listele() => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        return IslemSonucu<List<DuyuruDto>>.Tamam(_duyurular.Listele());
    });

    public IslemSonucu<int> Kaydet(DuyuruDto d) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        d.Baslik = (d.Baslik ?? "").Trim();
        d.Icerik = (d.Icerik ?? "").Trim();
        if (d.Baslik.Length == 0) return IslemSonucu<int>.Hata("Duyuru başlığını yazın.");
        if (d.Baslik.Length > 120) return IslemSonucu<int>.Hata("Başlık en fazla 120 karakter olabilir.");
        if (d.Icerik.Length == 0) return IslemSonucu<int>.Hata("Duyuru metnini yazın.");
        if (d.Icerik.Length > 1000) return IslemSonucu<int>.Hata("Duyuru metni en fazla 1000 karakter olabilir.");
        if (d.BitisTarihi is DateTime b && b.Date < d.BaslangicTarihi.Date) return IslemSonucu<int>.Hata("Bitiş tarihi başlangıçtan önce olamaz.");
        if (d.Onem > 2) d.Onem = 2;
        if (d.DuyuruId == 0) d.OlusturanKullaniciId = Oturum.Kullanici!.KullaniciId;

        var id = _duyurular.Kaydet(d);
        _log.Ekle(Oturum.Kullanici!.KullaniciId, "DuyuruKaydet", d.Baslik);
        return IslemSonucu<int>.Tamam(id, d.YayindaMi ? "Duyuru yayında." : "Duyuru kaydedildi (şu an yayında değil).");
    });

    public IslemSonucu Sil(int duyuruId) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        _duyurular.Sil(duyuruId);
        return IslemSonucu.Tamam("Duyuru silindi.");
    });

    public IslemSonucu<List<IslemLoguDto>> IslemKaydi(DateTime baslangic, DateTime bitis) => Calistir(() =>
    {
        Oturum.YetkiGerekli(Rol.Yonetici);
        if (bitis < baslangic) return IslemSonucu<List<IslemLoguDto>>.Hata("Bitiş tarihi başlangıçtan önce olamaz.");
        return IslemSonucu<List<IslemLoguDto>>.Tamam(_loglar.Listele(baslangic.Date, bitis.Date.AddDays(1)));
    });
}
