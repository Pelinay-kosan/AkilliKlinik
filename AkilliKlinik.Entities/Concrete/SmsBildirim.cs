namespace AkilliKlinik.Entities.Concrete;

public class SmsKaydi
{
    public int SmsId { get; set; }
    public int RandevuId { get; set; }
    public string Telefon { get; set; } = "";
    public string Tur { get; set; } = "Hatirlatma";      // Hatirlatma / Bilgi
    public string MesajMetni { get; set; } = "";
    public DateTime GonderimZamani { get; set; }
    public string Durum { get; set; } = "Gonderildi";    // Gonderildi / Yanitlandi / ZamanAsimi
    public string? YanitMetni { get; set; }
    public DateTime? YanitZamani { get; set; }

    // Simülasyon ekranında göstermek için (sorgu ile doldurulur)
    public string? HastaAdSoyad { get; set; }
    public string? DoktorAdSoyad { get; set; }
    public DateTime? RandevuZamani { get; set; }
    public string? RandevuDurumu { get; set; }
}

public class Bildirim
{
    public int BildirimId { get; set; }
    public int AliciKullaniciId { get; set; }
    public int? RandevuId { get; set; }
    public string Baslik { get; set; } = "";
    public string Mesaj { get; set; } = "";
    public bool OkunduMu { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
}
