using AkilliKlinik.Entities.Enums;

namespace AkilliKlinik.Entities.Concrete;

public class Randevu
{
    public int RandevuId { get; set; }
    public int HastaId { get; set; }
    public int DoktorId { get; set; }
    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }
    public RandevuDurum DurumId { get; set; } = RandevuDurum.Beklemede;
    public string? Sikayet { get; set; }
    public int? OnerilenPoliklinikId { get; set; }
    public string? IptalNedeni { get; set; }
    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? GuncellemeTarihi { get; set; }
}

public class Muayene
{
    public int MuayeneId { get; set; }
    public int RandevuId { get; set; }
    public string? Sikayet { get; set; }
    public string? Bulgular { get; set; }
    public string? Notlar { get; set; }
    public DateTime MuayeneTarihi { get; set; }
}

public class Tani
{
    public int TaniId { get; set; }
    public string IcdKodu { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Gorunen => $"{IcdKodu} - {Ad}";
}

public class MuayeneTanisi
{
    public int MuayeneId { get; set; }
    public int TaniId { get; set; }
    public bool AnaTaniMi { get; set; }
}

public class Ilac
{
    public int IlacId { get; set; }
    public string Ad { get; set; } = "";
    public string? EtkenMadde { get; set; }
    public string? Form { get; set; }
}

public class Recete
{
    public int ReceteId { get; set; }
    public int MuayeneId { get; set; }
    public string ReceteNo { get; set; } = "";
    public DateTime Tarih { get; set; }
}

public class ReceteIlaci
{
    public int ReceteIlacId { get; set; }
    public int ReceteId { get; set; }
    public int IlacId { get; set; }
    public string Doz { get; set; } = "";
    public string KullanimSekli { get; set; } = "";
    public byte Adet { get; set; } = 1;
    public byte? GunSayisi { get; set; }

    /// <summary>Grid'de göstermek için (veritabanında yok, sorgu ile doldurulur).</summary>
    public string? IlacAdi { get; set; }
}
