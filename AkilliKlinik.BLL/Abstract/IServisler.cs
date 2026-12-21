using AkilliKlinik.BLL.Results;
using AkilliKlinik.Entities.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.BLL.Abstract;

public interface IAuthService
{
    IslemSonucu<Kullanici> GirisYap(string eposta, string sifre);
    IslemSonucu<int> HastaKayit(HastaKayitDto kayit);
    IslemSonucu<int> DoktorHesabiOlustur(DoktorKayitDto kayit);
    IslemSonucu<int> StajyerHesabiOlustur(StajyerKayitDto kayit);
    IslemSonucu<int> YoneticiHesabiOlustur(string tc, string ad, string soyad, string eposta, string telefon, string sifre);
    IslemSonucu SifreDegistir(string eskiSifre, string yeniSifre, string yeniSifreTekrar);
    void CikisYap();
}

public interface ITriyajService
{
    /// <summary>Şikayete göre en uygun (en fazla 3) polikliniği ve her birindeki doktorları önerir.</summary>
    IslemSonucu<List<TriyajSonucDto>> Oner(string sikayet);
}

public interface IRandevuService
{
    IslemSonucu<List<MusaitSlotDto>> MusaitSlotlar(int doktorId, DateTime tarih);
    IslemSonucu<int> RandevuAl(int doktorId, DateTime baslangic, string? sikayet, int? onerilenPoliklinikId);
    IslemSonucu<int> RandevuAlHastaAdina(int hastaId, int doktorId, DateTime baslangic, string? sikayet);
    IslemSonucu<List<RandevuDetayDto>> Randevularim();
    IslemSonucu<List<RandevuDetayDto>> DoktorTakvimi(DateTime baslangic, DateTime bitis, int? doktorId = null);
    IslemSonucu<List<RandevuDetayDto>> Listele(DateTime baslangic, DateTime bitis, int? poliklinikId = null, RandevuDurum? durum = null);
    IslemSonucu Iptal(int randevuId, string neden);
    IslemSonucu DurumDegistir(int randevuId, RandevuDurum durum);
    IslemSonucu<int> GelmeyenleriIsaretle();
}

public interface IMuayeneService
{
    IslemSonucu<MuayeneEkranVerisi> EkranVerisi(int randevuId);
    IslemSonucu<int> Kaydet(MuayeneKayitDto kayit);
    IslemSonucu<MuayeneOzetiDto> Ozet(int muayeneId);
    List<Tani> Tanilar();
    List<Ilac> Ilaclar();
}

public interface ISmsService
{
    IslemSonucu<int> HatirlatmalariGonder(DateTime gun);
    IslemSonucu<RandevuDurum> YanitIsle(int smsId, SmsYaniti yanit);
    IslemSonucu<List<SmsKaydi>> Listele(DateTime gun);
}

public interface IBildirimService
{
    /// <summary>Oturumdaki kullanıcının okunmamış bildirimlerini döndürür ve okundu işaretler.</summary>
    List<Bildirim> YenileriAl();
}

public interface IRaporService
{
    IslemSonucu<DashboardVerisi> Dashboard(DateTime baslangic, DateTime bitis);
}

/// <summary>Muayene ekranının açılışta ihtiyaç duyduğu her şey.</summary>
public class MuayeneEkranVerisi
{
    public RandevuDetayDto Randevu { get; set; } = new();
    public HastaListeDto Hasta { get; set; } = new();
    public List<HastaSaglikBilgisi> KronikHastaliklar { get; set; } = new();
    public List<HastaSaglikBilgisi> Alerjiler { get; set; } = new();
    public List<HastaGecmisDto> Gecmis { get; set; } = new();
    public Muayene? MevcutMuayene { get; set; }
    public List<int> MevcutTanilar { get; set; } = new();
    public List<ReceteSatirDto> MevcutRecete { get; set; } = new();
}

public class DashboardVerisi
{
    public DashboardOzetDto Ozet { get; set; } = new();
    public List<PoliklinikYogunlukDto> PoliklinikYogunluk { get; set; } = new();
    public List<GelmemeOraniDto> GelmemeOrani { get; set; } = new();
    public List<GunlukRandevuDto> GunlukRandevu { get; set; } = new();
    public List<DurumSayiDto> DurumDagilimi { get; set; } = new();
}
