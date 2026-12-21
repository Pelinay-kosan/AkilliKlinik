using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.Entities.Concrete;

public class Kullanici
{
    public int KullaniciId { get; set; }
    public string TcKimlikNo { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string SifreHash { get; set; } = "";
    public string SifreSalt { get; set; } = "";
    public Rol RolId { get; set; }
    public bool AktifMi { get; set; } = true;
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? SonGirisTarihi { get; set; }

    public string AdSoyad => $"{Ad} {Soyad}";
}

public class IslemLogu
{
    public int LogId { get; set; }
    public int? KullaniciId { get; set; }
    public string Islem { get; set; } = "";
    public string? Detay { get; set; }
    public DateTime Tarih { get; set; }
}
