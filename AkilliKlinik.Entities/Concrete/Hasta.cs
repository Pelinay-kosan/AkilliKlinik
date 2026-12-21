namespace AkilliKlinik.Entities.Concrete;

public class Hasta
{
    public int HastaId { get; set; }
    public int KullaniciId { get; set; }
    public DateTime DogumTarihi { get; set; }
    public string Cinsiyet { get; set; } = "K";   // K / E
    public string? KanGrubu { get; set; }
    public string? Adres { get; set; }
    public string? AcilDurumKisi { get; set; }
    public string? AcilDurumTelefon { get; set; }

    public int Yas => (int)((DateTime.Today - DogumTarihi).TotalDays / 365.2425);
}

public class HastaSaglikBilgisi
{
    public int BilgiId { get; set; }
    public int HastaId { get; set; }
    public string Tur { get; set; } = "Kronik";   // Kronik / Alerji
    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }
    public DateTime KayitTarihi { get; set; }
}
