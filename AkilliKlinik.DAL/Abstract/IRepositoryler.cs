using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.DAL.Abstract;

public interface IKullaniciRepository
{
    Kullanici? GetirEpostaIle(string eposta);
    Kullanici? GetirIdIle(int kullaniciId);
    bool EpostaVarMi(string eposta);
    bool TcVarMi(string tcKimlikNo);
    /// <summary>Kullanıcı + hasta kaydını tek transaction'da ekler; yeni HastaId döner.</summary>
    int HastaKaydet(Kullanici kullanici, Hasta hasta);
    /// <summary>Kullanıcı + doktor kaydını tek transaction'da ekler; yeni DoktorId döner.</summary>
    int DoktorKaydet(Kullanici kullanici, Doktor doktor);
    int YoneticiKaydet(Kullanici kullanici);
    void SonGirisGuncelle(int kullaniciId);
    void SifreGuncelle(int kullaniciId, string hash, string salt);
    void AktiflikDegistir(int kullaniciId, bool aktif);
    void IletisimGuncelle(int kullaniciId, string eposta, string telefon);
    List<KullaniciListeDto> Listele(Rol? rol = null);
}

public interface IHastaRepository
{
    Hasta? GetirKullaniciIdIle(int kullaniciId);
    Hasta? GetirIdIle(int hastaId);
    HastaListeDto? GetirListeDto(int hastaId);
    List<HastaListeDto> Listele();
    void Guncelle(Hasta hasta);
    List<HastaSaglikBilgisi> SaglikBilgileri(int hastaId);
    int SaglikBilgisiEkle(HastaSaglikBilgisi bilgi);
    void SaglikBilgisiSil(int bilgiId);
}

public interface IPoliklinikRepository
{
    List<Poliklinik> Listele(bool sadeceAktif = true);
    Poliklinik? GetirAdIle(string ad);
    int Ekle(Poliklinik poliklinik);
    void Guncelle(Poliklinik poliklinik);
}

public interface IDoktorRepository
{
    Doktor? GetirKullaniciIdIle(int kullaniciId);
    Doktor? GetirIdIle(int doktorId);
    DoktorListeDto? GetirListeDto(int doktorId);
    List<DoktorListeDto> Listele(int? poliklinikId = null, bool sadeceAktif = true);
    void Guncelle(Doktor doktor);
    List<DoktorCalismaSaati> CalismaSaatleri(int doktorId);
    /// <summary>Doktorun haftalık çalışma planını tek seferde değiştirir.</summary>
    void CalismaSaatleriKaydet(int doktorId, IEnumerable<DoktorCalismaSaati> saatler);
    List<DoktorIzni> Izinler(int doktorId);
    int IzinEkle(DoktorIzni izin);
    void IzinSil(int izinId);
}

public interface ITriyajRepository
{
    List<TriyajSonucDto> Oner(string sikayetMetni);
    List<Semptom> Semptomlar();
    List<SemptomAnahtarKelime> AnahtarKelimeler(int semptomId);
    List<SemptomPoliklinik> Eslesmeler(int semptomId);
    int SemptomEkle(string ad);
    void SemptomSil(int semptomId);
    /// <summary>Bir semptomun anahtar kelimelerini ve poliklinik ağırlıklarını tek transaction'da yeniler.</summary>
    void SemptomTanimKaydet(int semptomId, IEnumerable<string> kelimeler, IEnumerable<SemptomPoliklinik> eslesmeler);
}

public interface IRandevuRepository
{
    List<MusaitSlotDto> MusaitSlotlar(int doktorId, DateTime tarih);
    int Olustur(int hastaId, int doktorId, DateTime baslangic, string? sikayet, int? onerilenPoliklinikId);
    Randevu? GetirIdIle(int randevuId);
    RandevuDetayDto? GetirDetay(int randevuId);
    List<RandevuDetayDto> HastaRandevulari(int hastaId);
    List<RandevuDetayDto> DoktorRandevulari(int doktorId, DateTime baslangic, DateTime bitis);
    List<RandevuDetayDto> Listele(DateTime baslangic, DateTime bitis, int? poliklinikId = null, RandevuDurum? durum = null);
    void DurumGuncelle(int randevuId, RandevuDurum durum, string? iptalNedeni = null);
    int GelmeyenleriIsaretle();
    /// <summary>Verilen gündeki, henüz SMS gönderilmemiş (Beklemede) randevular.</summary>
    List<RandevuDetayDto> SmsBekleyenler(DateTime gun);
}

public interface IMuayeneRepository
{
    Muayene? GetirRandevuIdIle(int randevuId);
    List<Tani> Tanilar();
    List<Ilac> Ilaclar();
    /// <summary>Muayene, tanılar, reçete ve reçete satırlarını kaydeder, randevuyu Tamamlandı yapar. MuayeneId döner.</summary>
    int Kaydet(MuayeneKayitDto kayit, string? receteNo);
    List<int> MuayeneTanilari(int muayeneId);
    List<ReceteSatirDto> ReceteSatirlari(int muayeneId);
    MuayeneOzetiDto? Ozet(int muayeneId);
    List<HastaGecmisDto> HastaGecmisi(int hastaId);
    int BugunkuReceteSayisi();
}

