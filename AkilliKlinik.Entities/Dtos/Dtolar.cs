using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.Entities.Dtos;

/// <summary>sp_MusaitSlotlar sonucu. Dolu = true olan slotlar arayüzde pasif gösterilir.</summary>
public class MusaitSlotDto
{
    public DateTime SlotBaslangic { get; set; }
    public DateTime SlotBitis { get; set; }
    public bool Dolu { get; set; }
    public string Neden { get; set; } = "";
    public string Saat => SlotBaslangic.ToString("HH:mm");
}

/// <summary>sp_TriyajOner sonucu + önerilen poliklinikteki doktorlar.</summary>
public class TriyajSonucDto
{
    public int PoliklinikId { get; set; }
    public string Poliklinik { get; set; } = "";
    public int Puan { get; set; }
    public decimal UyumYuzdesi { get; set; }
    public string? EslesenSemptomlar { get; set; }
    public bool VarsayilanOneri { get; set; }
    /// <summary>Öneri Gemini'den geldiyse true; EslesenSemptomlar bu durumda modelin kısa gerekçesidir.</summary>
    public bool YapayZeka { get; set; }
    public bool AcilUyari { get; set; }
    public List<DoktorListeDto> Doktorlar { get; set; } = new();
}

public class DoktorListeDto
{
    public int DoktorId { get; set; }
    public int KullaniciId { get; set; }
    public string Unvan { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public int PoliklinikId { get; set; }
    public string Poliklinik { get; set; } = "";
    public byte MuayeneSuresiDk { get; set; }
    public string Eposta { get; set; } = "";
    public string Telefon { get; set; } = "";
    public bool AktifMi { get; set; }
    public string AdSoyad => $"{Unvan} {Ad} {Soyad}";
    public override string ToString() => AdSoyad;
}

public class HastaListeDto
{
    public int HastaId { get; set; }
    public int KullaniciId { get; set; }
    public string TcKimlikNo { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Eposta { get; set; } = "";
    public DateTime DogumTarihi { get; set; }
    public string Cinsiyet { get; set; } = "";
    public string? KanGrubu { get; set; }
    public string AdSoyad => $"{Ad} {Soyad}";
    public int Yas => (int)((DateTime.Today - DogumTarihi).TotalDays / 365.2425);
}

/// <summary>vw_RandevuDetay satırı. Grid'ler, takvim ve raporlar bunu kullanır.</summary>
public class RandevuDetayDto
{
    public int RandevuId { get; set; }
    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }
    public RandevuDurum DurumId { get; set; }
    public string Durum { get; set; } = "";
    public int HastaId { get; set; }
    public string HastaAdSoyad { get; set; } = "";
    public string HastaTc { get; set; } = "";
    public string HastaTelefon { get; set; } = "";
    public int DoktorId { get; set; }
    public int DoktorKullaniciId { get; set; }
    public string DoktorAdSoyad { get; set; } = "";
    public int PoliklinikId { get; set; }
    public string Poliklinik { get; set; } = "";
    public string PoliklinikRenk { get; set; } = "";
    public string? Sikayet { get; set; }
    public int? OnerilenPoliklinikId { get; set; }
    public string? IptalNedeni { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    /// <summary>Hastanın verdiği memnuniyet puanı (1-5); görünümde yok, BLL doldurur.</summary>
    public byte? Puan { get; set; }
    public string PuanYildiz => Puan is byte p ? new string('★', p) + new string('☆', 5 - p) : "";
}

public class KullaniciListeDto
{
    public int KullaniciId { get; set; }
    public string TcKimlikNo { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Telefon { get; set; } = "";
    public Rol RolId { get; set; }
    public string RolAdi { get; set; } = "";
    public bool AktifMi { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? SonGirisTarihi { get; set; }
}

/// <summary>Hasta kayıt ekranından gelen bilgiler.</summary>
public class HastaKayitDto
{
    public string TcKimlikNo { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Sifre { get; set; } = "";
    public string SifreTekrar { get; set; } = "";
    public DateTime DogumTarihi { get; set; }
    public string Cinsiyet { get; set; } = "K";
    public string? KanGrubu { get; set; }
    public string? Adres { get; set; }
}

/// <summary>Yöneticinin doktor hesabı açarken girdiği bilgiler.</summary>
public class DoktorKayitDto
{
    public string TcKimlikNo { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Sifre { get; set; } = "";
    public int PoliklinikId { get; set; }
    public string Unvan { get; set; } = "Dr.";
    public byte MuayeneSuresiDk { get; set; } = 15;
}

/// <summary>Muayene ekranında kaydedilen her şey tek pakette (tek transaction).</summary>
public class MuayeneKayitDto
{
    public int RandevuId { get; set; }
    public string? Sikayet { get; set; }
    public string? Bulgular { get; set; }
    public string? Notlar { get; set; }
    public List<int> TaniIdleri { get; set; } = new();
    public int? AnaTaniId { get; set; }
    public List<ReceteSatirDto> ReceteSatirlari { get; set; } = new();
}

public class ReceteSatirDto
{
    public int IlacId { get; set; }
    public string IlacAdi { get; set; } = "";
    public string Doz { get; set; } = "";
    public string KullanimSekli { get; set; } = "";
    public byte Adet { get; set; } = 1;
    public byte? GunSayisi { get; set; }
}

/// <summary>Muayene / reçete PDF'i için tüm veri.</summary>
public class MuayeneOzetiDto
{
    public int MuayeneId { get; set; }
    public int HastaId { get; set; }
    public DateTime MuayeneTarihi { get; set; }
    public string HastaAdSoyad { get; set; } = "";
    public string HastaTc { get; set; } = "";
    public DateTime HastaDogumTarihi { get; set; }
    public string DoktorAdSoyad { get; set; } = "";
    public string Poliklinik { get; set; } = "";
    public string? Sikayet { get; set; }
    public string? Bulgular { get; set; }
    public string? Notlar { get; set; }
    public string? ReceteNo { get; set; }
    public List<string> Tanilar { get; set; } = new();
    public List<ReceteSatirDto> Ilaclar { get; set; } = new();
    public List<string> Alerjiler { get; set; } = new();
}

public class HastaGecmisDto
{
    public int MuayeneId { get; set; }
    public int RandevuId { get; set; }
    public string? PoliklinikRenk { get; set; }
    public string? ReceteNo { get; set; }
    public int IlacSayisi { get; set; }
    public DateTime MuayeneTarihi { get; set; }
    public string Poliklinik { get; set; } = "";
    public string DoktorAdSoyad { get; set; } = "";
    public string? Tanilar { get; set; }
    public string? Notlar { get; set; }
}

public class PoliklinikYogunlukDto
{
    public string Poliklinik { get; set; } = "";
    public string Renk { get; set; } = "";
    public int RandevuSayisi { get; set; }
}

public class GelmemeOraniDto
{
    public string Poliklinik { get; set; } = "";
    public int Gelen { get; set; }
    public int Gelmeyen { get; set; }
    public decimal GelmemeYuzdesi { get; set; }
}

public class GunlukRandevuDto
{
    public DateTime Tarih { get; set; }
    public int RandevuSayisi { get; set; }
}

public class DashboardOzetDto
{
    public int BugunRandevu { get; set; }
    public int BugunOnaylanan { get; set; }
    public int AyRandevu { get; set; }
    public decimal GelmemeYuzdesi { get; set; }
    public int AktifDoktor { get; set; }
    public int ToplamHasta { get; set; }
}

// ---------------- Stajyerler ----------------

public class StajyerListeDto
{
    public int StajyerId { get; set; }
    public int KullaniciId { get; set; }
    public int DoktorId { get; set; }
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Okul { get; set; } = "";
    public string? Donem { get; set; }
    public DateTime BaslangicTarihi { get; set; }
    public string DoktorAdSoyad { get; set; } = "";
    public string Poliklinik { get; set; } = "";
    public bool AktifMi { get; set; }
    public int NotSayisi { get; set; }
    public DateTime? SonNotTarihi { get; set; }
    public string AdSoyad => $"{Ad} {Soyad}";
    public int GunSayisi => Math.Max(1, (int)(DateTime.Today - BaslangicTarihi.Date).TotalDays + 1);
}

public class StajyerDoktorNotuDto
{
    public int NotId { get; set; }
    public int StajyerId { get; set; }
    public int? HastaId { get; set; }
    public string? HastaAdSoyad { get; set; }
    public string Konu { get; set; } = "";
    public string Icerik { get; set; } = "";
    public DateTime Tarih { get; set; }
}

/// <summary>Stajyerin göreceği hasta satırı: danışman doktorunun hastaları + stajyerin çalışma notu.</summary>
public class StajyerHastaDto
{
    public int HastaId { get; set; }
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string TcKimlikNo { get; set; } = "";
    public DateTime DogumTarihi { get; set; }
    public string Cinsiyet { get; set; } = "";
    public string? KanGrubu { get; set; }
    public int RandevuSayisi { get; set; }
    public DateTime? SonRandevu { get; set; }
    public DateTime? SiradakiRandevu { get; set; }
    public string? SonSikayet { get; set; }
    public string? CalismaNotu { get; set; }
    public DateTime? NotTarihi { get; set; }
    public string AdSoyad => $"{Ad} {Soyad}";
    public int Yas => (int)((DateTime.Today - DogumTarihi).TotalDays / 365.2425);
    /// <summary>KVKK: stajyer T.C. numarasının tamamını görmez.</summary>
    public string MaskeliTc => TcKimlikNo.Length == 11 ? $"{TcKimlikNo[..3]}*****{TcKimlikNo[^3..]}" : "";
}

public class StajyerKayitDto
{
    public string TcKimlikNo { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Sifre { get; set; } = "";
    public int DoktorId { get; set; }
    public string Okul { get; set; } = "";
    public string? Donem { get; set; }
}

// ---------------- Bekleme listesi ve değerlendirme ----------------

public class BeklemeKaydiDto
{
    public int KayitId { get; set; }
    public int HastaId { get; set; }
    public int HastaKullaniciId { get; set; }
    public string HastaAdSoyad { get; set; } = "";
    public string HastaTelefon { get; set; } = "";
    public int DoktorId { get; set; }
    public string DoktorAdSoyad { get; set; } = "";
    public string Poliklinik { get; set; } = "";
    public DateTime Tarih { get; set; }
    public byte Durum { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? BildirimZamani { get; set; }
    public DateTime? BosalanSaat { get; set; }
    public string DurumMetni => Durum switch
    {
        0 => "Sırada bekliyor",
        1 => BosalanSaat is DateTime s ? $"Yer açıldı: {s:HH:mm} (SMS gönderildi)" : "Haber verildi",
        _ => "İptal edildi"
    };
}

public class DegerlendirmeDto
{
    public int RandevuId { get; set; }
    public byte Puan { get; set; }
    public string? Yorum { get; set; }
    public DateTime Tarih { get; set; }
}

// ---------------- Doktor: reçete şablonları, haftalık özet ----------------

public class ReceteSablonuDto
{
    public int SablonId { get; set; }
    public int DoktorId { get; set; }
    public string Ad { get; set; } = "";
    public int KullanimSayisi { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public List<ReceteSatirDto> Satirlar { get; set; } = new();
    public string Ozet => string.Join(", ", Satirlar.Select(s => s.IlacAdi));
}

public class SablonSatirKaydi
{
    public int SablonId { get; set; }
    public int IlacId { get; set; }
    public string IlacAdi { get; set; } = "";
    public string Doz { get; set; } = "";
    public string KullanimSekli { get; set; } = "";
    public byte Adet { get; set; }
    public byte? GunSayisi { get; set; }
}

public class GunlukDoktorOzetDto
{
    public DateTime Gun { get; set; }
    public int Toplam { get; set; }
    public int Tamamlanan { get; set; }
    public int Gelmedi { get; set; }
    public int Iptal { get; set; }
    public int Bekleyen => Math.Max(0, Toplam - Tamamlanan - Gelmedi - Iptal);
}

/// <summary>Dashboard: seçili aralıkta her randevu durumundan kaç tane var.</summary>
public class DurumSayiDto
{
    public RandevuDurum DurumId { get; set; }
    public string Durum { get; set; } = "";
    public int Adet { get; set; }
}

public class AdSayiDto
{
    public string Ad { get; set; } = "";
    public int Sayi { get; set; }
}

public class HaftalikOzetDto
{
    public DateTime HaftaBasi { get; set; }
    public List<GunlukDoktorOzetDto> Gunler { get; set; } = new();
    public int GecenHaftaToplam { get; set; }
    public int GecenHaftaTamamlanan { get; set; }
    public List<AdSayiDto> EnSikTanilar { get; set; } = new();
    public decimal? OrtalamaPuan { get; set; }
    public int PuanSayisi { get; set; }
    public List<DegerlendirmeYorumDto> SonYorumlar { get; set; } = new();
    public int Toplam => Gunler.Sum(g => g.Toplam - g.Iptal);
    public int Tamamlanan => Gunler.Sum(g => g.Tamamlanan);
    public int Gelmedi => Gunler.Sum(g => g.Gelmedi);
}

public class DegerlendirmeYorumDto
{
    public byte Puan { get; set; }
    public string? Yorum { get; set; }
    public DateTime Tarih { get; set; }
    public string HastaAdSoyad { get; set; } = "";
}

// ---------------- Yönetici: duyurular, işlem kaydı ----------------

public class DuyuruDto
{
    public int DuyuruId { get; set; }
    public string Baslik { get; set; } = "";
    public string Icerik { get; set; } = "";
    public byte? HedefRolId { get; set; }
    public string Hedef => HedefRolId switch { null => "Herkes", 1 => "Hastalar", 2 => "Doktorlar", 3 => "Yöneticiler", 4 => "Asistanlar", _ => "?" };
    public byte Onem { get; set; }
    public string OnemMetni => Onem switch { 2 => "Acil", 1 => "Önemli", _ => "Bilgi" };
    public DateTime BaslangicTarihi { get; set; }
    public DateTime? BitisTarihi { get; set; }
    public bool AktifMi { get; set; }
    public int OlusturanKullaniciId { get; set; }
    public string OlusturanAdSoyad { get; set; } = "";
    public DateTime OlusturmaTarihi { get; set; }
    public bool YayindaMi => AktifMi && BaslangicTarihi.Date <= DateTime.Today && (BitisTarihi == null || BitisTarihi.Value.Date >= DateTime.Today);
}

public class IslemLoguDto
{
    public int LogId { get; set; }
    public DateTime Tarih { get; set; }
    public int? KullaniciId { get; set; }
    public string? KullaniciAdSoyad { get; set; }
    public string? RolAdi { get; set; }
    public string Islem { get; set; } = "";
    public string? Detay { get; set; }
    public string IslemAciklama => Islem switch
    {
        "Giris" => "Giriş yaptı",
        "Cikis" => "Çıkış yaptı",
        "HataliGiris" => "Hatalı giriş denemesi",
        "SifreDegistir" => "Şifresini değiştirdi",
        "HastaKayit" => "Hasta kaydı oluşturdu",
        "DoktorHesabiOlustur" => "Doktor hesabı açtı",
        "YoneticiHesabiOlustur" => "Yönetici hesabı açtı",
        "StajyerHesabiOlustur" => "Asistan hesabı açtı",
        "RandevuAl" => "Randevu aldı",
        "RandevuIptal" => "Randevu iptal etti",
        "MuayeneKaydet" => "Muayene kaydetti",
        "StajyerNotuEkle" => "Asistan notu yazdı",
        "BeklemeListesi" => "Bekleme listesine girdi",
        "BeklemeBildirimi" => "Bekleme listesine SMS gitti",
        "Degerlendirme" => "Randevuyu puanladı",
        "DuyuruKaydet" => "Duyuru yayınladı / düzenledi",
        "ReceteSablonu" => "Reçete şablonu kaydetti",
        _ => Islem
    };
}
