namespace AkilliKlinik.Entities.Concrete;

public class Poliklinik
{
    public int PoliklinikId { get; set; }
    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }
    public string Renk { get; set; } = "#4F81BD";
    public bool AktifMi { get; set; } = true;

    public override string ToString() => Ad;
}

public class Doktor
{
    public int DoktorId { get; set; }
    public int KullaniciId { get; set; }
    public int PoliklinikId { get; set; }
    public string Unvan { get; set; } = "Dr.";
    public byte MuayeneSuresiDk { get; set; } = 15;
}

public class DoktorCalismaSaati
{
    public int CalismaId { get; set; }
    public int DoktorId { get; set; }
    /// <summary>1 = Pazartesi ... 7 = Pazar</summary>
    public byte Gun { get; set; }
    public TimeSpan BaslangicSaati { get; set; }
    public TimeSpan BitisSaati { get; set; }
    public TimeSpan? OgleArasiBaslangic { get; set; }
    public TimeSpan? OgleArasiBitis { get; set; }
}

public class DoktorIzni
{
    public int IzinId { get; set; }
    public int DoktorId { get; set; }
    public DateTime BaslangicTarihi { get; set; }
    public DateTime BitisTarihi { get; set; }
    public string? Aciklama { get; set; }
}