public interface ISmsRepository
{
    int Ekle(SmsKaydi sms);
    List<SmsKaydi> Listele(DateTime baslangic, DateTime bitis);
    int? RandevuIdGetir(int smsId);
    /// <summary>sp_SmsYanitIsle: SMS'i yanıtlandı yapar, randevu durumunu günceller, doktora bildirim yazar.</summary>
    RandevuDurum YanitIsle(int smsId, SmsYaniti yanit);
}

public interface IBildirimRepository
{
    int Ekle(Bildirim bildirim);
    List<Bildirim> Okunmamislar(int kullaniciId);
    void OkunduIsaretle(IEnumerable<int> bildirimIdleri);
    /// <summary>Bildirim merkezi (zil) için son bildirimler, okunmuşlar dahil, yeniden eskiye.</summary>
    List<Bildirim> Sonlar(int kullaniciId, int adet);
    void TumunuOkundu(int kullaniciId);
}

public interface IRaporRepository
{
    DashboardOzetDto Ozet(DateTime baslangic, DateTime bitis);
    List<PoliklinikYogunlukDto> PoliklinikYogunluk(DateTime baslangic, DateTime bitis);
    List<GelmemeOraniDto> GelmemeOrani(DateTime baslangic, DateTime bitis);
    List<GunlukRandevuDto> GunlukRandevu(DateTime baslangic, DateTime bitis);
    List<DurumSayiDto> DurumDagilimi(DateTime baslangic, DateTime bitis);
}

public interface ILogRepository
{
    void Ekle(int? kullaniciId, string islem, string? detay = null);
}

public interface IStajyerRepository
{
    StajyerListeDto? GetirKullaniciIdIle(int kullaniciId);
    StajyerListeDto? GetirIdIle(int stajyerId);
    List<StajyerListeDto> DoktorunStajyerleri(int doktorId);
    List<StajyerListeDto> Listele();
    /// <summary>Kullanıcı + stajyer kaydını tek transaction'da ekler; yeni StajyerId döner.</summary>
    int Kaydet(Kullanici kullanici, Stajyer stajyer);
    void DoktorDegistir(int stajyerId, int doktorId);

    List<StajyerDoktorNotuDto> DoktorNotlari(int stajyerId);
    int DoktorNotuEkle(StajyerDoktorNotu not);
    /// <summary>Notu yalnızca stajyerin danışman doktoru silebilir; silinen satır sayısını döndürür.</summary>
    int DoktorNotuSil(int notId, int doktorId);

    /// <summary>Doktorun randevu kaydı olan hastaları; stajyerId verilirse o stajyerin çalışma notu da gelir.</summary>
    List<StajyerHastaDto> DoktorHastalari(int doktorId, int? stajyerId);
    void CalismaNotuKaydet(int stajyerId, int hastaId, string? icerik);
}

public interface IHastaHizmetRepository
{
    int BeklemeEkle(int hastaId, int doktorId, DateTime tarih);
    bool BeklemeVarMi(int hastaId, int doktorId, DateTime tarih);
    List<BeklemeKaydiDto> HastaBeklemeleri(int hastaId);
    /// <summary>Verilen doktor ve gün için sıradaki (en eski) bekleyen kayıtlar.</summary>
    List<BeklemeKaydiDto> Bekleyenler(int doktorId, DateTime tarih);
    void BeklemeDurum(int kayitId, byte durum, DateTime? bosalanSaat = null);
    BeklemeKaydiDto? BeklemeGetir(int kayitId);

    void DegerlendirmeKaydet(int randevuId, byte puan, string? yorum);
    Dictionary<int, byte> HastaPuanlari(int hastaId);
    DegerlendirmeDto? Degerlendirme(int randevuId);
}

public interface IDoktorAracRepository
{
    List<ReceteSablonuDto> Sablonlar(int doktorId);
    int SablonKaydet(int doktorId, string ad, IEnumerable<ReceteSatirDto> satirlar);
    int SablonSil(int sablonId, int doktorId);
    void SablonKullanildi(int sablonId);

    List<GunlukDoktorOzetDto> GunlukOzet(int doktorId, DateTime baslangic, DateTime bitis);
    List<AdSayiDto> EnSikTanilar(int doktorId, DateTime baslangic, DateTime bitis, int adet);
    (decimal? Ortalama, int Sayi) PuanOzeti(int doktorId, DateTime baslangic, DateTime bitis);
    List<DegerlendirmeYorumDto> SonYorumlar(int doktorId, int adet);
}

public interface IDuyuruRepository
{
    List<DuyuruDto> Listele();
    List<DuyuruDto> Yayindakiler(byte rolId);
    int Kaydet(DuyuruDto d);
    void Sil(int duyuruId);
}

public interface ILogOkumaRepository
{
    List<IslemLoguDto> Listele(DateTime baslangic, DateTime bitis, int enFazla = 2000);
}
